using Microsoft.EntityFrameworkCore;
using NumbersGoUp.Models;
using NumbersGoUp.Utils;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace NumbersGoUp.Local
{
    /// <summary>The ticker picks list in the local database's TickerPicks table, shared by the runner and NGUInterface.</summary>
    public class SqliteTickerPickStore : ITickerPickStore
    {
        private readonly string _connectionString;
        internal TimeProvider Clock { get; set; } = TimeProvider.System;

        public SqliteTickerPickStore(string connectionString) => _connectionString = connectionString;

        private SqliteStocksContext Open()
        {
            var options = new DbContextOptionsBuilder<SqliteStocksContext>();
            SqliteDatabase.Configure(options, _connectionString);
            return new SqliteStocksContext(options.Options);
        }

        public async Task<List<TickerPickEntry>> Load(CancellationToken cancellationToken = default)
        {
            await using var context = Open();
            var rows = await context.TickerPicks.AsNoTracking().OrderBy(p => p.SortOrder).ThenBy(p => p.Id).ToListAsync(cancellationToken);
            return rows.Select(p => new TickerPickEntry(p.Symbol, p.Score, p.Sector ?? string.Empty, p.Name ?? string.Empty)).ToList();
        }

        /// <summary>Replaces every row in one transaction, so a reader sees the old list or the new one, never a mix.</summary>
        public async Task Save(IReadOnlyList<TickerPickEntry> picks, CancellationToken cancellationToken = default)
        {
            var duplicate = picks.GroupBy(p => p.Symbol).FirstOrDefault(g => g.Count() > 1);
            if (duplicate != null) { throw new InvalidOperationException($"{duplicate.Key} is in the picks twice"); }
            var now = Clock.GetUtcNow().UtcDateTime;
            await using var context = Open();
            await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
            await context.TickerPicks.ExecuteDeleteAsync(cancellationToken);
            context.TickerPicks.AddRange(picks.Select((p, i) => new StoredTickerPick
            {
                Symbol = p.Symbol,
                Score = p.Score,
                Sector = Truncate(p.Sector, 64),
                Name = Truncate(p.Name, 128),
                SortOrder = i,
                UpdatedUtc = now,
            }));
            await context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        public async Task<int> SaveSectors(IReadOnlyDictionary<string, string> sectors, CancellationToken cancellationToken = default)
        {
            await using var context = Open();
            var changed = new HashSet<string>();
            string New(string symbol, string current) => sectors.TryGetValue(symbol, out var sector) && !string.IsNullOrWhiteSpace(sector) && Truncate(sector, 64) != current ? Truncate(sector, 64) : null;
            foreach (var pick in await context.TickerPicks.ToListAsync(cancellationToken)) { if (New(pick.Symbol, pick.Sector) is { } sector) { pick.Sector = sector; changed.Add(pick.Symbol); } }
            foreach (var ticker in await context.Tickers.ToListAsync(cancellationToken)) { if (New(ticker.Symbol, ticker.Sector) is { } sector) { ticker.Sector = sector; changed.Add(ticker.Symbol); } }
            foreach (var ticker in await context.TickerBank.ToListAsync(cancellationToken)) { if (New(ticker.Symbol, ticker.Sector) is { } sector) { ticker.Sector = sector; changed.Add(ticker.Symbol); } }
            await context.SaveChangesAsync(cancellationToken);
            return changed.Count;
        }

        public async Task<DateTime?> LastUpdatedUtc(CancellationToken cancellationToken = default)
        {
            await using var context = Open();
            var updated = await context.TickerPicks.Select(p => (DateTime?)p.UpdatedUtc).MaxAsync(cancellationToken);
            return updated.HasValue ? DateTime.SpecifyKind(updated.Value, DateTimeKind.Utc) : null;
        }

        private static string Truncate(string value, int length) => (value ?? string.Empty).Length <= length ? value ?? string.Empty : value.Substring(0, length);
    }
}
