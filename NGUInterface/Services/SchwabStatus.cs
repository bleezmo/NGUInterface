using NumbersGoUp.Local;
using NumbersGoUpBase.Utils;

namespace NGUInterface.Services
{
    public sealed record TokenStatus(bool Found, DateTime? IssuedLocal, TimeSpan? Remaining, string? Path)
    {
        public bool Expired => Remaining is { } r && r <= TimeSpan.Zero;
        public bool ExpiresSoon => Remaining is { } r && r > TimeSpan.Zero && r < TimeSpan.FromDays(2);
    }

    public sealed record SignInCheck(bool Ok, string Output);

    /// <summary>The Schwab refresh token saved by SchwabLocalAuth, shared with the scheduled runner.</summary>
    public sealed class SchwabStatus
    {
        private readonly IConfiguration _configuration;
        private readonly ILoggerFactory _loggerFactory;

        public SchwabStatus(IConfiguration configuration, ILoggerFactory loggerFactory)
        {
            _configuration = configuration;
            _loggerFactory = loggerFactory;
        }

        public TokenStatus Token()
        {
            var path = SchwabTokenStore.FindExisting(_configuration);
            if (path == null) { return new TokenStatus(false, null, null, null); }
            return new TokenStatus(true, SchwabTokenStore.IssuedUtc(path)?.ToLocalTime(), SchwabTokenStore.Remaining(path), path);
        }

        /// <summary>Refreshes an access token and checks the account, like RUN_TYPE=checkauth. Places no orders.</summary>
        public async Task<SignInCheck> Check()
        {
            using var output = new StringWriter();
            try
            {
                var code = await SchwabAuthorization.Check(_configuration, _loggerFactory, output, output);
                return new SignInCheck(code == 0, output.ToString().Trim());
            }
            catch (Exception e)
            {
                output.WriteLine(e.Message);
                return new SignInCheck(false, output.ToString().Trim());
            }
        }
    }
}
