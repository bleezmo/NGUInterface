using System.Net;
using System.Net.Sockets;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using NGUInterface.Services;

namespace NGUInterface.Tests
{
    /// <summary>
    /// The sign-in flow with the real redirect listener on a spare port, and a fake token exchange: nothing here calls Schwab.
    /// </summary>
    public sealed class SchwabSignInTests : IAsyncDisposable
    {
        private sealed class FakeExchange : ISchwabTokenExchange
        {
            public List<(string Code, string CallbackUrl)> Codes { get; } = new();
            public string? Error { get; set; }
            public bool AccountOk { get; set; } = true;

            public Task<(string? Path, string? AccessToken, string? Error)> ExchangeAndSave(string code, string callbackUrl, CancellationToken cancellationToken)
            {
                lock (Codes) { Codes.Add((code, callbackUrl)); }
                return Task.FromResult<(string?, string?, string?)>(Error == null ? ("refresh_token", "access", null) : (null, null, Error));
            }

            public Task<(bool Ok, string Message)> VerifyAccount(string accessToken, CancellationToken cancellationToken) =>
                Task.FromResult((AccountOk, AccountOk ? "Verified access to account ****8811." : "Account 1234 not found."));
        }

        private readonly FakeExchange _exchange = new();
        private readonly int _port = FreePort();
        private SchwabSignIn? _signIn;

        private string CallbackUrl => $"https://127.0.0.1:{_port}/schwabauth";

        private static int FreePort()
        {
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            var port = ((IPEndPoint)listener.LocalEndpoint).Port;
            listener.Stop();
            return port;
        }

        private SchwabSignIn Create(Dictionary<string, string?>? overrides = null)
        {
            var settings = new Dictionary<string, string?>
            {
                ["schwab_appkey"] = "test-app-key",
                ["schwab_appsecret"] = "test-secret",
                ["schwab_keyiv"] = "test-keyiv",
                ["SchwabCallbackUrl"] = CallbackUrl,
            };
            foreach (var (key, value) in overrides ?? new()) { settings[key] = value; }
            var config = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
            return _signIn = new SchwabSignIn(config, _exchange, NullLogger<SchwabSignIn>.Instance);
        }

        public async ValueTask DisposeAsync()
        {
            if (_signIn != null) { await _signIn.DisposeAsync(); }
        }

        private HttpClient Browser() => new(new HttpClientHandler { ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator });

        private static async Task WaitFor(Func<bool> condition)
        {
            var deadline = DateTime.UtcNow.Add(TestTimeouts.Render);
            while (!condition() && DateTime.UtcNow < deadline) { await Task.Delay(20); }
            Assert.True(condition());
        }

        private async Task<bool> Listening()
        {
            try
            {
                using var client = new TcpClient();
                await client.ConnectAsync(IPAddress.Loopback, _port);
                return true;
            }
            catch (SocketException) { return false; }
        }

        [Fact]
        public async Task SignIn_ListensForTheRedirect_SavesTheToken_AndStops()
        {
            var signIn = Create();
            var changes = 0;
            signIn.Changed += () => Interlocked.Increment(ref changes);

            var status = await signIn.Start();

            Assert.Equal(SignInState.Waiting, status.State);
            Assert.Contains("client_id=test-app-key", status.AuthorizeUrl);
            Assert.Contains(Uri.EscapeDataString(CallbackUrl), status.AuthorizeUrl);

            using var browser = Browser();
            var page = await browser.GetStringAsync($"{CallbackUrl}?code=C0.abc%40&session=x");

            Assert.Contains("Schwab sign-in complete", page);
            Assert.Contains("Verified access to account ****8811.", page);
            Assert.Equal(new[] { ("C0.abc@", CallbackUrl) }, _exchange.Codes);
            await WaitFor(() => signIn.Status.State == SignInState.Succeeded);
            Assert.Contains("Saved the refresh token", signIn.Status.Message);
            Assert.False(await Listening());
            Assert.True(changes >= 2);
        }

        [Fact]
        public async Task RedirectWithoutACode_ShowsTheErrorAndKeepsWaiting()
        {
            var signIn = Create();
            await signIn.Start();
            using var browser = Browser();

            var page = await browser.GetStringAsync($"{CallbackUrl}?error=access_denied");

            Assert.Contains("access_denied", page);
            Assert.Equal(SignInState.Waiting, signIn.Status.State);
            Assert.Empty(_exchange.Codes);
        }

        [Fact]
        public async Task ACodeIsOnlyUsedOnce()
        {
            var signIn = Create();
            await signIn.Start();

            await signIn.HandleCallback("abc", null, CancellationToken.None);
            var second = await signIn.HandleCallback("abc", null, CancellationToken.None);

            Assert.Equal("Already handled", second.Title);
            Assert.Single(_exchange.Codes);
        }

        [Fact]
        public async Task FailedExchange_IsReported()
        {
            _exchange.Error = "Token request failed: 400 Bad Request";
            var signIn = Create();
            await signIn.Start();

            var result = await signIn.HandleCallback("abc", null, CancellationToken.None);

            Assert.False(result.Ok);
            Assert.Contains("400 Bad Request", result.Message);
            await WaitFor(() => signIn.Status.State == SignInState.Failed);
            Assert.False(await Listening());
        }

        [Fact]
        public async Task SavedTokenButWrongAccount_IsAFailure()
        {
            _exchange.AccountOk = false;
            var signIn = Create();
            await signIn.Start();

            var result = await signIn.HandleCallback("abc", null, CancellationToken.None);

            Assert.False(result.Ok);
            await WaitFor(() => signIn.Status.State == SignInState.Failed);
            Assert.Contains("Account 1234 not found.", signIn.Status.Message);
        }

        [Fact]
        public async Task Cancel_StopsListening()
        {
            var signIn = Create();
            await signIn.Start();
            Assert.True(await Listening());

            await signIn.Cancel();

            Assert.Equal(SignInState.Idle, signIn.Status.State);
            Assert.False(await Listening());
        }

        [Fact]
        public async Task StartingTwice_KeepsTheSameSignIn()
        {
            var signIn = Create();
            var first = await signIn.Start();

            var second = await signIn.Start();

            Assert.Same(first, second);
        }

        [Fact]
        public async Task WhenThePortIsTaken_SaysSo()
        {
            // e.g. the scheduled SchwabLocalAuth sign-in is running.
            var other = new TcpListener(IPAddress.Loopback, _port);
            other.Start();
            try
            {
                var status = await Create().Start();

                Assert.Equal(SignInState.Failed, status.State);
                Assert.Contains($"Could not listen on 127.0.0.1:{_port}", status.Message);
            }
            finally
            {
                other.Stop();
            }
        }

        [Fact]
        public async Task MissingSchwabSettings_AreNamed()
        {
            var status = await Create(new() { ["schwab_appsecret"] = null, ["schwab_keyiv"] = "" }).Start();

            Assert.Equal(SignInState.Failed, status.State);
            Assert.Equal("Missing Schwab settings: schwab_appsecret, schwab_keyiv. Add them to the user secrets.", status.Message);
        }

        [Theory]
        [InlineData("http://127.0.0.1/schwabauth")]
        [InlineData("https://example.com/schwabauth")]
        public async Task CallbackMustBeLocalHttps(string callback)
        {
            var status = await Create(new() { ["SchwabCallbackUrl"] = callback }).Start();

            Assert.Equal(SignInState.Failed, status.State);
            Assert.Contains("must be an https://127.0.0.1 or https://localhost address", status.Message);
        }
    }
}
