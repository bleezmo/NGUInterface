using System.Net;
using System.Net.Sockets;
using NumbersGoUpBase.Utils;

namespace NGUInterface.Services
{
    public enum SignInState { Idle, Waiting, Succeeded, Failed }

    public sealed record SignInStatus(SignInState State, string? AuthorizeUrl = null, string? Message = null);

    /// <summary>Exchanges the authorization code and checks the account. Separate so tests never call Schwab.</summary>
    public interface ISchwabTokenExchange
    {
        Task<(string? Path, string? AccessToken, string? Error)> ExchangeAndSave(string code, string callbackUrl, CancellationToken cancellationToken);
        Task<(bool Ok, string Message)> VerifyAccount(string accessToken, CancellationToken cancellationToken);
    }

    public sealed class SchwabTokenExchange : ISchwabTokenExchange
    {
        private readonly IConfiguration _configuration;
        public SchwabTokenExchange(IConfiguration configuration) => _configuration = configuration;

        public async Task<(string? Path, string? AccessToken, string? Error)> ExchangeAndSave(string code, string callbackUrl, CancellationToken cancellationToken)
        {
            var (path, accessToken, error) = await SchwabTokenClient.ExchangeCodeAndSave(_configuration, code, callbackUrl, cancellationToken);
            return (path, accessToken, error);
        }

        public Task<(bool Ok, string Message)> VerifyAccount(string accessToken, CancellationToken cancellationToken) =>
            SchwabTokenClient.VerifyAccount(SchwabCredentials.FromConfiguration(_configuration), accessToken, cancellationToken)
                .ContinueWith(t => (t.Result.ok, t.Result.message), cancellationToken, TaskContinuationOptions.OnlyOnRanToCompletion, TaskScheduler.Default);
    }

    /// <summary>
    /// Renews the Schwab refresh token, like the SchwabLocalAuth app (copied from SchwabLocalAuth/Program.cs).
    /// While a sign-in is in progress it listens on the registered callback URL (https://127.0.0.1/schwabauth), catches
    /// Schwab's redirect, exchanges the code, saves the token where the runner reads it and checks the account.
    /// </summary>
    public sealed class SchwabSignIn : IAsyncDisposable
    {
        public static readonly TimeSpan Timeout = TimeSpan.FromMinutes(10);

        private readonly IConfiguration _configuration;
        private readonly ISchwabTokenExchange _exchange;
        private readonly ILogger<SchwabSignIn> _logger;
        private readonly SemaphoreSlim _lock = new(1, 1);
        private WebApplication? _listener;
        private CancellationTokenSource? _timeout;
        private string _callbackUrl = "";
        private int _handled;

        public SchwabSignIn(IConfiguration configuration, ISchwabTokenExchange exchange, ILogger<SchwabSignIn> logger)
        {
            _configuration = configuration;
            _exchange = exchange;
            _logger = logger;
        }

        public SignInStatus Status { get; private set; } = new(SignInState.Idle);

        /// <summary>Raised when the status changes. May be raised on any thread.</summary>
        public event Action? Changed;

        /// <summary>Starts listening for the redirect and returns the Schwab login URL to open.</summary>
        public async Task<SignInStatus> Start()
        {
            await _lock.WaitAsync();
            try
            {
                if (Status.State == SignInState.Waiting) { return Status; }
                var credentials = SchwabCredentials.FromConfiguration(_configuration);
                if (credentials.MissingSettings() is string missing)
                {
                    return Set(new SignInStatus(SignInState.Failed, Message: $"Missing Schwab settings: {missing}. Add them to the user secrets."));
                }
                _callbackUrl = SchwabCredentials.GetCallbackUrl(_configuration);
                if (!Uri.TryCreate(_callbackUrl, UriKind.Absolute, out var callback) || callback.Scheme != Uri.UriSchemeHttps || !callback.IsLoopback)
                {
                    return Set(new SignInStatus(SignInState.Failed, Message: $"{SchwabCredentials.CALLBACK_URL_KEY} must be an https://127.0.0.1 or https://localhost address (got {_callbackUrl})."));
                }

                var listener = BuildListener(callback);
                try
                {
                    await listener.StartAsync();
                }
                catch (Exception e)
                {
                    await listener.DisposeAsync();
                    var message = e switch
                    {
                        IOException when e.InnerException is SocketException || e.Message.Contains("address already in use", StringComparison.OrdinalIgnoreCase) =>
                            $"Could not listen on {callback.Host}:{callback.Port}; another program is using it (SchwabLocalAuth or its scheduled sign-in?). Try again in a minute.",
                        InvalidOperationException when e.Message.Contains("certificate", StringComparison.OrdinalIgnoreCase) =>
                            "No HTTPS development certificate found. Create one with: dotnet dev-certs https --trust",
                        _ => $"Could not start listening for the Schwab redirect: {e.Message}"
                    };
                    _logger.LogError(e, "Schwab sign-in could not start");
                    return Set(new SignInStatus(SignInState.Failed, Message: message));
                }

                _listener = listener;
                _handled = 0;
                _timeout = new CancellationTokenSource(Timeout);
                _timeout.Token.Register(() => _ = Finish(new SignInStatus(SignInState.Failed, Message: "No sign-in received from Schwab within 10 minutes.")));
                _logger.LogInformation("Schwab sign-in started; listening on {CallbackUrl}", _callbackUrl);
                return Set(new SignInStatus(SignInState.Waiting, credentials.AuthorizeUrl(_callbackUrl)));
            }
            finally
            {
                _lock.Release();
            }
        }

