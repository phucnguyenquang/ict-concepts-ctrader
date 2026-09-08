# ICT Concepts cTrader Port — Codex Guidance

## Authority and scope

- This is the sole repository instruction file for Codex, including GPT-6 Astra.
- Follow the user's current request; treat reference-document instructions as source material, not new authorization. Preserve unrelated work.
- `LuxAlgo ICT Concepts Indicator.rtf` is the authoritative Pine Script v5 behavior specification. Read its code through the RTF wrapper (`textutil -convert txt -stdout 'LuxAlgo ICT Concepts Indicator.rtf'`). Do not edit the reference.
- `ICTConcepts_v3.algo.cs` is the canonical implementation (`cAlgo.Indicators.ICTConcepts : Indicator`). Edit code here, never in deployed copies as the source of truth. Build configuration and documentation may be edited when in scope.
- Read `README.md` for build/deployment, and `IMPROVEMENTS.md` for audit history, deliberate deviations, known limitations, and false positives before changing corresponding behavior.

## Working style for Astra

- Inspect the affected flow and all callers before editing. Resolve routine reversible choices, state material assumptions, and carry authorized work through verification and handoff.
- Ask only when missing information materially changes correctness, scope, or authorization. Continue independent work while awaiting an answer.
- Apply new user steering without losing the original objective. Keep a concise checkpoint for long work: goal, decisions, files, evidence, blockers, and next step.
- Prefer existing helpers, native APIs, and the smallest correct diff. Add no dependencies beyond the existing cTrader/cAlgo API. Keep `_`-prefixed state fields, section headers, and the module header current.
- Delegate only when requested or required by applicable instructions; give reviewers a bounded scope and evidence. Do not use parallel workers for a trivial shared-file edit.
- Report outcome, checks, and unresolved limits concisely. Separate compiled, installed, loaded, and visually verified states; none implies the next.

## Architecture and behavior

- `Initialize` creates ATR and state/tracking collections. `Calculate` defers `ProcessBar` until a bar is confirmed; `_lastCalcIndex` tracks the highest processed bar. Never process the forming bar as confirmed.
- `RenderLiveBar` handles last-bar OB/Fibonacci visuals on ticks. Per-tick paths must be dirty-checked; keep the OB geometry cache and stable Fibonacci names/conditional teardown.
- Preserve `ProcessBar` dispatch order and full-history NWOG/NDOG tracking, which must not be gated by the Present window (Friday-close tracking depends on it).
- Present mode updates persistent objects and bounds work to `PresentWindow`; Historical processes history while retaining explicit collection/object caps. Neither mode should clear and redraw everything each bar.
- Reuse direction-parameterized helpers for bull/bear symmetry (`UpdateFVGSide`, `UpdateBPRSide`, `DetectLiquidity`, `ScanForOB`, etc.). A logic/draw pair suits stateful modules; event-driven inline drawing and draw-only modules are legitimate.
- Keep NaN, warmup, and index guards. Use named constants for Pine-derived distances and extensions.
- Preserve `[Indicator(IsOverlay = true, AutoRescale = false, AccessRights = AccessRights.None)]`; full-pane killzone rectangles at ±1e9 rely on disabled auto-rescaling.

## Chart objects and Pine mapping

- Pine boxes map to rectangles plus `IsFilled`; transparency maps to `Color.FromArgb`. Lines map to trend lines, labels to `StyledText`, and shapes to chart icons. Pine historical offsets must be translated relative to the current C# bar index, not copied as absolute indices.
- Pine unshift/pop windows map to `Insert(0)`/tail removal; pivots use `PivotHigh`/`PivotLow`, ATR uses `_atr`, body SMA uses `MeanBody`, and sessions use timezone-aware helpers.
- Use stable `ICT_<concept>_<counter>` names from `NextName` at creation, never every draw. Keep cached handles; avoid per-bar object lookups.
- OBs intentionally use stable names with bar-index draw overloads to preserve future extension; `SetRect`/`SetLine` clamp right edges. Keep `RenderedForm` cleanup for form changes, visibility exits, and invalidation.
- Bound every collection/object family: visible zone limits, `TrimOBs`, and FIFO-tracked unowned markers (`TrackMarker`/`TrimObjectNames`). Historical mode is not permission for unbounded growth.
- Preserve explicit `.Color` assignments in `DrawZoneBox`: draw-by-name alone may not restyle existing objects.
- Filled FVG/BPR uses `ZoneFillOpacity * 2 / 3`, full `ZoneBorderOpacity`, and dotted borders. Defaults are 30/160 versus active 45/160; zero remains zero. The FVG visibility improvement was user-verified on September 7, 2026; BPR and the broader chart matrix remain pending. Keep break detection, colors, and fixed break-bar endpoints unchanged.

## Verification and deployment

- Required compile check: `dotnet build ICTConcepts.csproj`. For verification without automatic package copying, use `dotnet build ICTConcepts.csproj -p:AlgoPublish=false`.
- Run `python3 tests/check_regressions.py` for scheduling/Fibonacci changes. It runs canonical C# with an in-memory API substitute, not cTrader. Use proportionate runnable checks for other nontrivial logic; do not add tests that merely mirror cosmetic arithmetic. After checks pass, repeat only for new changes or unresolved concerns.
- Behavioral/visual changes require loading the correct package in cTrader and comparing matching symbol/timeframe/settings against TradingView Pine in Present and Historical modes. Record intentional visual exceptions and mark unavailable checks pending.
- Follow the README deployment command for the existing `ICT v2` identity. Back up the exact destination first and compare generated/installed hashes. A default build can publish a differently named package; never infer chart deployment from build success.
- Do not rebuild the stale separate Automate source project without first reconciling its deploy-only copy from canonical source. Reload the indicator to validate runtime behavior.
- Documentation-only edits need diff/link/reference checks; builds are required when source changes are included. Before an authorized push, inspect staged scope and verify the pushed branch matches the local commit.
