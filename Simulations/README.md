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
| Fixed 20% cash, plus more when growth beats 10% a year | Measured over 20 days it loses clearly; measured since the start it ties with fixed cash | Not used |
| Cash that follows the account's own 20-day growth | Sells after falls and misses the rebound; 4 to 7 points a year behind a fixed 20% | Not used |
| A large cash reserve for smoother growth | Every 10 points of cash costs about 2 points of return and takes about 3.5 off the worst drop; moving the share around does no better | Fixed share built 2026-12-24, off |
| Cash reserve that is empty in a neutral market | Spent too early, so it protects less | Not used: half the maximum is kept at neutral |
| Cash reserve that waits for a record high | The best reserve so far, but its timing could be luck and it failed on 1990–2014 | Built 2026-12-24, off |
| Limiting or favouring sectors when picking stocks | None beat live; at most 3 a sector gives a smaller drop, but so does 3–5% cash | Not used |
| Using one sector's move to predict another's | No reliable leads beyond a day; the next-day link costs more to trade than it earns | Not used |
| Holding cash based on the three largest companies | Mostly repeats the market's own trend, and no earlier | Not used |
| Holding cash based on M2, debt or company borrowing costs | None beat staying invested, or beat steady cash in every test | Not used |
| Holding cash when the market is bearish and volatile | Predicts risk but not losses; steady cash did better | Not used |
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

### 2026-12-24: fixed cash that rises when growth beats expectations

The reverse of the next entry: always hold 20% cash, and more when the account grows faster than an expected 10% a year. Cash never goes under 20%. Two ways of measuring "faster":

- **Last 20 days:** cash rises by the strength (in points) for each 0.1% a day that the 20-day average growth is above 0.04%.
- **Since the start:** a line grows at 10% a year from the first day. A share of whatever the account has above that line is added to the 20%. It falls back when the account does.

The simulator sold holdings once cash was over 5 points short, at most 10% of the account a day. 32 full runs, all without withdrawals.

From cash, one run each:

| Cash rule | Return | Worst drop | Volatility | Average cash | Return and drop without tax |
|---|---|---|---|---|---|
| **Live (1%)** | 18.9% | 35.3% | 22.7% | 1% | 19.5%, 35% |
| Fixed 20% | 14.8% | 27.4% | 18.0% | 20% | 15.3%, 27% |
| Fixed 40% | 11.0% | 21.4% | 13.7% | 39% | 11.5%, 21% |
| 20 days, strength 5 | 10.9% | 31.3% | 16.8% | 25% | 12.4%, 29% |
| 20 days, strength 10 | 8.9% | 31.0% | 16.2% | 30% | |
| Since the start, half of the excess | 14.3% | 25.6% | 17.1% | 24% | |
| Since the start, all of the excess | 13.8% | 25.3% | 16.5% | 28% | 14.2%, 22% |

Tougher tests, average return and worst drop:

| Cash rule | No Nvidia | Stocks removed (8 runs) | Changing over (14 runs) |
|---|---|---|---|
| **Live (1%)** | 16.7%, drop 34% | 17.0%, drop 35% | 20.7%, drop 36% |
| Fixed 20% | 13.9%, drop 27% | 13.7%, drop 28% | 17.1%, drop 29% |
| Fixed 40% | 10.3%, drop 21% | 10.1%, drop 22% | 12.9%, drop 22% |
| 20 days, strength 5 | 10.0%, drop 28% | | |
| Since the start, half of the excess | 13.2%, drop 26% | | |
| Since the start, all of the excess | 12.4%, drop 24% | 12.6%, drop 26% | 14.6%, drop 26% |

Return of "since the start, all of the excess" minus fixed cash with the same risk:

| Test | Same worst drop | Same volatility |
|---|---|---|
| From cash | +0.3 | +0.3 |
| No Nvidia | +0.4 | −0.2 |
| Stocks removed | +0.3 (ahead in 4 of 8) | −0.1 (ahead in 3 of 8) |
| Changing over | −0.3 (ahead in 6 of 14) | −0.3 (ahead in 6 of 14) |

