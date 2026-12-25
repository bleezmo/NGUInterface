# NGUInterface (NGUI)

NumbersGoUp Interface: a local web app to view the logs and run data collection and trading.

## Run it

```powershell
dotnet run --project NGUInterface\NGUInterface
```

Then open http://127.0.0.1:5280. It only listens on this machine (127.0.0.1), and has no sign-in, so don't expose it to a network.

## Pages

- **Run**: Schwab sign-in status, *Sign in to Schwab* (renews the 7-day refresh token, like SchwabLocalAuth: NGUI listens on https://127.0.0.1/schwabauth only while a sign-in is in progress), *Check sign-in*, whether the scheduled runner is running, and buttons to *Collect data*, *Collect and trade* (the same steps as the scheduled run) and *Trade only*. Trade buttons ask for confirmation. The log of a run streams live, and runs can be stopped.
- **Charts**: pick a stock and a period (1, 2, 5 years or all) for four charts on a shared date axis: price, AlmaSMA with its fitted degree-4 trend, the five Legendre coefficients, and the Fourier spectrum as five lines, the strength of each band of cycle lengths (60–120, 30–59, 15–29, 8–14, 2–7 days); the tooltip lists the three strongest cycles and says where each day is in those cycles (peak, falling, trough, rising). Below them, option spreads: the at-the-money call and put spread % over time, and the latest snapshot's spread % by strike. One crosshair and tooltip across the date charts, and tables of the last 60 days and the latest snapshot. Buttons next to the period choice hide or show each chart, and clicking a band in the Fourier legend hides or shows it; the browser remembers both. Fits and spectra are computed from the stored AlmaSMA with the runner's own code.
- **Projection** (off; set `NGUI:ShowProjection` to `true` in `appsettings.json` and restart to show it): a chart of projected growth over the next 10 years, with low and high lines around it, and a slider for the percentage of the account withheld as cash. More cash lowers the growth and narrows the band. The growth and volatility at each percentage come from the simulation of live's settings, or from the S&P 500 since 1990 for a more cautious view; the band holds 9 in 10 outcomes if swings stay as they were. *Save for live* saves the percentage to `%USERPROFILE%\.numbersgoup\live_settings.json`, which live and NGUI both use instead of `FixedCash` in their `appsettings.json` from the next run on. Saving more cash than live holds makes it sell some of every holding, and 0% turns it off. If that file can't be read, neither app starts; deleting it goes back to `appsettings.json`.
- **Logs**: the scheduled runner's and NGUI's log files, with level, text and database-command filters. Newest entries first; *Follow* re-reads every 5 seconds.

## Simulation results

[Simulations/README.md](Simulations/README.md) records what has been simulated, how the live setup compares with index funds, and what was decided.

## How it relates to the NumbersGoUp runner

- **No code dependency.** `NGUInterface.Engine` is a copy of `NumbersGoUpBase` (Services, Utils, Models, JsonModels) and the local runner pieces of `NumbersGoUp` (`Local/*`, `LocalTickerPick.cs`, `SchwabAccessTokenService.cs`, the SQLite migrations), taken on 2026-12-16. Copied files keep their original namespaces so they can be compared with the originals. NGUI-specific changes are marked "NGUInterface:" in comments:
  - `LocalJob.Run` returns a `RunOutcome`.
  - `SchwabAuthorization.Check` can write to any output.
  - `LocalTickerPickFile` accepts an absolute folder.
  - `RunTypes` replaces the run-type constants of `NumbersGoUp/Program.cs`.
  - `TradierPostOrder.cs` (unused) was left out.
  - The sign-in listener in `Services/SchwabSignIn.cs` is copied from `SchwabLocalAuth/Program.cs`.
- **Shared data.** NGUI uses the runner's database and Schwab token (`%USERPROFILE%\.numbersgoup`), its log folder (found relative to the NGUI build folder, so keep `NumbersGoUp` and `NGUInterface` side by side), and its user secrets (same `UserSecretsId`).
- **Copied settings.** The trading settings in `appsettings.json` (cash minimum, blacklist, bond settings, lookback, `EnableTrading`) are copies of the runner's. Change both together. The cash percentage saved on the Projection page is the exception: both read it from one file.
- **One run at a time.** NGUI won't start a run while the `NumbersGoUp` process is running. The scheduled runner doesn't know about NGUI, so avoid starting a run from NGUI just before 6:15 AM on weekdays.
- Bootstrap (rebuilding the database) isn't offered; run it from the runner's command line.

## Tests

```powershell
dotnet test NGUInterface.slnx
```

The tests use a fake engine or a temporary database with no Schwab settings: they never call Schwab or place orders.
