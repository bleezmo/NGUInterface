# Simulation results

Simulated results for the NumbersGoUp trader: how the live setup compares with index funds, what has been tested, and what was decided. Newest results come first.

These are simulations of past prices, not predictions. Read [How far to trust these](#how-far-to-trust-these) before relying on any number.

- [Live setup against index funds](#live-setup-against-index-funds)
- [Decisions so far](#decisions-so-far)
- [How the simulations work](#how-the-simulations-work)
- [How far to trust these](#how-far-to-trust-these)
- [Results log](#results-log)
- [Adding results](#adding-results)

## Live setup against index funds

*Live settings as of 2026-12-24: a list of 25 stocks, off-list selling, spread buying, the new ticker score, a 20% cap on one stock and no cash reserve.*

**In short:** the live setup beat the S&P 500 by about 6 points a year in the simulations. It roughly matched the Nasdaq-100 (QQQ) when nothing was withdrawn, and beat it by 1 to 2 points with weekly withdrawals.

Starting from cash, February 2015 to August 2025. All results are after tax with dividends included. The live rows average five runs, or three without Nvidia.

| | Return, no withdrawals | Worst drop | Return, weekly withdrawals | Worst drop |
|---|---|---|---|---|
| **Live setup** | **18.5%** | 35% | **17.1%** | 37% |
| Live setup, no Nvidia | 16.3% | 34% | 15.1% | 37% |
| QQQ (Nasdaq-100) | 18.1% | 35% | 16.3% | 38% |
| SPY (S&P 500) | 12.7% | 34% | 10.0% | 34% |
| ITOT (whole US market) | 12.2% | 35% | 9.3% | 35% |
| DIA (Dow 30) | 10.7% | 37% | 8.1% | 37% |
| RSP (S&P 500, equal weight) | 9.5% | 39% | not comparable | |
| IWM (small companies) | 7.2% | 42% | not comparable | |

The no-withdrawal columns are the fairer comparison. Withdrawals force a fund to sell shares and pay tax, while the trader is selling anyway. The withdrawal tests don't give a full-period result for RSP and IWM.

Changing over from older holdings, with weekly withdrawals in 11 of the 14 starts:

| | Return | Worst drop | Live setup ahead in |
|---|---|---|---|
| **Live setup** | **19.5%** | 37% | |
| QQQ | 17.2% | 37% | 14 of 14 starts |
| SPY | 11.9% | 32% | 14 of 14 |
| ITOT | 11.0% | 34% | 14 of 14 |

The funds here start fresh with cash, while the live setup starts with holdings that already have taxable gains. One 2016 start pulls the SPY and ITOT averages down by 0.6 to 0.7 points.

Return by calendar year, from cash with no withdrawals:

| | 2015* | 2016 | 2017 | 2018 | 2019 | 2020 | 2021 | 2022 | 2023 | 2024 | 2025* |
|---|---|---|---|---|---|---|---|---|---|---|---|
| **Live setup** | −1% | 2% | 31% | 0% | 43% | 38% | 35% | −31% | 54% | 37% | 15% |
| QQQ | 6% | 7% | 32% | 0% | 39% | 48% | 27% | −33% | 55% | 25% | 14% |
| SPY | −1% | 11% | 21% | −5% | 30% | 18% | 28% | −18% | 26% | 24% | 10% |

\* Part years: from mid-February 2015 and to mid-August 2025.

- **Against QQQ,** most of the lead comes from 2021 and 2024. Without Nvidia the live setup is behind it, though QQQ holds Nvidia too.
- **Against SPY,** it was ahead in most years, but fell much further in 2022.
- **Don't expect the same lead in future.** The live settings were chosen using these same years, and the funds' weren't.
- Tax on gains that haven't been sold by the end isn't counted for either side.

## Decisions so far

| Idea | Result | Live |
|---|---|---|
| Rounding small buys up to one share | No clear gain in any test, and often worse | Not used |
| Shorter list: 25 stocks instead of 50 | With off-list selling, +1.3 points a year and a 3.2-point deeper drop than 50 stocks without it | **On** since 2026-12-24 |
| Off-list selling: +0.01 a day to the sell signal past rank 100, small leftovers sold | Clears old holdings; the return gain is within luck | **On** since 2026-12-24 |
| Performance override (multiply scores by an 18-month price trend) | Mostly bought more Nvidia; same or worse on the live setup in most tests | Not used |
| New ticker score (five figures, price trend counted twice) with a 50% pick weight | About 2 points a year over the old score | **On** since 2026-12-23 |
| Spread buying (shrink every buy to fit the cash) | About the same return, smaller worst drop | **On** since 2026-12-23 |
| Cash reserve | Costs return for a smaller drop | Off since 2026-12-23 |
| 20% cap on one stock | Costs some return; without it one stock can reach 28–68% of the account | **On** |
| Rank weighting 0.4 | Best of 0.1 to 0.6 with the cap on | **On** |
| Rewarding a high (or low) P/E | Worse, or no clear gain | Not used |
| SPY puts, always or timed | Help only in a sudden crash; cash limits the worst drop for less | Not used |
| Boosting buys on R², L2, momentum, or market turbulence | No better than random boosts | Not used |
| Intraday limit trades | Lose money once fills are realistic | Not used |

## How the simulations work

- **Period:** February 14, 2015 to August 14, 2025, one trading day at a time.
- **Stocks:** each month's candidates are the largest holdings of the ITOT total-market fund *at that time*, not today's list. About 108 names that were later delisted or bought out have no price data and are left out; prices cover 91% of the monthly picks (81% in 2015, 97% by 2024).
- **Scores:** worked out each day with the app's own formula, using only prices and SEC filings available before that day.
- **Trading:** the app's own rebalancing rules, whole shares only, limit prices that must be reached that day, and the live waiting periods between trades.
- **Costs:** dividends are included. Each January, 30% of the past year's gains is paid in tax. No commissions.
- **Withdrawals:** most tests take out a fixed amount each week, rising 2% a year. Returns count these as money taken out, not as losses.
- **Return** is the average per year after tax. **Worst drop** is the largest fall from a peak. Differences are in percentage points.

The usual tests:

| Test | What it does | Runs |
|---|---|---|
| From cash | Starts with cash only | 3 to 5, with small random variations |
| Changing over | Starts with a mix of older holdings, on 14 starts from 2016 to 2022, and measures from there | 14 |
| No Nvidia | Either of the above with Nvidia removed, to check that one stock isn't deciding the result | same |
| Stocks removed | Removes a different random third of the stocks each time | 8 |

## How far to trust these

- **One stretch of history.** Every test replays 2015 to 2025, which was unusually good for giant tech companies. Beating an index in 14 of 14 starts is weaker evidence than it sounds, because the starts overlap.
- **The settings were chosen on these same years,** after trying many versions, so the live setup is probably flattered. Index funds had no such advantage.
- **Some failures are missing.** Delisted companies can't be traded in the simulator, which probably flatters returns a little, most of all in the early years.
- **Small gaps are noise.** With withdrawals, runs of the same live settings ranged from 15.9% to 17.8% a year. Treat differences under about a point as unproven unless they show up in every test.
- **Results from before 2026-12-23 are less reliable.** Until then the simulator multiplied scores by a price trend that live doesn't use (the "performance override"), which raised returns by about 1.4 points. Entries that used it are marked *old scores*.

## Results log

### 2026-12-24: rounding small buys up to one share

Many wanted buys are for less than one share, so the app skips them. Should it round some up to a whole share? 80 new runs, compared with the live setup.

- **Leftover cash, any size:** after the normal buys, spend remaining cash on one share of each skipped stock.
- **Leftover cash, half a share or more:** the same, but only when at least half a share was wanted.
- **In rank order:** round up while buying, before lower-ranked stocks get their turn.

All three only buy when the stock is at least one full share below its target. Change in return, in points a year (positive is better), with the change in worst drop in brackets (negative is smaller):

| Test | Runs | Any size | Half a share or more | In rank order |
|---|---|---|---|---|
| From cash | 3 | −0.6 (−1.4) | −0.6 (−1.2) | −0.3 (−1.4) |
| From cash, no Nvidia | 3 | +0.2 (−1.0) | +0.1 (−1.2) | 0.0 (−1.1) |
| From cash, no withdrawals | 3 | −0.8 (−0.4) | −0.4 (−0.3) | not tested |
| From cash, smaller account | 3 | −2.3 (+1.1) | +0.2 (+0.2) | not tested |
| Changing over | 14 | −0.3 (+0.4) | −0.5 (+0.4) | not tested |
| Stocks removed | 8 | −0.2 (−0.4) | 0.0 (−0.6) | not tested |

- **No test showed a clear gain.** Changing over, it was ahead in only 3 or 4 of the 14 starts, and the rest are within run-to-run luck.
- **Skipped buys cost little.** Little cash sits idle anyway: 0.79% of the account on average, against 0.64% to 0.76% with rounding.
- **Rounding any size did worst on a smaller account,** where one share is a bigger commitment.

**Decision:** not added to live.

### 2026-12-24: the live setup against index funds

Seven new runs, plus runs shared with the rounding and performance override tests. The results are in [Live setup against index funds](#live-setup-against-index-funds).

- **Without withdrawals,** the five runs came out almost identical, from 18.47% to 18.50%. With withdrawals they ranged from 15.9% to 17.8%.
- **With random stocks removed** and withdrawals in six of the eight runs, the live setup returned 15.8% with a 35% worst drop.

### 2026-12-24: the performance override

The simulator used to multiply each score by an 18-month price trend. Should live do the same? 230 runs.

- **Why it looked better:** on the old setup (50 stocks, no off-list selling) it added 1.4 points a year from cash, but only 0.2 without Nvidia, and nothing on average with random stocks removed. In one traced run, Nvidia made up 14.2 of the 15.2 points gained over ten years.
- **It doesn't pick better stocks:** its top 25 returned 16.2% over the next year, against 16.6% for the normal score's top 25.

Change in return on the live setup, in points a year:

| Version | From cash | From cash, no Nvidia | Changing over | Changing over, no Nvidia | Stocks removed |
|---|---|---|---|---|---|
| Full override | −1.6 | −1.2 | −0.1 | −1.2 | +0.7 |
| Reordering only | −0.9 | −1.0 | −0.5 | not tested | +0.5 |
| Larger top positions only | +0.9 | +0.4 | +0.1 | −0.7 | +0.2 |
| Only marking down falling stocks | +0.4 | +0.1 | −0.1 | −0.6 | +0.2 |
| Blending in 25% trend | +0.7 | 0.0 | +0.5 | not tested | +0.6 |

**Decision:** not added to live, and no longer used in the simulator.

### 2026-12-23: how many stocks to buy

Average of all five tests, compared with a list of 50:

| List | No off-list selling: return | Worst drop | With off-list selling: return | Worst drop |
|---|---|---|---|---|
| 25 | +0.6 | 2.0 deeper | +1.0 | 2.0 deeper |
| 20 | +0.9 | 2.9 deeper | +1.2 | 2.9 deeper |
| 15 | not tested | not tested | +1.5 | 4.2 deeper |
| 10 | not tested | not tested | +2.1 | 7.3 deeper |

It's mostly more risk for more return: the gain and the drop both grow as the list shrinks. Longer lists did worse from cash: 75 stocks returned 14.9% and 100 returned 14.5%, against 16.2% for 50 (all with off-list selling).

**Decision:** 25 stocks with off-list selling. Against the previous setup (50, no off-list selling) it was ahead in all five tests, by 0.4 to 2.3 points a year, averaging +1.3 with a 3.2-point deeper worst drop.

### 2026-12-23: one setting at a time

318 runs with off-list selling on and a list of 50. The second number in each pair is without Nvidia. Worst drop averages the four tests. "Changing over" here is six starts, not 14.

| Setup | From cash | Changing over | Worst drop |
|---|---|---|---|
| Previous live setup (no off-list selling) | 15.9% / 14.8% | 19.6% / 15.9% | 34.2% |
| **Off-list selling, nothing else changed** | 16.2% / 14.5% | 20.3% / 16.4% | 35.7% |
| List of 20 | 17.2% / 15.5% | 21.4% / 17.8% | 37.8% |
| List of 30 | 17.5% / 15.1% | 20.5% / 16.0% | 37.0% |
| List of 40 | 17.1% / 14.8% | 21.1% / 16.1% | 36.7% |
| No 20% cap | 17.8% / 17.3% | 20.8% / 17.0% | 35.9% |
| Buying in rank order, not spread | 16.9% / 14.3% | 20.5% / 15.9% | 40.3% |
| Cash reserve on | 15.5% / 13.9% | 19.0% / 16.2% | 34.3% |
| 75% pick weight | 15.4% / 14.0% | 19.1% / 16.1% | 33.8% |

- **No cap** earned more by letting one stock, usually Microsoft or Apple, grow to 28–68% of the account.
- **Lower caps** cost return without a clearly smaller drop: 14.6% at 10% and 15.6% at 15%, from cash.
- **The rule's own numbers** (daily increase, leftover size, sell signal) moved returns by about a third of a point at most.

### 2026-12-23: what to do with holdings that drop off the list

List of 50. Changing over, average of six starts:

| Rule | Return | Without Nvidia | Worst drop |
|---|---|---|---|
| Sell only on a sell signal (previous live rule) | 19.6% | 15.9% | 35.8% |
| +0.005 a day past rank 100 | 19.4% | 15.8% | 35.7% |
| **+0.01 a day past rank 100** | 19.7% | 16.2% | 35.8% |
| +0.02 a day past rank 100 | 19.6% | 15.9% | 36.7% |
| Sell at once past rank 100 | 20.7% | 16.6% | 38.8% |
| Sell at once past rank 150 | 20.7% | 16.0% | 37.7% |
| Sell as soon as it's off the list | 19.1% | not tested | 41.4% |
| Trim to target | 18.0% | not tested | 39.0% |

- Holdings that dropped off the list returned 3.4 points less over the next year than listed stocks, but 66% were back on it within six months.
- These runs came before small leftovers were sold out completely.

**Decision:** +0.01 a day past rank 100. It clears old holdings without the deeper drop of selling at once.

### 2026-12-23: earlier settings rechecked with corrected scores

From cash, three runs each, list of 50:

| Setup | Return | Worst drop |
|---|---|---|
| **Live settings at the time** | 15.9% | 33.3% |
| Old score, 10% pick weight | 13.6% | 33.1% |
| Old score, 50% pick weight | 13.8% | 30.3% |
| New score, 10% / 25% / 75% pick weight | 16.2% / 16.0% / 15.4% | 33.0% / 33.3% / 30.3% |
| No 20% cap | 17.4% | 32.7% |
| Buys in order instead of spread | 16.7% | 38.8% |
| Cash reserve on, buys in order | 17.1% | 34.7% |

- **The new score** still beats the old one by about 2 points a year.
- **Pick weight** makes little difference between 10% and 75%.
- **Spread buying** returned about the same as buying in order without Nvidia, with a worst drop about 6 points smaller.

### 2026-12-23: reducing the worst drop

*Old scores.* Estimates applied to the daily results of the live setup at the time, without withdrawals:

| Method | Return after tax | Worst drop |
|---|---|---|
| **Live as it was** | 16.3% | 33% |
| 90% stocks, 10% cash | 15.1% | 31% |
| 80% stocks, 20% cash | 13.2% | 28% |
| 70% stocks, 30% cash | 11.6% | 25% |
| Hold less when the portfolio gets volatile | 11.1% | 24% |
| Half in cash when the S&P 500 is below its 200-day average | 11.7% | 33% |
| Short the S&P 500 with 20% of the account | 12.9% | 32% |
| 70% live, 30% S&P 500 fund | 15.3% | 32% |

Most of the drop comes from the whole market falling. Holding some cash was the simplest and most predictable way to reduce it.

### 2026-12-23: SPY puts as crash insurance

*Old scores.* Modelled put prices, checked against Cboe's put index and one morning of real quotes. One-year puts replaced every six months:

| Protection | Return | 2020 crash | Worst drop |
|---|---|---|---|
| **None** | 16.3% | 32% | 33% |
| Puts 30% below the price | 14.1–14.6% | 26% | 33% |
| Puts 20% below | 13.5–14.1% | 22% | 32% |
| Puts 10% below | 12.1–13.1% | 15% | 30% |
| Buy after 80 bullish days, sell after 80 bearish (10% below) | 13.8–14.5% | 13% | 29% |
| 20% in cash | 13.2% | 27% | 28% |

The 80/80 timing then failed on the S&P 500 from 1990 to 2014: it cost 2 to 3 points a year and left the worst drop at 55%, because it sold its puts in March 2008.

**Decision:** no puts. They help in a sudden crash like 2020, but not in a slow decline like 2022.

### 2026-12-22: cash reserve and spread buying

*Old scores.* Average of five runs with weekly withdrawals:

| Setup | Return | Worst drop | Average stocks held |
|---|---|---|---|
| Reserve on, buys in order (live at the time) | 17.2% | 36.1% | 59 |
| **Spread buying, no reserve** | 17.2% | 33.6% | 96 |
| Spread buying, reserve rising on a curve | 16.5% | 32.6% | 93 |
| Buys in order, reserve rising on a curve | 18.1% | 37.3% | not counted |

- **Without Nvidia,** spread buying returned 15.0% against 14.0%, and was ahead in all five runs.
- **A bigger reserve** (up to 20% or 30%) or **selling stocks to fill it** did worse than a 10% reserve that fills by itself.

**Decision:** spread buying on, reserve off.

### 2026-12-22: ticker score and pick weight

*Old scores.* The new financial score ranks companies on earnings size, price trend (counted twice), current ratio, low debt and return on equity, all available from Schwab. The pick weight is how much the fund's own ranking counts.

| Return | Old score, 10% pick weight | Old score, 50% | **New score, 50%** |
|---|---|---|---|
| Normal | 14.3% | 14.5% | **16.1%** |
| Without Nvidia | 12.6% | 14.1% | **14.4%** |
| Without withdrawals | 13.7% | 14.6% | **14.9%** |

- **High P/E:** adding it lowered the return at every weight, from 15.9% to 15.3% at double weight. This hasn't been repeated with corrected scores.
- **Rank weighting:** with the 20% cap on, 0.4 returned 14.3%, against 10.9% at 0.1, 12.8% at 0.2, 12.7% at 0.3 and 13.7% at 0.6.
- **The 20% cap** cost about 0.6 points a year, but without it Apple reached 80% of the account.

**Decision:** new score with a 50% pick weight.

### Before 2026-12-22

These used a fixed list of 123 stocks that are still around today, which flatters returns, so only the comparisons are worth keeping.

- **Price signals:** the one pattern that held up is one the app already uses: a stock whose AlmaSMA is low tends to do slightly better over the next 20 days. Boosting buys on R², L2, momentum or dips in turbulent markets did no better than boosting random stocks.
- **Screens with no usable signal:** earnings timing and drift, volume, sector rotation, overnight against intraday returns, low volatility, pairs trading, Kalman filters, empirical mode decomposition and machine learning.
- **Rebalancer settings:** 26 alternatives to the buy, sell and sizing formulas were worse or no better, except sharper rank weighting. That was moved from 0.8 to 0.4.
- **Volatility weighting, volatility targets and forced selling:** all cost return without reliably reducing the worst drop.
- **Intraday limit trades:** the gain disappeared once a price had to trade 0.2% past the limit to count as filled.

## Adding results

Add an entry for every batch of simulations, including ideas that failed.

1. Put it at the top of the [results log](#results-log), headed with the date and the question.
2. Give the setup, the number of runs, and a table with return and worst drop next to the live setup's.
3. Say what was decided, and update [Decisions so far](#decisions-so-far) and [Live setup against index funds](#live-setup-against-index-funds) if they changed.
4. If a later finding makes an entry unreliable, say so in the entry instead of deleting it.

**This repository is public.** Leave out account sizes, balances, withdrawal amounts, holdings and dollar results. Use percentages and points.