- **The 20-day version lost clearly.** It returned 4 to 6 points a year less than fixed cash with the same worst drop. It sells into rises that often carry on, which brings tax and missed growth, and it is back at only 20% when a fall comes.
- **The version since the start ties with fixed cash.** It is a little ahead in some tests and a little behind in others, all within luck.
- **It works like a cash percentage that grows with success.** It stayed at 20% until 2019, held 28% in early 2020 and 38% in late 2021, was back near 21% at the 2022 low, and ended at 46%. So it gets steadily more cautious after good years, and how much cash it holds depends on the day it started.
- **Tax decides it.** With no tax, one run returned about 1.6 points a year more than fixed cash with the same worst drop, and 0.8 more with the same volatility. In the quick estimate on daily results, the untaxed lead was up to 1.7 points on live and about nothing on the S&P 500.
- **Other versions did no better in the quick estimate:** averages of 60, 120 and 250 days, expected growth from 0% to 80%, and a 10% starting point.

**Decision:** not used. A fixed percentage gives the same result and is simpler. The version since the start would be worth another look for an account that isn't taxed on its gains.

### 2026-12-24: cash that follows the account's own growth

Set an expected growth rate and a cash percentage: 10% a year, or 0.04% a day, and 20% cash. Average the account's daily growth over the last 20 days. Hold more cash when that is below 0.04%, in proportion to the shortfall, and less when it is above.

"Strength" is how many points of cash are added for each 0.1% a day of missing growth. Cash was kept between 0% and 95%, and tax payments weren't counted as growth. The simulator sold holdings once cash was over 5 points short, at most 10% of the account a day. 32 full runs, all without withdrawals.

From cash, one run each:

| Cash rule | Return | Worst drop | Volatility | Average cash | Return without tax |
|---|---|---|---|---|---|
| **Live (1%)** | 18.9% | 35.3% | 22.7% | 1% | 19.5% |
| Fixed 20% | 14.8% | 27.4% | 18.0% | 20% | 15.3% |
| Fixed 40% | 11.0% | 21.4% | 13.7% | 39% | 11.5% |
| Growth rule, strength 5 | 10.3% | 32.1% | 15.6% | 21% | |
| Growth rule, strength 10 | 7.8% | 29.5% | 14.0% | 25% | 10.1% |
| Growth rule, strength 20 | 6.5% | 27.1% | 12.3% | 35% | 8.7% |
| Growth rule, strength 40 | 5.0% | 29.0% | 10.8% | 47% | |
| Strength 10, selling at most 1% a day | 10.5% | 38.9% | 18.8% | 12% | |
| 60-day average, strength 50 | 5.3% | 25.5% | 12.6% | 38% | |
| 120-day average, strength 100 | 5.0% | 21.9% | 11.9% | 43% | 7.2% |
| Strength 10, only pausing buys | 19.0% | 36.2% | 22.9% | 2% | |
| Strength 40, only pausing buys | 19.9% | 35.9% | 23.2% | 0% | |

Tougher tests, average return and worst drop:

| Cash rule | No Nvidia | Stocks removed (4 runs) | Changing over (4 runs) |
|---|---|---|---|
| **Live (1%)** | 16.7%, drop 34% | 17.5%, drop 35% | 22.9%, drop 36% |
| Fixed 20% | 13.9%, drop 27% | 14.1%, drop 29% | 18.7%, drop 28% |
| Growth rule, strength 5 | 9.0%, drop 31% | 10.0%, drop 30% | 11.9%, drop 32% |

A quicker estimate laid the rule (strength 10) over daily results instead of trading each stock. The first two pairs are after 30% tax on gains, the last two without tax or trading costs:

| Measured on | Fixed 20%, taxed | Growth rule, taxed | Fixed 20%, untaxed | Growth rule, untaxed |
|---|---|---|---|---|
| Live's daily results | 14.4%, drop 30% | 11.0%, drop 31% | 14.8%, drop 29% | 15.2%, drop 27% |
| S&P 500, 1990–2026 | 8.4%, drop 47% | 5.7%, drop 44% | 8.8%, drop 47% | 8.2%, drop 42% |
| S&P 500, 2015–2026 | 10.3%, drop 28% | 8.0%, drop 23% | 10.6%, drop 28% | 11.2%, drop 18% |

