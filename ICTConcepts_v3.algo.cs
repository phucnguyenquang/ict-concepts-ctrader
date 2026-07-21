// =============================================================================
// ICT Concepts Indicator for cTrader / cAlgo
// Converted from Pine Script v5 "ICT Concepts [LuxAlgo]"
// Original: © LuxAlgo (CC BY-NC-SA 4.0)
// =============================================================================
// Modules: Market Structure (MSS/BOS), Order Blocks, Fair Value Gaps (FVG/IFVG),
//          Balance Price Range, Liquidity Zones, Volume Imbalance, NWOG/NDOG,
//          Killzones, Displacement, Fibonacci
// =============================================================================

using System;
using System.Collections.Generic;
using cAlgo.API;
using cAlgo.API.Indicators;
using cAlgo.API.Internals;

namespace cAlgo.Indicators
{
    [Indicator(IsOverlay = true, AutoRescale = false, AccessRights = AccessRights.None)]
    public class ICTConcepts : Indicator
    {
        // =====================================================================
        // PARAMETERS
        // =====================================================================

        #region Mode
        [Parameter("Mode", DefaultValue = ModeOption.Present, Group = "General")]
        public ModeOption Mode { get; set; }
        public enum ModeOption { Present, Historical }

        [Parameter("Show Text Labels", DefaultValue = true, Group = "General")]
        public bool ShowLabels { get; set; }

        [Parameter("Label Size", DefaultValue = 9, MinValue = 6, MaxValue = 20, Group = "General")]
        public int LabelSize { get; set; }

        // cTrader gives a ChartRectangle ONE colour for outline + fill, so every zone is drawn as a
        // translucent fill rect + a crisp border rect on top (Pine's bgcolor/border_color split).
        // Defaults are tuned for cTrader's dark theme rather than Pine-exact (25/89).
        [Parameter("Zone Fill Opacity", DefaultValue = 45, MinValue = 0, MaxValue = 255, Group = "General")]
        public int ZoneFillOpacity { get; set; }

        [Parameter("Zone Border Opacity", DefaultValue = 160, MinValue = 0, MaxValue = 255, Group = "General")]
        public int ZoneBorderOpacity { get; set; }
        #endregion

        #region Market Structure
        [Parameter("Show Market Structure", DefaultValue = true, Group = "Market Structure")]
        public bool ShowMS { get; set; }

        [Parameter("MS Length", DefaultValue = 5, MinValue = 3, MaxValue = 10, Group = "Market Structure")]
        public int MSLength { get; set; }

        [Parameter("Show MSS", DefaultValue = true, Group = "Market Structure")]
        public bool ShowMSS { get; set; }

        [Parameter("Show BOS", DefaultValue = true, Group = "Market Structure")]
        public bool ShowBOS { get; set; }

        [Parameter("MSS Bullish Color", DefaultValue = "#00E6A1", Group = "Market Structure")]
        public Color MSSBullColor { get; set; }

        [Parameter("MSS Bearish Color", DefaultValue = "#E60400", Group = "Market Structure")]
        public Color MSSBearColor { get; set; }

        [Parameter("BOS Bullish Color", DefaultValue = "#00E6A1", Group = "Market Structure")]
        public Color BOSBullColor { get; set; }

        [Parameter("BOS Bearish Color", DefaultValue = "#E60400", Group = "Market Structure")]
        public Color BOSBearColor { get; set; }
        #endregion

        #region Order Blocks
        [Parameter("Show Order Blocks", DefaultValue = true, Group = "Order Blocks")]
        public bool ShowOB { get; set; }

        [Parameter("OB Swing Lookback", DefaultValue = 10, MinValue = 3, Group = "Order Blocks")]
        public int OBLength { get; set; }

        [Parameter("Show Last Bullish OB", DefaultValue = 1, MinValue = 0, Group = "Order Blocks")]
        public int ShowBullOB { get; set; }

        [Parameter("Show Last Bearish OB", DefaultValue = 1, MinValue = 0, Group = "Order Blocks")]
        public int ShowBearOB { get; set; }

        [Parameter("Use Candle Body", DefaultValue = true, Group = "Order Blocks")]
        public bool UseBody { get; set; }

        [Parameter("Bullish OB Color", DefaultValue = "#3E89FA", Group = "Order Blocks")]
        public Color BullOBColor { get; set; }

        [Parameter("Bearish OB Color", DefaultValue = "#FF3131", Group = "Order Blocks")]
        public Color BearOBColor { get; set; }

        [Parameter("Bullish OB Break Color", DefaultValue = "#4785F9", Group = "Order Blocks")]
        public Color BullOBBreakColor { get; set; }

        [Parameter("Bearish OB Break Color", DefaultValue = "#F9FF57", Group = "Order Blocks")]
        public Color BearOBBreakColor { get; set; }

        [Parameter("Show Historical Polarity Changes", DefaultValue = false, Group = "Order Blocks")]
        public bool ShowOBLabels { get; set; }
        #endregion

        #region Fair Value Gaps
        [Parameter("Show FVGs", DefaultValue = true, Group = "Fair Value Gaps")]
        public bool ShowFVG { get; set; }

        [Parameter("FVG Type", DefaultValue = FVGOption.FVG, Group = "Fair Value Gaps")]
        public FVGOption FVGType { get; set; }
        public enum FVGOption { FVG, IFVG }

        // BPR is derived from the FVG lists, so "Show FVGs" must stay on for this to do anything --
        // it swaps the FVG boxes for BPR boxes rather than working standalone. Same coupling as
        // Pine, where the whole imbalance block sits behind shwFVG.
        [Parameter("Show BPR instead of FVGs (needs Show FVGs)", DefaultValue = false, Group = "Fair Value Gaps")]
        public bool ShowBPR { get; set; }

        [Parameter("Visible FVGs (per side)", DefaultValue = 2, MinValue = 1, MaxValue = 20, Group = "Fair Value Gaps")]
        public int VisibleFVGs { get; set; }

        [Parameter("Show Zone Labels", DefaultValue = true, Group = "Fair Value Gaps")]
        public bool ShowZoneLabels { get; set; }

        [Parameter("Bullish FVG Color", DefaultValue = "#00E676", Group = "Fair Value Gaps")]
        public Color BullFVGColor { get; set; }

        [Parameter("Bearish FVG Color", DefaultValue = "#FF5252", Group = "Fair Value Gaps")]
        public Color BearFVGColor { get; set; }

        [Parameter("Bullish FVG Break Color", DefaultValue = "#808000", Group = "Fair Value Gaps")]
        public Color BullFVGBreakColor { get; set; }

        [Parameter("Bearish FVG Break Color", DefaultValue = "#FF0000", Group = "Fair Value Gaps")]
        public Color BearFVGBreakColor { get; set; }
        #endregion

        #region Liquidity
        [Parameter("Show Liquidity", DefaultValue = true, Group = "Liquidity")]
        public bool ShowLiquidity { get; set; }

        [Parameter("Liq Zone Width (x ATR/10)", DefaultValue = 4.0, MinValue = 2.0, MaxValue = 7.0, Step = 0.1, Group = "Liquidity")]
        public double LiqMargin { get; set; }

        [Parameter("Visible Liq (per side)", DefaultValue = 2, MinValue = 1, MaxValue = 50, Group = "Liquidity")]
        public int VisibleLiq { get; set; }

        [Parameter("Buyside Liq Color", DefaultValue = "#FA451C", Group = "Liquidity")]
        public Color BuysideLiqColor { get; set; }

        [Parameter("Sellside Liq Color", DefaultValue = "#1CE4FA", Group = "Liquidity")]
        public Color SellsideLiqColor { get; set; }
        #endregion

        #region Volume Imbalance
        [Parameter("Show Volume Imbalance", DefaultValue = true, Group = "Volume Imbalance")]
        public bool ShowVI { get; set; }

        [Parameter("Visible VIs", DefaultValue = 2, MinValue = 2, MaxValue = 100, Group = "Volume Imbalance")]
        public int VisibleVIs { get; set; }

        [Parameter("VI Color", DefaultValue = "#06B2D0", Group = "Volume Imbalance")]
        public Color VIColor { get; set; }
        #endregion

        #region NWOG/NDOG
        [Parameter("Show NWOG", DefaultValue = true, Group = "NWOG/NDOG")]
        public bool ShowNWOG { get; set; }

        [Parameter("Max NWOGs", DefaultValue = 3, MinValue = 0, MaxValue = 50, Group = "NWOG/NDOG")]
        public int MaxNWOG { get; set; }

        [Parameter("Show NDOG", DefaultValue = false, Group = "NWOG/NDOG")]
        public bool ShowNDOG { get; set; }

        [Parameter("Max NDOGs", DefaultValue = 1, MinValue = 0, MaxValue = 50, Group = "NWOG/NDOG")]
        public int MaxNDOG { get; set; }

        [Parameter("NWOG Box Color", DefaultValue = "#B2B5BE", Group = "NWOG/NDOG")]
        public Color NwogBoxColor { get; set; }

        [Parameter("NWOG Line Color", DefaultValue = "#FF5252", Group = "NWOG/NDOG")]
        public Color NwogLineColor { get; set; }

        [Parameter("NDOG Box Color", DefaultValue = "#4DD0E1", Group = "NWOG/NDOG")]
        public Color NdogBoxColor { get; set; }

        [Parameter("NDOG Line Color", DefaultValue = "#FF9800", Group = "NWOG/NDOG")]
        public Color NdogLineColor { get; set; }
        #endregion

        #region Killzones
        [Parameter("Show Killzones", DefaultValue = false, Group = "Killzones")]
        public bool ShowKZ { get; set; }

        [Parameter("New York (07:00-09:00 New York)", DefaultValue = true, Group = "Killzones")]
        public bool ShowNY { get; set; }

        [Parameter("London Open (07:00-10:00 London)", DefaultValue = true, Group = "Killzones")]
        public bool ShowLDNO { get; set; }

        [Parameter("London Close (15:00-17:00 London)", DefaultValue = true, Group = "Killzones")]
        public bool ShowLDNC { get; set; }

        [Parameter("Asian (10:00-14:00 Tokyo)", DefaultValue = true, Group = "Killzones")]
        public bool ShowAsian { get; set; }

        [Parameter("New York Color", DefaultValue = "#FF5D00", Group = "Killzones")]
        public Color NYColor { get; set; }

        [Parameter("London Open Color", DefaultValue = "#00BCD4", Group = "Killzones")]
        public Color LondonOpenColor { get; set; }

        [Parameter("London Close Color", DefaultValue = "#2157F3", Group = "Killzones")]
        public Color LondonCloseColor { get; set; }

        [Parameter("Asian Color", DefaultValue = "#E91E63", Group = "Killzones")]
        public Color AsianColor { get; set; }
        #endregion

        #region Displacement
        [Parameter("Show Displacement", DefaultValue = false, Group = "Displacement")]
        public bool ShowDisplacement { get; set; }

        [Parameter("Displacement Up Color", DefaultValue = "Lime", Group = "Displacement")]
        public Color DisplacementUpColor { get; set; }

        [Parameter("Displacement Down Color", DefaultValue = "Red", Group = "Displacement")]
        public Color DisplacementDownColor { get; set; }
        #endregion

        #region Fibonacci
        [Parameter("Fibonacci Between Last", DefaultValue = FibOption.None, Group = "Fibonacci")]
        public FibOption FibSource { get; set; }
        public enum FibOption { None, FVG, BPR, OB, Liq, VI, NWOG }

        [Parameter("Extend Fib Lines", DefaultValue = false, Group = "Fibonacci")]
        public bool FibExtend { get; set; }
        #endregion

        #region Advanced
        [Parameter("ATR Period", DefaultValue = 10, MinValue = 1, Group = "Advanced")]
        public int AtrPeriod { get; set; }

