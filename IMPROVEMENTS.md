# ICTConcepts_v3 — Improvement Review

A module-by-module comparison of the C# cTrader port (`ICTConcepts_v3.algo.cs`) against the Pine v5
source of truth (`LuxAlgo ICT Concepts Indicator.rtf`). Items are grouped by priority and preserve the earlier audit history. Names and observations
in historical findings may describe the pre-fix implementation; the dated update at the end
records the current visibility change and acceptance evidence.

> Build locally with `dotnet build ICTConcepts.csproj` (net6.0 + `cTrader.Automate`). This catches
> all C# / cAlgo-API errors without opening the Automate IDE. It does **not** render the indicator —
> visual checks still require cTrader / cTrader Web.

---

## ⚠️ False positives — DO NOT "fix" these

Automated exploration flagged these as critical bugs. Each was checked and is **correct**. Changing
them would introduce regressions.

| Reported "bug" | Verdict |
|---|---|
| Liquidity break direction (`cl > Top` for buyside) is inverted | **Correct.** Buyside liquidity = buy-stops resting *above* price; swept on the upside. Sellside is swept on the downside (`cl < Btm`). |
| Liquidity `minP=0 / maxP=1e10` init is a bug | **Not a bug.** The names are misleading (`minP` accumulates the max, `maxP` the min), but `avg=(minP+maxP)/2` is the correct cluster midpoint. Prices are always positive. |
| NWOG/NDOG trim deletes the freshly-drawn zone | **Correct.** The new gap is `Insert(0)` at the head; the `while` loop trims from the **tail** (oldest). With max=1 the newest is kept. |
| Pivot detection has lookahead (`PivotHigh` loop `i <= index`) | **Correct.** The pivot sits at `index-rightBars`; the closed current bar confirms it — exactly Pine `ta.pivothigh(left, 1)`. The proposed `i < index` "fix" would delete right-side confirmation entirely. |
| `OBLength=10` deviates from Pine's `5` | **Correct.** `10` matches Pine's Order-Block `length` input default. The `5` is Market Structure's separate `len` input. |
| OB active/breaker rendering is inverted | **Correct.** Verified against Pine `method display()`: `if id.breaker → box`, `else → line+label`. The C# does exactly this (breaker = filled box, active = line + `+OB`/`-OB`). Do **not** swap the branches. |
| OB initial-minima off-by-one (seed bar `[1]` vs current) | **Not a real deviation.** The C# seeds a sentinel and scans the same `i=1..dist-1` range as Pine, converging to the identical extreme-bar result. |

---

## Tier 1 — Feature parity gaps

### 1. Fibonacci module is entirely missing  ✅ FIXED
Pine has a full module and the port had none. **Now implemented:** `FibSource` (`FVG / BPR / OB /
Liq / VI / NWOG / None`) and `FibExtend` parameters plus `DrawFibonacci(index)`, drawing
0 / 0.236 / 0.382 / 0.5 / 0.618 / 0.786 / 1 and the 1.618 extension between the last two objects of
the selected source, on the last bar. Anchor geometry is shared via `BoxPairFib` / `LeftPairFib`.

### 2. Killzone timezone / DST handling is wrong  ✅ FIXED
`DrawKillzones()` hardcoded fixed UTC windows and assumed bar times were UTC — off by 1h for
roughly half the year, and wholesale wrong on a non-UTC server. **Now fixed:** `_tzNewYork` /
`_tzLondon` / `_tzTokyo` are resolved once via `FindTimeZone()` (IANA id with a Windows-id
fallback), and `InSessionTz()` converts each bar with `TimeZoneInfo.ConvertTimeFromUtc`, so DST is
handled automatically.

---

## Tier 2 — Correctness deviations

### 4. `ShowOBLabels` is not wired  ✅ FIXED
The parameter existed but nothing referenced it; Pine's "Historical Polarity Changes" markers
(lines 880–925: a tiny `▼`/`▲` drawn at the swing when an already-broken OB is re-tested within its
range) were not implemented. **Now ported** in `CalculateOrderBlocks`: edge-triggered `blConf`/
`brConf` mirror Pine's `blBrkConf > blBrkConf[1]`, drawing `ChartIconType.DownTriangle` (bull OB
invalidated) / `UpTriangle` (bear OB invalidated) at the swing point.