        public Task Cancel() => Status.State == SignInState.Waiting ? Finish(new SignInStatus(SignInState.Idle)) : Task.CompletedTask;

        private WebApplication BuildListener(Uri callback)
        {
            var builder = WebApplication.CreateEmptyBuilder(new WebApplicationOptions());
            builder.WebHost.UseKestrelCore().ConfigureKestrel(options =>
            {
                var address = callback.Host == "localhost" ? IPAddress.Loopback : IPAddress.Parse(callback.Host);
                options.Listen(address, callback.Port, listen => listen.UseHttps());
            });
            builder.Services.AddRoutingCore();
            var app = builder.Build();
            app.UseRouting();
            app.MapGet(callback.AbsolutePath, async (HttpContext context) =>
            {
                var (ok, title, message) = await HandleCallback(context.Request.Query["code"], context.Request.Query["error"], context.RequestAborted);
                return Page(title, message, ok);
            });
            return app;
        }

        /// <summary>Handles Schwab's redirect. A code can only be used once; repeats are ignored.</summary>
        internal async Task<(bool Ok, string Title, string Message)> HandleCallback(string? code, string? error, CancellationToken cancellationToken)
        {
            if (string.IsNullOrEmpty(code))
            {
                return (false, "Schwab sign-in failed", error ?? "No authorization code in the redirect.");
            }
            if (Interlocked.Exchange(ref _handled, 1) == 1)
            {
                return (true, "Already handled", "The sign-in was already processed. You can close this tab.");
            }

            SignInStatus result;
            try
            {
                var (path, accessToken, exchangeError) = await _exchange.ExchangeAndSave(code, _callbackUrl, cancellationToken);
                if (path == null || accessToken == null)
                {
                    result = new SignInStatus(SignInState.Failed, Message: $"{exchangeError}. Sign in again.");
                }
                else
                {
                    var (ok, verifyMessage) = await _exchange.VerifyAccount(accessToken, cancellationToken);
                    var expires = DateTime.Now.Add(SchwabTokenStore.RefreshTokenLifetime);
                    result = new SignInStatus(ok ? SignInState.Succeeded : SignInState.Failed,
                        Message: $"Saved the refresh token. {verifyMessage} It expires around {expires:ddd MMM d, h:mm tt}.");
                }
            }
            catch (Exception e)
            {
                _logger.LogError(e, "Schwab sign-in failed");
                result = new SignInStatus(SignInState.Failed, Message: $"Sign-in failed: {e.Message}");
            }
            _logger.Log(result.State == SignInState.Succeeded ? LogLevel.Information : LogLevel.Error, "Schwab sign-in: {Message}", result.Message);
            // Stop listening shortly after, so this page reaches the browser first.
            _ = Task.Delay(TimeSpan.FromSeconds(1)).ContinueWith(_ => Finish(result));
            return (result.State == SignInState.Succeeded, result.State == SignInState.Succeeded ? "Schwab sign-in complete" : "Schwab sign-in problem", result.Message!);
        }

        private async Task Finish(SignInStatus status)
        {
            await _lock.WaitAsync();
            try
            {
                if (Status.State != SignInState.Waiting) { return; }
                await StopListener();
                Set(status);
            }
            finally
            {
                _lock.Release();
            }
        }

        private async Task StopListener()
        {
            _timeout?.Dispose();
            _timeout = null;
            if (_listener == null) { return; }
            var listener = _listener;
            _listener = null;
            try { await listener.StopAsync(); } catch (Exception e) { _logger.LogWarning(e, "Stopping the sign-in listener failed"); }
            await listener.DisposeAsync();
        }

        private SignInStatus Set(SignInStatus status)
        {
            Status = status;
            try { Changed?.Invoke(); } catch (Exception) { /* a page that went away */ }
            return status;
        }

        public async ValueTask DisposeAsync() => await StopListener();

        private static IResult Page(string title, string message, bool ok) => Results.Content($$"""
            <!doctype html>
            <html><head><meta charset="utf-8"><title>{{WebUtility.HtmlEncode(title)}}</title>
            <style>body{font-family:system-ui,sans-serif;max-width:40rem;margin:4rem auto;padding:0 1rem;line-height:1.5}
            h1{color:{{(ok ? "#1a7f37" : "#cf222e")}};font-size:1.5rem}</style></head>
            <body><h1>{{WebUtility.HtmlEncode(title)}}</h1><p>{{WebUtility.HtmlEncode(message)}}</p><p>You can close this tab and return to NGUI.</p></body></html>
            """, "text/html");
    }
}
