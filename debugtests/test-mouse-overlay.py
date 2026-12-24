#!/usr/bin/env python3
"""Runs the REAL ReadMouseDelta (AimRig.cs) and EdgePoint (WTMouseAimPlugin.cs) against a fake Windows pointer.

    python debugtests/test-mouse-overlay.py        # needs dotnet; exit 1 on failure

Proves: a still mouse never moves the marker, also when the pointer lands a pixel off (issue #5, display scaling) or may
not reach the screen centre; without user32.dll the engine's own axis is read and it is counted once; hand movement comes through one to one, in all directions; the off-screen arrow is on the
right side and inside the screen. The pointer is a model: nothing here touches the real one.
"""
import shutil, subprocess, sys, tempfile
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
PROJ = """<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework>
<Nullable>disable</Nullable><ImplicitUsings>disable</ImplicitUsings><RollForward>Major</RollForward></PropertyGroup></Project>"""
SHIM = r"""
using System;
struct Vector2 { public float x,y; public Vector2(float a,float b){x=a;y=b;} public static Vector2 zero=>new Vector2(0,0);
  public float sqrMagnitude=>x*x+y*y; public static Vector2 operator*(Vector2 a,float k)=>new Vector2(a.x*k,a.y*k); }
static class Mathf { public static float Abs(float a)=>MathF.Abs(a); public static float Min(float a,float b)=>MathF.Min(a,b); public static float Max(float a,float b)=>MathF.Max(a,b); }
static class Input { public static float X,Y; public static float GetAxisRaw(string n)=>n=="Mouse X"?X:n=="Mouse Y"?Y:throw new ArgumentException(n); }
static class SystemInfo { public static string operatingSystem="test"; }
static class UsageStats { public static int N; public static void Caught(Exception e)=>N++; }
static class WTMouseAimPlugin { public static class Log { public static void LogWarning(string s){} } }
static class P {
  static bool _noUser32, noDll;
  struct POINT { public int X,Y; } struct RECT { public int Left,Top,Right,Bottom; }
  const int SM_CXSCREEN=0, SM_CYSCREEN=1; const float PixelToAxis=0.1f;
  static bool _captureFresh; static POINT _origin;
  static int px,py,offX,offY; static RECT clip; static int W=2560,H=1440;
  static int Cl(int v,int a,int b)=>v<a?a:v>b?b:v;
  static void Put(int x,int y){ px=Cl(x,clip.Left,clip.Right-1); py=Cl(y,clip.Top,clip.Bottom-1); }
  static int GetSystemMetrics(int n)=>noDll?throw new DllNotFoundException("user32.dll"):n==0?W:H;
  static bool GetCursorPos(out POINT p){ p=new POINT{X=px,Y=py}; return true; }
  static bool SetCursorPos(int x,int y){ Put(x+offX,y+offY); return true; }
  static bool GetClipCursor(out RECT r){ r=clip; return true; }
//METHODS
  static int fails; static void Check(bool ok,string what){ if(!ok){ fails++; Console.WriteLine("FAIL "+what); } }
  static void Case(string name,RECT c,int ox,int oy){
    clip=c; offX=ox; offY=oy; Put(5,5); _captureFresh=true; _origin=default;
    var d=ReadMouseDelta(); Check(d.x==0&&d.y==0,name+": the first frame is not ignored");
    float sx=0,sy=0; for(int i=0;i<600;i++){ d=ReadMouseDelta(); sx+=d.x; sy+=d.y; }
    Check(sx==0&&sy==0,$"{name}: a still mouse drifts {sx:0.0},{sy:0.0} in 600 frames");
    foreach(var (mx,my) in new[]{(7,0),(-7,0),(0,7),(0,-7),(1,1)}){ sx=sy=0;
      for(int i=0;i<50;i++){ Put(px+mx,py+my); d=ReadMouseDelta(); sx+=d.x; sy+=d.y; }
      Check(MathF.Abs(sx-5*mx)<.01f&&MathF.Abs(sy+5*my)<.01f,$"{name}: moved {mx},{my} x50, read {sx:0.0},{sy:0.0}"); } }
  static int Main(){
    var all=new RECT{Left=0,Top=0,Right=2560,Bottom=1440};
    Case("plain",all,0,0); Case("lands 1 px left",all,-1,0); Case("lands off both ways",all,1,-1);
    Case("confined to a left monitor",new RECT{Left=-1920,Top=0,Right=0,Bottom=1080},0,0);
    Case("confined up to the centre",new RECT{Left=0,Top=0,Right=1281,Bottom=1440},0,0);
    foreach(var (x,y,sx,sy) in new[]{(1f,0f,1,0),(-1f,0f,-1,0),(0f,1f,0,1),(0f,-1f,0,-1),(3f,2f,1,1),(-.001f,-5f,0,-1),(0f,0f,0,1)}){
      var e=EdgePoint(new Vector2(x,y),1920,1080,40); float dx=e.x-960,dy=e.y-540;
      Check(e.x>=39.9f&&e.x<=1880.1f&&e.y>=39.9f&&e.y<=1040.1f,$"arrow {x},{y} outside the margin: {e.x},{e.y}");
      Check(MathF.Abs(MathF.Abs(dx)-920)<.1f||MathF.Abs(MathF.Abs(dy)-500)<.1f,$"arrow {x},{y} not at an edge: {e.x},{e.y}");
      Check((sx==0||MathF.Sign(dx)==sx)&&(sy==0||MathF.Sign(dy)==sy),$"arrow {x},{y} on the wrong side: {e.x},{e.y}"); }
    Case("through ReadMouse",all,0,0); Put(px+7,py); Check(MathF.Abs(ReadMouse().x-.7f)<.001f&&!_noUser32,"with user32.dll the pointer is not used");
    noDll=true; Input.X=.7f; Input.Y=-.3f;
    for(int i=0;i<100;i++){ var d=ReadMouse(); Check(d.x==.7f&&d.y==-.3f,$"without user32.dll: read {d.x},{d.y}"); }
    Check(_noUser32&&UsageStats.N==1,$"without user32.dll: counted {UsageStats.N} times, not once");
    return fails==0?0:1; }
}
"""

def method(src, sig):
    i = src.index(sig); d = 0
    for k in range(src.index("{", i), len(src)):
        d += (src[k] == "{") - (src[k] == "}")
        if d == 0: return src[i:k + 1]

def main():
    if shutil.which("dotnet") is None: sys.exit("SKIP is not a pass: dotnet not found")
    code = method((ROOT / "AimRig.cs").read_text(encoding="utf-8"), "private static Vector2 ReadMouseDelta(") + "\n" + \
           method((ROOT / "AimRig.cs").read_text(encoding="utf-8"), "private static Vector2 ReadMouse()") + "\n" + \
           method((ROOT / "WTMouseAimPlugin.cs").read_text(encoding="utf-8"), "private static Vector2 EdgePoint(")
    with tempfile.TemporaryDirectory(ignore_cleanup_errors=True) as d:
        (Path(d) / "mo.csproj").write_text(PROJ, encoding="utf-8")
        (Path(d) / "Program.cs").write_text(SHIM.replace("//METHODS", code), encoding="utf-8")
        r = subprocess.run(["dotnet", "run", "--project", d, "-v", "quiet", "--nologo"], capture_output=True, text=True)
    print((r.stdout + r.stderr).strip()[-4000:]); print("ok  mouse and overlay" if r.returncode == 0 else "FAILED")
    return r.returncode

if __name__ == "__main__": sys.exit(main())
