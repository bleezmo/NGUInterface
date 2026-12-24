using System.Text.RegularExpressions;
using Microsoft.Data.Sqlite;
using NumbersGoUp.Local;
using NumbersGoUp.Utils;
using NumbersGoUpBase.Services;

namespace NGUInterface.Services
{
    /// <summary>What a refresh from the fund download did: the new count, and the old picks the download doesn't have.</summary>
    public sealed record PickRefreshResult(int Count, IReadOnlyList<TickerPickEntry> Missing);

    /// <summary>
    /// Reads and edits the ticker picks: the TickerPicks table in the stocks database, which the runner reads on its next
    /// run. A ticker added by hand takes the score of the ticker it's inserted above (or of the last ticker, at the end). A
    /// refresh replaces the whole list with the fund's holdings (see <see cref="TickerPickDownloadService"/>) and remembers
    /// the old picks it dropped, so they can be added back.
    /// </summary>
    public class TickerPickEditor
    {
        private static readonly Regex SYMBOL = new("^[A-Z][A-Z0-9./-]{0,9}$", RegexOptions.Compiled);
        private readonly IConfiguration _configuration;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILoggerFactory _loggerFactory;
        private readonly ITickerPickStore _store;
        private readonly SemaphoreSlim _lock = new(1, 1);
        private List<TickerPickEntry> _missing = new();

        /// <summary>The database file holding the TickerPicks table.</summary>
        public string DatabasePath { get; }

        public TickerPickEditor(IConfiguration configuration, IHttpClientFactory httpClientFactory, ILoggerFactory loggerFactory)
        {
            _configuration = configuration;
            _httpClientFactory = httpClientFactory;
            _loggerFactory = loggerFactory;
            var connectionString = SqliteDatabase.GetConnectionString(configuration);
            DatabasePath = new SqliteConnectionStringBuilder(connectionString).DataSource;
            _store = new SqliteTickerPickStore(connectionString);
        }

        /// <summary>Old picks the last refresh dropped and that haven't been added back or dismissed.</summary>
        public IReadOnlyList<TickerPickEntry> Missing => _missing;

        public static string Normalize(string? symbol) => (symbol ?? string.Empty).Trim().ToUpperInvariant();

        public async Task<List<TickerPickEntry>> Load()
        {
            await _lock.WaitAsync();
            try { return await _store.Load(); }
            finally { _lock.Release(); }
        }

        /// <summary>When the list was last saved, in local time; null when it's empty.</summary>
        public async Task<DateTime?> LastSaved() => (await _store.LastUpdatedUtc())?.ToLocalTime();

        /// <summary>
        /// Inserts <paramref name="symbol"/> above <paramref name="aboveSymbol"/> with that ticker's score, or at the end with
        /// the last ticker's score when <paramref name="aboveSymbol"/> is null (100 in an empty list). Returns the new pick.
        /// </summary>
        public async Task<TickerPickEntry> Add(string symbol, string? aboveSymbol)
        {
            symbol = Normalize(symbol);
            if (!SYMBOL.IsMatch(symbol)) { throw new ArgumentException($"\"{symbol}\" isn't a ticker symbol"); }
            await _lock.WaitAsync();
            try
            {
                var rows = await _store.Load();
                if (rows.Any(r => r.Symbol == symbol)) { throw new InvalidOperationException($"{symbol} is already a pick"); }
                var index = aboveSymbol == null ? rows.Count : rows.FindIndex(r => r.Symbol == aboveSymbol);
                if (index < 0) { throw new InvalidOperationException($"{aboveSymbol} isn't in the picks any more"); }
                var score = index < rows.Count ? rows[index].Score : rows.Count > 0 ? rows[^1].Score : 100;
                var missing = _missing.FirstOrDefault(m => m.Symbol == symbol);
                var row = new TickerPickEntry(symbol, score, missing?.Sector ?? string.Empty, missing?.Name ?? string.Empty);
                rows.Insert(index, row);
                await _store.Save(rows);
                _missing = _missing.Where(m => m.Symbol != symbol).ToList();
                return row;
            }
            finally { _lock.Release(); }
        }

        public async Task Remove(string symbol)
        {
            await _lock.WaitAsync();
            try
            {
                var rows = await _store.Load();
                if (rows.RemoveAll(r => r.Symbol == symbol) > 0) { await _store.Save(rows); }
            }
            finally { _lock.Release(); }
        }

        public void DismissMissing(string? symbol = null) =>
            _missing = symbol == null ? new() : _missing.Where(m => m.Symbol != symbol).ToList();

        /// <summary>Replaces the picks with the fund's latest holdings; the old list is saved as a CSV first.</summary>
        public async Task<PickRefreshResult> Refresh(CancellationToken cancellationToken = default)
        {
            await _lock.WaitAsync(cancellationToken);
            try
            {
                var before = await _store.Load(cancellationToken);
                var service = new TickerPickDownloadService(_configuration, _httpClientFactory, _store, new LocalJobCancellation(cancellationToken), _loggerFactory.CreateLogger<TickerPickDownloadService>());
                var after = await service.Refresh(force: true);
                var symbols = after!.Select(r => r.Symbol).ToHashSet();
                // Most dropped picks are still in the fund, only too small to be picked, so their sector is known if they're added back.
                _missing = before.Where(r => !symbols.Contains(r.Symbol))
                                 .Select(r => service.FundSectors.TryGetValue(r.Symbol, out var sector) ? r with { Sector = sector } : r).ToList();
                return new PickRefreshResult(after.Count, _missing);
            }
            finally { _lock.Release(); }
        }
    }
}