        [Parameter("ZigZag History", DefaultValue = 50, MinValue = 10, MaxValue = 200, Group = "Advanced")]
        public int ZzHistory { get; set; }

        [Parameter("Large-Body Ratio (0-1)", DefaultValue = 0.36, MinValue = 0.01, MaxValue = 1.0, Step = 0.01, Group = "Advanced")]
        public double BodyPercent { get; set; }

        [Parameter("Present Window (bars)", DefaultValue = 500, MinValue = 50, MaxValue = 5000, Group = "Advanced")]
        public int PresentWindow { get; set; }

        // Caps the "event marker" object families that Pine gets for free (bgcolor / plotshape have
        // no object cost there, but every one is a real ChartObject here). Oldest are shed first.
        [Parameter("Max Event Markers", DefaultValue = 40, MinValue = 5, MaxValue = 500, Group = "Advanced")]
        public int MaxEventMarkers { get; set; }
        #endregion

        // =====================================================================
        // DATA STRUCTURES
        // =====================================================================

        #region Internal Classes

        private class ZigZagPoint
        {
            public int Direction;   // 1 = high, -1 = low
            public int BarIndex;
            public double Price;
        }

        private class SwingPoint
        {
            public double Price = double.NaN;
            public int BarIndex = 0;
            public bool Crossed = false;
        }

        private class OrderBlock
        {
            public double Top;
            public double Btm;
            public int BarIndex;
            public bool Breaker = false;
            public int BreakBarIndex = -1;
            public string ObjectBaseName;   // stable -> idempotent redraw, no per-bar NextName churn
            public int RenderedForm = 0;    // 0 = none, 1 = active (line+label), 2 = breaker (box)
            // Geometry actually on the chart, so a per-tick redraw can be skipped when nothing about
            // this OB moved. RenderedForm alone only catches active<->breaker transitions.
            public double DrawnTop = double.NaN;
            public double DrawnBtm = double.NaN;
            public int DrawnRight = int.MinValue;

            public bool NeedsRedraw(int right, int form) =>
                RenderedForm != form || DrawnRight != right || DrawnTop != Top || DrawnBtm != Btm;

            public void MarkDrawn(int right, int form)
            {
                DrawnTop = Top;
                DrawnBtm = Btm;
                DrawnRight = right;
                RenderedForm = form;
            }
        }

        // A rectangular zone drawn as two cached rects: a translucent Fill and a crisp Border on top
        // (cTrader gives one ChartRectangle a single colour for both). The Border also carries the
        // lifecycle line-style: solid = active, dashed = touched, dotted = broken.
        private class ZoneBox
        {
            public double Top;
            public double Btm;
            public int StartBar;
            public int EndBar;
            public bool Active = true;
            public string ObjectBaseName;
            public ChartRectangle Fill;    // cached handles -> update in place, no Chart.FindObject
            public ChartRectangle Border;
        }

        private class FVGZone : ZoneBox
        {
            public bool IsBullish;
            public bool Broken = false;
        }

        private class BPRZone : ZoneBox
        {
            public int Pos;             // Pine 'pos': directional break sense (1 / -1 / 0)
        }

        private class LiqZone
        {
            public double Top;
            public double Btm;
            public double LinePrice;
            public int StartBar;
            public bool Broken = false;
            public bool BrokenTop = false;
            public bool BrokenBtm = false;
            public bool IsBuyside;
            public string ObjectBaseName;
            public ChartTrendLine Line; // cached handle -> update in place, no Chart.FindObject
        }

        private class VIZone
        {
            public double Line1Price;
            public double Line2Price;
            public int StartBar;
            public bool IsBullish;
            public string ObjectBaseName;
        }

        private class GapZone
        {
            public double Top;
            public double Btm;
            public double Mid;
            public int StartBar;   // gap left edge:  Pine friCi (NWOG) / prDCi (NDOG)
            // Gap right edge: Pine monOi (NWOG) / cuDOi (NDOG), i.e. the bar the new session opens
            // on. Two roles, both Pine's: it is where the dotted mid-line STARTS (the line only ever
            // extends right from there), and it is the box's logical right edge -- Pine never calls
            // set_right on these boxes, so get_right() stays at creation value, which is what the
            // Fibonacci anchor reads. The Box handle is stretched to the live bar purely to emulate
            // extend.right, which cTrader lacks; that visual span is not the logical edge.
            public int GapEndBar;
            public string ObjectBaseName;
            public bool IsNWOG;
            public ChartRectangle Box;  // cached handles -> extend right edge each bar (Pine extend.right)
            public ChartTrendLine Line;
        }

        // Tracks an in-progress full-height killzone band (merges consecutive in-session bars).
        private class KzBand
        {
            public int Start = -1;
            public ChartRectangle Rect;
        }

        #endregion

        // =====================================================================
        // STATE VARIABLES
        // =====================================================================

        private AverageTrueRange _atr;
        private List<ZigZagPoint> _zzPoints;

        // Market Structure
        private int _mssDir = 0;
        // Last drawn MSS / BOS level per direction (NaN = none). BOS is drawn only when its level
        // differs from both, mirroring Pine's l_bos/l_mss get_y2() dedupe (no per-bar duplicates).
        private double _lastMssLvlUp = double.NaN;
        private double _lastMssLvlDn = double.NaN;
        private double _lastBosLvlUp = double.NaN;
        private double _lastBosLvlDn = double.NaN;
        private readonly List<string> _msObjects = new List<string>();

        // Order Blocks
        private List<OrderBlock> _bullishOBs;
        private List<OrderBlock> _bearishOBs;
        private SwingPoint _swingTop;
        private SwingPoint _swingBtm;
        private int _swingOs = 0;
        private int _blBrkConf = 0;
        private int _brBrkConf = 0;

        // FVG
        private List<FVGZone> _bullFVGs;
        private List<FVGZone> _bearFVGs;
        // Whether the previous processed bar produced a bull/bear imbalance (Pine imbalance[1]):
        // consecutive imbalances widen the head FVG in place instead of stacking a new zone.
        private bool _prevImbUp;
        private bool _prevImbDn;

        // BPR
        private List<BPRZone> _bullBPRs;
        private List<BPRZone> _bearBPRs;

        // Liquidity
        private List<LiqZone> _buysideLiq;
        private List<LiqZone> _sellsideLiq;

        // Volume Imbalance
        private List<VIZone> _viZones;

        // NWOG/NDOG
        private List<GapZone> _nwogZones;
        private List<GapZone> _ndogZones;

        // Fibonacci
        private readonly List<string> _fibObjects = new List<string>();
        // Whether the fib set is currently on the chart, so it is torn down exactly once when the
        // source stops resolving rather than on every tick.
        private bool _fibDrawn;

        // Pine per-level palette (silver scaffold, orange/yellow/green retracements) so the 0.618
        // "golden pocket" reads distinctly instead of blending into one gray. Constant, so they are
        // built once rather than per tick.
        private static readonly Color FibSilver = Color.FromArgb(242, 178, 181, 190);      // 0 / 1 anchors
        private static readonly Color FibSilverFaint = Color.FromArgb(128, 178, 181, 190); // diagonal / vertical
        private static readonly Color FibOrange = Color.FromArgb(191, 255, 152, 0);        // 0.236 / 0.786
        private static readonly Color FibYellow = Color.FromArgb(191, 255, 235, 59);       // 0.382 / 0.618 / 1.618
        private static readonly Color FibGreen = Color.FromArgb(191, 76, 175, 80);         // 0.5

        // Killzone timezones (resolved once, may be null if unavailable)
        private TimeZoneInfo _tzNewYork;
        private TimeZoneInfo _tzLondon;
        private TimeZoneInfo _tzTokyo;
        private bool _tzResolved;

        // Bounded object-name registries for the marker families that have no other lifecycle:
        // killzone bands, displacement triangles, and OB polarity-change triangles are all
        // "fire and forget" draws with no owning zone object to hang a handle off.
        private readonly List<string> _kzObjects = new List<string>();
        private readonly List<string> _dispObjects = new List<string>();
        private readonly List<string> _obIconObjects = new List<string>();

        // Killzone bands (full-height, merged across consecutive in-session bars)
        private readonly KzBand _kzNY = new KzBand();
        private readonly KzBand _kzLO = new KzBand();
        private readonly KzBand _kzLC = new KzBand();
        private readonly KzBand _kzAS = new KzBand();
        // Full-pane vertical extent for killzone shading (cTrader has no bgcolor; AutoRescale=false)
        private const double KzTop = 1e9;
        private const double KzBtm = -1e9;
        // Pine caps its BOS arrays at 200 per side.
        private const int MsObjectCap = 400;
        // How many OBs to keep per side relative to the visible count (see TrimOBs).
        private const int ObRetentionFactor = 4;

        // Tracking
        private double _friClose;
        private int _friBar;
        private DayOfWeek _prevDayOfWeek;
        private int _objectCounter = 0;
        private int _lastCalcIndex = -1;

        // =====================================================================
        // INITIALIZATION
        // =====================================================================

        protected override void Initialize()
        {
            _atr = Indicators.AverageTrueRange(AtrPeriod, MovingAverageType.WilderSmoothing); // Pine ta.atr uses RMA
            _zzPoints = new List<ZigZagPoint>();
            _bullishOBs = new List<OrderBlock>();
            _bearishOBs = new List<OrderBlock>();
            _swingTop = new SwingPoint();
            _swingBtm = new SwingPoint();
            _bullFVGs = new List<FVGZone>();
            _bearFVGs = new List<FVGZone>();
            _bullBPRs = new List<BPRZone>();
            _bearBPRs = new List<BPRZone>();
            _buysideLiq = new List<LiqZone>();
            _sellsideLiq = new List<LiqZone>();
            _viZones = new List<VIZone>();
            _nwogZones = new List<GapZone>();
            _ndogZones = new List<GapZone>();
            _prevDayOfWeek = DayOfWeek.Sunday;
            _friClose = double.NaN; // so the "Friday seen" guard in NWOG works

            // Reset all scalar/tracking state so a re-Initialize (recalc, timeframe change) starts
            // clean instead of carrying stale guards, counters, or object-name lists.
            _mssDir = 0;
            _lastMssLvlUp = _lastMssLvlDn = _lastBosLvlUp = _lastBosLvlDn = double.NaN;
            _swingOs = 0;
            _blBrkConf = 0;
            _brBrkConf = 0;
            _prevImbUp = false;
            _prevImbDn = false;
            _friBar = 0;
            _objectCounter = 0;
            _lastCalcIndex = -1;
            _tzResolved = false;
            _msObjects.Clear();
            _fibObjects.Clear();
            _fibDrawn = false;
            _kzObjects.Clear();
            _dispObjects.Clear();
            _obIconObjects.Clear();
            ResetKzBand(_kzNY);
            ResetKzBand(_kzLO);
            ResetKzBand(_kzLC);
            ResetKzBand(_kzAS);
        }

        private static void ResetKzBand(KzBand band)
        {
            band.Start = -1;
            band.Rect = null;
        }

        // =====================================================================
        // MAIN CALCULATE
        // =====================================================================

        public override void Calculate(int index)
        {
            int minBar = Math.Max(MSLength, OBLength) + 2;
            if (index < minBar)
                return;

            // cTrader calls Calculate on EVERY tick of the forming bar. A bar's detection logic
            // must run once, on its FINAL (closed) data, to match Pine's confirmed-bar semantics.
            // So ProcessBar(b) runs only once a LATER index appears (i.e. bar b has closed);
            // detection results are then identical to a single-pass historical run. The forming
            // bar is (re)rendered every tick via RenderLiveBar, but never commits state until it
            // closes. (_lastCalcIndex = highest bar index already handed to ProcessBar.)
            for (int b = _lastCalcIndex + 1; b < index; b++)
                if (b >= minBar)
                    ProcessBar(b);
            if (index - 1 > _lastCalcIndex)
                _lastCalcIndex = index - 1;

            RenderLiveBar(index);
        }