- **It lost to fixed cash in every full test.** With about the same average cash, it returned 4 to 7 points a year less than a fixed 20% and usually fell further.
- **20 days of growth says little about the next 20.** On the S&P 500 since 1990, the fifth of days with the worst last 20 days were followed by the best next 20: about 19% a year, against 8% to 12% for the rest. Those days were also the most volatile, so the rule does cut risk, but it gives up the rebound. In 2020, strength 10 had 95% in cash on March 20, one trading day before the low.
- **It trades far too much.** It sold about 5,000 to 22,000 times, against 285 for fixed cash, and paid two to six times the tax.
- **Tax is only part of it.** Untaxed, the quick estimate has it level with fixed cash or slightly ahead for the same volatility. The full simulator still had it 5 points behind, because it sells every holding alike and then buys back slowly, and not always the same stocks.
- **Growth wasn't smoother.** Volatility fell, but a straight line fitted worse (73% to 91%, against 96% for fixed cash), and the wait for a new high was longer (27 to 59 months, against 20).
- **Only pausing buys never builds the cash.** With no selling, the cash was spent again whenever growth picked up. It averaged 0% to 4%, so it behaves like live. Its returns, 0.4 points below live's to 1.0 above, are within luck.
- **Other versions did no better in the quick estimate:** averages from 5 to 250 days, expected growth from 0% to 30%, growth of the stocks alone, and moving the cash a step each day. That last one can get stuck, because an account in cash doesn't grow, so it always looks too slow and adds still more cash.

**Decision:** not used, and not built into live. A fixed percentage does the same job for less.

### 2026-12-24: the smoothest growth a cash reserve can give

What reserve gives the steadiest growth, and how much growth is left? 806 rules for how much cash to hold were laid over live's daily results and the S&P 500 since 1990: fixed shares, and shares that move with the market's trend, its volatility, both, or how far it has fallen. The best were then run in the full simulator: 138 runs, all without withdrawals. The simulator sold holdings to fill the reserve once cash was 5 points short.

"Off the line" is the typical distance from a straight line of steady compound growth. "Longest wait" is the longest time below an earlier high.

From cash, one run each:

| Cash held | Return | Worst drop | Volatility | Off the line | Longest wait | Worst 12 months | Return with interest on cash |
|---|---|---|---|---|---|---|---|
| **Live (1%)** | 18.9% | 35.3% | 22.7% | 11.4% | 23 months | −33.5% | 18.9% |
| 20% | 14.8% | 27.4% | 18.0% | 9.0% | 20 months | −26.1% | 15.1% |
| 30% | 13.1% | 24.6% | 15.9% | 8.1% | 20 months | −23.8% | 13.6% |
| 40% | 11.0% | 21.4% | 13.7% | 7.1% | 20 months | −20.8% | 11.6% |
| 50% | 9.1% | 18.8% | 11.6% | 6.0% | 21 months | −17.5% | 9.9% |
| 60% | 7.3% | 15.2% | 9.2% | 5.0% | 22 months | −14.8% | 8.2% |
| 70% | 5.9% | 11.6% | 7.0% | 3.9% | 23 months | −11.3% | 6.9% |
| 20%, plus the record-high reserve of up to 20% | 13.7% | 28.0% | 17.1% | 9.2% | 20 months | −26.6% | 14.1% |
| 40% to 95%: more when volatile or bearish | 7.6% | 15.8% | 9.2% | 4.7% | 26 months | −13.8% | 8.4% |

These returns start in June 2015, once the money is invested, so live's is a little higher than in the other entries. The interest is Treasury bill rates after 30% tax.

Tougher tests, average return and worst drop:

| Cash held | Stocks removed (8 runs) | Changing over (14 runs) |
|---|---|---|
| **Live (1%)** | 17.0%, drop 35% | 20.7%, drop 36% |
| 20% | 13.7%, drop 28% | 17.1%, drop 29% |
| 40% | 10.1%, drop 22% | 12.9%, drop 22% |
| 60% | 6.6%, drop 15% | 8.9%, drop 16% |
| 20%, plus the record-high reserve | 12.3%, drop 27% | 16.1%, drop 28% |
| 40% to 95%: more when volatile or bearish | 6.9%, drop 15% | 8.2%, drop 15% |

The same on the S&P 500 itself, after 30% tax on gains, with interest on cash:

| Cash held | 1990–2014 | 2015–2026 |
|---|---|---|
| None | 9.5%, drop 55% | 13.0%, drop 34% |
| 20% | 8.1%, drop 47% | 10.7%, drop 28% |
| 40% | 6.5%, drop 37% | 8.2%, drop 22% |
| 60% | 5.0%, drop 27% | 6.0%, drop 15% |
| 40% to 95%: more when volatile or bearish | 5.2%, drop 16% | 4.7%, drop 13% |