> Note: items originally numbered 3 (OB rendering "inverted") and 5 (OB seed off-by-one) were
> **verified against Pine and dropped as false positives** — see the table above.

---

## Tier 3 — Design / robustness / performance

### 6. Object churn  ✅ FIXED
The cached-handle pattern (`ChartRectangle`/`ChartTrendLine` on the zone classes + `SetRect`/
`SetLine`) is in place for FVG, killzones, and liquidity lines, and there are **no** remaining
`Chart.FindObject` calls (the old `UpdateRectangle`/`UpdateTrendLine` helpers are gone). Market
Structure is event-driven: MSS draws only on direction flips, and BOS now dedupes against the last
BOS/MSS level per direction (Pine `l_bos`/`l_mss` `get_y2()` check) so it no longer stacks a
duplicate line every trending bar. `_msObjects` is capped (`TrimMSObjects`) to bound Historical-mode
growth.

The last real churner was `DrawOrderBlocks`, which removed **all** OB objects and recreated them
with a fresh `NextName(...)` on every draw (unbounded object-counter growth + delete-all/recreate-
all). **Now fixed:** each `OrderBlock` carries a stable `ObjectBaseName` (assigned once at creation)
and a `RenderedForm` flag; `DrawOBSide` redraws with stable names (cTrader updates in place), and
stale objects are shed when an OB leaves the visible window, switches form (active ↔ breaker), or is
invalidated (`RemoveOBObjects`). `NextName` is now called per-OB-creation (bounded), not per-draw.

> Note: OBs deliberately keep using the int-`barIndex` `DrawRectangle`/`DrawTrendLine` overloads
> rather than `SetRect`/`SetLine`, because those helpers clamp the right edge to the last bar and
> OBs extend `index + 20` into the future (Pine parity). Stable names preserve the future extension
> while still eliminating the churn.

### 7. Hardcoded constants Pine exposes  ✅ FIXED
ATR period, the ZigZag history cap (formerly `MaxZZSize = 50`), and the body-size percentage
(`perc_Body`) are now `[Parameter]`s: `AtrPeriod` (default 10), `ZzHistory` (default 50), and
`BodyPercent` (default 0.36) — all in the **Advanced** group.

### 8. Cosmetic  ✅ FIXED
The misleading liquidity locals were renamed to `clusterMax`/`clusterMin` (with an explanatory
comment) in both `DetectBuysideLiquidity` and `DetectSellsideLiquidity`. The `minP`/`maxP` that
remain in `CalculateOrderBlocks` are the legitimate per-bar min/max of price used to seed the OB
extreme, not the cluster accumulators. Keep the header module list honest as modules change.

---

## Tier 4 — Visual fidelity / aesthetics (TradingView parity)

The earlier review identified rendering differences requiring chart-based iteration.
The entries below distinguish implemented changes from remaining visual checks.

