using NumbersGoUpBase.Utils;

namespace NGUInterface.Services
{
    /// <summary>Whether the scheduled run downloads minute bars: read from the settings, and saved where the scheduled runner reads it too.</summary>
    public sealed class MinuteBarSwitch
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<MinuteBarSwitch> _logger;

        public MinuteBarSwitch(IConfiguration configuration, ILogger<MinuteBarSwitch> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public bool On => MinuteBarSettings.From(_configuration).DailyDownload;

        public void Save(bool on)
        {
            var path = LiveSettings.SaveDailyMinuteBars(_configuration, on);
            (_configuration as IConfigurationRoot)?.Reload();
            _logger.LogInformation($"The daily minute bar download was turned {(on ? "on" : "off")}, saved in {path}");
        }
    }
}