        // All per-bar detection + per-bar rendering for a CONFIRMED (closed) bar. `index` is the
        // bar's own index (final OHLC), so results match a single-pass historical calculation.
        private void ProcessBar(int index)
        {
            bool isPresent = Mode == ModeOption.Present
                ? (Bars.ClosePrices.Count - 1 - index) <= PresentWindow
                : true;

            double atr = _atr.Result[index];
            double liqA = 10.0 / LiqMargin;

            // ---- ZigZag / Pivots for Market Structure & Liquidity ----
            if (ShowMS || ShowLiquidity)
                CalculateZigZag(index, atr, liqA, isPresent);

            // ---- Market Structure (MSS / BOS) ----
            if (ShowMS && isPresent)
                CalculateMarketStructure(index);

            // ---- Order Block Swings ----
            if (ShowOB && isPresent)
                CalculateOrderBlocks(index);

            // ---- Fair Value Gaps ----
            if (ShowFVG && isPresent)
                CalculateFVG(index);

            // ---- Balance Price Range ----
            if (ShowBPR && isPresent)
                CalculateBPR(index);

            // ---- FVG Break Updates ----
            if (ShowFVG && isPresent)
                UpdateFVGBreaks(index);

            // ---- BPR Break Updates ----
            if (ShowBPR && isPresent)
                UpdateBPRBreaks(index);

            // ---- Volume Imbalance ----
            if (ShowVI && isPresent)
                CalculateVI(index);

            // ---- NWOG / NDOG ---- (not gated by the Present window: Pine keeps the last
            // maxNWOG/maxNDOG gaps from all history and needs Friday-close tracking every bar)
            CalculateNWOGNDOG(index);

            // ---- Liquidity Break Updates ----
            if (ShowLiquidity && isPresent)
                UpdateLiquidityBreaks(index);

            // ---- Killzones ----
            if (ShowKZ && isPresent)
                DrawKillzones(index);

            // ---- Displacement ----
            if (ShowDisplacement && isPresent)
                DrawDisplacement(index);
        }

        // Live/forming-bar rendering only (Pine: barstate.islast). Runs every tick so the newest
        // bar's OB extensions and fib projection follow price; safe to re-run because these draws
        // are idempotent (stable object names / clear-and-redraw).
        private void RenderLiveBar(int index)
        {
            if (index != Bars.ClosePrices.Count - 1)
                return;

            // ---- Draw OBs on last bar ----
            if (ShowOB)
                DrawOrderBlocks(index);

            // ---- Fibonacci on last bar (Pine: barstate.islast) ----
            if (FibSource != FibOption.None)
                DrawFibonacci(index);
            else
                ClearFibObjects();   // switched to None: shed the set once
        }

        // =====================================================================
        // ZIGZAG (for Market Structure + Liquidity)
        // =====================================================================

        private void CalculateZigZag(int index, double atr, double liqA, bool isPresent)
        {
            int left = MSLength;
            int rightBars = 1;

            // Pivot High
            double? ph = PivotHigh(index, left, rightBars);
            // Pivot Low
            double? pl = PivotLow(index, left, rightBars);

            if (ph.HasValue)
            {
                double y2 = Bars.HighPrices[index - 1];
                int x2 = index - 1;

                if (_zzPoints.Count == 0 || _zzPoints[0].Direction != 1)
                {
                    // Add new high point
                    AddZZPoint(1, x2, y2);
                }
                else if (_zzPoints[0].Direction == 1 && ph.Value > _zzPoints[0].Price)
                {
                    _zzPoints[0].BarIndex = x2;
                    _zzPoints[0].Price = y2;
                }

                // Buyside Liquidity detection
                if (ShowLiquidity && isPresent && _zzPoints.Count > 0)
                    DetectBuysideLiquidity(ph.Value, atr, liqA, index);
            }

            if (pl.HasValue)
            {
                double y2 = Bars.LowPrices[index - 1];
                int x2 = index - 1;

                if (_zzPoints.Count == 0 || _zzPoints[0].Direction != -1)
                {
                    AddZZPoint(-1, x2, y2);
                }
                else if (_zzPoints[0].Direction == -1 && pl.Value < _zzPoints[0].Price)
                {
                    _zzPoints[0].BarIndex = x2;
                    _zzPoints[0].Price = y2;
                }

                // Sellside Liquidity detection
                if (ShowLiquidity && isPresent && _zzPoints.Count > 0)
                    DetectSellsideLiquidity(pl.Value, atr, liqA, index);
            }
        }

        private void AddZZPoint(int dir, int barIdx, double price)
        {
            _zzPoints.Insert(0, new ZigZagPoint
            {
                Direction = dir,
                BarIndex = barIdx,
                Price = price
            });
            if (_zzPoints.Count > ZzHistory)
                _zzPoints.RemoveAt(_zzPoints.Count - 1);
        }

        // =====================================================================
        // MARKET STRUCTURE (MSS / BOS)
        // =====================================================================

        private void CalculateMarketStructure(int index)
        {
            if (_zzPoints.Count < 3) return;

            double cl = Bars.ClosePrices[index];

            int iH = _zzPoints.Count > 2 && _zzPoints[2].Direction == 1 ? 2 : 1;
            int iL = _zzPoints.Count > 2 && _zzPoints[2].Direction == -1 ? 2 : 1;

            if (iH >= _zzPoints.Count || iL >= _zzPoints.Count) return;

            double highLevel = _zzPoints[iH].Price;
            int highBar = _zzPoints[iH].BarIndex;
            double lowLevel = _zzPoints[iL].Price;
            int lowBar = _zzPoints[iL].BarIndex;

            // MSS Bullish
            if (cl > highLevel && _zzPoints[iH].Direction == 1 && _mssDir < 1)
            {
                _mssDir = 1;
                if (Mode == ModeOption.Present)
                {
                    ClearMSObjects();
                    _lastBosLvlUp = double.NaN;   // Pine clears the BOS arrays on each MSS
                    _lastBosLvlDn = double.NaN;
                }
                _lastMssLvlUp = highLevel;         // tracked even when the MSS line is hidden

                if (ShowMSS)
                {
                    string name = NextName("MSS_Bull");
                    Chart.DrawTrendLine(name, highBar, highLevel, index, highLevel,
                        MSSBullColor, 1, LineStyle.Solid);
                    string lblName = NextName("MSS_Bull_Lbl");
                    StyledText(lblName, "MSS", (highBar + index) / 2, highLevel,
                        MSSBullColor, VerticalAlignment.Top, HorizontalAlignment.Center, true);
                    _msObjects.Add(name);
                    _msObjects.Add(lblName);
                }
            }
            // MSS Bearish
            else if (cl < lowLevel && _zzPoints[iL].Direction == -1 && _mssDir > -1)
            {
                _mssDir = -1;
                if (Mode == ModeOption.Present)
                {
                    ClearMSObjects();
                    _lastBosLvlUp = double.NaN;   // Pine clears the BOS arrays on each MSS
                    _lastBosLvlDn = double.NaN;
                }
                _lastMssLvlDn = lowLevel;          // tracked even when the MSS line is hidden

                if (ShowMSS)
                {
                    string name = NextName("MSS_Bear");
                    Chart.DrawTrendLine(name, lowBar, lowLevel, index, lowLevel,
                        MSSBearColor, 1, LineStyle.Solid);
                    string lblName = NextName("MSS_Bear_Lbl");
                    StyledText(lblName, "MSS", (lowBar + index) / 2, lowLevel,
                        MSSBearColor, VerticalAlignment.Bottom, HorizontalAlignment.Center, true);
                    _msObjects.Add(name);
                    _msObjects.Add(lblName);
                }
            }
            // BOS Bullish — only when this level differs from the last BOS and last MSS level
            else if (_mssDir == 1 && cl > highLevel && _zzPoints[iH].Direction == 1 && ShowBOS
                     && (double.IsNaN(_lastBosLvlUp) || highLevel != _lastBosLvlUp)
                     && (double.IsNaN(_lastMssLvlUp) || highLevel != _lastMssLvlUp))
            {
                string name = NextName("BOS_Bull");
                Chart.DrawTrendLine(name, highBar, highLevel, index, highLevel,
                    BOSBullColor, 1, LineStyle.Dots);
                string lblName = NextName("BOS_Bull_Lbl");
                StyledText(lblName, "BOS", (highBar + index) / 2, highLevel,
                    BOSBullColor, VerticalAlignment.Top);
                _msObjects.Add(name);
                _msObjects.Add(lblName);
                _lastBosLvlUp = highLevel;
            }
            // BOS Bearish — only when this level differs from the last BOS and last MSS level
            else if (_mssDir == -1 && cl < lowLevel && _zzPoints[iL].Direction == -1 && ShowBOS
                     && (double.IsNaN(_lastBosLvlDn) || lowLevel != _lastBosLvlDn)
                     && (double.IsNaN(_lastMssLvlDn) || lowLevel != _lastMssLvlDn))
            {
                string name = NextName("BOS_Bear");
                Chart.DrawTrendLine(name, lowBar, lowLevel, index, lowLevel,
                    BOSBearColor, 1, LineStyle.Dots);
                string lblName = NextName("BOS_Bear_Lbl");
                StyledText(lblName, "BOS", (lowBar + index) / 2, lowLevel,
                    BOSBearColor, VerticalAlignment.Bottom);
                _msObjects.Add(name);
                _msObjects.Add(lblName);
                _lastBosLvlDn = lowLevel;
            }

            TrimMSObjects();
        }

        // Pine caps its BOS arrays at 200/side; bound Historical-mode growth (Present mode already
        // clears MS objects on each MSS flip). Oldest names are at the front of the list.
        private void TrimMSObjects()
        {
            TrimObjectNames(_msObjects, MsObjectCap);
        }

        // Shared FIFO cap for the object-name registries. Appended newest-last, so the oldest
        // objects are at the front and get shed first.
        private void TrimObjectNames(List<string> names, int cap)
        {
            while (names.Count > cap)
            {
                Chart.RemoveObject(names[0]);
                names.RemoveAt(0);
            }
        }

        // Records a just-created marker object and sheds the oldest once past the cap.
        private void TrackMarker(List<string> names, string name)
        {
            names.Add(name);
            TrimObjectNames(names, MaxEventMarkers);
        }

        // =====================================================================
        // ORDER BLOCKS
        // =====================================================================

