# CLAUDE.md — ICT Concepts (Pine → cTrader) Conversion

## Project Overview

This project ports the TradingView Pine Script v5 indicator **"ICT Concepts [LuxAlgo]"** into a
cTrader / cAlgo C# indicator. The repository contains (no unit tests):

| File | Role |
|------|------|
| `LuxAlgo ICT Concepts Indicator.rtf` | **Original Pine Script v5** — the source of truth / spec (~1,227 lines, wrapped in RTF). |
| `ICTConcepts_v3.algo.cs` | **C# conversion** for cTrader (~2,120 lines, class `ICTConcepts : Indicator`). |
| `ICTConcepts.csproj` | Local build target (net6.0 + `cTrader.Automate` NuGet) — compiles the `.cs` without the Automate IDE. |
| `IMPROVEMENTS.md` | Module-by-module review: verified false positives, plus the Tier 1–4 improvement log. |

The goal of any work here is to make the C# indicator faithfully reproduce the Pine indicator's
behavior and visuals.

## Working on This Project

- **The Pine `.rtf` is authoritative.** When behavior is ambiguous or you're adding a feature,
  read the Pine source as the spec and match its logic. The `.rtf` is RTF-wrapped — read past the
  formatting markup to the actual Pine code.
- **Only `ICTConcepts_v3.algo.cs` is edited.** The `.rtf` is reference, not a build target.
- Keep the module list in the `.cs` header comment in sync with what's actually implemented.

## C# Architecture

- Class `cAlgo.Indicators.ICTConcepts : Indicator`, attribute
  `[Indicator(IsOverlay = true, AutoRescale = false, AccessRights = AccessRights.None)]`.
- **`Initialize()`** — creates the ATR (`AverageTrueRange`, period = `AtrPeriod`, default 10) and
  instantiates all state lists / tracking fields.
- **`Calculate(int index)`** — cTrader calls this on every tick of the forming bar. To match
  Pine's confirmed-bar semantics, detection is **deferred**: `Calculate` runs `ProcessBar(b)` for
  a bar only once a later index appears (i.e. `b` has closed), tracked by `_lastCalcIndex`
  (= highest bar handed to `ProcessBar`). This makes real-time results identical to a single-pass
  historical run — signals fire on **bar close**, not intra-bar. `RenderLiveBar(index)` runs every
  tick for last-bar-only visuals (OB extension, fib). `ProcessBar` dispatches the per-module
  methods in this fixed order:

  `ZigZag → MarketStructure → OrderBlocks → FVG → BPR → VI → NWOG/NDOG → Liquidity → Killzones → Displacement`

  (NWOG/NDOG is **not** gated by the Present 500-bar window — it needs Friday-close tracking across
  all history.)
- **Per-module pattern:** the intent is a `Calculate<X>()` (logic/state) + `Draw<X>()` (chart
  rendering) pair, e.g. `CalculateOrderBlocks()` / `DrawOrderBlocks()`. In practice only Order
  Blocks, FVG, BPR, and Liquidity actually split that way. ZigZag, Market Structure, VI and
  NWOG/NDOG **inline their drawing** into the `Calculate` method (they draw on discrete events,
  not every bar), and Killzones, Displacement and Fibonacci are **draw-only** (no state to keep).
  Follow the pair when adding a module with per-bar state; don't force it otherwise.
- **Bull/bear symmetry:** almost every module handles both directions through one
  direction-parameterised helper (`DetectLiquidity`, `ScanForOB`, `AddOrWidenFVG`,
  `UpdateFVGSide`, `UpdateBPRSide`, …) rather than two mirrored blocks. Keep new work in that
  shape — the mirrors were deduplicated deliberately.
- **Mode:** `Present` incrementally updates long-lived objects in place via cached handles (and
  clears MS objects on each MSS flip / trims collections to their visible limits); `Historical`
  accumulates objects across all bars. Neither mode does a full clear-and-redraw every bar.
- **Custom data classes** (one per Pine UDT): `ZigZagPoint`, `SwingPoint`, `OrderBlock`,
  `FVGZone`, `BPRZone`, `LiqZone`, `VIZone`, `GapZone`.
- **State fields** are `_`-prefixed (e.g. `_zzPoints`, `_bullishOBs`, `_mssDir`, `_objectCounter`).
- ~60 `[Parameter]` inputs, grouped to mirror the Pine input groups.

## Pine → cTrader Mapping

Recurring translation patterns used throughout the port — follow these when porting more code:

| Pine Script | cTrader / C# |
|-------------|--------------|
| `box.new(...)` | `Chart.DrawRectangle(...)` + `.IsFilled`, alpha via `Color.FromArgb(a,r,g,b)` |
| `line.new(...)` | `Chart.DrawTrendLine(...)` (`LineStyle.Solid` / `.Dots`) |
| `label.new(...)` | `Chart.DrawText(...)` |
| `plotshape(...)` | `Chart.DrawIcon(name, ChartIconType.UpTriangle/DownTriangle, ...)` |
| `array.unshift` / `array.pop` (LIFO window) | `List<T>.Insert(0, x)` / `RemoveAt(Count - 1)` |
| `type` (UDT) | C# class |
| `ta.pivothigh` / `ta.pivotlow` | helper `PivotHigh()` / `PivotLow()` |
| `ta.atr()` | `Indicators.AverageTrueRange(...)` (the `_atr` field) |
| `ta.sma()` of body size | helper `MeanBody()` |
| `time()` / `input.session()` strings | `Bars.OpenTimes[index]` + helper `IsInSession()` |
| `close[i]`, `high[i]`, etc. | `Bars.ClosePrices[index]`, `Bars.HighPrices[index]`, … |

**Chart object conventions:** names are generated as `ICT_<concept>_<counter>` via `NextName()`.
Long-lived objects (FVG rectangles, liquidity lines, killzone bands) cache their `ChartObject`
handle on the zone class and are updated in place via `SetRect()` / `SetLine()` — **no
`Chart.FindObject` in per-bar loops**. Order Blocks instead keep a stable `ObjectBaseName` (assigned
once at creation) and redraw with that name so cTrader updates the object in place — this preserves
their `index + 20` future extension, which `SetRect`/`SetLine` would clamp to the last bar; a
`RenderedForm` flag + `RemoveOBObjects()` shed stale objects on active↔breaker form changes, when an
OB leaves the visible window, or when it's invalidated. **`NextName()` is called per object creation,
never per draw**, so the counter stays bounded. Cleanup uses `Chart.RemoveObject(name)` plus helpers
like `ClearMSObjects()` / `RemoveLiqObjects()`. Labels go through `StyledText()` for a consistent font.

**Every object family must have a lifecycle.** The "fire and forget" markers that have no owning
zone object — killzone bands, displacement triangles, OB polarity triangles — are registered in a
name list (`_kzObjects`, `_dispObjects`, `_obIconObjects`) and FIFO-trimmed by `TrackMarker()` /
`TrimObjectNames()` against the `Max Event Markers` parameter. Pine gets these free (`bgcolor` and
`plotshape` cost no objects), which is exactly why they're easy to leak here. If you add a draw
that isn't reachable from a zone's cached handle, register it.

**Per-tick draw paths must be dirty-checked.** `RenderLiveBar` runs on every tick, so anything it
calls redraws continuously unless guarded: `DrawOBSide` compares against `OrderBlock`'s cached
`DrawnTop`/`DrawnBtm`/`DrawnRight`, and the Fibonacci set uses stable names and is torn down only
by `ClearFibObjects()` when the source stops resolving (Pine holds its levels as persistent
`var line`s for the same reason).

## Conversion Status / Parity

| Module | Pine | C# | Notes |
|--------|:---:|:---:|-------|
| Market Structure (MSS / BOS) | ✓ | ✓ | |
| Order Blocks (+ breaker/labels) | ✓ | ✓ | |
| Fair Value Gaps (FVG / IFVG) | ✓ | ✓ | |
| Balance Price Range (BPR) | ✓ | ✓ | |
| Liquidity (buyside / sellside) | ✓ | ✓ | |
| Volume Imbalance | ✓ | ✓ | |
| NWOG / NDOG opening gaps | ✓ | ✓ | NDOG first-bar-of-session edge case (uses `index - 1`). |
| Killzones (NY / LDN open/close / Asia) | ✓ | ✓ | Timezone-aware via `TimeZoneInfo` (NY/London/Tokyo) → DST handled; rendered as full-height merged bands (`UpdateKzBand`). |
| Displacement candles | ✓ | ✓ | |
| Fibonacci retracements | ✓ | ✓ | `FibSource` (`FVG`/`BPR`/`OB`/`Liq`/`VI`/`NWOG`/`None`) + `FibExtend`; `DrawFibonacci` draws 0/0.236/0.382/0.5/0.618/0.786/1/1.618 on the last bar. |

All modules are feature-complete and the project compiles clean (`dotnet build`, 0 warnings).
**Tier 1–3 improvements are all done** (feature parity, timezone/DST, object-churn/perf, constants
promoted to parameters). **Tier 4 — visual fidelity** is now largely done too: Pine RGBA/opacity
adopted as defaults (active FVG/BPR fills at alpha 25, break hues at alpha 13, killzone/gap/OB-break
colours parameterised), FVG touched→broken line-style states, label anchoring/size/bold via
`StyledText`, per-level Fibonacci colours, and a `Show Text Labels` master toggle + `Advanced`
parameter group. The remaining deferred piece is **two-rect border/fill separation** (cTrader gives
a `ChartRectangle` one colour for both), which needs a live chart to judge — plus fine-tuning the
label vertical-alignment direction and killzone session labels. See `IMPROVEMENTS.md`.

