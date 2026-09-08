#!/usr/bin/env python3
"""Run canonical C# logic with a small in-memory cTrader boundary (no NuGet/test framework).

Requires Python 3 and a .NET SDK; targets net6.0 and allows a newer runtime. This checks
closed-bar scheduling and draw calls, not cTrader rendering, ATR, or host lifecycle.
"""
from pathlib import Path
import subprocess
import tempfile

ROOT = Path(__file__).resolve().parents[1]

SHIM = r'''
using System;
using System.Collections.Generic;
namespace cAlgo.API {
 [AttributeUsage(AttributeTargets.Class)] public class IndicatorAttribute : Attribute {
  public bool IsOverlay {get;set;} public bool AutoRescale {get;set;} public AccessRights AccessRights {get;set;}
 }
 [AttributeUsage(AttributeTargets.Property)] public class ParameterAttribute : Attribute {
  public ParameterAttribute(string name) {} public object DefaultValue {get;set;}
  public double MinValue {get;set;} public double MaxValue {get;set;} public double Step {get;set;} public string Group {get;set;}
 }
 public enum AccessRights {None} public enum MovingAverageType {WilderSmoothing}
 public enum LineStyle {Solid, Lines, Dots} public enum ChartIconType {UpTriangle, DownTriangle}
 public enum VerticalAlignment {Top, Bottom, Center} public enum HorizontalAlignment {Left, Right, Center}
 public struct Color { public int R,G,B; public static Color FromArgb(int a,int r,int g,int b)=>new Color {R=r,G=g,B=b}; }
 public class ChartRectangle { public bool IsFilled; public Color Color; public LineStyle LineStyle; public DateTime Time1,Time2; public double Y1,Y2; }
 public class ChartTrendLine { public DateTime Time1,Time2; public double Y1,Y2; }
 public class ChartText { public int FontSize; public bool IsBold; public VerticalAlignment VerticalAlignment; public HorizontalAlignment HorizontalAlignment; }
 public class TestChart {
  public int Draws, Removes; public Dictionary<string,object> Objects = new();
  public List<(string Name,int Right,double Price)> Lines = new();
  T Put<T>(string name,T obj) { Draws++; Objects[name]=obj; return obj; }
  public ChartRectangle DrawRectangle(string n,int l,double t,int r,double b,Color c)=>Put(n,new ChartRectangle());
  public ChartTrendLine DrawTrendLine(string n,int l,double y,int r,double z,Color c,int width=1,LineStyle style=LineStyle.Solid) {
   Lines.Add((n,r,z)); return Put(n,new ChartTrendLine());
  }
  public ChartText DrawText(string n,string text,int bar,double y,Color c)=>Put(n,new ChartText());
  public void DrawIcon(string n,ChartIconType type,int bar,double y,Color c)=>Put(n,new object());
  public void RemoveObject(string n) { Removes++; Objects.Remove(n); }
 }
 public class TestBars {
  public List<double> OpenPrices=new(), ClosePrices=new(), HighPrices=new(), LowPrices=new();
  public List<DateTime> OpenTimes=new();
  public void Add(DateTime time,double op,double cl,double hi,double lo) {
   OpenTimes.Add(time); OpenPrices.Add(op); ClosePrices.Add(cl); HighPrices.Add(hi); LowPrices.Add(lo);
  }
 }
 public abstract class Indicator {
  public TestBars Bars=new(); public TestChart Chart=new(); public TestIndicators Indicators=new();
  protected abstract void Initialize(); public abstract void Calculate(int index);
 }
 public class TestIndicators {
  public cAlgo.API.Indicators.AverageTrueRange AverageTrueRange(int p,MovingAverageType t)=>new();
 }
}
namespace cAlgo.API.Indicators {
 public class AverageTrueRange { public TestSeries Result=new(); }
 public class TestSeries { public double this[int i]=>double.NaN; }
}
namespace cAlgo.API.Internals {}
'''