- **Killzones → full-height bands.** Pine `bgcolor()` shades the entire pane; the C# draws
  bounded-height rectangles. Redraw each session with a very large Y range to emulate full-height
  shading (safe — `AutoRescale=false` is already set). Highest-impact visual change.
  **✅ DONE** — `DrawKillzones`/`UpdateKzBand` now merge consecutive in-session bars into one
  full-height rectangle (`KzTop`/`KzBtm` = ±1e9) at alpha 18 (≈ Pine's 93% transparency).
- **Label styling.** `ChartText.FontSize` etc.; terse consistent text. **✅ DONE (baseline)** — all
  labels go through `StyledText()` with a compact `FontSize = 9`.
- **Opacity hierarchy.** Active FVG/BPR uses the general fill/border controls (defaults 45/160).
  Filled FVG/BPR now uses two-thirds fill and full border opacity (30/160), retaining break hues
  and dotted borders. This intentionally exceeds Pine's faint broken fill for readability.
- **Box border / fill separation.** **Implemented** by `DrawZoneBox` using separate filled and
  outline rectangles with stable names and explicit color updates.
- **Deliberate line-style mapping.** _Optional._ Map Pine solid/dashed/dotted + widths per object.

**Platform limits (not fully fixable):** cTrader draws indicator objects *on top of* candles — there
is no true `bgcolor` background layer, so deep transparency is the only mitigation; and
`Chart.DrawText` is less expressive than Pine `label` (no bubbles). Target "as close as possible,"
not pixel-parity.

> The remaining color/border items are deliberately left for an interactive cTrader session:
> they're subjective tuning that needs the chart rendered to judge, and changing them blind risks
> regressing the look. Everything structural and logic-level is done and compiles clean.

---

## Tier 5 — Second audit pass

A full re-read of the file against the Pine source. Everything here is **done**; the visual
checklist at the end of this section is what still needs a live chart to confirm.

### 9. Unbounded chart-object growth  ✅ FIXED
Killzone bands, displacement triangles, and OB polarity triangles were the only object families
with no lifecycle at all — created and never tracked or removed. Pine gets these free (`bgcolor`
and `plotshape` cost no objects); here each is a real `ChartObject`, so a long Historical-mode
chart accumulated thousands. Each is now registered in a name list (`_kzObjects`, `_dispObjects`,
`_obIconObjects`) capped by the new **Max Event Markers** parameter, via the shared
`TrackMarker` / `TrimObjectNames` helpers that generalise the old `TrimMSObjects`.

`_bullishOBs` / `_bearishOBs` were also the only zone collections never trimmed — they shrank only
on full invalidation. `TrimOBs` now caps both at `ObRetentionFactor ×` the visible count. Beyond
that an OB can neither be drawn nor drive a polarity marker, so shedding it is unobservable.

### 10. FVG break-scan depth was hardcoded  ✅ FIXED
`UpdateFVGBreaks` scanned `Math.Min(10, count)` while `VisibleFVGs` allows 20. This is the **only**
place a zone is extended or break-checked, so zones 11–20 froze at their creation geometry and
stayed `Active` forever. Pine's `bxBack = 10` is a cap it needs because its arrays are unbounded;
both lists here are already trimmed to `VisibleFVGs` on insert, so the whole list is the correct
range.

### 11. `MeanBody` warmup diverged from `ta.sma`  ✅ FIXED
The `i >= 0` clamp meant the first `period-1` bars averaged a *partial* window, giving an
artificially small mean, so early bars reported large bodies Pine would not. Pine's `ta.sma`
returns `na` until the window fills. Now returns `NaN` until `count == period`; callers test
`body > meanBody`, which is false against `NaN` — the same suppression Pine gets from `na`.

### 12. Pine-parity deviations in drawn output  ✅ FIXED
| Deviation | Fix |
|---|---|
| NWOG/NDOG mid-line started at the box's left edge, drawing back across the weekend/overnight gap | Pine draws it from `monOi` / `cuDOi` extending right. `GapZone.GapEndBar` (was the inert `EndBar`) now carries the gap's right edge, used both as the line's start and — matching Pine, which never calls `set_right` on these boxes — as the box's logical right edge for the Fibonacci anchor. |
| VI Fibonacci anchor was one bar left on both ends | Pine takes `math.max` over both of a zone's line `x1`s, and its `l1`/`l2` sit at `n-1`/`n`, so the anchor is `n`. `VIZone.StartBar` holds `l1`'s bar, hence `+1`. |
| OB extreme-scan kept the newer bar on a tie | Pine's `minima == min[i]` / `maxima == max[i]` still holds on a tie, selecting the *older* bar. `<` / `>` became `<=` / `>=`. |
| Liquidity zones carried a fully-transparent rectangle that was never extended | Removed. `UpdateLiquidityBreaks` draws the box for real, with the correct right edge, when the zone is swept. One fewer object per zone. |

### 13. Per-tick rendering cost  ✅ FIXED
`RenderLiveBar` runs on every tick and both draw paths did full work unconditionally.
`DrawFibonacci` removed and recreated its whole ~18-object set per tick — the names were already
stable, so the unconditional delete was the only thing forcing destroy/recreate; it now tears down
exactly once, via `ClearFibObjects`, when the source stops resolving. `DrawOBSide` walked the whole
list and reissued every draw call; `OrderBlock` now caches its drawn geometry (`NeedsRedraw` /
`MarkDrawn`) so active OBs draw once and breakers refresh once per bar. `StyledText` no longer
issues a `RemoveObject` per label per tick when labels are off.

### 14. Bull/bear duplication  ✅ FIXED
~450 lines of near-verbatim mirrors collapsed into the shape `UpdateBPRSide` already demonstrated:
`DetectLiquidity`, `UpdateLiquiditySide`, `ScanForOB`, `UpdateOBSide`, `DrawPolarityMarker`,
`AddOrWidenFVG`, `AddOrExtendBPR`, `UpdateFVGSide`, `AddVIZone`, `DrawMSLevel`, `IsLargeBody`.
Magic numbers became named constants tied to their Pine origin (`ZoneExtend`, `LiqExtend`,
`ObLineExtend`, `ObBoxExtend`, `FibProject`, and the fill alphas). Write-only fields removed:
`_prevDayOfWeek`, `GapZone.IsNWOG`, `FVGZone.IsBullish`/`Broken`, `VIZone.IsBullish`,
`LiqZone.IsBuyside`. Net −182 lines.

### ⚠️ Additions to the false-positive list

| Reported "bug" | Verdict |
|---|---|
| `DrawZoneBox` re-assigns `.Color` right after `DrawRectangle` with the same colour | **Keep.** That method doubles as the restyle path (active → touched → broken); a draw-by-name onto an existing object is not guaranteed to re-apply the colour argument. Only the duplicated `FromArgb` allocations were removed. |
| `Show BPR` does nothing unless `Show FVGs` is also on | **Correct, matches Pine** — the whole imbalance block sits behind `shwFVG`, and BPR is derived from the FVG lists. Only the parameter label was misleading; it now reads "Show BPR instead of FVGs (needs Show FVGs)". |
| NWOG/NDOG zero-width guard (`Math.Abs(top - btm) > 0`) is not in Pine | **Keep.** Pine will happily create a degenerate box; suppressing it is a deliberate improvement. Documented here so it is not "restored". |
| `ShowMSS = false` hides all MSS lines where Pine hides only the newest | **Keep.** Pine keeps creating every MSS line and only nulls `get(0)`'s colour, so older lines stay visible in Historical mode. The C# behaviour is more sensible and the BOS dedupe still tracks `_lastMssLvlUp/Dn` unconditionally. |

### Still open

- **History-load lifecycle verification.** The earlier index-invalidation concern assumed bars
  could be prepended without indicator reinitialization. The installed cTrader.Automate 1.0.19
  API documentation states that `LoadMoreHistory` and its async overloads restart indicators;
  `Initialize` already resets stored state. [Spotware also describes reinitialization on chart
  history loading](https://community.ctrader.com/forum/indicator-support/35709/).
  No duplicate rebuild mechanism is warranted by this evidence. A live scroll/reconnect check
  on the installed host remains pending; this is not a confirmed current bug.
- **Broader Tier 4 visual tuning** — filled-FVG contrast was user-verified on September 7, 2026; the remaining chart matrix still needs explicit coverage.
- **`isDark` / `chart.bg_color` adaptation.** Pine derives `isDark` from the chart background and
  adapts colours; the port has no equivalent.

### Visual checklist for Tier 5

`dotnet build` is clean (0 errors, 0 warnings) but proves compilation only — it does not render.
Run each of these in **both Present and Historical** mode, since object lifecycle differs:

| Check | What to look for |
|---|---|
| Killzone bands | Multi-month Historical chart: bands still shade correctly and the count is now bounded by **Max Event Markers**. Verify the Mar/Nov DST boundaries shift with the exchange, not UTC. |
| Order blocks | Active OBs still render as a short line + `+OB`/`-OB` label; breakers as a box. Form transitions leave no orphan objects. |
| FVG | Set `VisibleFVGs` above 10 — zones 11–20 must now extend and break like the first 10. This is the whole point of #10. |
| NWOG/NDOG | Mid-line starts at the Monday-open / current-day bar, **not** back across the gap. Box span unchanged. |
| Fibonacci | Cycle `FibSource` through all 7 values. The VI anchor sits one bar right of where it was. No flicker on live ticks. |
| Displacement | No triangles on the first `MSLength` bars of the chart (the `MeanBody` warmup fix). |
| Liquidity | Zones and break shading unchanged from previous behaviour. |
| Per-tick cost | On a live tick stream the chart stays responsive; no redraw flicker on OBs or fib. |

Compare against the Pine indicator on TradingView with matching inputs. Tier 5 §12 changes output
**deliberately** — verify it changed the *right* way. Tier 5 §14 must change nothing at all —
verify it didn't.


## September 7, 2026 — Filled FVG visibility and Codex migration

- `DrawBrokenZone` now uses `ZoneFillOpacity * 2 / 3` and `ZoneBorderOpacity`: default
  30/160 instead of 15/80. Both FVG and BPR callers retain state logic, geometry, names, and dotted borders.
- Build passed with zero warnings/errors; independent review found no material code issues.
  Arithmetic checks covered all 256 allowed alpha values, default mapping, and zero preservation.
- Initial build published a different package. Corrected deployment rebuilt canonical source under
  the existing ICT v2 package/assembly identity, backed up the old package, and verified matching hashes.
  See README for the repeatable command. The user subsequently confirmed the filled-FVG result;
  this does not establish completion of every broader visual checklist above.
- Consolidated project instructions into `AGENTS.md` for Codex/GPT-6 Astra and removed the obsolete
  Claude instruction file. Preserved architecture, rendering safeguards, false-positive guidance,
  and deployment constraints while removing duplicate and stale status text.

## September 9, 2026 — Warmup isolation and Fibonacci rendering

- Removed the global `max(MSLength, OBLength) + 2` processing gate. Confirmed bars now dispatch
  from index zero in the original module order. OB swings guard their own `OBLength` lookback;
  existing pivot, FVG, VI, and mean-body guards remain. Friday-close tracking and sessions no
  longer lose early bars because of an unrelated lookback setting, including when OBs are off.
- Fibonacci caches both resolved anchors and the projection length. Unchanged geometry issues
  no draw calls; anchor/projection changes redraw using stable names. Missing, zero-range, and
  NaN sources still clear once, and subsequent valid geometry can redraw even when unchanged
  from the previous valid source. Parameters trigger host reinitialization, resetting `_fibDrawn`.
- Removed the unused `OrderBlock.BreakBarIndex` field and assignment. Kept bounded OB retention
  and corrected its comment: a discarded older block might otherwise become visible after newer
  blocks invalidate. This is a deliberate parity tradeoff, not an unobservable optimization.
- Added `python3 tests/check_regressions.py`: canonical C# runs against a small API substitute
  with no new dependencies. Checks cover early Friday/Monday gaps with OBs on/off, independent
  displacement/FVG warmup, confirmed-bar deduplication, both modes, and Fibonacci redraw/cleanup.
  The original code failed the warmup and repeated-tick checks before the fixes.
- Both regression groups passed; `dotnet build ICTConcepts.csproj -p:AlgoPublish=false` passed
  with zero warnings/errors. Independent review found no actionable issues.
- On user authorization, deployed with the README command under the existing ICT v2 identity;
  build passed with zero warnings/errors. Backed up the previous package under
  `~/cAlgo/package-backups/2026-09-09-024356-warmup-fibonacci/` before replacement.
  Generated and installed package SHA-256 matched before and after cTrader synchronization:
  `06e6326ebba881e4f2be1515bb8b5f801e22a64f2b5ce7400c07bcc683f8769c`.
  Opened FTMO Platform cTrader 5.9.142 and selected Local for the ICT v2 cloud-version conflict.
  Both existing XAUUSD M5/H1 charts list ICT v2; this does not establish full behavioral parity.
- Host checks remain pending: compare both modes against TradingView, scroll to load history,
  reconnect, and verify Fibonacci across all source types (the existing charts have Fibonacci off).
  The standalone checks cannot establish rendering, ATR, or cTrader lifecycle behavior.
