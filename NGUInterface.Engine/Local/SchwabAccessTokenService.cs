using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using NumbersGoUp.Utils;
using NumbersGoUpBase.Utils;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace NumbersGoUp
{
    /// <summary>
    /// Local equivalent of NumbersGoUpFunctions' SchwabAccessTokenService: reads the encrypted refresh token from a file
    /// (see <see cref="SchwabTokenStore"/>, written by the SchwabLocalAuth app) instead of Azure blob storage,
    /// and exchanges it for an access token.
    /// </summary>
    public class SchwabAccessTokenService : ISchwabAccessTokenService
    {
        public const string SIGN_IN_HINT = "Run SchwabLocalAuth to sign in to Schwab again.";

        private readonly IConfiguration _configuration;
        private readonly IAppCancellation _appCancellation;
        private readonly ILogger<SchwabAccessTokenService> _logger;

        public SchwabAccessTokenService(IConfiguration configuration, IAppCancellation appCancellation, ILogger<SchwabAccessTokenService> logger)
        {
            _configuration = configuration;
            _appCancellation = appCancellation;
            _logger = logger;
        }

        /// <summary>Optional client for tests; null uses a new client per call.</summary>
        internal System.Net.Http.HttpClient HttpClient { get; set; }

        public async Task<string> GetAccessToken()
        {
            var credentials = SchwabCredentials.FromConfiguration(_configuration);
            if (credentials.MissingSettings() is string missing)
            {
                _logger.LogError($"Missing Schwab settings: {missing}");
                return null;
            }
            var refreshTokenFile = SchwabTokenStore.FindExisting(_configuration);
            if (refreshTokenFile == null)
            {
                _logger.LogError($"No refresh token found. Looked in: {string.Join(", ", SchwabTokenStore.ReadCandidates(_configuration))}. {SIGN_IN_HINT}");
                return null;
            }
            if (SchwabTokenStore.Remaining(refreshTokenFile) is TimeSpan remaining && remaining < TimeSpan.Zero)
            {
                _logger.LogWarning($"Refresh token {refreshTokenFile} is probably expired (issued {SchwabTokenStore.IssuedUtc(refreshTokenFile):u}). {SIGN_IN_HINT}");
            }
            try
            {
                var refreshToken = RefreshTokenCrypto.DecryptFromBase64(await File.ReadAllTextAsync(refreshTokenFile, _appCancellation.Token), credentials.KeyIV);
                var (auth, error) = await SchwabTokenClient.RequestToken(credentials, new[]
                {
                    KeyValuePair.Create("grant_type", "refresh_token"),
                    KeyValuePair.Create("refresh_token", refreshToken)
                }, _appCancellation.Token, HttpClient);
                if (auth == null)
                {
                    _logger.LogError($"Error retrieving access token. {error}. If the refresh token expired: {SIGN_IN_HINT}");
                }
                return auth?.access_token;
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                _logger.LogError(e, $"Unable to read or decrypt refresh token {refreshTokenFile}");
                return null;
            }
        }
    }
}