        private void CalculateOrderBlocks(int index)
        {
            // Swing detection for OB (separate from ZZ for MSS)
            double upper = HighestHigh(index, OBLength);
            double lower = LowestLow(index, OBLength);

            double hiBack = Bars.HighPrices[index - OBLength];
            double loBack = Bars.LowPrices[index - OBLength];

            int prevOs = _swingOs;
            if (hiBack > upper) _swingOs = 0;
            else if (loBack < lower) _swingOs = 1;

            if (_swingOs == 0 && prevOs != 0)
                _swingTop = new SwingPoint { Price = Bars.HighPrices[index - OBLength], BarIndex = index - OBLength };

            if (_swingOs == 1 && prevOs != 1)
                _swingBtm = new SwingPoint { Price = Bars.LowPrices[index - OBLength], BarIndex = index - OBLength };

            double cl = Bars.ClosePrices[index];
            double op = Bars.OpenPrices[index];
            double maxP = UseBody ? Math.Max(cl, op) : Bars.HighPrices[index];
            double minP = UseBody ? Math.Min(cl, op) : Bars.LowPrices[index];

            // Bullish OB: close breaks above swing high
            if (cl > _swingTop.Price && !_swingTop.Crossed && !double.IsNaN(_swingTop.Price))
            {
                _swingTop.Crossed = true;
                double minima = maxP;
                double maxima = minP;
                int loc = index;

                int dist = index - _swingTop.BarIndex;
                for (int i = 1; i < dist; i++)
                {
                    double iMin = UseBody ? Math.Min(Bars.ClosePrices[index - i], Bars.OpenPrices[index - i]) : Bars.LowPrices[index - i];
                    double iMax = UseBody ? Math.Max(Bars.ClosePrices[index - i], Bars.OpenPrices[index - i]) : Bars.HighPrices[index - i];
                    // Pine: `minima := math.min(min[i], minima)` then `maxima := minima == min[i] ? ...`
                    // -- the equality still holds on a tie, so Pine takes the OLDER bar. i counts
                    // backwards, so <= reproduces that; strict < kept the newer bar and picked a
                    // different OB anchor and Top whenever two bars shared an extreme.
                    if (iMin <= minima)
                    {
                        minima = iMin;
                        maxima = iMax;
                        loc = index - i;
                    }
                }
                _bullishOBs.Insert(0, new OrderBlock { Top = maxima, Btm = minima, BarIndex = loc, ObjectBaseName = NextName("BullOB") });
                TrimOBs(_bullishOBs, ShowBullOB);
            }

            // Update bullish OBs
            int blConf = 0;
            for (int i = _bullishOBs.Count - 1; i >= 0; i--)
            {
                var ob = _bullishOBs[i];
                if (!ob.Breaker)
                {
                    if (Math.Min(cl, op) < ob.Btm)
                    {
                        ob.Breaker = true;
                        ob.BreakBarIndex = index;
                    }
                }
                else
                {
                    if (cl > ob.Top)
                    {
                        RemoveOBObjects(ob);
                        _bullishOBs.RemoveAt(i);
                    }
                    else if (i < ShowBullOB && _swingTop.Price < ob.Top && _swingTop.Price > ob.Btm)
                        blConf = 1; // broken bull OB re-tested by current swing = polarity change
                }
            }
            // Historical polarity-change marker (Pine: showLabels), edge-triggered
            if (ShowOBLabels && blConf > _blBrkConf && !double.IsNaN(_swingTop.Price))
            {
                string name = NextName("OBLbl_Bl");
                Chart.DrawIcon(name, ChartIconType.DownTriangle,
                    _swingTop.BarIndex, _swingTop.Price, BearOBColor);
                TrackMarker(_obIconObjects, name);
            }
            _blBrkConf = blConf;

            // Bearish OB: close breaks below swing low
            if (cl < _swingBtm.Price && !_swingBtm.Crossed && !double.IsNaN(_swingBtm.Price))
            {
                _swingBtm.Crossed = true;
                double maxima = minP;
                double minima = maxP;
                int loc = index;

                int dist = index - _swingBtm.BarIndex;
                for (int i = 1; i < dist; i++)
                {
                    double iMax = UseBody ? Math.Max(Bars.ClosePrices[index - i], Bars.OpenPrices[index - i]) : Bars.HighPrices[index - i];
                    double iMin = UseBody ? Math.Min(Bars.ClosePrices[index - i], Bars.OpenPrices[index - i]) : Bars.LowPrices[index - i];
                    // Mirror of the bullish scan: Pine's `maxima == max[i]` holds on a tie, so the
                    // older bar wins. See the comment there.
                    if (iMax >= maxima)
                    {
                        maxima = iMax;
                        minima = iMin;
                        loc = index - i;
                    }
                }
                _bearishOBs.Insert(0, new OrderBlock { Top = maxima, Btm = minima, BarIndex = loc, ObjectBaseName = NextName("BearOB") });
                TrimOBs(_bearishOBs, ShowBearOB);
            }

            // Update bearish OBs
            int brConf = 0;
            for (int i = _bearishOBs.Count - 1; i >= 0; i--)
            {
                var ob = _bearishOBs[i];
                if (!ob.Breaker)
                {
                    if (Math.Max(cl, op) > ob.Top)
                    {
                        ob.Breaker = true;
                        ob.BreakBarIndex = index;
                    }
                }
                else
                {
                    if (cl < ob.Btm)
                    {
                        RemoveOBObjects(ob);
                        _bearishOBs.RemoveAt(i);
                    }
                    else if (i < ShowBearOB && _swingBtm.Price > ob.Btm && _swingBtm.Price < ob.Top)
                        brConf = 1; // broken bear OB re-tested by current swing = polarity change
                }
            }
            if (ShowOBLabels && brConf > _brBrkConf && !double.IsNaN(_swingBtm.Price))
            {
                string name = NextName("OBLbl_Br");
                Chart.DrawIcon(name, ChartIconType.UpTriangle,
                    _swingBtm.BarIndex, _swingBtm.Price, BullOBColor);
                TrackMarker(_obIconObjects, name);
            }
            _brBrkConf = brConf;
        }

        private void DrawOrderBlocks(int index)
        {
            int extBars = index + 20;
            DrawOBSide(_bullishOBs, ShowBullOB, BullOBColor, BullOBBreakColor, true, extBars);
            DrawOBSide(_bearishOBs, ShowBearOB, BearOBColor, BearOBBreakColor, false, extBars);
        }

        // Render one OB side with stable per-OB names so cTrader updates objects in place
        // (no per-bar remove-all/recreate-all, no unbounded NextName growth). OBs that fall
        // out of the visible window or change form (active <-> breaker) shed their stale objects.
        // Runs on every tick, so each OB is redrawn only when its geometry or form actually moved.
        private void DrawOBSide(List<OrderBlock> obs, int visible, Color c, Color breakC, bool isBull, int extBars)
        {
            // Nothing past `visible` is ever drawn, and TrimOBs bounds the tail, so stop early
            // instead of walking the whole list every tick.
            int upto = Math.Min(visible, obs.Count);
            for (int i = 0; i < obs.Count; i++)
            {
                var ob = obs[i];

                if (i >= upto)
                {
                    if (ob.RenderedForm != 0)
                        RemoveOBObjects(ob);
                    continue;
                }

                if (ob.Breaker)
                {
                    // Breaker boxes track the live right edge, so they refresh once per bar.
                    if (!ob.NeedsRedraw(extBars, 2)) continue;
                    if (ob.RenderedForm == 1)   // was active line+label -> drop before switching form
                        RemoveOBObjects(ob);
                    // Pine breaker: distinct break colour, drawn as fill + border like other zones
                    var rect = Chart.DrawRectangle(ob.ObjectBaseName + "_bx", ob.BarIndex, ob.Top, extBars, ob.Btm,
                        Color.FromArgb(ZoneFillOpacity, breakC.R, breakC.G, breakC.B));
                    rect.IsFilled = true;
                    var bd = Chart.DrawRectangle(ob.ObjectBaseName + "_bd", ob.BarIndex, ob.Top, extBars, ob.Btm,
                        Color.FromArgb(ZoneBorderOpacity, breakC.R, breakC.G, breakC.B));
                    bd.IsFilled = false;
                    ob.MarkDrawn(extBars, 2);
                }
                else
                {
                    // Pine active OB: short line from the OB origin (loc -> loc+10), not a long ray.
                    // Fixed geometry, so after the first draw this never needs touching again.
                    int obRight = ob.BarIndex + 10;
                    if (!ob.NeedsRedraw(obRight, 1)) continue;
                    if (ob.RenderedForm == 2)   // was breaker box -> drop before switching form
                        RemoveOBObjects(ob);
                    double lvl = isBull ? ob.Btm : ob.Top;
                    Chart.DrawTrendLine(ob.ObjectBaseName + "_ln", ob.BarIndex, lvl, obRight, lvl,
                        c, 2, LineStyle.Solid);
                    StyledText(ob.ObjectBaseName + "_lbl", isBull ? "+OB" : "-OB", obRight, lvl, c,
                        isBull ? VerticalAlignment.Bottom : VerticalAlignment.Top, HorizontalAlignment.Right);
                    ob.MarkDrawn(obRight, 1);
                }
            }
        }

        // OBs are the only zone collection with no natural bound: entries leave only on full
        // invalidation, so a ranging market accumulates them forever. Retain a generous multiple
        // of the visible count -- beyond that an OB can neither be drawn (DrawOBSide skips
        // i >= visible) nor drive a polarity marker (both checks are gated on i < visible), so
        // dropping it is unobservable.
        private void TrimOBs(List<OrderBlock> obs, int visible)
        {
            int cap = Math.Max(visible, 1) * ObRetentionFactor;
            while (obs.Count > cap)
            {
                RemoveOBObjects(obs[obs.Count - 1]);
                obs.RemoveAt(obs.Count - 1);
            }
        }

        private void RemoveOBObjects(OrderBlock ob)
        {
            Chart.RemoveObject(ob.ObjectBaseName + "_bx");
            Chart.RemoveObject(ob.ObjectBaseName + "_bd");
            Chart.RemoveObject(ob.ObjectBaseName + "_ln");
            Chart.RemoveObject(ob.ObjectBaseName + "_lbl");
            // Form 0 already forces the next NeedsRedraw to fire; clear the cached geometry too so
            // nothing stale can match if this OB is drawn again later.
            ob.RenderedForm = 0;
            ob.DrawnTop = double.NaN;
            ob.DrawnBtm = double.NaN;
            ob.DrawnRight = int.MinValue;
        }

        // =====================================================================
        // FAIR VALUE GAPS
        // =====================================================================

        private void CalculateFVG(int index)
        {
            if (index < 3) return;

            double cl1 = Bars.ClosePrices[index - 1];
            double op1 = Bars.OpenPrices[index - 1];
            double hi1 = Bars.HighPrices[index - 1];
            double lo1 = Bars.LowPrices[index - 1];
            double hi0 = Bars.HighPrices[index];
            double lo0 = Bars.LowPrices[index];
            double hi2 = Bars.HighPrices[index - 2];
            double lo2 = Bars.LowPrices[index - 2];

            double body1 = Math.Abs(cl1 - op1);
            double meanBody = MeanBody(index - 1, MSLength);
            double mx1 = Math.Max(cl1, op1);
            double mn1 = Math.Min(cl1, op1);

            bool largeBodyUp = body1 > meanBody
                && (hi1 - mx1 < body1 * BodyPercent)
                && (mn1 - lo1 < body1 * BodyPercent)
                && cl1 > op1;

            bool largeBodyDn = body1 > meanBody
                && (hi1 - mx1 < body1 * BodyPercent)
                && (mn1 - lo1 < body1 * BodyPercent)
                && cl1 < op1;

            // Bullish FVG
            bool imbUp = largeBodyUp && (FVGType == FVGOption.FVG ? lo0 > hi2 : lo0 < hi2);
            if (imbUp)
            {
                double top = FVGType == FVGOption.FVG ? lo0 : hi2;
                double btm = FVGType == FVGOption.FVG ? hi2 : lo0;

                // Pine: consecutive imbalances widen the head zone in place (set_lefttop/rightbottom)
                // rather than stacking a second box.
                if (_prevImbUp && _bullFVGs.Count > 0)
                {
                    var head = _bullFVGs[0];
                    head.StartBar = index - 2;
                    head.EndBar = index + 8;
                    head.Top = top;
                    head.Btm = btm;
                    head.Active = true;
                    if (!ShowBPR)
                        SetZoneRects(head);
                }
                else
                {
                    var fvg = new FVGZone
                    {
                        Top = top,
                        Btm = btm,
                        StartBar = index - 2,
                        EndBar = index + 8,
                        Active = true,
                        IsBullish = true,
                        ObjectBaseName = NextName("FVG_Bull")
                    };
                    _bullFVGs.Insert(0, fvg);

                    if (!ShowBPR)
                    {
                        DrawActiveZone(fvg, BullFVGColor);
                        DrawZoneLabel(fvg.ObjectBaseName, FVGType == FVGOption.FVG ? "FVG" : "IFVG",
                            fvg.StartBar, fvg.Top, BullFVGColor);
                    }

                    while (_bullFVGs.Count > VisibleFVGs)
                    {
                        RemoveZoneBox(_bullFVGs[_bullFVGs.Count - 1]);
                        _bullFVGs.RemoveAt(_bullFVGs.Count - 1);
                    }
                }
            }

            // Bearish FVG
            bool imbDn = largeBodyDn && (FVGType == FVGOption.FVG ? hi0 < lo2 : hi0 > lo2);
            if (imbDn)
            {
                double top = FVGType == FVGOption.FVG ? lo2 : hi0;
                double btm = FVGType == FVGOption.FVG ? hi0 : lo2;

                if (_prevImbDn && _bearFVGs.Count > 0)
                {
                    var head = _bearFVGs[0];
                    head.StartBar = index - 2;
                    head.EndBar = index + 8;
                    head.Top = top;
                    head.Btm = btm;
                    head.Active = true;
                    if (!ShowBPR)
                        SetZoneRects(head);
                }
                else
                {
                    var fvg = new FVGZone
                    {
                        Top = top,
                        Btm = btm,
                        StartBar = index - 2,
                        EndBar = index + 8,
                        Active = true,
                        IsBullish = false,
                        ObjectBaseName = NextName("FVG_Bear")
                    };
                    _bearFVGs.Insert(0, fvg);

                    if (!ShowBPR)
                    {
                        DrawActiveZone(fvg, BearFVGColor);
                        DrawZoneLabel(fvg.ObjectBaseName, FVGType == FVGOption.FVG ? "FVG" : "IFVG",
                            fvg.StartBar, fvg.Top, BearFVGColor);
                    }

                    while (_bearFVGs.Count > VisibleFVGs)
                    {
                        RemoveZoneBox(_bearFVGs[_bearFVGs.Count - 1]);
                        _bearFVGs.RemoveAt(_bearFVGs.Count - 1);
                    }
                }
            }

            _prevImbUp = imbUp;
            _prevImbDn = imbDn;
        }