CHECKS = r'''
using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using cAlgo.API;
using cAlgo.Indicators;
class Checks {
 const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
 static void Check(bool ok,string why) { if(!ok) throw new Exception(why); }
 static object Get(ICTConcepts x,string name)=>typeof(ICTConcepts).GetField(name,Hidden).GetValue(x);
 static void Call(ICTConcepts x,string name,params object[] args)=>typeof(ICTConcepts).GetMethod(name,Hidden).Invoke(x,args);
 static ICTConcepts New() {
  var x=new ICTConcepts();
  foreach(var p in typeof(ICTConcepts).GetProperties()) {
   var a=p.GetCustomAttribute<ParameterAttribute>();
   if(a!=null && p.PropertyType!=typeof(Color)) p.SetValue(x,a.DefaultValue);
  }
  x.ShowMS=x.ShowLiquidity=x.ShowOB=x.ShowFVG=x.ShowBPR=x.ShowVI=x.ShowKZ=x.ShowDisplacement=false;
  x.ShowNWOG=x.ShowNDOG=false; x.FibSource=ICTConcepts.FibOption.None;
  Call(x,"Initialize"); return x;
 }
 static void Seed(ICTConcepts x) {
  var start=new DateTime(2026,9,4,12,0,0); // Friday
  for(int i=0;i<5;i++) x.Bars.Add(start.AddHours(i),100,100,101,99);
  x.Bars.Add(new DateTime(2026,9,7),110,110,111,109); // Monday
  x.Bars.Add(new DateTime(2026,9,7,1,0,0),110,110,111,109); // forming
 }
 static void Warmup() {
  foreach(bool enabled in new[]{false,true}) {
   var x=New(); x.OBLength=100; x.ShowOB=enabled; x.ShowNWOG=x.ShowNDOG=true; Seed(x);
   for(int i=0;i<x.Bars.ClosePrices.Count;i++) x.Calculate(i);
   var gaps=(IList)Get(x,"_nwogZones");
   Check(gaps.Count==1,"Friday tracking must survive a long OB warmup, including disabled OBs");
   Check((double)gaps[0].GetType().GetField("Top").GetValue(gaps[0])==110,"Monday gap top");
   Check((double)gaps[0].GetType().GetField("Btm").GetValue(gaps[0])==100,"Friday gap bottom");
   Check((int)Get(x,"_lastCalcIndex")==5,"Only confirmed bars may be processed");
   int draws=x.Chart.Draws; x.Calculate(6);
   Check(x.Chart.Draws==draws && gaps.Count==1,"Repeated ticks must not duplicate confirmed-bar events");
   x.Calculate(2); Check((int)Get(x,"_lastCalcIndex")==5,"Old callbacks must not rewind state");
  }
  var d=New(); d.ShowDisplacement=true; d.OBLength=100;
  for(int i=0;i<5;i++) d.Bars.Add(new DateTime(2026,9,4).AddHours(i),100,101,101,100);
  d.Bars.Add(new DateTime(2026,9,4,5,0,0),100,110,110,100);
  d.Calculate(5); Check(d.Chart.Draws==0,"Forming displacement must not draw");
  d.Bars.Add(new DateTime(2026,9,4,6,0,0),110,110,111,109); d.Calculate(6);
  Check(d.Chart.Objects.ContainsKey("ICT_Disp_Up_5"),"Displacement must use its own body warmup");
  foreach(var mode in new[]{ICTConcepts.ModeOption.Present,ICTConcepts.ModeOption.Historical}) {
   var f=New(); f.Mode=mode; f.MSLength=3; f.OBLength=100;
   f.ShowOB=f.ShowMS=f.ShowLiquidity=f.ShowFVG=f.ShowVI=f.ShowKZ=true;
   for(int i=0;i<4;i++) f.Bars.Add(new DateTime(2026,9,4).AddHours(i),100,101,101,100);
   f.Bars.Add(new DateTime(2026,9,4,4,0,0),100,110,110,100);
   f.Bars.Add(new DateTime(2026,9,4,5,0,0),112,113,113,112);
   f.Calculate(5); Check(((IList)Get(f,"_bullFVGs")).Count==0,"Forming FVG must not commit");
   f.Bars.Add(new DateTime(2026,9,4,6,0,0),113,114,114,113); f.Calculate(6);
   Check(((IList)Get(f,"_bullFVGs")).Count==1,"FVG must form before OB warmup in "+mode);
  }
 }
 static object Zone(ICTConcepts x,string field,int start,int end,double top,double btm) {
  var list=(IList)Get(x,field); var type=list.GetType().GetGenericArguments()[0]; var z=Activator.CreateInstance(type);
  foreach(var (key,value) in new (string,object)[]{("StartBar",start),("EndBar",end),("Top",top),("Btm",btm)})
   type.GetField(key).SetValue(z,value);
  list.Add(z); return z;
 }
 static void Fib() {
  var x=New(); x.MSLength=x.OBLength=3; Seed(x); x.FibSource=ICTConcepts.FibOption.FVG; x.FibExtend=false;
  var bull=Zone(x,"_bullFVGs",1,3,105,100); var bear=Zone(x,"_bearFVGs",4,6,120,115);
  x.Calculate(6); Check(x.Chart.Draws==18,"Initial Fibonacci needs 10 lines and 8 labels");
  Check(x.Chart.Lines.Single(l=>l.Name=="ICT_FIB_0")==("ICT_FIB_0",56,120),"Initial zero anchor/projection");
  for(int i=0;i<100;i++) x.Calculate(6);
  Check(x.Chart.Draws==18,"Unchanged live ticks must not redraw Fibonacci");
  x.Bars.Add(new DateTime(2026,9,7,2,0,0),110,110,111,109); x.Calculate(7);
  Check(x.Chart.Draws==18,"Fixed Fibonacci should not redraw just because a bar opens");
  x.FibExtend=true; x.Calculate(7);
  Check(x.Chart.Draws==36 && x.Chart.Lines.Last().Right==57,"Extended projection must track the last bar");
  bear.GetType().GetField("Top").SetValue(bear,125.0); x.Calculate(7);
  Check(x.Chart.Draws==54,"Changed anchor price must redraw");
  bear.GetType().GetField("EndBar").SetValue(bear,8); x.Calculate(7);
  Check(x.Chart.Draws==72,"Changed anchor time must redraw");
  var list=(IList)Get(x,"_bearFVGs"); list.Clear(); x.Calculate(7); x.Calculate(7);
  Check(x.Chart.Removes==18 && x.Chart.Objects.Count==0,"Missing source must clear exactly once");
  list.Add(bear); x.Calculate(7); Check(x.Chart.Draws==90,"Same geometry must redraw after cleanup");
  bear.GetType().GetField("Top").SetValue(bear,105.0);
  bear.GetType().GetField("Btm").SetValue(bear,105.0);
  bull.GetType().GetField("Btm").SetValue(bull,105.0);
  x.Calculate(7); x.Calculate(7);
  Check(x.Chart.Removes==36,"Zero-range source clears exactly once");
  bear.GetType().GetField("Top").SetValue(bear,double.NaN); x.Calculate(7);
  Check(x.Chart.Draws==90 && x.Chart.Removes==36,"NaN source stays cleared");
  bear.GetType().GetField("Top").SetValue(bear,125.0); x.Calculate(7);
  x.FibSource=ICTConcepts.FibOption.None; x.Calculate(7); x.Calculate(7);
  Check(x.Chart.Removes==54 && x.Chart.Objects.Count==0,"None clears exactly once");
 }
 static int Main() {
  int failed=0;
  foreach(var (name,run) in new (string,Action)[]{("warmup/closed bars",Warmup),("Fibonacci lifecycle",Fib)}) {
   try { run(); Console.WriteLine("PASS "+name); }
   catch(Exception e) { failed++; Console.WriteLine("FAIL "+name+": "+e.GetBaseException().Message); }
  }
  return failed==0 ? 0 : 1;
 }
}
'''

with tempfile.TemporaryDirectory(prefix="ict-regression-") as directory:
    temp = Path(directory)
    (temp / "Checks.csproj").write_text(
        '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType>'
        '<TargetFramework>net6.0</TargetFramework><RollForward>Major</RollForward>'
        '<CheckEolTargetFramework>false</CheckEolTargetFramework>'
        '</PropertyGroup></Project>')
    (temp / "Indicator.cs").write_text((ROOT / "ICTConcepts_v3.algo.cs").read_text())
    (temp / "Shim.cs").write_text(SHIM)
    (temp / "Checks.cs").write_text(CHECKS)
    result = subprocess.run(["dotnet", "run", "--project", str(temp / "Checks.csproj"), "--verbosity", "quiet"])
    raise SystemExit(result.returncode)
