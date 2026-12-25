using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using NumbersGoUp.Models;
using NumbersGoUp.Services;
using NumbersGoUp.Utils;
using NumbersGoUpBase.Services;
using NumbersGoUpBase.Utils;
using Polly;
using Polly.Extensions.Http;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace NumbersGoUp.Local
{
    /// <summary>
    /// One execution of the collect/trade pipeline. Every run gets its own service provider so that stateful singletons
    /// (Schwab access token, cached market days, cancellation) start fresh each day, just like a function invocation.
    /// </summary>
    public class LocalJob
    {
        private readonly IConfiguration _configuration;
        private readonly IHostEnvironment _environment;
        private readonly ILoggerFactory _loggerFactory;
        private readonly ILogger<LocalJob> _logger;
        private readonly LocalRunnerOptions _options;
        private readonly string _connectionString;

        public LocalJob(IConfiguration configuration, IHostEnvironment environment, ILoggerFactory loggerFactory, LocalRunnerOptions options, string connectionString)
        {
            _configuration = configuration;
            _environment = environment;
            _loggerFactory = loggerFactory;
            _logger = loggerFactory.CreateLogger<LocalJob>();
            _options = options;
            _connectionString = connectionString;
        }

        // NGUInterface: returns how the run ended (the original returns nothing and only logs it).
        public async Task<RunOutcome> Run(string runType, CancellationToken stoppingToken)
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
            timeout.CancelAfter(TimeSpan.FromMinutes(_options.MaxRunMinutes));
            await using var provider = BuildServiceProvider(timeout.Token);
            var runtimeSettings = provider.GetRequiredService<IRuntimeSettings>();
            var dataService = provider.GetRequiredService<DataService>();
            var traderService = provider.GetRequiredService<TraderService>();
            var tickerBankService = provider.GetRequiredService<ITickerBankService>();

            _logger.LogInformation($"Starting local {runType} run");
            SchwabAuthorization.LogTokenExpiry(_configuration, _logger);
            var start = DateTime.Now;
            try
            {
                if (runType == RunTypes.BOOTSTRAP_RUN) { runtimeSettings.ForceDataCollection = true; }
                await RunSteps(runType, tickerBankService.Load, dataService.Run, () => Trade(traderService), provider.GetRequiredService<OptionSpreadService>().Run, provider.GetRequiredService<AlmaSmaFitService>().Run, _logger);
                _logger.LogInformation($"Completed local {runType} run in {DateTime.Now.Subtract(start).TotalMinutes:0.0} minutes");
                return RunOutcome.Succeeded;
            }
            catch (OperationCanceledException) when (timeout.IsCancellationRequested && !stoppingToken.IsCancellationRequested)
            {
                _logger.LogError($"Exceeded maximum run time of {_options.MaxRunMinutes} minutes. Run cancelled.");
                return RunOutcome.TimedOut;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                _logger.LogWarning("Run cancelled due to shutdown.");
                return RunOutcome.Cancelled;
            }
            catch (Exception e)
            {
                _logger.LogError(e, $"Local {runType} run failed");
                return RunOutcome.Failed;
            }
        }

        /// <summary>
        /// The steps of each run type, in order. The ticker bank is refreshed first so a new pick reaches the ticker
        /// list (refreshed by the data step) in the same run, and can be traded that day. AlmaSMA fits and option spreads
        /// come last, after trading, so they never delay orders.
        /// </summary>
        internal static async Task RunSteps(string runType, Func<Task> refreshBank, Func<Task> collectData, Func<Task> trade, Func<Task> collectOptions, Func<Task> fitAlmaSma, ILogger logger)
        {
            switch (runType)
            {
                case RunTypes.BOOTSTRAP_RUN:
                    // Populate an empty database: ticker bank -> tickers -> bar history -> metrics -> averages. Never trades.
                    // The bank is required here, so a failure stops the run.
                    await refreshBank();
                    await collectData();
                    break;
                case RunTypes.DATA_COLLECT_RUN:
                    await RefreshBankOrContinue(refreshBank, logger);
                    await collectData();
                    await ContinueOnFailure(fitAlmaSma, "AlmaSMA fitting failed", logger);
                    await ContinueOnFailure(collectOptions, "Option spread collection failed", logger);
                    break;
                case RunTypes.TRADE_RUN:
                    await trade();
                    break;
                case RunTypes.RUN_BOTH:
                    await RefreshBankOrContinue(refreshBank, logger);
                    await collectData();
                    await trade();
                    await ContinueOnFailure(fitAlmaSma, "AlmaSMA fitting failed", logger);
                    await ContinueOnFailure(collectOptions, "Option spread collection failed", logger);
                    break;
                default:
                    // Never fall back to a run that trades.
                    throw new ArgumentException($"Unknown run type '{runType}'", nameof(runType));
            }
        }

        /// <summary>A bank failure mustn't stop collection or trading; yesterday's bank is still usable.</summary>
        private static async Task RefreshBankOrContinue(Func<Task> refreshBank, ILogger logger)
        {
            try
            {
                await refreshBank();
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                logger.LogError(e, "Ticker bank refresh failed; continuing with the existing ticker bank");
            }
        }

        /// <summary>For steps that only add information (fits, option spreads): a failure mustn't fail the run.</summary>
        private static async Task ContinueOnFailure(Func<Task> step, string failure, ILogger logger)
        {
            try
            {
                await step();
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                logger.LogError(e, failure);
            }
        }

        private async Task Trade(TraderService traderService)
        {
            if (!_options.EnableTrading)
            {
                _logger.LogWarning($"Trading is disabled. Set {LocalRunnerOptions.SECTION}:{nameof(LocalRunnerOptions.EnableTrading)}=true to place orders from this machine.");
                return;
            }
            await traderService.Run();
        }

        private ServiceProvider BuildServiceProvider(CancellationToken cancellationToken)
        {
            var services = new ServiceCollection();
            // Shared, host-owned instances. Registered as instances so disposing this provider doesn't dispose them.
            services.AddSingleton(_configuration);
            services.AddSingleton(_environment);
            services.AddSingleton(_loggerFactory);
            services.AddSingleton(typeof(ILogger<>), typeof(Logger<>));

            services.AddSingleton<IAppCancellation>(new LocalJobCancellation(cancellationToken));
            services.AddSingleton<IRuntimeSettings>(new LocalRuntimeSettings(_options.LookbackYears));
            services.AddSingleton<RateLimiter>();
            services.AddDbContextFactory<SqliteStocksContext>(optionsBuilder => SqliteDatabase.Configure(optionsBuilder, _connectionString));
            services.AddSingleton<IStocksContextFactory, SqliteStocksContextFactory>();
            services.AddSingleton<PredicterService>();
            services.AddSingleton<IOffListHoldingStore>(new SqliteOffListHoldingStore(_connectionString));
            services.AddSingleton<RebalancerService>();
            services.AddSingleton<ITickerPickStore>(new SqliteTickerPickStore(_connectionString));
            services.AddSingleton<ITickerPickProcessor, StoreTickerPickProcessor>();
            services.AddSingleton<TickerService>();
            services.AddSingleton<ITickerBankService, SchwabTickerBankService>();
            services.AddSingleton<ISchwabAccessTokenService, SchwabAccessTokenService>();
            services.AddSingleton<IBrokerService, SchwabService>();
            services.AddSingleton<DataService>();
            services.AddSingleton<TraderService>();
            services.AddSingleton<OptionSpreadService>();
            services.AddSingleton<AlmaSmaFitService>();
            services.AddHttpClient("retry", client =>
            {
                client.Timeout = TimeSpan.FromSeconds(90);
            }).AddPolicyHandler(HttpPolicyExtensions
                                .HandleTransientHttpError()
                                .WaitAndRetryAsync(6, retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt))));
            services.AddHttpClient();
            return services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true });
        }
    }

    /// <summary>Cancellation for a single local run. Unlike <see cref="AppCancellation"/>, Shutdown ends the run, not the process.</summary>
    public class LocalJobCancellation : IAppCancellation
    {
        private CancellationTokenSource _cancellationTokenSource;

        public LocalJobCancellation(CancellationToken cancellationToken)
        {
            _cancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        }
        public void AddCancellationToken(CancellationToken cancellationToken)
        {
            _cancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _cancellationTokenSource.Token);
        }
        public bool IsCancellationRequested => _cancellationTokenSource.IsCancellationRequested;
        public CancellationToken Token => _cancellationTokenSource.Token;
        public void Cancel()
        {
            if (!IsCancellationRequested)
            {
                _cancellationTokenSource.Cancel();
            }
        }
        public void Dispose() => _cancellationTokenSource.Dispose();
        public Task Shutdown()
        {
            Cancel();
            return Task.CompletedTask;
        }
    }

    public class LocalRuntimeSettings : IRuntimeSettings
    {
        public LocalRuntimeSettings(int lookbackYears)
        {
            LookbackYears = lookbackYears;
        }
        public bool ForceDataCollection { get; set; }
        public int LookbackYears { get; }
    }
}