- **Smoothness has a nearly fixed price.** Every 10 points of cash cost about 2 points of return a year and took about 3.5 points off the worst drop. No share stands out as a sweet spot.
- **Cash makes growth flatter, not straighter.** It shrinks the swings and the growth together. How well a straight line fits hardly changed (95% to 96% from cash), and neither did the wait for a new high.
- **Moving the percentage around didn't beat a fixed one.** Trend rules did worse. The best rule, with more cash when the market is volatile or bearish, matched fixed cash with the same worst drop: 0.25 points a year better in one test and level in the other.
- **That rule helped in long declines.** On the S&P 500 from 1990 to 2014 it returned about the same as a fixed 60%, with a worst drop of 16% instead of 27%. Since 2015 it returned less than fixed cash.
- **The record-high reserve didn't add to a fixed 20%.** With the same worst drop it returned 0.6 points a year less.
- **Expect worse than these drops.** 2015 to 2025 had no long decline. On the S&P 500, the same shares of cash fell 1.6 to 1.8 times as far in 2000–02 or 2008.

**Decision:** a fixed cash percentage is built into live as `FixedCash`, switched off and set to 20%. The share of cash is a choice about risk, not something the tests can settle.

### 2026-12-24: a cash reserve that is empty at neutral

The record-high reserve holds half its maximum when the market is neutral, and spends the rest as it turns bearish. Here it holds nothing at neutral: it is full only in a fully bullish market and spent by the time the trend turns. 54 runs, compared with the runs in the next entry, all without withdrawals.

From cash, one run each:

| Rule | At neutral | Average cash | Return | Worst drop | Return, no Nvidia | Worst drop, no Nvidia |
|---|---|---|---|---|---|---|
| **Live (no reserve)** | – | 1.6% | 18.5% | 35.3% | 16.3% | 34.2% |
| Record high, up to 10% | 5% | 4.4% | 18.2% | 33.5% | 16.7% | 32.6% |
| **Record high, up to 10%** | 0% | 3.2% | 18.3% | 35.2% | 16.1% | 33.6% |
| Record high, up to 20% | 10% | 6.3% | 18.3% | 33.9% | 15.8% | 32.6% |
| **Record high, up to 20%** | 0% | 4.6% | 18.4% | 33.9% | 16.0% | 33.3% |
| Record high, up to 30% | 15% | 7.9% | 17.6% | 33.5% | 15.3% | 32.5% |
| **Record high, up to 30%** | 0% | 5.5% | 17.8% | 34.6% | 15.5% | 34.4% |
| Old reserve, up to 10% | 5% | 6.0% | 17.7% | 33.6% | 16.2% | 33.0% |
| **Old reserve, up to 10%** | 0% | 3.7% | 17.8% | 35.1% | 16.3% | 34.4% |
| Old reserve, up to 20% | 10% | 8.9% | 17.4% | 32.8% | 15.9% | 32.3% |
| **Old reserve, up to 20%** | 0% | 5.4% | 17.1% | 34.5% | 15.7% | 34.4% |

Tougher tests of the record-high rule, as the change from live in points a year, with the change in worst drop in brackets:

| Test | Runs | Up to 10%, half at neutral | Up to 10%, 0% at neutral | Up to 20%, half at neutral | Up to 20%, 0% at neutral |
|---|---|---|---|---|---|
| Stocks removed | 8 | −0.3 (−0.8) | −0.2 (−0.4) | −0.6 (−1.9) | −0.3 (−0.7) |
| Changing over | 14 | 0.0 (−1.4) | 0.0 (−0.1) | 0.0 (−1.9) | −0.2 (−0.8) |

The record-high rule at up to 20% on the S&P 500 itself, after 30% tax on gains, with interest on cash:

| At neutral | 1990–2014 | 2015–2026 |
|---|---|---|
| Always invested | 9.5%, drop 55% | 12.9%, drop 34% |
| 10% | 8.2%, drop 56% | 11.8%, drop 29% |
| **0%** | 8.6%, drop 56% | 11.8%, drop 31% |

- **It protects less.** Its worst drop was 0.4 to 1.2 points deeper than with half held at neutral, which gives up half or more of the protection.
- **The cash is spent too early.** In the 2022 fall the reserve of up to 20% was gone by February, while live's lowest point was in November. With half held at neutral there was still 8% in February and 3% in March.
- **A smaller reserve does the same job better.** Up to 20% with nothing at neutral holds about as much cash on average as up to 10% with half at neutral. Its return was the same or 0.2 lower, and its worst drop 0.1 to 0.6 deeper.
- **The timing is no better than chance.** The real dates beat 51% to 60% of other dates on return, against 60% to 75% with half held at neutral.

