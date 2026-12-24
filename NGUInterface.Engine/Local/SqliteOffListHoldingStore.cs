using Microsoft.EntityFrameworkCore;
using NumbersGoUp.Models;
using NumbersGoUpBase.Services;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace NumbersGoUp.Local
{
    /// <summary>The off-list day counts in the local database's OffListHoldings table, shared by the runner and NGUInterface.</summary>
    public class SqliteOffListHoldingStore : IOffListHoldingStore
    {
        private readonly string _connectionString;

        public SqliteOffListHoldingStore(string connectionString) => _connectionString = connectionString;

        private SqliteStocksContext Open()
        {
            var options = new DbContextOptionsBuilder<SqliteStocksContext>();
            SqliteDatabase.Configure(options, _connectionString);
            return new SqliteStocksContext(options.Options);
        }

        public async Task<List<OffListHolding>> Load(CancellationToken cancellationToken = default)
        {
            await using var context = Open();
            return await context.OffListHoldings.AsNoTracking().OrderBy(h => h.Symbol).ToListAsync(cancellationToken);
        }

        /// <summary>Replaces every row in one transaction, so a failure leaves the old counts.</summary>
        public async Task Save(IReadOnlyList<OffListHolding> holdings, CancellationToken cancellationToken = default)
        {
            await using var context = Open();
            await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
            await context.OffListHoldings.ExecuteDeleteAsync(cancellationToken);
            context.OffListHoldings.AddRange(holdings.Select(h => new OffListHolding { Symbol = h.Symbol, Days = h.Days, LastDay = h.LastDay }));
            await context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
    }
}