        private void UpdateFVGBreaks(int index)
        {
            double lo = Bars.LowPrices[index];
            double hi = Bars.HighPrices[index];

            // Pine scans `for i = 0 to math.min(bxBack, size-1)` with bxBack = 10 -- a cap it needs
            // because its arrays are unbounded. Here both lists are already trimmed to VisibleFVGs
            // (max 20) on insert, so the whole list is the correct scan range. Scanning a fixed 10
            // instead left zones 11..VisibleFVGs frozen at their creation geometry and permanently
            // Active, since this is the only place a zone is extended or break-checked.

            // Bullish FVG breaks
            for (int i = 0; i < _bullFVGs.Count; i++)
            {
                var fvg = _bullFVGs[i];
                if (!fvg.Active) continue;

                // Extend active FVG (update the cached handles in place)
                fvg.EndBar = index + 8;
                SetZoneRects(fvg);

                // Touched: price entered the gap but hasn't filled it -> dashed border (Pine)
                if (!ShowBPR && lo < fvg.Top)
                    SetZoneBorderStyle(fvg, LineStyle.Lines);

                if (lo < fvg.Btm)
                {
                    fvg.Active = false;
                    fvg.Broken = true;
                    fvg.EndBar = index;
                    if (!ShowBPR)
                        DrawBrokenZone(fvg, BullFVGBreakColor);
                }
            }

            // Bearish FVG breaks
            for (int i = 0; i < _bearFVGs.Count; i++)
            {
                var fvg = _bearFVGs[i];
                if (!fvg.Active) continue;

                fvg.EndBar = index + 8;
                SetZoneRects(fvg);

                // Touched: price entered the gap but hasn't filled it -> dashed border (Pine)
                if (!ShowBPR && hi > fvg.Btm)
                    SetZoneBorderStyle(fvg, LineStyle.Lines);

                if (hi > fvg.Top)
                {
                    fvg.Active = false;
                    fvg.Broken = true;
                    fvg.EndBar = index;
                    if (!ShowBPR)
                        DrawBrokenZone(fvg, BearFVGBreakColor);
                }
            }
        }

        // =====================================================================
        // BALANCE PRICE RANGE
        // =====================================================================

        private void CalculateBPR(int index)
        {
            if (_bullFVGs.Count == 0 || _bearFVGs.Count == 0) return;

            var bullFvg = _bullFVGs[0];
            var bearFvg = _bearFVGs[0];
            double cl = Bars.ClosePrices[index];

            // Check for overlap: bull bottom < bear top && bear bottom < bull bottom
            if (bullFvg.Btm < bearFvg.Top && bearFvg.Btm < bullFvg.Btm)
            {
                double top = bearFvg.Top;
                double btm = bullFvg.Btm;
                int left = Math.Min(bullFvg.StartBar, bearFvg.StartBar);
                int right = Math.Max(bullFvg.EndBar, bearFvg.EndBar);

                // Pine: same left edge -> extend the head in place if still active, else no-op
                // (never a duplicate). Otherwise unshift a fresh zone.
                if (_bullBPRs.Count > 0 && _bullBPRs[0].StartBar == left)
                {
                    var head = _bullBPRs[0];
                    if (head.Active)
                    {
                        head.EndBar = right;
                        SetZoneRects(head);
                    }
                }
                else
                {
                    var bpr = new BPRZone
                    {
                        Top = top,
                        Btm = btm,
                        StartBar = left,
                        EndBar = right,
                        Active = true,
                        Pos = cl > btm ? 1 : cl < top ? -1 : 0,
                        ObjectBaseName = NextName("BPR_Bull")
                    };
                    _bullBPRs.Insert(0, bpr);

                    DrawActiveZone(bpr, BullFVGColor);
                    DrawZoneLabel(bpr.ObjectBaseName, "BPR", left, top, BullFVGColor);

                    while (_bullBPRs.Count > VisibleFVGs)
                    {
                        RemoveZoneBox(_bullBPRs[_bullBPRs.Count - 1]);
                        _bullBPRs.RemoveAt(_bullBPRs.Count - 1);
                    }
                }
            }

            // Inverse overlap
            if (bearFvg.Btm < bullFvg.Top && bullFvg.Btm < bearFvg.Btm)
            {
                double top = bullFvg.Top;
                double btm = bearFvg.Btm;
                int left = Math.Min(bullFvg.StartBar, bearFvg.StartBar);
                int right = Math.Max(bullFvg.EndBar, bearFvg.EndBar);

                if (_bearBPRs.Count > 0 && _bearBPRs[0].StartBar == left)
                {
                    var head = _bearBPRs[0];
                    if (head.Active)
                    {
                        head.EndBar = right;
                        SetZoneRects(head);
                    }
                }
                else
                {
                    var bpr = new BPRZone
                    {
                        Top = top,
                        Btm = btm,
                        StartBar = left,
                        EndBar = right,
                        Active = true,
                        Pos = cl > btm ? 1 : cl < top ? -1 : 0,
                        ObjectBaseName = NextName("BPR_Bear")
                    };
                    _bearBPRs.Insert(0, bpr);

                    DrawActiveZone(bpr, BearFVGColor);
                    DrawZoneLabel(bpr.ObjectBaseName, "BPR", left, top, BearFVGColor);

                    while (_bearBPRs.Count > VisibleFVGs)
                    {
                        RemoveZoneBox(_bearBPRs[_bearBPRs.Count - 1]);
                        _bearBPRs.RemoveAt(_bearBPRs.Count - 1);
                    }
                }
            }
        }

        // Pine BPR break loop: extend active zones to bar+8, mark them dashed once price touches the
        // zone in its `pos` direction, and break them (dotted + inactive, stop extending) once price
        // violates it. Bull and bear share the same pos-driven logic.
        private void UpdateBPRBreaks(int index)
        {
            double hi = Bars.HighPrices[index];
            double lo = Bars.LowPrices[index];
            UpdateBPRSide(_bullBPRs, hi, lo, index, BullFVGBreakColor);
            UpdateBPRSide(_bearBPRs, hi, lo, index, BearFVGBreakColor);
        }

        private void UpdateBPRSide(List<BPRZone> bprs, double hi, double lo, int index, Color breakC)
        {
            foreach (var bpr in bprs)
            {
                if (!bpr.Active) continue;

                bpr.EndBar = index + 8;
                SetZoneRects(bpr);

                // Touched: price has entered the zone from its `pos` side but not cleared it
                if ((bpr.Pos == -1 && hi > bpr.Btm) || (bpr.Pos == 1 && lo < bpr.Top))
                    SetZoneBorderStyle(bpr, LineStyle.Lines);

                bool broke = (bpr.Pos == -1 && hi > bpr.Top) || (bpr.Pos == 1 && lo < bpr.Btm);
                if (broke)
                {
                    bpr.Active = false;
                    bpr.EndBar = index;
                    DrawBrokenZone(bpr, breakC);
                }
            }
        }

        // =====================================================================
        // LIQUIDITY
        // =====================================================================

        private void DetectBuysideLiquidity(double pivotHigh, double atr, double liqA, int index)
        {
            if (double.IsNaN(atr)) return;   // ATR not warmed up yet -> avoid NaN zone geometry

            int count = 0;
            int startBar = 0;
            double startPrice = 0;
            // clusterMax/clusterMin accumulate the high/low of the coinciding pivots;
            // their midpoint is the zone center.
            double clusterMax = double.MinValue;
            double clusterMin = double.MaxValue;

            int sz = Math.Min(_zzPoints.Count, ZzHistory);
            for (int i = 0; i < sz; i++)
            {
                if (_zzPoints[i].Direction == 1)
                {
                    if (_zzPoints[i].Price > pivotHigh + (atr / liqA))
                        break;

                    if (_zzPoints[i].Price > pivotHigh - (atr / liqA) &&
                        _zzPoints[i].Price < pivotHigh + (atr / liqA))
                    {
                        count++;
                        startBar = _zzPoints[i].BarIndex;
                        startPrice = _zzPoints[i].Price;
                        if (_zzPoints[i].Price > clusterMax) clusterMax = _zzPoints[i].Price;
                        if (_zzPoints[i].Price < clusterMin) clusterMin = _zzPoints[i].Price;
                    }
                }
            }

            if (count > 2)
            {
                double avg = (clusterMax + clusterMin) / 2.0;
                double top = avg + (atr / liqA);
                double btm = avg - (atr / liqA);

                // Pine: if the head zone shares this cluster's left edge, update it in place
                // rather than stacking a duplicate zone every time the cluster grows.
                if (_buysideLiq.Count > 0 && !_buysideLiq[0].Broken && _buysideLiq[0].StartBar == startBar)
                {
                    var head = _buysideLiq[0];
                    head.Top = top;
                    head.Btm = btm;
                    if (!head.BrokenBtm)
                        SetLine(head.Line, head.StartBar, head.LinePrice, index + 3, head.LinePrice);
                    StyledText(head.ObjectBaseName + "_txt", "BSL", head.StartBar + 2, top, BuysideLiqColor,
                        VerticalAlignment.Top);
                    return;
                }

                var liq = new LiqZone
                {
                    Top = top,
                    Btm = btm,
                    LinePrice = startPrice,
                    StartBar = startBar,
                    IsBuyside = true,
                    ObjectBaseName = NextName("BSL")
                };
                _buysideLiq.Insert(0, liq);

                // No box at creation: it would be fully transparent and, unlike the line, was never
                // extended (Pine extends both). UpdateLiquidityBreaks draws "_bx" for real -- with
                // the correct right edge -- the moment the zone is swept, so nothing is lost.
                liq.Line = Chart.DrawTrendLine(liq.ObjectBaseName + "_ln", startBar, startPrice, index + 3, startPrice,
                    BuysideLiqColor, 1, LineStyle.Solid);
                StyledText(liq.ObjectBaseName + "_txt", "BSL", startBar + 2, liq.Top, BuysideLiqColor,
                    VerticalAlignment.Top);

                while (_buysideLiq.Count > VisibleLiq)
                {
                    var old = _buysideLiq[_buysideLiq.Count - 1];
                    RemoveLiqObjects(old);
                    _buysideLiq.RemoveAt(_buysideLiq.Count - 1);
                }
            }
        }

