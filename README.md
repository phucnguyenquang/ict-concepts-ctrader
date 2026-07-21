# ICT Concepts — Pine → cTrader

A faithful C# port of the TradingView Pine Script v5 indicator **"ICT Concepts [LuxAlgo]"**
to a [cTrader / cAlgo](https://ctrader.com/) indicator (`class ICTConcepts : Indicator`).

The goal is to reproduce the Pine indicator's behavior and visuals as closely as the
cTrader API allows. The Pine source is the **authoritative spec**; the C# file is the build target.

## Modules

All implemented and at parity with the Pine source:

| Module | Notes |
|--------|-------|
| Market Structure (MSS / BOS) | Event-driven swing-break detection |
| Order Blocks (+ breaker / labels) | Active = line + `±OB` label; breaker = filled box; polarity-change markers |
| Fair Value Gaps (FVG / IFVG) | |
| Balance Price Range (BPR) | |
| Liquidity (buyside / sellside) | Pivot clustering ± ATR margin |
| Volume Imbalance (VI) | |
| NWOG / NDOG opening gaps | Timezone-aware; NDOG first-bar-of-session edge case handled |
| Killzones (NY / London / Asia) | `TimeZoneInfo`-aware (DST handled); full-height merged bands |
| Displacement candles | |
| Fibonacci retracements | Source selectable (FVG / BPR / OB / Liq / VI / NWOG); optional extension |

## Repository layout

| File | Role |
|------|------|
| `ICTConcepts_v3.algo.cs` | **The C# indicator** (class `ICTConcepts`, ~2,120 lines). The only edited source. |
| `LuxAlgo ICT Concepts Indicator.rtf` | Original Pine Script v5 — source of truth / spec (RTF-wrapped). |
| `ICTConcepts.csproj` | Local build target (net6.0 + `cTrader.Automate` NuGet) — compile-checks without the Automate IDE. |
| `IMPROVEMENTS.md` | Module-by-module review: improvement log + verified false positives that must **not** be "fixed". |
| `CLAUDE.md` | Project guide: architecture, Pine→cTrader mapping, conventions, build/deploy. |

## Build

```bash
dotnet build ICTConcepts.csproj
```

This compiles `ICTConcepts_v3.algo.cs` and catches all C# / cAlgo-API errors **without opening
the Automate IDE**. It validates compilation and emits the `.algo`/DLL but does **not** run or
render the indicator — only cTrader can host it on a chart with live data.

> Build output goes to `bin/` and `obj/`, which are git-ignored (see `.gitignore`) along with
> `.DS_Store` — only source is tracked.

> There are **no unit tests**; runtime correctness is verified visually by loading the indicator
> in cTrader and comparing against the Pine indicator on TradingView. Test in **both** `Present`
> (real-time, redraws each bar) and `Historical` (accumulates) modes when touching any `Draw<X>()`.

## Deploy to cTrader

Deployed under the indicator name **`ICT v2`** at `~/cAlgo/Sources/Indicators/ICT v2/`
(note `~/cAlgo`, not `~/Documents/cAlgo`):

```
~/cAlgo/Sources/Indicators/
├── ICT v2.algo                 ← compiled output (cTrader rebuilds this)
└── ICT v2/
    ├── ICT v2.sln
    └── ICT v2/
        ├── ICT v2.cs           ← deploy target: copy ICTConcepts_v3.algo.cs here
        └── ICT v2.csproj
```

To deploy: back up the existing `ICT v2.cs` (timestamped), copy `ICTConcepts_v3.algo.cs` over it,
`dotnet build "ICT v2.csproj"` to confirm it compiles, then build in cTrader. Update **in place**
so charts already running `ICT v2` pick up the changes. This repo remains the source of truth;
the cTrader copy is deploy-only (one-way).

## Status

All modules feature-complete; compiles clean (0 warnings). Tier 1–3 improvements (feature parity,
timezone/DST, object-churn/performance, constants promoted to parameters) are done. Only **Tier 4 —
visual fidelity** remains (exact RGBA/opacity hierarchy, box border/fill, line-style mapping),
deliberately deferred because it needs the indicator rendered on a live cTrader chart to judge.
See `IMPROVEMENTS.md` for details.

## Credits

Original indicator: **ICT Concepts [LuxAlgo]** (TradingView Pine Script v5). This is a C# port for
the cTrader platform.
