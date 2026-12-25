using NGUInterface.Components;
using NGUInterface.Services;
using NumbersGoUpBase.Utils;

// Run from the app folder so the settings and Logs folder are found however the app is started.
var builder = WebApplication.CreateBuilder(new WebApplicationOptions { Args = args, ContentRootPath = AppContext.BaseDirectory });
// Serve wwwroot and the framework scripts from the build output in every environment (a published app has them in place).
builder.WebHost.UseStaticWebAssets();

// Schwab app key, secret and account number, shared with the runner. Loaded in every environment, like the runner.
builder.Configuration.AddUserSecrets<Program>(optional: true);
// Settings saved on the Run and Projection pages, shared with the runner.
builder.Configuration.AddLiveSettings(builder.Configuration);

var ngui = builder.Configuration.GetSection(NguiOptions.SECTION).Get<NguiOptions>() ?? new NguiOptions();
// The file logger doesn't apply the Logging:LogLevel settings, so its levels are set here: the engine and NGUI at
// Information, everything else (web requests, database commands) only when it's a warning or worse.
builder.Logging.AddFile(Path.Combine(NguiOptions.Resolve(ngui.LogDirectory), "NGUInterface-{Date}.log"), LogLevel.Warning,
    new Dictionary<string, LogLevel>
    {
        ["NumbersGoUp"] = LogLevel.Information,
        ["NumbersGoUpBase"] = LogLevel.Information,
        ["NGUInterface"] = LogLevel.Information,
        ["Microsoft.Hosting.Lifetime"] = LogLevel.Information,
    }, false, 64 * 1024 * 1024, 31);
builder.Services.AddSingleton<ILoggerProvider, RunLogProvider>();

builder.Services.Configure<NguiOptions>(builder.Configuration.GetSection(NguiOptions.SECTION));
builder.Services.AddSingleton<IJobRunner, LocalJobRunner>();
builder.Services.AddSingleton<IRunnerProcessCheck, RunnerProcessCheck>();
builder.Services.AddSingleton(sp => new RunManager(sp.GetRequiredService<IJobRunner>(), sp.GetRequiredService<IRunnerProcessCheck>(),
    sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<NguiOptions>>(), sp.GetRequiredService<ILogger<RunManager>>()));
builder.Services.AddSingleton<LogFileReader>();
builder.Services.AddSingleton<SchwabStatus>();
builder.Services.AddSingleton<ISchwabTokenExchange, SchwabTokenExchange>();
builder.Services.AddSingleton<SchwabSignIn>();
builder.Services.AddSingleton<StockChartReader>();
builder.Services.AddSingleton<ILiveBarSource, LiveBarSource>();
builder.Services.AddHttpClient();
builder.Services.AddSingleton<TickerPickEditor>();
builder.Services.AddSingleton<TickerTableReader>();
builder.Services.AddSingleton<CashSetting>();
builder.Services.AddSingleton<MinuteBarSwitch>();

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();

public partial class Program { }