        private void DetectSellsideLiquidity(double pivotLow, double atr, double liqA, int index)
        {
            if (double.IsNaN(atr)) return;   // ATR not warmed up yet -> avoid NaN zone geometry

            int count = 0;
            int startBar = 0;
            double startPrice = 0;
            double clusterMax = double.MinValue;
            double clusterMin = double.MaxValue;

            int sz = Math.Min(_zzPoints.Count, ZzHistory);
            for (int i = 0; i < sz; i++)
            {
                if (_zzPoints[i].Direction == -1)
                {
                    if (_zzPoints[i].Price < pivotLow - (atr / liqA))
                        break;

                    if (_zzPoints[i].Price > pivotLow - (atr / liqA) &&
                        _zzPoints[i].Price < pivotLow + (atr / liqA))
                    {
                        count++;
                        startBar = _zzPoints[i].BarIndex;
                        startPrice = _zzPoints[i].Price;
                        if (_zzPoints[i].Price > clusterMax) clusterMax = _zzPoints[i].Price;
                        if (_zzPoints[i].Price < clusterMin) clusterMin = _zzPoints[i].Price;
                    }
                }
            }

            if (count > 2)
            {
                double avg = (clusterMax + clusterMin) / 2.0;
                double top = avg + (atr / liqA);
                double btm = avg - (atr / liqA);

                // Pine: if the head zone shares this cluster's left edge, update it in place
                // rather than stacking a duplicate zone every time the cluster grows.
                if (_sellsideLiq.Count > 0 && !_sellsideLiq[0].Broken && _sellsideLiq[0].StartBar == startBar)
                {
                    var head = _sellsideLiq[0];
                    head.Top = top;
                    head.Btm = btm;
                    if (!head.BrokenTop)
                        SetLine(head.Line, head.StartBar, head.LinePrice, index + 3, head.LinePrice);
                    StyledText(head.ObjectBaseName + "_txt", "SSL", head.StartBar + 2, btm, SellsideLiqColor,
                        VerticalAlignment.Bottom);
                    return;
                }

                var liq = new LiqZone
                {
                    Top = top,
                    Btm = btm,
                    LinePrice = startPrice,
                    StartBar = startBar,
                    IsBuyside = false,
                    ObjectBaseName = NextName("SSL")
                };
                _sellsideLiq.Insert(0, liq);

                // See the buyside note: no transparent box at creation.
                liq.Line = Chart.DrawTrendLine(liq.ObjectBaseName + "_ln", startBar, startPrice, index + 3, startPrice,
                    SellsideLiqColor, 1, LineStyle.Solid);
                StyledText(liq.ObjectBaseName + "_txt", "SSL", startBar + 2, liq.Btm, SellsideLiqColor,
                    VerticalAlignment.Bottom);

                while (_sellsideLiq.Count > VisibleLiq)
                {
                    var old = _sellsideLiq[_sellsideLiq.Count - 1];
                    RemoveLiqObjects(old);
                    _sellsideLiq.RemoveAt(_sellsideLiq.Count - 1);
                }
            }
        }

        private void UpdateLiquidityBreaks(int index)
        {
            double cl = Bars.ClosePrices[index];

            // Buyside breaks — Pine fills the box on the FIRST edge swept (brokenBtm), removes the
            // line, and keeps extending until the second edge (brokenTop) fully breaks it.
            foreach (var liq in _buysideLiq)
            {
                if (liq.Broken) continue;

                if (!liq.BrokenTop && cl > liq.Top) liq.BrokenTop = true;
                if (!liq.BrokenBtm && cl > liq.Btm) liq.BrokenBtm = true;

                if (liq.BrokenBtm)
                {
                    if (liq.Line != null)   // remove the line once, then stop touching it
                    {
                        Chart.RemoveObject(liq.ObjectBaseName + "_ln");
                        liq.Line = null;
                    }
                    int right = liq.BrokenTop ? index : index + 3;
                    var rect = Chart.DrawRectangle(liq.ObjectBaseName + "_bx", liq.StartBar, liq.Top, right, liq.Btm,
                        Color.FromArgb(25, BuysideLiqColor.R, BuysideLiqColor.G, BuysideLiqColor.B));
                    rect.IsFilled = true;
                    if (liq.BrokenTop)
                        liq.Broken = true;
                }
                else
                {
                    SetLine(liq.Line, liq.StartBar, liq.LinePrice, index + 3, liq.LinePrice);
                }
            }

            // Sellside breaks — mirror: fill on brokenTop, fully broken on brokenBtm.
            foreach (var liq in _sellsideLiq)
            {
                if (liq.Broken) continue;

                if (!liq.BrokenTop && cl < liq.Top) liq.BrokenTop = true;
                if (!liq.BrokenBtm && cl < liq.Btm) liq.BrokenBtm = true;

                if (liq.BrokenTop)
                {
                    if (liq.Line != null)
                    {
                        Chart.RemoveObject(liq.ObjectBaseName + "_ln");
                        liq.Line = null;
                    }
                    int right = liq.BrokenBtm ? index : index + 3;
                    var rect = Chart.DrawRectangle(liq.ObjectBaseName + "_bx", liq.StartBar, liq.Top, right, liq.Btm,
                        Color.FromArgb(25, SellsideLiqColor.R, SellsideLiqColor.G, SellsideLiqColor.B));
                    rect.IsFilled = true;
                    if (liq.BrokenBtm)
                        liq.Broken = true;
                }
                else
                {
                    SetLine(liq.Line, liq.StartBar, liq.LinePrice, index + 3, liq.LinePrice);
                }
            }
        }

        // =====================================================================
        // VOLUME IMBALANCE
        // =====================================================================

        private void CalculateVI(int index)
        {
            if (index < 2) return;

            double cl = Bars.ClosePrices[index];
            double op = Bars.OpenPrices[index];
            double hi = Bars.HighPrices[index];
            double lo = Bars.LowPrices[index];
            double cl1 = Bars.ClosePrices[index - 1];
            double op1 = Bars.OpenPrices[index - 1];
            double hi1 = Bars.HighPrices[index - 1];
            double lo1 = Bars.LowPrices[index - 1];
            double mx = Math.Max(cl, op);
            double mn = Math.Min(cl, op);
            double mx1 = Math.Max(cl1, op1);
            double mn1 = Math.Min(cl1, op1);

            // Bullish VI
            bool viBull = op > cl1 && hi1 > lo && cl > cl1 && op > op1 && hi1 < mn;
            // Bearish VI
            bool viBear = op < cl1 && lo1 < hi && cl < cl1 && op < op1 && lo1 > mx;

            if (viBull)
            {
                var vi = new VIZone
                {
                    Line1Price = mx1,
                    Line2Price = mn,
                    StartBar = index - 1,
                    IsBullish = true,
                    ObjectBaseName = NextName("VI_Bull")
                };
                _viZones.Insert(0, vi);

                Chart.DrawTrendLine(vi.ObjectBaseName + "_l1", index - 1, mx1, index + 3, mx1, VIColor, 1, LineStyle.Solid);
                Chart.DrawTrendLine(vi.ObjectBaseName + "_l2", index, mn, index + 3, mn, VIColor, 1, LineStyle.Solid);
                StyledText(vi.ObjectBaseName + "_txt", "VI", index + 3, (mx1 + mn) / 2.0, VIColor);

                TrimVIZones();
            }

            if (viBear)
            {
                var vi = new VIZone
                {
                    Line1Price = mn1,
                    Line2Price = mx,
                    StartBar = index - 1,
                    IsBullish = false,
                    ObjectBaseName = NextName("VI_Bear")
                };
                _viZones.Insert(0, vi);

                Chart.DrawTrendLine(vi.ObjectBaseName + "_l1", index - 1, mn1, index + 3, mn1, VIColor, 1, LineStyle.Solid);
                Chart.DrawTrendLine(vi.ObjectBaseName + "_l2", index, mx, index + 3, mx, VIColor, 1, LineStyle.Solid);
                StyledText(vi.ObjectBaseName + "_txt", "VI", index + 3, (mn1 + mx) / 2.0, VIColor);

                TrimVIZones();
            }
        }

        private void TrimVIZones()
        {
            while (_viZones.Count > VisibleVIs)
            {
                var old = _viZones[_viZones.Count - 1];
                Chart.RemoveObject(old.ObjectBaseName + "_l1");
                Chart.RemoveObject(old.ObjectBaseName + "_l2");
                Chart.RemoveObject(old.ObjectBaseName + "_txt");
                _viZones.RemoveAt(_viZones.Count - 1);
            }
        }

        // =====================================================================
        // NWOG / NDOG
        // =====================================================================

        private void CalculateNWOGNDOG(int index)
        {
            var barTime = Bars.OpenTimes[index];
            var prevTime = index > 0 ? Bars.OpenTimes[index - 1] : barTime;

            DayOfWeek dow = barTime.DayOfWeek;

            // Pine draws NWOG/NDOG boxes and mid-lines with extend.right; keep every existing zone
            // running to the current bar instead of a 1-2 bar sliver. Note the box and the mid-line
            // start at DIFFERENT bars in Pine: the box spans the gap (friCi->monOi, prDCi->cuDOi)
            // while the line begins at the gap's right edge (monOi/cuDOi) and only extends right.
            // Starting the line at StartBar drew it back across the weekend/overnight gap.
            foreach (var g in _nwogZones)
            {
                SetRect(g.Box, g.StartBar, g.Top, index, g.Btm);
                SetLine(g.Line, g.GapEndBar, g.Mid, index, g.Mid);
            }
            foreach (var g in _ndogZones)
            {
                SetRect(g.Box, g.StartBar, g.Top, index, g.Btm);
                SetLine(g.Line, g.GapEndBar, g.Mid, index, g.Mid);
            }

            // Track Friday close
            if (dow == DayOfWeek.Friday)
            {
                _friClose = Bars.ClosePrices[index];
                _friBar = index;
            }

            // Day change detection
            bool dayChanged = barTime.Date != prevTime.Date && index > 0;

            if (dayChanged)
            {
                double todayOpen = Bars.OpenPrices[index];
                double yesterdayClose = Bars.ClosePrices[index - 1];

                // NWOG: Monday open vs Friday close
                if (dow == DayOfWeek.Monday && ShowNWOG && MaxNWOG > 0 && !double.IsNaN(_friClose))
                {
                    double top = Math.Max(_friClose, todayOpen);
                    double btm = Math.Min(_friClose, todayOpen);
                    double mid = (top + btm) / 2.0;

                    if (Math.Abs(top - btm) > 0)
                    {
                        var gap = new GapZone
                        {
                            Top = top, Btm = btm, Mid = mid,
                            StartBar = _friBar,
                            GapEndBar = index,      // Pine monOi
                            IsNWOG = true,
                            ObjectBaseName = NextName("NWOG")
                        };
                        _nwogZones.Insert(0, gap);

                        gap.Box = Chart.DrawRectangle(gap.ObjectBaseName + "_bx", _friBar, top, index, btm,
                            Color.FromArgb(128, NwogBoxColor.R, NwogBoxColor.G, NwogBoxColor.B));
                        gap.Line = Chart.DrawTrendLine(gap.ObjectBaseName + "_ln", index, mid, index, mid,
                            Color.FromArgb(184, NwogLineColor.R, NwogLineColor.G, NwogLineColor.B), 1, LineStyle.Dots);

                        while (_nwogZones.Count > MaxNWOG)
                        {
                            var old = _nwogZones[_nwogZones.Count - 1];
                            Chart.RemoveObject(old.ObjectBaseName + "_bx");
                            Chart.RemoveObject(old.ObjectBaseName + "_ln");
                            _nwogZones.RemoveAt(_nwogZones.Count - 1);
                        }
                    }
                }

                // NDOG: current open vs previous close
                if (ShowNDOG && MaxNDOG > 0)
                {
                    double top = Math.Max(yesterdayClose, todayOpen);
                    double btm = Math.Min(yesterdayClose, todayOpen);
                    double mid = (top + btm) / 2.0;

                    if (Math.Abs(top - btm) > 0)
                    {
                        var gap = new GapZone
                        {
                            Top = top, Btm = btm, Mid = mid,
                            StartBar = index - 1,
                            GapEndBar = index,      // Pine cuDOi
                            IsNWOG = false,
                            ObjectBaseName = NextName("NDOG")
                        };
                        _ndogZones.Insert(0, gap);

                        gap.Box = Chart.DrawRectangle(gap.ObjectBaseName + "_bx", index - 1, top, index, btm,
                            Color.FromArgb(89, NdogBoxColor.R, NdogBoxColor.G, NdogBoxColor.B));
                        gap.Line = Chart.DrawTrendLine(gap.ObjectBaseName + "_ln", index, mid, index, mid,
                            Color.FromArgb(204, NdogLineColor.R, NdogLineColor.G, NdogLineColor.B), 1, LineStyle.Dots);

                        while (_ndogZones.Count > MaxNDOG)
                        {
                            var old = _ndogZones[_ndogZones.Count - 1];
                            Chart.RemoveObject(old.ObjectBaseName + "_bx");
                            Chart.RemoveObject(old.ObjectBaseName + "_ln");
                            _ndogZones.RemoveAt(_ndogZones.Count - 1);
                        }
                    }
                }
            }

            _prevDayOfWeek = dow;
        }