**Decision:** keep half the maximum at neutral. The reserve is still switched off in live.

### 2026-12-24: a cash reserve that waits for a record high

The old cash reserve started building as soon as the market turned bullish, which can be in the middle of a rebound. This version waits: after a bearish trend, it stays empty until the S&P 500 sets its first record close with the market bullish again. Then it builds to full size over 200 market days. In a bearish trend its target only falls, so it is spent. 92 runs, all without withdrawals.

From cash, one run each. The reserve fills only by pausing buys:

| Rule | Average cash | Return | Worst drop | Return, no Nvidia | Worst drop, no Nvidia |
|---|---|---|---|---|---|
| **Live (no reserve)** | 1.6% | 18.5% | 35.3% | 16.3% | 34.2% |
| Old reserve, up to 10% | 6.0% | 17.7% | 33.6% | 16.2% | 33.0% |
| Old reserve, up to 20% | 8.9% | 17.4% | 32.8% | 15.9% | 32.3% |
| Old reserve, up to 30% | 11.2% | 17.2% | 32.7% | 15.9% | 32.0% |
| **Record high, up to 10%** | 4.4% | 18.2% | 33.5% | 16.7% | 32.6% |
| **Record high, up to 20%** | 6.3% | 18.3% | 33.9% | 15.8% | 32.6% |
| Record high, up to 30% | 7.9% | 17.6% | 33.5% | 15.3% | 32.5% |
| Steady 5% cash | 6.3% | 17.7% | 33.6% | 15.8% | 32.6% |
| Steady 10% cash | 11.0% | 16.7% | 31.6% | 15.1% | 30.8% |

Tougher tests, as the change from live in points a year, with the change in worst drop in brackets:

| Test | Runs | Record high, up to 10% | Record high, up to 20% | Steady 5% cash |
|---|---|---|---|---|
| Stocks removed | 8 | −0.3 (−0.8) | −0.6 (−1.9) | −0.8 (−1.6) |
| Changing over | 14 | 0.0 (−1.4) | 0.0 (−1.9) | −0.8 (−1.8) |

The same rules on the S&P 500 itself, after 30% tax on gains, with interest on cash:

| Rule | 1990–2014 | 2015–2026 |
|---|---|---|
| **Always invested** | 9.5%, drop 55% | 12.9%, drop 34% |
| Old reserve, up to 20% | 7.7%, drop 55% | 11.3%, drop 29% |
| Record high, up to 20% | 8.2%, drop 56% | 11.8%, drop 29% |
| The same average cash as the record-high rule, held all the time | 9.3%, drop 55% | 12.4%, drop 32% |

- **It is the best reserve so far.** In the simulator it returned more than steady 5% cash in 40 of the 44 tougher comparisons (22 of 22 at 10%, 18 of 22 at 20%). At 20% the worst drop was about the same as with steady cash; at 10% it was about half a point deeper.
- **It still costs a little.** It lowered the worst drop by about 1 to 2 points, for 0.0 to 0.6 points of return a year.
- **The timing could be luck.** Moving the same cash to other dates did nearly as well: the real dates beat 55% to 75% of the others on return, and about half on worst drop. This used live's daily returns with the extra cash laid over them. The market only turned a handful of times in ten years.
- **It failed before 2015.** From 1990 to 2014 it cost over a point a year and didn't reduce the worst drop, because the reserve was spent early in the long falls of 2000–02 and 2008. Every fall since 2015 was short, which suits a rule that buys on the way down.
- **Selling to fill the reserve faster** did worse than pausing buys at every size, returning 14.4% to 16.9%.
- The simulator pays no interest on cash, so every version that holds cash looks slightly worse than it would be.

**Decision:** built into live, switched off. Live works out the records from Schwab's own S&P 500 prices, and its target matched the simulator's on every day checked, once there was enough history.

Building it turned up a fault in live's market trend. Schwab stamps the same day's prices at different times for different stocks, and live counted each time as a separate day, so its averages covered too few real days. It now counts by date. Only the cash reserve uses this trend, and the simulator's data never had the problem.

### 2026-12-24: using sectors to pick stocks

The live rules lean on Technology: on average 8.6 of the 25 stocks, and at times up to 66% of the money invested. Materials, Utilities and Real Estate are almost never chosen. Would picking by sector do better? 104 runs, all without withdrawals.

