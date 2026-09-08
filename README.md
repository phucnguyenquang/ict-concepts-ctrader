# ICT Concepts — Pine → cTrader

A faithful C# port of the TradingView Pine Script v5 indicator **"ICT Concepts [LuxAlgo]"**
to a [cTrader / cAlgo](https://ctrader.com/) indicator (`class ICTConcepts : Indicator`).

The goal is to reproduce the Pine indicator's behavior and visuals as closely as the
cTrader API allows. The Pine source is the **authoritative spec**; the C# file is the build target.

## Modules

All modules are implemented; visual parity is assessed with the checklist in `IMPROVEMENTS.md`.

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
| `ICTConcepts_v3.algo.cs` | **The C# indicator** (class `ICTConcepts`). The canonical implementation. |
| `LuxAlgo ICT Concepts Indicator.rtf` | Original Pine Script v5 — source of truth / spec (RTF-wrapped). |
| `ICTConcepts.csproj` | Local build target (net6.0 + `cTrader.Automate` NuGet) — compile-checks without the Automate IDE. |
| `IMPROVEMENTS.md` | Module-by-module review: improvement log + verified false positives that must **not** be "fixed". |
| `AGENTS.md` | Sole Codex project guidance: authority, architecture, lifecycle safeguards, verification. |
| `tests/check_regressions.py` | Standalone C# logic checks using an in-memory cTrader API substitute. |

## Build

```bash
dotnet build ICTConcepts.csproj
```

This compiles `ICTConcepts_v3.algo.cs` and catches all C# / cAlgo-API errors **without opening
the Automate IDE**. It validates compilation and emits the `.algo`/DLL but does **not** run or
render the indicator — only cTrader can host it on a chart with live data.

> Build output goes to `bin/` and `obj/`, which are git-ignored (see `.gitignore`) along with
> `.DS_Store` — only source is tracked.

Run the focused scheduling and Fibonacci regression checks with:

```bash
python3 tests/check_regressions.py
```

The script compiles the canonical C# in a temporary console project with a small in-memory API
substitute, using the installed .NET SDK/runtime and no test framework or NuGet dependencies.
It checks confirmed-bar scheduling, independent warmup, and Fibonacci draw/cleanup calls.
It does **not** validate cTrader rendering, ATR values, or history-load/reconnect lifecycle.
Compare the loaded indicator against TradingView in **both** `Present` (updates objects in place)
and `Historical` modes for runtime/visual verification.

## Deploy to cTrader

The existing chart indicator is **`ICT v2`**, installed at
`~/cAlgo/Sources/Indicators/ICT v2.algo` (not `~/Documents/cAlgo`).
From this repository, back up that exact package before deployment, then run:

```bash
dotnet build ICTConcepts.csproj '-p:_AlgoRootDirectoryName=ICT v2' '-p:AssemblyName=ICT v2'
```

The installed cTrader build tooling automatically copies the generated package into the
Indicators folder. Compare its SHA-256 with `bin/Debug/net6.0/ICT v2.algo`, then reload
**ICT v2** on the chart. Package copying does not establish which binary a chart has loaded.
The override matches the existing package/assembly identity; verify it after SDK upgrades.

A plain build derives the package name from the parent directory and currently publishes
`cTrader Source Codes.algo`, which does **not** replace ICT v2. Use
`dotnet build ICTConcepts.csproj -p:AlgoPublish=false` for compile-only verification.

The separate `~/cAlgo/Sources/Indicators/ICT v2/ICT v2/ICT v2.cs` remains a stale deploy-only
copy. Rebuilding that project can restore old behavior. Use the canonical source and command
above; if Automate source editing is needed, back up and synchronize that copy first.

## Status

Tier 1–3 and Tier 5 code improvements are implemented. Historical audit results and remaining
visual checks are recorded in `IMPROVEMENTS.md`; they are not a claim of exhaustive runtime parity.

On September 7, 2026, filled FVG/BPR contrast changed from default fill/border alpha 15/80 to
30/160, retaining break colors and dotted borders. The user verified the filled-FVG fix after
corrected deployment to ICT v2. Build and independent code review passed. Full TradingView,
BPR, and Present/Historical matrix coverage was not separately reported.

`AGENTS.md` consolidates the former Claude guidance for Codex/GPT-6 Astra. Its concise autonomy,
verification, and communication rules follow the [official Astra guidance](https://developers.openai.com/api/docs/guides/latest-model).
Model selection remains in Codex settings; this repository does not change account/global configuration.

September 9, 2026: module warmup no longer depends on the OB lookback globally; Fibonacci skips
unchanged geometry on ticks. See `IMPROVEMENTS.md` for checks and remaining host validation.

## Credits

Original indicator: **ICT Concepts [LuxAlgo]** (TradingView Pine Script v5). This is a C# port for
the cTrader platform.