        // =====================================================================
        // KILLZONES
        // =====================================================================

        private void DrawKillzones(int index)
        {
            ResolveTimeZones();

            // Bars.OpenTimes are UTC; convert to each exchange's local time so DST is handled
            // automatically (matches Pine's timezone-aware input.session()).
            DateTime utcBar = DateTime.SpecifyKind(Bars.OpenTimes[index], DateTimeKind.Utc);

            // Full-height bands (emulates Pine bgcolor); alpha 18 ≈ Pine's 93% transparency.
            UpdateKzBand(_kzNY, ShowNY && InSessionTz(utcBar, _tzNewYork, 7, 0, 9, 0),
                index, Color.FromArgb(18, NYColor.R, NYColor.G, NYColor.B));
            UpdateKzBand(_kzLO, ShowLDNO && InSessionTz(utcBar, _tzLondon, 7, 0, 10, 0),
                index, Color.FromArgb(18, LondonOpenColor.R, LondonOpenColor.G, LondonOpenColor.B));
            UpdateKzBand(_kzLC, ShowLDNC && InSessionTz(utcBar, _tzLondon, 15, 0, 17, 0),
                index, Color.FromArgb(18, LondonCloseColor.R, LondonCloseColor.G, LondonCloseColor.B));
            UpdateKzBand(_kzAS, ShowAsian && InSessionTz(utcBar, _tzTokyo, 10, 0, 14, 0),
                index, Color.FromArgb(18, AsianColor.R, AsianColor.G, AsianColor.B));
        }

        private void UpdateKzBand(KzBand band, bool inSession, int index, Color css)
        {
            if (inSession)
            {
                if (band.Start < 0)
                {
                    band.Start = index;
                    string name = NextName("KZ");
                    band.Rect = Chart.DrawRectangle(name, index, KzTop, index + 1, KzBtm, css);
                    band.Rect.IsFilled = true;
                    band.Rect.Color = css;
                    // A finished band keeps its rectangle but drops the handle, so this registry is
                    // the only thing that can ever reclaim it.
                    TrackMarker(_kzObjects, name);
                }
                else
                {
                    SetRect(band.Rect, band.Start, KzTop, index + 1, KzBtm);
                }
            }
            else
            {
                band.Start = -1;
                band.Rect = null;
            }
        }

        private void ResolveTimeZones()
        {
            if (_tzResolved) return;
            _tzResolved = true;
            _tzNewYork = FindTimeZone("America/New_York", "Eastern Standard Time");
            _tzLondon = FindTimeZone("Europe/London", "GMT Standard Time");
            _tzTokyo = FindTimeZone("Asia/Tokyo", "Tokyo Standard Time");
        }

        private static TimeZoneInfo FindTimeZone(string ianaId, string windowsId)
        {
            try { return TimeZoneInfo.FindSystemTimeZoneById(ianaId); }
            catch
            {
                try { return TimeZoneInfo.FindSystemTimeZoneById(windowsId); }
                catch { return null; }
            }
        }

        private bool InSessionTz(DateTime utcBar, TimeZoneInfo tz, int sh, int sm, int eh, int em)
        {
            if (tz == null) return false;
            DateTime local = TimeZoneInfo.ConvertTimeFromUtc(utcBar, tz);
            return IsInSession(local, sh, sm, eh, em);
        }

        // =====================================================================
        // DISPLACEMENT
        // =====================================================================

        private void DrawDisplacement(int index)
        {
            double cl = Bars.ClosePrices[index];
            double op = Bars.OpenPrices[index];
            double hi = Bars.HighPrices[index];
            double lo = Bars.LowPrices[index];
            double body = Math.Abs(cl - op);
            double mx = Math.Max(cl, op);
            double mn = Math.Min(cl, op);
            double meanBody = MeanBody(index, MSLength);

            bool largeBody = body > meanBody
                && (hi - mx < body * BodyPercent)
                && (mn - lo < body * BodyPercent);

            if (largeBody && cl > op)
            {
                string name = "ICT_Disp_Up_" + index;
                Chart.DrawIcon(name, ChartIconType.UpTriangle, index, lo, DisplacementUpColor);
                TrackMarker(_dispObjects, name);
            }
            else if (largeBody && cl < op)
            {
                string name = "ICT_Disp_Dn_" + index;
                Chart.DrawIcon(name, ChartIconType.DownTriangle, index, hi, DisplacementDownColor);
                TrackMarker(_dispObjects, name);
            }
        }

        // =====================================================================
        // FIBONACCI
        // =====================================================================

        // Anchors a fib between the last two objects of the selected source, mirroring the Pine
        // module: a diagonal across the move, then 0/0.236/0.382/0.5/0.618/0.786/1.0 retracements
        // plus a 1.618 extension drawn to the right of the right-most anchor.
        private void DrawFibonacci(int index)
        {
            // Runs on every tick of the live bar. All fib object names are stable, so redrawing
            // updates them in place -- the objects are only torn down when the source stops
            // resolving. Removing them unconditionally here meant ~18 destroy/recreate cycles per
            // tick, which is what Pine avoids by holding its levels as persistent `var line`s.
            double x1 = 0, y1 = 0, x2 = 0, y2 = 0;
            bool ok = false;

            switch (FibSource)
            {
                case FibOption.FVG:
                    if (_bullFVGs.Count > 0 && _bearFVGs.Count > 0)
                    {
                        var p = _bullFVGs[0]; var q = _bearFVGs[0];
                        BoxPairFib(p.StartBar, p.EndBar, p.Top, p.Btm, q.StartBar, q.EndBar, q.Top, q.Btm,
                            out x1, out y1, out x2, out y2);
                        ok = true;
                    }
                    break;
                case FibOption.BPR:
                    if (_bullBPRs.Count > 0 && _bearBPRs.Count > 0)
                    {
                        var p = _bullBPRs[0]; var q = _bearBPRs[0];
                        BoxPairFib(p.StartBar, p.EndBar, p.Top, p.Btm, q.StartBar, q.EndBar, q.Top, q.Btm,
                            out x1, out y1, out x2, out y2);
                        ok = true;
                    }
                    break;
                case FibOption.NWOG:
                    if (_nwogZones.Count > 1)
                    {
                        var p = _nwogZones[0]; var q = _nwogZones[1];
                        BoxPairFib(p.StartBar, p.GapEndBar, p.Top, p.Btm, q.StartBar, q.GapEndBar, q.Top, q.Btm,
                            out x1, out y1, out x2, out y2);
                        ok = true;
                    }
                    break;
                case FibOption.OB:
                    // Pine pairs the most-recent bull OB with the most-recent bear OB (not the two
                    // most-recent regardless of side). Active OBs collapse to their line level.
                    if (_bullishOBs.Count > 0 && _bearishOBs.Count > 0)
                    {
                        var a = _bullishOBs[0]; var b = _bearishOBs[0];
                        double aT = a.Breaker ? a.Top : a.Btm;
                        double aB = a.Btm;
                        double bT = b.Top;
                        double bB = b.Breaker ? b.Btm : b.Top;
                        LeftPairFib(a.BarIndex, aT, aB, b.BarIndex, bT, bB,
                            out x1, out y1, out x2, out y2);
                        ok = true;
                    }
                    break;
                case FibOption.Liq:
                    if (_buysideLiq.Count > 0 && _sellsideLiq.Count > 0)
                    {
                        var a = _buysideLiq[0]; var b = _sellsideLiq[0];
                        // Pine anchors liquidity fibs at the zone's line price (yT == yB)
                        LeftPairFib(a.StartBar, a.LinePrice, a.LinePrice, b.StartBar, b.LinePrice, b.LinePrice,
                            out x1, out y1, out x2, out y2);
                        ok = true;
                    }
                    break;
                case FibOption.VI:
                    if (_viZones.Count > 1)
                    {
                        var a = _viZones[1]; var b = _viZones[0]; // older, newer
                        double aLo = Math.Min(a.Line1Price, a.Line2Price);
                        double aHi = Math.Max(a.Line1Price, a.Line2Price);
                        double bLo = Math.Min(b.Line1Price, b.Line2Price);
                        double bHi = Math.Max(b.Line1Price, b.Line2Price);
                        bool aBt = bLo > aLo;
                        // Pine anchors at math.max over BOTH of the zone's line x1's; its l1 sits at
                        // n-1 and l2 at n, so the anchor is n. StartBar holds l1's bar (n-1), hence +1.
                        x1 = a.StartBar + 1;
                        x2 = b.StartBar + 1;
                        y1 = aBt ? aLo : aHi;
                        y2 = aBt ? bHi : bLo;
                        ok = true;
                    }
                    break;
            }

            if (!ok) { ClearFibObjects(); return; }

            int last = Bars.ClosePrices.Count - 1;
            int rt = (int)Math.Max(x1, x2);
            double zero = rt == (int)x1 ? y1 : y2;
            double one = rt == (int)x1 ? y2 : y1;
            double df = one - zero;
            // A zero or NaN range would collapse all eight levels onto one line, or push NaN
            // coordinates into Chart.DrawTrendLine. Zone geometry can be degenerate when the two
            // anchors share a price, so bail rather than draw garbage.
            if (double.IsNaN(df) || df == 0) { ClearFibObjects(); return; }
            int plus = FibExtend ? Math.Max(50, last - rt + 50) : 50;

            // Same stable name set every time, so repopulate the registry rather than growing it.
            _fibObjects.Clear();

            // Diagonal (dashed) across the move + vertical projection (dotted) at the right anchor
            FibLine("diag", (int)x1, y1, (int)x2, y2, FibSilverFaint, LineStyle.Lines);
            FibLine("vert", rt, zero, rt, zero + df * 1.618, FibSilverFaint, LineStyle.Dots);

            // Levels (label : multiplier of df from the 0 anchor)
            FibLevel("0",    rt, zero,              plus, FibSilver, "0");
            FibLevel("0236", rt, zero + df * 0.236, plus, FibOrange, "0.236");
            FibLevel("0382", rt, zero + df * 0.382, plus, FibYellow, "0.382");
            FibLevel("0500", rt, zero + df * 0.500, plus, FibGreen,  "0.5");
            FibLevel("0618", rt, zero + df * 0.618, plus, FibYellow, "0.618");
            FibLevel("0786", rt, zero + df * 0.786, plus, FibOrange, "0.786");
            FibLevel("1",    rt, one,               plus, FibSilver, "1");
            FibLevel("1618", rt, zero + df * 1.618, plus, FibYellow, "1.618");
            _fibDrawn = true;
        }

