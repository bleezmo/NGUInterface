using Microsoft.EntityFrameworkCore;
using NumbersGoUp.Local;
using NumbersGoUp.Models;

namespace NGUInterface.Services
{
    /// <summary>
    /// The current Tickers (the stocks the trader ranks and trades) and TickerBank (fundamentals for every pick and held
    /// stock) tables, with each symbol's pick score from TickerPicks (null when it isn't a pick).
    /// </summary>
    public sealed record TickerTables(IReadOnlyList<Ticker> Tickers, IReadOnlyList<BankTicker> Bank, IReadOnlyDictionary<string, double> PickScores);

    public class TickerTableReader
    {
        private readonly string _connectionString;

        public TickerTableReader(IConfiguration configuration) => _connectionString = SqliteDatabase.GetConnectionString(configuration);

        public async Task<TickerTables> Load(CancellationToken cancellationToken = default)
        {
            var options = new DbContextOptionsBuilder<SqliteStocksContext>();
            SqliteDatabase.Configure(options, _connectionString);
            await using var context = new SqliteStocksContext(options.Options);
            var tickers = await context.Tickers.AsNoTracking().OrderByDescending(t => t.PerformanceVector).ToListAsync(cancellationToken);
            var bank = await context.TickerBank.AsNoTracking().OrderByDescending(t => t.PerformanceVector).ToListAsync(cancellationToken);
            var picks = await context.TickerPicks.AsNoTracking().ToListAsync(cancellationToken);
            return new TickerTables(tickers, bank, picks.GroupBy(p => p.Symbol).ToDictionary(g => g.Key, g => g.First().Score));
        }
    }
}
