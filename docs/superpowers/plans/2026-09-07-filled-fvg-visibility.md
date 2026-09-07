# Filled FVG Visibility Implementation Plan

> **For agentic workers:** Use superpowers:executing-plans to implement this plan inline, task-by-task.

**Goal:** Make fully filled FVGs readable on the user's dark cTrader chart while retaining their inactive appearance.

**Architecture:** Tune the existing shared broken-zone renderer, retaining cached chart objects and the existing break colors. No new rendering layer or parameters are needed for the first pass.

**Tech Stack:** C#, cTrader Automate, existing ICTConcepts.csproj.

**Spec:** User's September 7 screenshot and visibility request; repository AGENTS.md; LuxAlgo ICT Concepts Indicator.rtf for state behavior. Interpret “filled FVGs” as gaps crossed through their far edge, which UpdateFVGSide marks inactive.

## Evidence and constraints

- ICTConcepts_v3.algo.cs:2051 currently uses ZoneFillOpacity / 3 and ZoneBorderOpacity / 2. Defaults 45/160 become 15/80; the bullish break color is dark olive #808000.
- Pine also uses a very faint broken fill (95% transparency). Improved fill visibility is an intentional presentation deviation requested by the user.
- DrawBrokenZone has two callers: UpdateFVGSide and UpdateBPRSide. Apply the same style to BPR, which shares FVG break colors and state presentation.
- Preserve closed-bar processing, detection, strict far-edge comparisons, stopping at the break bar, bounded collections, and stable object names.
- Keep the existing break colors and opacity controls. Zero opacity must remain zero.
- Do not modify the authoritative Pine RTF or deployed copies.

### Task 1: Adjust broken-zone contrast and verify visually

**Files:** Modify ICTConcepts_v3.algo.cs, specifically DrawBrokenZone and its adjacent explanatory comment.

**Interface:** Keep DrawBrokenZone(ZoneBox z, Color breakC) unchanged; both existing callers continue to use it.

- [ ] Capture a before image with the existing indicator and record symbol, timeframe, settings, and visible filled bullish/bearish gaps.
- [x] Replace the broken-zone opacity expression with the following initial tuning:

```csharp
private void DrawBrokenZone(ZoneBox z, Color breakC) =>
    DrawZoneBox(z, breakC, ZoneFillOpacity * 2 / 3, ZoneBorderOpacity, LineStyle.Dots);
```

  This gives fill alpha 30 instead of 15, and border alpha 160 instead of 80 at default settings. Retain dotted borders to distinguish filled gaps from solid active and dashed touched gaps. Update the adjacent comment to describe softer fill with a readable border.
- [x] Run `dotnet build ICTConcepts.csproj`; require a successful build. This arithmetic-only style change needs no new test framework.
- [ ] Load the rebuilt indicator in cTrader and compare before/after on XAUUSD M5 and H1 using identical settings. Confirm the loaded build is the edited source: the screenshot title says ICT v2, whereas the implementation filename is v3; the screenshot alone cannot establish binary identity.
- [ ] Inspect filled bullish and bearish gaps, active and touched gaps, and overlapping zones. Filled gaps must be easy to locate, candle bodies/wicks must remain readable, and inactive endpoints must stay fixed. Check Present and Historical modes, then BPR mode because it shares the helper.
- [ ] Compare the same symbol/timeframe/settings against TradingView Pine: state transitions and geometry must match; the stronger filled-state contrast is the documented exception. Check zero fill/border opacity still honors the user's settings.
- [ ] Treat 30/160 as provisional until visual inspection passes. If unavailable, report build status separately and mark cTrader/TradingView visual acceptance pending. Do not claim the visual issue is resolved based on compilation alone.

## Current status

Implemented on branch `codex/filled-fvg-visibility`. `dotnet build ICTConcepts.csproj` succeeded with 0 warnings and 0 errors; `git diff --check` passed. The build also automatically copied its generated package to `~/cAlgo/Sources/Indicators/cTrader Source Codes.algo` through the installed build tooling.

The supplied screenshot remains the before reference (XAUUSD M5/H1); exact loaded binary and all settings have not been verified. No cTrader or TradingView desktop process was found during verification. Chart loading, before/after checks, and TradingView visual acceptance remain pending.

Independent review completed: no material code findings; pass with residual visual acceptance risk. The reviewer verified both callers, unchanged lifecycle/state logic, and valid opacity bounds. A one-off arithmetic check passed for all 256 allowed alpha values, including zero and the default 45 -> 30 mapping.

## Deployment correction after second screenshot

The chart displays ICT v2, but the initial default build published a separate cTrader Source Codes package. Local ICT v2.algo was still dated July 22 and its deployed project source retained the old /3 fill and /2 border formula. The second screenshot therefore does not establish that the revised opacity was loaded.

Backed up the existing package to `~/cAlgo/package-backups/2026-09-07-fvg/ICT v2.before-visibility.algo`. Built the canonical source with the existing package and assembly identity:

```bash
dotnet build ICTConcepts.csproj '-p:_AlgoRootDirectoryName=ICT v2' '-p:AssemblyName=ICT v2'
```

Build passed with 0 warnings/errors. Build output and installed `~/cAlgo/Sources/Indicators/ICT v2.algo` have identical SHA-256 hashes and differ from the backed-up package. No additional color tuning was applied. Reloading the chart indicator and visual acceptance remain pending. The old cTrader project source was not edited; rebuilding that separate project would restore its old behavior, so future builds must use the canonical source and command above.


## User acceptance — September 7, 2026

After corrected ICT v2 deployment, the user confirmed verification of the filled-FVG fix.
Implementation, independent code review, installation, and user acceptance of the reported
visibility issue are complete. Earlier pending notes above describe the evidence available
at those stages. Detailed BPR/zero-opacity/Present-Historical and TradingView comparisons were
not individually reported; their unchecked steps are retained as broader acceptance coverage.
Current build and deployment instructions live in README.md; AGENTS.md is the sole Codex guide.