        // Tear the fib set down once, when the source stops resolving (no anchors, or a degenerate
        // range). Guarded so a chart with Fibonacci off does not issue removals every tick.
        private void ClearFibObjects()
        {
            if (!_fibDrawn) return;
            foreach (var n in _fibObjects)
                Chart.RemoveObject(n);
            _fibObjects.Clear();
            _fibDrawn = false;
        }

        // FVG / BPR / NWOG: two boxes, diagonal from left-most box's far corner to right-most box's.
        private void BoxPairFib(int pL, int pR, double pT, double pB, int qL, int qR, double qT, double qB,
            out double x1, out double y1, out double x2, out double y2)
        {
            bool qFirst = pL > qL;      // q is the left-most object
            bool pHigher = pT > qT;     // p sits above q
            x1 = qFirst ? qL : pL;
            x2 = qFirst ? pR : qR;
            y1 = qFirst ? (pHigher ? qB : qT) : (pHigher ? pT : pB);
            y2 = qFirst ? (pHigher ? pT : pB) : (pHigher ? qB : qT);
        }

        // OB / Liq: two objects referenced by their left edge only.
        private void LeftPairFib(int xA, double yAT, double yAB, int xB, double yBT, double yBB,
            out double x1, out double y1, out double x2, out double y2)
        {
            bool aFirst = xB > xA;          // a is the left-most object
            bool aLower = yAB < yBB;        // a's bottom is lower than b's
            x1 = aFirst ? xA : xB;
            x2 = aFirst ? xB : xA;
            y1 = aFirst ? (aLower ? yAB : yAT) : (aLower ? yBT : yBB);
            y2 = aFirst ? (aLower ? yBT : yBB) : (aLower ? yAB : yAT);
        }

        // Stable fib object names (Pine uses persistent `var line`s). Redrawing with the same name
        // updates in place, so the object counter no longer grows once per live-bar tick.
        private void FibLine(string suffix, int x1, double y1, int x2, double y2, Color css, LineStyle style)
        {
            string name = "ICT_FIB_" + suffix;
            Chart.DrawTrendLine(name, x1, y1, x2, y2, css, 1, style);
            _fibObjects.Add(name);
        }

        private void FibLevel(string suffix, int rt, double price, int plus, Color css, string label)
        {
            FibLine(suffix, rt, price, rt + plus, price, css, LineStyle.Solid);
            string txt = "ICT_FIB_T" + suffix;
            StyledText(txt, label, rt + plus, price, css);
            _fibObjects.Add(txt);
        }

        // =====================================================================
        // HELPER METHODS
        // =====================================================================

        #region Helpers

        private double? PivotHigh(int index, int leftBars, int rightBars)
        {
            if (index - leftBars - rightBars < 0) return null;

            int pivotBar = index - rightBars;
            double pivotValue = Bars.HighPrices[pivotBar];

            for (int i = pivotBar - leftBars; i < pivotBar; i++)
                if (Bars.HighPrices[i] >= pivotValue) return null;

            for (int i = pivotBar + 1; i <= index; i++)
                if (Bars.HighPrices[i] > pivotValue) return null;

            return pivotValue;
        }

        private double? PivotLow(int index, int leftBars, int rightBars)
        {
            if (index - leftBars - rightBars < 0) return null;

            int pivotBar = index - rightBars;
            double pivotValue = Bars.LowPrices[pivotBar];

            for (int i = pivotBar - leftBars; i < pivotBar; i++)
                if (Bars.LowPrices[i] <= pivotValue) return null;

            for (int i = pivotBar + 1; i <= index; i++)
                if (Bars.LowPrices[i] < pivotValue) return null;

            return pivotValue;
        }

        private double HighestHigh(int index, int period)
        {
            double highest = double.MinValue;
            for (int i = index - period + 1; i <= index; i++)
            {
                if (i >= 0 && Bars.HighPrices[i] > highest)
                    highest = Bars.HighPrices[i];
            }
            return highest;
        }

        private double LowestLow(int index, int period)
        {
            double lowest = double.MaxValue;
            for (int i = index - period + 1; i <= index; i++)
            {
                if (i >= 0 && Bars.LowPrices[i] < lowest)
                    lowest = Bars.LowPrices[i];
            }
            return lowest;
        }

        private double MeanBody(int index, int period)
        {
            double sum = 0;
            int count = 0;
            for (int i = index; i > index - period && i >= 0; i--)
            {
                sum += Math.Abs(Bars.ClosePrices[i] - Bars.OpenPrices[i]);
                count++;
            }
            // NaN until the window is full, matching Pine's ta.sma (na during warmup). The `i >= 0`
            // clamp above means the first `period-1` bars only ever accumulate a partial window;
            // averaging that gave an artificially small mean, so early bars reported large bodies
            // Pine would not. Callers test `body > meanBody`, which is false against NaN -- the
            // same suppression Pine gets from na.
            return count == period ? sum / count : double.NaN;
        }

        private bool IsInSession(DateTime time, int startHour, int startMin, int endHour, int endMin)
        {
            int barMinutes = time.Hour * 60 + time.Minute;
            int startMinutes = startHour * 60 + startMin;
            int endMinutes = endHour * 60 + endMin;

            if (startMinutes < endMinutes)
                return barMinutes >= startMinutes && barMinutes < endMinutes;
            else
                return barMinutes >= startMinutes || barMinutes < endMinutes;
        }

        private string NextName(string prefix)
        {
            _objectCounter++;
            return "ICT_" + prefix + "_" + _objectCounter;
        }

        // Consistent, compact label styling so the chart stays scannable. Alignment offsets the
        // text off its anchor line (Pine label_up/label_down); size/bold are user-controllable and
        // the global "Show Text Labels" toggle suppresses all text for a clean chart.
        private ChartText StyledText(string name, string text, int barIndex, double y, Color color,
            VerticalAlignment valign = VerticalAlignment.Center,
            HorizontalAlignment halign = HorizontalAlignment.Center,
            bool bold = false)
        {
            // No removal here: ShowLabels cannot change without cTrader reloading the indicator
            // (parameter edits re-run Initialize against a clean chart), so there is never a stale
            // label to shed. Removing unconditionally cost one RemoveObject per label per tick --
            // on the live bar that is every fib level and OB label, every tick, for nothing.
            if (!ShowLabels)
                return null;
            var t = Chart.DrawText(name, text, barIndex, y, color);
            t.FontSize = LabelSize;
            t.VerticalAlignment = valign;
            t.HorizontalAlignment = halign;
            t.IsBold = bold;
            return t;
        }

        // Draw (or update) a zone's fill + border rects. Draw-by-name is idempotent in cTrader, so
        // this doubles as the restyle path — no remove-then-recreate. Fill is always drawn BEFORE
        // the border because paint order is creation order (cTrader has no z-index).
        private void DrawZoneBox(ZoneBox z, Color c, int fillAlpha, int borderAlpha, LineStyle borderStyle)
        {
            z.Fill = Chart.DrawRectangle(z.ObjectBaseName, z.StartBar, z.Top, z.EndBar, z.Btm,
                Color.FromArgb(fillAlpha, c.R, c.G, c.B));
            z.Fill.IsFilled = true;
            z.Fill.Color = Color.FromArgb(fillAlpha, c.R, c.G, c.B);

            z.Border = Chart.DrawRectangle(z.ObjectBaseName + "_bd", z.StartBar, z.Top, z.EndBar, z.Btm,
                Color.FromArgb(borderAlpha, c.R, c.G, c.B));
            z.Border.IsFilled = false;
            z.Border.Color = Color.FromArgb(borderAlpha, c.R, c.G, c.B);
            z.Border.LineStyle = borderStyle;
        }

        // Active zone at the user's opacity; broken zones derive from the same params so the
        // active > broken hierarchy survives any tuning.
        private void DrawActiveZone(ZoneBox z, Color c) =>
            DrawZoneBox(z, c, ZoneFillOpacity, ZoneBorderOpacity, LineStyle.Solid);

        private void DrawBrokenZone(ZoneBox z, Color breakC) =>
            DrawZoneBox(z, breakC, ZoneFillOpacity / 3, ZoneBorderOpacity / 2, LineStyle.Dots);

        private void SetZoneRects(ZoneBox z)
        {
            SetRect(z.Fill, z.StartBar, z.Top, z.EndBar, z.Btm);
            SetRect(z.Border, z.StartBar, z.Top, z.EndBar, z.Btm);
        }

        private void SetZoneBorderStyle(ZoneBox z, LineStyle style)
        {
            if (z.Border != null)
                z.Border.LineStyle = style;
        }

        private void RemoveZoneBox(ZoneBox z)
        {
            Chart.RemoveObject(z.ObjectBaseName);
            Chart.RemoveObject(z.ObjectBaseName + "_bd");
            Chart.RemoveObject(z.ObjectBaseName + "_zt");
        }

        // "FVG"/"IFVG"/"BPR" text tag inside a zone so boxes aren't anonymous (Pine box text).
        private void DrawZoneLabel(string baseName, string text, int bar, double y, Color c)
        {
            if (ShowZoneLabels)
                StyledText(baseName + "_zt", text, bar, y, Color.FromArgb(200, c.R, c.G, c.B),
                    VerticalAlignment.Top, HorizontalAlignment.Left);
        }

        private void ClearMSObjects()
        {
            foreach (var name in _msObjects)
                Chart.RemoveObject(name);
            _msObjects.Clear();
        }

        private void RemoveLiqObjects(LiqZone liq)
        {
            Chart.RemoveObject(liq.ObjectBaseName + "_bx");
            Chart.RemoveObject(liq.ObjectBaseName + "_ln");
            Chart.RemoveObject(liq.ObjectBaseName + "_txt");
        }

        // Bar index -> open time, clamped to the loaded range at BOTH ends. The right-hand
        // coordinate previously clamped only the upper bound, so a negative index would throw;
        // zone geometry is derived from bar arithmetic that can legitimately go negative near the
        // start of history.
        private DateTime BarTime(int index)
        {
            int last = Bars.ClosePrices.Count - 1;
            return Bars.OpenTimes[Math.Max(0, Math.Min(index, last))];
        }

        // Update objects via their cached handle (no Chart.FindObject lookup in hot loops).
        private void SetRect(ChartRectangle obj, int left, double top, int right, double btm)
        {
            if (obj == null) return;
            obj.Time1 = BarTime(left);
            obj.Time2 = BarTime(right);
            obj.Y1 = top;
            obj.Y2 = btm;
        }

        private void SetLine(ChartTrendLine obj, int x1, double y1, int x2, double y2)
        {
            if (obj == null) return;
            obj.Time1 = BarTime(x1);
            obj.Time2 = BarTime(x2);
            obj.Y1 = y1;
            obj.Y2 = y2;
        }

        #endregion
    }
}