using NumbersGoUpBase.Services;
using NumbersGoUpBase.Utils;

namespace NGUInterface.Services
{
    /// <summary>The fixed cash percentage that live runs use: read from the settings, and saved where the scheduled runner reads it too.</summary>
    public sealed class CashSetting
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<CashSetting> _logger;

        public CashSetting(IConfiguration configuration, ILogger<CashSetting> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public FixedCashSettings Current => FixedCashSettings.From(_configuration);

        /// <summary>The share of equity now held as cash; 0 while fixed cash is off.</summary>
        public double Share => Current is { Enabled: true } settings ? settings.Share : 0;

        public void Save(double share)
        {
            if (!(share >= 0 && share <= FixedCashSettings.MAX_SHARE)) { throw new ArgumentOutOfRangeException(nameof(share), share, "Not a share of equity that can be held as cash"); }
            var before = Share;
            var path = LiveSettings.SaveFixedCash(_configuration, share);
            // So that runs started from here use it as well; the scheduled runner reads the file when it starts.
            (_configuration as IConfigurationRoot)?.Reload();
            _logger.LogInformation($"Cash to hold changed from {before:P0} to {share:P0} of equity, saved in {path}");
        }
    }
}
