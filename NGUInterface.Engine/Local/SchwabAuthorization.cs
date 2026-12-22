using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using NumbersGoUpBase.Utils;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace NumbersGoUp.Local
{
    /// <summary>
    /// Checks on the Schwab refresh token saved by the SchwabLocalAuth app. RUN_TYPE=checkauth confirms it still works;
    /// scheduled runs log a warning as it nears its 7-day expiry.
    /// </summary>
    public static class SchwabAuthorization
    {
        public static Task<int> Check(IConfiguration configuration, ILoggerFactory loggerFactory) => Check(configuration, loggerFactory, Console.Out, Console.Error);

        /// <summary>NGUInterface: writes to the given output and error writers instead of the console.</summary>
        public static async Task<int> Check(IConfiguration configuration, ILoggerFactory loggerFactory, TextWriter output, TextWriter error)
        {
            var path = SchwabTokenStore.FindExisting(configuration);
            if (path == null)
            {
                error.WriteLine($"No refresh token found. Looked in: {string.Join(", ", SchwabTokenStore.ReadCandidates(configuration))}");
                error.WriteLine(SchwabAccessTokenService.SIGN_IN_HINT);
                return 1;
            }
            var remaining = SchwabTokenStore.Remaining(path).Value;
            output.WriteLine($"Refresh token: {path}");
            output.WriteLine($"Issued about {SchwabTokenStore.IssuedUtc(path).Value.ToLocalTime():ddd yyyy-MM-dd HH:mm}; " +
                              (remaining > TimeSpan.Zero ? $"expires in about {SchwabTokenClient.FormatSpan(remaining)}" : "probably expired"));

            using var cancellation = new LocalJobCancellation(CancellationToken.None);
            var tokenService = new SchwabAccessTokenService(configuration, cancellation, loggerFactory.CreateLogger<SchwabAccessTokenService>());
            var accessToken = await tokenService.GetAccessToken();
            if (accessToken == null)
            {
                error.WriteLine($"Could not get an access token. {SchwabAccessTokenService.SIGN_IN_HINT}");
                return 1;
            }
            output.WriteLine("Access token refresh works.");
            var (ok, message) = await SchwabTokenClient.VerifyAccount(SchwabCredentials.FromConfiguration(configuration), accessToken, CancellationToken.None);
            (ok ? output : error).WriteLine(message);
            return ok ? 0 : 1;
        }

        /// <summary>Warns in the log when the refresh token is close to its 7-day expiry.</summary>
        public static void LogTokenExpiry(IConfiguration configuration, ILogger logger)
        {
            var path = SchwabTokenStore.FindExisting(configuration);
            if (path == null)
            {
                logger.LogError($"No Schwab refresh token found. {SchwabAccessTokenService.SIGN_IN_HINT}");
                return;
            }
            var remaining = SchwabTokenStore.Remaining(path).Value;
            if (remaining <= TimeSpan.Zero)
            {
                logger.LogError($"Schwab refresh token has probably expired. {SchwabAccessTokenService.SIGN_IN_HINT}");
            }
            else if (remaining < TimeSpan.FromDays(2))
            {
                logger.LogWarning($"Schwab refresh token expires in about {SchwabTokenClient.FormatSpan(remaining)}. {SchwabAccessTokenService.SIGN_IN_HINT}");
            }
        }
    }
}
