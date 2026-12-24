using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using NumbersGoUp.Models;
using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace NumbersGoUp.Local
{
    /// <summary>
    /// SQLite-backed stocks database used by the local runner (the local equivalent of NumbersGoUpFunctions' SQL Server database).
    /// Migrations for this context live in Migrations/Sqlite.
    /// </summary>
    public class SqliteStocksContext : StocksContext
    {
        public SqliteStocksContext(DbContextOptions<SqliteStocksContext> options) : base(options) { }

        /// <summary>Option bid/ask spreads (see OptionSpreadService). Only in the local database, so the shared model is unchanged.</summary>
        public virtual DbSet<OptionSpread> OptionSpreads { get; set; }

        /// <summary>AlmaSMA polynomial fits and cycles per bar (see AlmaSmaFitService). Only in the local database.</summary>
        public virtual DbSet<AlmaSmaFit> AlmaSmaFits { get; set; }

        /// <summary>The ticker picks list (see SqliteTickerPickStore), which replaced ticker_picks.csv. Only in the local database.</summary>
        public virtual DbSet<StoredTickerPick> TickerPicks { get; set; }

        /// <summary>How long holdings have been far down the ranking (see SqliteOffListHoldingStore). Only in the local database.</summary>
        public virtual DbSet<OffListHolding> OffListHoldings { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<OptionSpread>(entity =>
            {
                entity.Property(e => e.Symbol).IsRequired().HasMaxLength(10);
                entity.Property(e => e.PutCall).IsRequired().HasMaxLength(4);
                entity.Property(e => e.OptionSymbol).IsRequired().HasMaxLength(32);
                entity.HasIndex(e => new { e.Symbol, e.SnapshotDate, e.OptionSymbol }).IsUnique();
                entity.HasIndex(e => e.SnapshotDate);
            });
            modelBuilder.Entity<AlmaSmaFit>(entity =>
            {
                entity.Property(e => e.Symbol).IsRequired().HasMaxLength(10);
                entity.HasIndex(e => e.BarMetricId).IsUnique();
                entity.HasIndex(e => new { e.Symbol, e.BarDayMilliseconds });
                // Deleted with its bar (e.g. when a split reloads the history), then refitted on the next run.
                entity.HasOne<BarMetric>().WithMany().HasForeignKey(e => e.BarMetricId).OnDelete(DeleteBehavior.Cascade);
            });
            modelBuilder.Entity<StoredTickerPick>(entity =>
            {
                entity.ToTable("TickerPicks");
                entity.Property(e => e.Symbol).IsRequired().HasMaxLength(10);
                entity.Property(e => e.Sector).IsRequired().HasMaxLength(64);
                entity.Property(e => e.Name).IsRequired().HasMaxLength(128);
                entity.HasIndex(e => e.Symbol).IsUnique();
                entity.HasIndex(e => e.SortOrder);
            });
            modelBuilder.Entity<OffListHolding>(entity =>
            {
                entity.Property(e => e.Symbol).IsRequired().HasMaxLength(10);
                entity.HasIndex(e => e.Symbol).IsUnique();
            });
        }
    }

    public class SqliteStocksContextFactory : IStocksContextFactory
    {
        private readonly IDbContextFactory<SqliteStocksContext> _contextFactory;

        public SqliteStocksContextFactory(IDbContextFactory<SqliteStocksContext> contextFactory)
        {
            _contextFactory = contextFactory;
        }
        public StocksContext CreateDbContext() => _contextFactory.CreateDbContext();
    }

    public static class SqliteDatabase
    {
        public const string CONNECTION_STRING_NAME = "sqlite";

        /// <summary>
        /// Resolves the SQLite connection string. Uses ConnectionStrings:sqlite when configured, otherwise
        /// %USERPROFILE%\.numbersgoup\stocks.db so the database survives rebuilds and doesn't depend on the working directory.
        /// </summary>
        public static string GetConnectionString(IConfiguration configuration)
        {
            var configured = configuration?.GetConnectionString(CONNECTION_STRING_NAME);
            var builder = new SqliteConnectionStringBuilder(string.IsNullOrWhiteSpace(configured) ? $"Data Source={DefaultDatabasePath()}" : configured);
            if (!string.IsNullOrEmpty(builder.DataSource) && builder.DataSource != ":memory:")
            {
                var fullPath = Path.GetFullPath(Environment.ExpandEnvironmentVariables(builder.DataSource), AppContext.BaseDirectory);
                Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
                builder.DataSource = fullPath;
            }
            // Data collection writes from several tasks in parallel; wait on locks rather than failing fast.
            if (builder.DefaultTimeout == 30) // 30 is the provider default, i.e. not explicitly configured
            {
                builder.DefaultTimeout = 120;
            }
            return builder.ToString();
        }

        public static string DefaultDatabasePath() => Path.Combine(NumbersGoUpBase.Utils.NumbersGoUpPaths.DataDirectory(), "stocks.db");

        public static void Configure(DbContextOptionsBuilder optionsBuilder, string connectionString)
        {
            optionsBuilder.UseSqlite(connectionString, options =>
            {
                options.CommandTimeout(120);
                options.MigrationsAssembly(typeof(SqliteStocksContext).Assembly.FullName);
            });
        }

        /// <summary>
        /// Applies pending migrations and switches the database to WAL mode so readers don't block the writer.
        /// </summary>
        public static async Task Initialize(string connectionString, ILogger logger, CancellationToken cancellationToken)
        {
            var optionsBuilder = new DbContextOptionsBuilder<SqliteStocksContext>();
            Configure(optionsBuilder, connectionString);
            await using var context = new SqliteStocksContext(optionsBuilder.Options);
            logger.LogInformation($"Using SQLite database {new SqliteConnectionStringBuilder(connectionString).DataSource}");
            await context.Database.MigrateAsync(cancellationToken);
            await context.Database.ExecuteSqlRawAsync("PRAGMA journal_mode=WAL;", cancellationToken);
        }
    }

    public class SqliteDesignTimeContextFactory : IDesignTimeDbContextFactory<SqliteStocksContext>
    {
        public SqliteStocksContext CreateDbContext(string[] args)
        {
            var optionsBuilder = new DbContextOptionsBuilder<SqliteStocksContext>();
            SqliteDatabase.Configure(optionsBuilder, SqliteDatabase.GetConnectionString(null));
            return new SqliteStocksContext(optionsBuilder.Options);
        }
    }
}