**Tier 5 (second audit pass) is done:** unbounded object growth bounded, the FVG break-scan depth
and `MeanBody` warmup corrected, four Pine-parity deviations in drawn output fixed (NWOG/NDOG
mid-line start bar, VI fib anchor, OB tie-breaking, liquidity box), the per-tick OB and Fibonacci
redraws eliminated, and ~450 lines of bull/bear duplication collapsed. These changes have **not yet
been visually confirmed on a live chart** — see the checklist in `IMPROVEMENTS.md`.

See `IMPROVEMENTS.md` for the full review, including verified **false positives that must not be
"fixed"** (e.g. liquidity break direction, pivot confirmation, OB box/line rendering).

## Conventions

- Add new features as a `Calculate<X>()` / `Draw<X>()` pair following the existing modules (see the
  caveat in **C# Architecture** — draw-only and inlined-draw modules are legitimate).
- Handle bull and bear through one direction-parameterised helper, not two mirrored blocks.
- Use `_`-prefixed instance fields for persistent state; keep region/section comment headers.
- Dynamically trim **every** collection and object family — zone lists to their "visible" limits
  (`VisibleFVGs`, `VisibleLiq`, `VisibleVIs`), Order Blocks via `TrimOBs`, and marker objects via
  `TrackMarker`. Nothing may grow without a bound.
- Prefer a named constant over a bare literal for anything carried over from Pine (`ZoneExtend`,
  `LiqExtend`, `ObBoxExtend`, the fill alphas), so the mapping back to the source stays legible.
- Guard against NaN and index out of bounds, matching existing checks.
- **No external dependencies** — cTrader/cAlgo API only.

## Build / Verify

- **Local compile (primary loop):** run `dotnet build ICTConcepts.csproj` in this folder. The
  `ICTConcepts.csproj` (net6.0 + `cTrader.Automate` NuGet) compiles `ICTConcepts_v3.algo.cs` and
  catches all C# / cAlgo-API errors **without opening the Automate IDE**.
- **Limitation:** `dotnet build` validates compilation and emits the `.algo`/DLL but does **not**
  run or render the indicator. Only cTrader can host it on a chart with live data.
- **Visual check (final):** load in cTrader / cTrader Web and **visually confirm** the drawn objects
  match the Pine indicator on TradingView. There are **no unit tests**; runtime verification is
  visual/manual. (cTrader Automate IDE still works too; it uses the same `cTrader.Automate` package.)

### Deploy to cTrader

- **Deployed indicator name:** **`ICT v2`** (shown under this name in the cTrader Automate IDE / on
  charts). Versions on disk go `ICT` (v1) → `ICT v2` (current); the class is `ICTConcepts` either way.
- **Target path:** `~/cAlgo/Sources/Indicators/ICT v2/` — note this is `~/cAlgo`, **not**
  `~/Documents/cAlgo` (a stale copy of that tree also exists; ignore it). Layout:
  ```
  ~/cAlgo/Sources/Indicators/
  ├── ICT v2.algo                 ← compiled output (cTrader rebuilds this)
  └── ICT v2/
      ├── ICT v2.sln
      └── ICT v2/
          ├── ICT v2.cs           ← deploy target: copy ICTConcepts_v3.algo.cs here
          └── ICT v2.csproj
  ```
- **To deploy:** back up the existing `ICT v2.cs` (timestamped), copy `ICTConcepts_v3.algo.cs` over
  it, then `dotnet build "ICT v2.csproj"` in its folder to confirm it compiles before opening cTrader.
  Update **in place** (don't create `ICT v3`) so charts already running `ICT v2` pick up the changes.
- This project folder remains the **source of truth**; the cTrader copy is one-way (deploy only).

## Gotchas

- The Pine source is RTF-wrapped — strip/ignore RTF markup when reading it (or
  `textutil -convert txt "LuxAlgo ICT Concepts Indicator.rtf"`).
- `Present` vs `Historical` Mode changes object lifecycle: Present bounds work to the last ~500
  bars and updates objects in place (clearing MS objects on MSS flips, trimming to visible limits),
  Historical accumulates across all bars — test both when touching any `Draw<X>()` method.
- Detection runs on **closed** bars (`ProcessBar`), one call behind the live index; the last
  forming bar isn't processed until it closes. This is intentional (Pine confirmed-bar parity) —
  don't "fix" it by processing the live `index` directly, which reintroduces first-tick evaluation.
- Killzone shading uses full-pane rectangles (`KzTop`/`KzBtm` = ±1e9) because cTrader has no
  `bgcolor`; this relies on `AutoRescale = false` (already set on the `[Indicator]`).