- **Stock limit:** at most a set number of the 25 from one sector.
- **Money limit:** at most a set share of the targets in one sector.
- **Variety:** mark a stock down for moving like the stocks already chosen over the past year.
- **Strong sectors:** raise the scores of the past year's best sectors by up to 5 or 10 points, and lower the worst by the same.
- **Size within its sector:** score a company's size against the largest in its sector, not the largest in the fund.

From cash, one run each (without withdrawals, repeat runs differ by hundredths of a point):

| Rule | Return | Worst drop | Return, no Nvidia | Worst drop, no Nvidia |
|---|---|---|---|---|
| **Live** | 18.5% | 35.3% | 16.3% | 34.2% |
| At most 2 stocks a sector | 15.7% | 33.1% | 15.4% | 33.4% |
| At most 3 stocks | 18.4% | 34.2% | 16.3% | 32.9% |
| At most 4 stocks | 18.1% | 34.1% | 15.9% | 33.1% |
| At most 6 stocks | 18.3% | 34.9% | 16.2% | 34.0% |
| At most 25% of the targets | 17.6% | 34.3% | 16.3% | 33.6% |
| At most 35% of the targets | 18.1% | 34.7% | 16.6% | 34.0% |
| Variety, three strengths | 17.7–18.4% | 34.9–35.2% | 15.5–16.2% | 33.8–34.1% |
| Strong sectors, two strengths | 17.8% | 35.1–35.3% | 15.5–15.7% | 34.0–34.4% |
| Weak sectors instead | 18.2% | 34.8% | 16.0% | 33.1% |
| Size within its sector, half weight | 15.2% | 29.7% | 13.6% | 29.8% |
| Size within its sector, full weight | 13.0% | 31.3% | 12.7% | 31.4% |

The two most promising rules in the tougher tests, as the change from live in points a year, with the change in worst drop in brackets:

| Test | Runs | At most 3 stocks | At most 35% of the targets |
|---|---|---|---|
| Stocks removed | 8 | −0.8 (−1.1), ahead in 0 | −0.3 (−0.4), ahead in 3 |
| Changing over | 14 | −0.9 (−1.7), ahead in 1 | −0.8 (−0.2), ahead in 0 |

- **No rule beat live overall.** The money limit was 0.3 points ahead without Nvidia, but behind in every other test. The best, at most 3 stocks a sector, matched it from cash but lost nearly a point a year in the tougher tests, in exchange for a worst drop 1 to 2 points smaller.
- **A little cash does the same job.** Keeping 3% to 5% in cash gives about the same smaller drop. It returned about 0.4 points less than the 3-stock limit from cash, 0.3 more with stocks removed, and the same when changing over.
- **The limit's effect is partly about sectors.** With sector labels shuffled between stocks (5 versions, with and without Nvidia), the drop changed by −0.7 to +0.3 points, against −1.1 and −1.3 with the real ones.
- **Judging size within a sector hurt most,** because it moves money from the giants to smaller companies.
- **This period favours no limit.** Technology led nearly all of 2015 to 2025. These tests can't show what a limit would save if Technology fell for years.

**Decision:** not added to live.

### 2026-12-24: does one sector lead another?

Which sectors move together, and does a move in one come before a move in another? Eleven sectors, built from each month's ITOT list with every stock counted equally, January 2015 to May 2026.

**Moving together.** Monthly correlation, where 1 means always together and 0 means unrelated:

| Closest | | Least related | |
|---|---|---|---|
| Industrials and Financials | 0.88 | Utilities and Energy | 0.21 |
| Industrials and Materials | 0.87 | Consumer Staples and Energy | 0.28 |
| Industrials and Consumer Discretionary | 0.86 | Utilities and Technology | 0.29 |
| Consumer Discretionary and Financials | 0.84 | Utilities and Financials | 0.30 |
| Technology and Consumer Discretionary | 0.83 | Utilities and Health Care | 0.32 |

**Leading.** One sector's move against the market, compared with another's later move. About 5 of the 110 pairs look like a link by luck alone, and up to 11 or 12 isn't unusual:

| Past move | Next move | Pairs linked | Without February–June 2020 |
|---|---|---|---|
| 1 day | 1 day | **24** | 8 |
| 5 days | 5 days | 9 | 7 |
| 5 days | 21 days | 6 | 3 |
| 21 days | 21 days | 5 | 5 |
| 63 days | 21 days | 4 | 9 |
| 63 days | 63 days | 5 | 4 |
| 126 days | 63 days | 5 | 3 |

**Acting on it.** Hold the three sectors expected to do best, learning only from earlier data. January 2018 to May 2026, no tax, 0.05% cost a trade:

| Rule | Return | Worst drop |
|---|---|---|
| **All sectors equally** | 10.2% | 38% |
| Three random sectors each month | 9.1% typical (4.3–13.5%) | 38% |
| Sector leads, updated monthly (eight versions) | 4.8–9.9% | 37–46% |
| Next-day leads, traded daily | -1.8% to 0.0% | 44–45% |
| Next-day leads with no trading cost | 16.8–19.0% | 36–37% |
| Three strongest sectors of the past year | 12.1% | 38% |

- **Beyond a day, there are no reliable leads.** The number of links is what luck gives, and the pairs linked in the first half of the period were mostly not linked in the second.
- **The next-day link is tiny and costs too much to use.** Most of it comes from spring 2020, and a trading cost of 0.05% removes the whole gain. The no-cost figure also assumes trading at the same closing price that gives the signal.
- **No sector clearly predicted the whole market either.** Energy came closest: weak energy was followed by stronger markets, only just beyond luck for one of twelve signals tried.
- Weighting stocks by company size gave the same conclusions, though three of its eight monthly versions roughly matched holding all sectors equally.

**Decision:** not added to live.

### 2026-12-24: the three largest companies as an early signal

Do the trend and volatility of the three largest companies show where the whole market is heading? Each January's three came from the ITOT fund's holdings at that time, for example Apple, Exxon and Microsoft in 2015, and Apple, Nvidia and Microsoft in 2025. "Bearish" and "volatile" are measured as in the volatility test below. February 2015 to May 2026.

What the S&P 500 did over the next 60 trading days:

| Three largest companies | Share of days | Return | Chance of a 10%+ fall |
|---|---|---|---|
| All days | 100% | 2.8% | 14% |
| Bullish and calm | 45% | 3.0% | 7% |
| Bullish and volatile | 31% | 2.6% | 18% |
| Bearish and calm | 7% | 2.4% | 4% |
| **Bearish and volatile** | 16% | 3.1% | **30%** |
| Bearish while the S&P 500 is still bullish | 6% | 2.2% | 8% |

Acting on it a day later, estimated on daily results without withdrawals, after 30% tax on gains. The last column holds the same average cash all the time:

| Half in cash when | S&P 500 | Live setup | Live setup, steady cash |
|---|---|---|---|
| **Never (always invested)** | 13.5%, drop 34% | 18.5%, drop 35% | |
| Three largest are bearish | 9.4%, drop 34% | 13.8%, drop 35% | 16.6%, drop 32% |
| Three largest are bearish and volatile | 10.7%, drop 34% | 16.0%, drop 38% | 17.4%, drop 34% |
| Three largest are volatile | 8.2%, drop 21% | 12.2%, drop 29% | 14.2%, drop 28% |
| Three largest are bearish, S&P 500 still bullish | 11.1%, drop 34% | 15.0%, drop 39% | 18.2%, drop 35% |

- **It repeats the market's own signal.** The three largest and the S&P 500 had the same trend on 87% of days.
- **It isn't early.** Around the five biggest falls, the three largest turned bearish sooner than the S&P 500 in 2015 and 2025, later in 2018 and 2022, and not before the low in 2020.
- **The three largest aren't special.** A quarter of 200 random trios from the top 100 linked "bearish" to large falls as strongly.
- **Without tax it looks better, but not proven.** On the live setup, half in cash when the three are bearish and volatile returned 18.5% with a 30% drop, against 17.4% and 33% for steady cash. On the S&P 500 it made almost no difference (12.9% and 34%, against 12.7% and 32%). About 1 in 10 randomly shifted versions of the signal returned as much on the live setup.

**Decision:** not added to live.

### 2026-12-24: money supply, debt and company borrowing costs

Do M2 (cash and bank deposits), debt compared with M2, or related figures warn of market falls? Ten figures from the St. Louis Fed's FRED database, tested against the S&P 500 from 1988 to 2026. Each was used only from when it would have been published, but with today's revised values.

Rules that hold half in cash while a figure looks bad, against holding the same average cash all the time. After 30% tax on gains, without withdrawals:

| Half in cash when | S&P 500, 1990–2014 | Steady cash | S&P 500, 2015–2026 | Steady cash | Live setup, 2015–2025 | Steady cash |
|---|---|---|---|---|---|---|
| **Never (always invested)** | 9.5%, drop 55% | | 12.9%, drop 34% | | 18.5%, drop 35% | |
| M2 growth is below its 5-year norm | 5.9%, drop 63% | 7.8%, drop 45% | 9.0%, drop 34% | 9.7%, drop 25% | 12.0%, drop 36% | 12.8%, drop 26% |
| M2 growth is slowing | 6.1%, drop 49% | 7.8%, drop 45% | 11.4%, drop 34% | 10.3%, drop 28% | 15.2%, drop 30% | 14.3%, drop 28% |
| Debt / M2 is above its 5-year norm | 7.8%, drop 32% | 6.8%, drop 39% | 9.6%, drop 34% | 11.1%, drop 29% | 13.0%, drop 35% | 16.6%, drop 32% |
| M2 / stock value is in its lowest fifth | 6.8%, drop 42% | 7.0%, drop 41% | 8.4%, drop 18% | 8.4%, drop 22% | 11.4%, drop 27% | 11.8%, drop 24% |
| Risky companies' extra interest is above its 5-year norm | 7.5%, drop 37% | 7.7%, drop 45% | 10.0%, drop 35% | 11.9%, drop 31% | 15.0%, drop 30% | 16.3%, drop 32% |

- **None beat staying invested,** and none beat steady cash in all three tests. Debt compared with M2 did in 1990–2014, then failed after 2015.
- **M2 compared with the value of stocks came closest.** In its lowest fifth of months, the S&P 500 returned 1.6% over the next year on average, and 45% of the time fell 15% or more. That comes mostly from 1998–2002 and 2007–08. It has been in that range since April 2024, while the S&P 500 rose 41%.
- **There is little to learn from.** 38 years hold only a few separate market cycles, and most of the links are within the range of luck.
- The debt figure includes loans as well as bonds. These are estimates applied to finished daily results, not runs of the trader itself.

**Decision:** not added to live.

### 2026-12-24: volatility combined with the market trend

Does high volatility in a bearish market warn of a fall, and is it worth holding cash then? "Bearish" is the app's own trend (40-day average below the 120-day). "Volatile" means the past 20 days were more volatile than the past year's median. In the first table, the 2015 columns use the app's stocks and end in May 2026, where prices for 122 of them stop. The S&P 500 columns in the second table use the index's own trend and volatility.

What the S&P 500 did over the next 60 trading days:

| Market | Return, 1990–2014 | Return, 2015–May 2026 | Chance of a 10%+ fall, 1990–2014 | 2015–May 2026 |
|---|---|---|---|---|
| Bullish and calm | 1.7% | 2.2% | 8% | 7% |
| Bullish and volatile | 2.6% | 2.6% | 9% | 12% |
| Bearish and calm | 2.9% | 5.6% | 19% | 4% |
| **Bearish and volatile** | 1.3% | 3.5% | **29%** | **33%** |

Acting on it a day later, estimated on daily results without withdrawals, after 30% tax on gains:

| Rule | S&P 500, 1990–2014 | S&P 500, 2015–2026 | Live setup | Live setup, no tax on these sales |
|---|---|---|---|---|
| **Always invested** | 9.5%, drop 55% | 12.9%, drop 34% | 18.5%, drop 35% | 18.5%, drop 35% |
| Half in cash when bearish and volatile | 7.6%, drop 46% | 7.5%, drop 33% | 14.5%, drop 40% | 17.3%, drop 33% |
| All in cash when bearish and volatile | 7.2%, drop 45% | 4.1%, drop 34% | 12.5%, drop 37% | 15.4%, drop 33% |
| Half in cash when bearish | 7.4%, drop 39% | 7.9%, drop 33% | 14.0%, drop 31% | 16.8%, drop 28% |
| Half in cash when volatile | 5.4%, drop 44% | 6.4%, drop 20% | 11.7%, drop 31% | 15.7%, drop 28% |
| The same average cash (9–12%), held all the time | 8.9%, drop 52% | 12.0%, drop 32% | 16.7%, drop 32% | 16.9%, drop 33% |

- **It warns of risk, not of losses.** Large falls were about four times as likely as in calm bullish markets, but returns were still positive on average, because rebounds start in the same conditions.
- **Acting on it cost more than it saved.** Selling triggers tax, and the rule missed rebounds such as 2020's. Holding the same average amount of cash all the time did better on the live setup, in both return and worst drop.
- **Other settings didn't rescue it.** 18 nearby combinations returned 11.9% to 14.8% a year on the live setup.
- These are estimates applied to finished daily results, not runs of the trader itself.

**Decision:** not added to live.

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
