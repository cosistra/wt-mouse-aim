#!/usr/bin/env python3
"""Flies the REAL LiftVector method (LiftVectorLaw, backlog #82), cut out of ChaseController.cs, in a small closed loop.

    python debugtests/test-lift-vector.py        # needs dotnet; exit 1 on failure

What it proves: the C# has the right signs, never parks with the target below the nose, and hands over cleanly between
upright and rolled over. What it does NOT prove: anything about a real airframe. The plant is a rate-lag point mass fitted
on Fighter1; the pitch, yaw and roll lines around the method are copies of ApplyEvolvedLegacy's, checked by eye.
"""
import re, shutil, subprocess, sys, tempfile
from pathlib import Path

SRC = Path(__file__).resolve().parent.parent / "ChaseController.cs"
PROJ = """<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework>
<Nullable>disable</Nullable><ImplicitUsings>disable</ImplicitUsings><RollForward>Major</RollForward></PropertyGroup></Project>"""

SHIM = r"""
using System;
struct Vector3 { public float x,y,z; public Vector3(float a,float b,float c){x=a;y=b;z=c;}
  public static Vector3 up => new Vector3(0,1,0);
  public static Vector3 operator+(Vector3 a,Vector3 b)=>new Vector3(a.x+b.x,a.y+b.y,a.z+b.z);
  public static Vector3 operator-(Vector3 a,Vector3 b)=>new Vector3(a.x-b.x,a.y-b.y,a.z-b.z);
  public static Vector3 operator*(Vector3 a,float k)=>new Vector3(a.x*k,a.y*k,a.z*k);
  public static Vector3 operator/(Vector3 a,float k)=>a*(1f/k);
  public static float Dot(Vector3 a,Vector3 b)=>a.x*b.x+a.y*b.y+a.z*b.z;
  public static Vector3 Cross(Vector3 a,Vector3 b)=>new Vector3(a.y*b.z-a.z*b.y,a.z*b.x-a.x*b.z,a.x*b.y-a.y*b.x);
  public float sqrMagnitude=>Dot(this,this); public float magnitude=>MathF.Sqrt(sqrMagnitude); public Vector3 normalized=>this/magnitude; }
static class Mathf { public const float Deg2Rad=MathF.PI/180f, Rad2Deg=180f/MathF.PI;
  public static float Abs(float a)=>MathF.Abs(a); public static float Min(float a,float b)=>MathF.Min(a,b); public static float Max(float a,float b)=>MathF.Max(a,b);
  public static float Clamp(float x,float a,float b)=>x<a?a:x>b?b:x; public static float Clamp01(float x)=>Clamp(x,0,1);
  public static float Atan(float a)=>MathF.Atan(a); public static float Atan2(float a,float b)=>MathF.Atan2(a,b); public static float Tan(float a)=>MathF.Tan(a);
  public static float Acos(float a)=>MathF.Acos(a); public static float Asin(float a)=>MathF.Asin(a); public static float Sin(float a)=>MathF.Sin(a); public static float Cos(float a)=>MathF.Cos(a);
  public const float PI=MathF.PI; public static float Sqrt(float a)=>MathF.Sqrt(a);
  public static float Sign(float a)=>a>=0?1:-1;  public static float Log(float x)=>MathF.Log(x);
  public static float DeltaAngle(float a,float b){ float d=(b-a)%360f; if(d<0)d+=360f; return d>180f?d-360f:d; }
  public static float MoveTowards(float c,float t,float d)=>Abs(t-c)<=d?t:c+Sign(t-c)*d; }
class Transform { public Vector3 forward,up,right; public Vector3 TransformDirection(Vector3 l)=>right*l.x+up*l.y+forward*l.z; }
class E { public float Value; public E(float v){Value=v;} }
static class Cfg { public static E FineAngle=new E(6), AlignAngle=new E(25), MaxBankAngle=new E(72), LiftVectorPushG=new E(2), CrashProtectionSeconds=new E(2), RollLearnPeak=new E(1); }
class Law {
  bool _lvPilot,_cgOn=true,_cgRoll=true; float _radarAlt=1e6f,_rpsRatedNow=.46f,_cgDanger,_cgLevel,_cgPathHit=float.PositiveInfinity,_cgAimHit=float.PositiveInfinity; Vector3 _cgPath,_cgPathN=Vector3.up,_cgAimN=Vector3.up;
  public bool guard; public float x, tower=float.PositiveInfinity; public float side; // side: ground that falls away to the left, rad
  public float hillAt=1e9f,hill=20f*Mathf.Deg2Rad,z; // the ground: flat, then a ramp
  float Under=>_radarAlt-MathF.Max(0,(z-hillAt)*MathF.Tan(hill));
  // a tower 80 m wide and higher than any flight here stands `tower` m ahead
  public float Ray(Vector3 d,out Vector3 n){ float r=Ground(d,out n); float k=(tower-z)/d.z; if(d.z>1e-3f&&k>0&&k<r&&k<15*V&&MathF.Abs(x+d.x*k)<40){ r=k; n=new Vector3(0,0,-1); } return r; }
  float Ground(Vector3 d,out Vector3 n){ n=Vector3.up; float r=d.y<-1e-4f?-_radarAlt/d.y:float.PositiveInfinity; var m=new Vector3(0,MathF.Cos(hill),-MathF.Sin(hill)); if(side!=0){ n=new Vector3(-MathF.Sin(side),MathF.Cos(side),0); float c=Vector3.Dot(d,n); r=c<-1e-4f?_radarAlt*n.y/-c:float.PositiveInfinity; return r<15*V?r:float.PositiveInfinity; } float k=Vector3.Dot(d,m);
    if(k<-1e-4f){ float x=MathF.Max(0,(_radarAlt*m.y+(z-hillAt)*m.z)/-k); if(x<r){r=x;n=m;} } return r<15*V?r:float.PositiveInfinity; }
  bool _lvOver,_lvSteep,_lvFar; float _lvT=9f,_lvSign,_rollAuth=2f,_rollSeen=2f,_bankAns=1f,_rollHeld,_rollPk,_stickPk,_lvElPrev=-9f,_lvElRate,_lvSink,_lvLead,_aimAzRateFilt,_omegaMaxNow,_aoaRoomNow=1f,_engR=0f,_outR,_rollRateFilt,_tBankSlewed,_fbwGLimit=9f;
//METHODS
  static bool Arm(E e)=>e.Value>0;
  // --- the aircraft and the copied stick lines ---
  const float G=9.81f, Dt=1/60f; float V,p,q,y,oP,oY,rps; Transform t=new Transform(); Vector3 v; public float kp=3.3f,pmax=2.4f,tp=.35f,tq=.3f; public int lag; float iP; readonly System.Collections.Generic.Queue<(float,float,float)> dq=new();
  static Vector3 Dir(float az,float el){az*=Mathf.Deg2Rad;el*=Mathf.Deg2Rad;return new Vector3(MathF.Sin(az)*MathF.Cos(el),MathF.Sin(el),MathF.Cos(az)*MathF.Cos(el));}
  public Law(float speed,float bank){V=speed;t.forward=Dir(0,0);float b=bank*Mathf.Deg2Rad;t.right=new Vector3(MathF.Cos(b),-MathF.Sin(b),0);t.up=Vector3.Cross(t.forward,t.right);v=t.forward;_tBankSlewed=bank;}
  public float off,bank; public bool over=>_lvOver; public float nz;
  public void Step(Vector3 aim){
    if(guard){ _cgPath=v; _cgPathHit=Ray(v,out _cgPathN); _cgAimHit=Ray(aim,out _cgAimN); float h=_radarAlt; _radarAlt=Under; CrashGuard(t,aim,V,Dt); _radarAlt=h; } z+=V*v.z*Dt; x+=V*v.x*Dt;
    var l=new Vector3(Vector3.Dot(aim,t.right),Vector3.Dot(aim,t.up),Vector3.Dot(aim,t.forward)); off=Mathf.Acos(Mathf.Clamp(l.z,-1,1))*Mathf.Rad2Deg;
    float qr=V*V*.83f/(160f*160f*1.225f),qS=Mathf.Clamp(qr,.3f,1); rps=9*G/Mathf.Max(V,120f)*qS; _omegaMaxNow=_rpsRatedNow=rps; _radarAlt+=V*(v.y-v.x*MathF.Tan(side))*Dt;
    float az=Mathf.DeltaAngle(MathF.Atan2(t.forward.x,t.forward.z)*Mathf.Rad2Deg,MathF.Atan2(aim.x,aim.z)*Mathf.Rad2Deg);
    float w=Mathf.Clamp(az*Mathf.Clamp01((Mathf.Abs(az)-.5f)/1.5f)*.9f*Mathf.Deg2Rad+_aimAzRateFilt*Mathf.Deg2Rad,-rps,rps);
    LiftVector(t,l,V,Mathf.Atan(w*V/G)*Mathf.Rad2Deg,q,y,Dt,out float d,out float turn); turn+=_lvLead;
    float fb=Mathf.Clamp01(1-off/6),fg=3*(1+2.5f*fb),damp=.25f+.35f*Mathf.Clamp01(1-off/25),bt=Mathf.Clamp01((off-6)/19);
    iP=Mathf.Clamp(iP+(-l.y*.8f*fb-iP*.5f)*Dt,-.12f,.12f); float tP=-l.y*fg*qS+iP+(q-turn)*damp-turn/rps; if((!_cgRoll||_cgDanger>0)&&!_lvPilot&&t.up.y<0) tP=Mathf.Max(tP,-Mathf.Clamp01(1+2*t.up.y)); tP=Mathf.Min(tP,Mathf.Max(0,Cfg.LiftVectorPushG.Value+t.up.y)*G/V/rps);
    float tR=(Mathf.Clamp(d*Mathf.Deg2Rad,-1.5f,1.5f)-_rollRateFilt*.3f)*Mathf.Clamp((2.5f-1.1f*(1-Mathf.Clamp01((off-3)/5)))/Mathf.Max(Arm(Cfg.RollLearnPeak)?_rollSeen:_rollAuth,.5f),.3f,2f), tY=l.x*fg*(1-.65f*bt)-y*(.8f-.55f*bt);
    _rollRateFilt+=Dt/(.06f+Dt)*(p-_rollRateFilt); float s=6*Dt;
    oP=Mathf.MoveTowards(oP,Mathf.Clamp(tP,-1,1),s);_outR=Mathf.MoveTowards(_outR,Mathf.Clamp(tR,-1,1),s);oY=Mathf.MoveTowards(oY,Mathf.Clamp(tY,-1,1),s);
    float a=MathF.Atan2(-Vector3.Dot(v,t.up),Vector3.Dot(v,t.forward))*Mathf.Rad2Deg,b=MathF.Atan2(-Vector3.Dot(v,t.right),Vector3.Dot(v,t.forward))*Mathf.Rad2Deg;
    dq.Enqueue((oP,_outR,oY)); var (xP,xR,xY)=dq.Count>lag?dq.Dequeue():(0f,0f,0f);
    q+=Dt/tq*(-xP*rps-q); p+=Dt/tp*(Mathf.Clamp(kp*xR,-pmax,pmax)-p); y+=Dt*(6.25f*(12*xY-b)*Mathf.Deg2Rad-3.5f*y);
    var f=(t.forward+t.up*(q*Dt)+t.right*(y*Dt)).normalized; var u=t.up-t.forward*(q*Dt)+t.right*(p*Dt); t.forward=f;t.right=Vector3.Cross(u,f).normalized;t.up=Vector3.Cross(f,t.right);
    float Q=.83f*V*V; nz=.125e-4f*a*Q; var acc=new Vector3(0,-G,0)+t.up*(nz*G)+t.right*(.015e-4f*b*Q*G); acc=acc-v*Vector3.Dot(acc,v); v=(v+acc*(Dt/V)).normalized;
    bank=MathF.Atan2(-t.right.y,t.up.y)*Mathf.Rad2Deg; }
  static int fails; static void Check(bool ok,string what){ if(!ok){fails++;Console.WriteLine("FAIL  "+what);} }
  static (float t2,float stall,float rock,int sw,float nmin) Fly(float V,float bank,float az,float el,float dAz=0,float dEl=0,float kp=3.3f,float pmax=2.4f,float tp=.35f){
    var s=new Law(V,bank){kp=kp,pmax=pmax,tp=tp}; for(int i=0;i<(bank==0?180:20);i++) s.Step(Dir(0,0));
    int N=840; var o=new float[N]; float t2=99,lo=999,hi=-999,nmin=9; int sw=0; bool was=false;
    for(int i=0;i<N;i++){ float T=MathF.Min(i*Dt,8); s.Step(Dir(az+dAz*T,el+dEl*T)); o[i]=s.off; if(s.off<2&&t2>90)t2=i*Dt; if(s.over!=was){sw++;was=s.over;} nmin=MathF.Min(nmin,s.nz);
      if(i>N-240){lo=MathF.Min(lo,s.bank);hi=MathF.Max(hi,s.bank);} }
    int st=0; for(int i=0;i<N-60;i++) if(o[i]>6&&o[i]-o[i+60]<2) st++; return (t2,st*Dt,hi-lo,sw,nmin); }
  static int Main(){
    var law=new Law(190,0); law._omegaMaxNow=.46f; Vector3 L(float az,float el)=>Dir(az,el);
    // 1 signs: a target right of the nose rolls right, left rolls left
    foreach(var sg in new[]{1f,-1f}){ var s=new Law(190,0){_omegaMaxNow=.46f}; float b=0,d=0; for(int i=0;i<30;i++) b=s.LiftVector(s.t,L(10*sg,0),190,40*sg,0,0,Dt,out d,out _); Check(b*sg>20&&d*sg>20,$"roll sign {sg}: bank {b} err {d}"); }
    // 2 the turn's own pitch rate: g(n-1/n)/V at 60 deg, zero wings level, zero once the target is well below
    { var s=new Law(200,60){_omegaMaxNow=.46f,_aimAzRateFilt=5}; s.LiftVector(s.t,L(0,0),200,60,0,0,Dt,out _,out float w); Check(MathF.Abs(w-G*1.5f/200)<1e-3f,$"turn rate {w}");
      var z=new Law(200,0){_omegaMaxNow=.46f}; z.LiftVector(z.t,L(0,0),200,0,0,0,Dt,out _,out w); Check(MathF.Abs(w)<1e-6f,$"level turn rate {w}");
      // rolled well past the wanted bank the term must not spike (R102: 1/cos at 80 deg asked for -0.9 stick), nor hold the nose up over a low target
      float top=0; for(float b=0;b<180;b+=1){ var h=new Law(200,b){_omegaMaxNow=.46f,_aimAzRateFilt=5,_tBankSlewed=60,_lvT=-9}; h.LiftVector(h.t,L(0,0),200,60,0,0,Dt,out _,out w); top=MathF.Max(top,w); } Check(top<G*1.7f/200,$"turn rate spikes to {top}");
      var g=new Law(200,45){_omegaMaxNow=.46f,_aimAzRateFilt=5,_lvT=-9}; g.LiftVector(g.t,L(0,-10),200,45,0,0,Dt,out _,out w); Check(w<1e-6f,$"turn rate {w} over a target 10 deg below");
      g=new Law(200,60){_omegaMaxNow=.46f,_aimAzRateFilt=5}; g.LiftVector(g.t,L(0,-2.1f),200,60,0,0,Dt,out _,out w); Check(w<1e-6f,$"turn rate {w} over a target 2.1 deg below in the banked frame (1 deg in the world)"); } // R127 drift legs
    // 2b the bank target moves at 70 % of the airframe's own roll rate (0.5 rad/s: 20 deg/s, so 10 deg in 0.5 s), 120 deg/s at most (L72)
    // HeliBankLead: a slow roller leads more, both ways alike, never less than the old lead, nothing in the steady turn a moving marker needs; the response is read from a held stick
    { float Ld(float ans,float bank,float old,float rate=0)=>new Law(90,0){_bankAns=ans,_aimAzRateFilt=rate}.BankLead(old,bank,90,Dt); float slow=Ld(.5f,.8f,1),quick=Ld(1.5f,.8f,1);
      Check(slow>2*quick&&quick>1&&MathF.Abs(slow+Ld(.5f,-.8f,-1))<1e-3f&&Ld(4,.1f,5)==5,$"bank lead {slow} {quick}"); float w=G*MathF.Tan(.8f)/90*Mathf.Rad2Deg; Check(MathF.Abs(Ld(.5f,.8f,0,w))<1e-3f,"bank lead in a steady turn");
      var h=new Law(90,0){_outR=.8f,_rollRateFilt=.4f}; for(int i=0;i<300;i++) h.BankLead(0,0,90,Dt); Check(MathF.Abs(h._bankAns-.5f)<.02f,$"roll response {h._bankAns}"); h._outR=.2f; h._rollRateFilt=.8f; h.BankLead(0,0,90,Dt); Check(h._bankAns<.55f,"read from a stick coming off");
      // the heading a roll-out covers is the integral of g tan(bank)/v: 64 deg of bank, rolled out at 80 % of 0.6 rad/s after 0.3/0.6 s
      float sum=MathF.Tan(1.117f)*.5f; for(float b=0;b<1.117f;b+=.001f) sum+=MathF.Tan(b)*.001f/(.8f*.6f); float got=Ld(.6f,1.117f,0)*Mathf.Deg2Rad*90/G; Check(MathF.Abs(got-sum)<.02f,$"heading covered {got}, integral {sum}"); }
    { var s=new Law(190,0){_omegaMaxNow=.46f,_rollAuth=.5f}; for(int i=0;i<30;i++) s.LiftVector(s.t,L(20,0),190,60,0,0,Dt,out _,out _); Check(MathF.Abs(s._tBankSlewed)<11&&MathF.Abs(s._tBankSlewed)>8,$"slow roller bank target {s._tBankSlewed}");
      s=new Law(190,0){_omegaMaxNow=.46f,_rollAuth=5}; for(int i=0;i<15;i++) s.LiftVector(s.t,L(20,0),190,60,0,0,Dt,out _,out _); Check(MathF.Abs(s._tBankSlewed)>28,$"fast roller bank target {s._tBankSlewed}"); }
    // 3 bank target is continuous as the wanted lift passes through zero
    { float prev=0; bool first=true; for(float el=1;el>-6;el-=.02f){ var s=new Law(190,0){_omegaMaxNow=.46f,_lvT=-9}; float b=0; for(int i=0;i<60;i++) b=s.LiftVector(s.t,L(0,el),190,10,0,0,Dt,out _,out _); if(!first)Check(MathF.Abs(b-prev)<2.5f,$"bank jump {prev}->{b} at el {el}"); prev=b;first=false; } }
    // 4 closed loop: no parking anywhere below, beside or above the nose, from level and banked entries
    float worst=0,stall=0; string at="";
    foreach(var V in new[]{150f,190f,260f}) foreach(var e in new[]{0f,40f,-60f}) foreach(var c in new[]{(20f,-20f),(-20f,-20f),(2f,-10f),(-2f,-10f),(6f,-12f),(0f,-20f),(0f,-10f),(20f,0f),(-20f,20f),(0f,20f),(4f,-4f),(30f,-8f)}){
      var r=Fly(V,e,c.Item1,c.Item2); if(r.t2>worst){worst=r.t2;at=$"V{V} bank{e} {c}";} stall=MathF.Max(stall,r.stall);
      Check(r.t2<9&&r.stall<1.5f&&r.rock<15&&r.sw<=8&&r.nmin>-2.6f,$"V{V} bank{e} {c}: t2 {r.t2:0.0} stall {r.stall:0.0} rock {r.rock:0} switches {r.sw} nmin {r.nmin:0.0}"); }
    // 4b far to the side and slightly low: must bank and turn, not fly on wings-level (code review 2026-12-22)
    foreach(var V in new[]{190f,260f}) foreach(var az in new[]{60f,-90f,120f,-150f}) foreach(var el in new[]{-.5f,-1f,-1.5f,-2f,-3f}){
      var s=new Law(V,0); for(int i=0;i<180;i++) s.Step(Dir(0,0)); float t2=99,flat=0; for(int i=0;i<1500;i++){ s.Step(Dir(az,el)); if(s.off<2&&t2>90)t2=i*Dt; if(s.off>20&&MathF.Abs(s.bank)<15)flat+=Dt; }
      Check(t2<20&&flat<2.5f,$"wide V{V} ({az},{el}): t2 {t2:0.0} wings-level {flat:0.0} s"); }
    // 5 moving marker: tracks without rocking
    foreach(var m in new[]{(2.5f,0f),(4.5f,0f),(2f,2f),(2f,-2f),(-3f,-3f)}){ var r=Fly(170,0,0,0,m.Item1,m.Item2); Check(r.stall<1.5f&&r.rock<20,$"drag {m}: stall {r.stall:0.0} rock {r.rock:0} switches {r.sw}"); }
    // 5b a target drifting down and to the side (R106 Fighter1 and COIN, L58), also with 100 ms of extra lag: bank swings of 15 deg or more, summed over 24
    // legs. A total, not a per-leg pass mark: this point mass is harsher than the ten fitted airframes (0 swings in 360 drift legs) in fast steep dives.
    { int n=0; foreach(var lag in new[]{0,6}) foreach(var V in new[]{130f,170f,230f}) foreach(var m in new[]{(2.5f,-2.5f),(-2.5f,-1.25f),(1.5f,-2.5f),(4f,-1f)}){
      var s=new Law(V,0){kp=2f,pmax=1.6f,tp=.5f,lag=lag}; for(int i=0;i<180;i++) s.Step(Dir(0,0)); float hi=-999,lo=999; int d=0,k=0;
      for(int i=0;i<1200;i++){ s.Step(Dir(m.Item1*i*Dt,m.Item2*i*Dt)); if(i<240) continue; float b=s.bank;
        if(d>=0){hi=MathF.Max(hi,b); if(hi-b>=15){k++;d=-1;lo=b;}} if(d<=0){lo=MathF.Min(lo,b); if(b-lo>=15){k++;d=1;hi=b;}} } n+=Math.Max(0,k-1); }
      Check(n<=45,$"drift legs: {n} bank swings (28 when written; the R106 build 68, R104 74)"); Console.WriteLine($"drift swings {n}"); }
    // 5d the bank target runs through the hand-over without a step while a real turn is wanted, up to where the target is mostly below and the latch picks one way (5e)
    { float prev=0; bool first=true; for(float el=2;el>-6.5f;el-=.05f){ var s=new Law(190,0){_omegaMaxNow=.46f,_lvT=-9}; float b=0; for(int i=0;i<90;i++) b=s.LiftVector(s.t,L(4,el),190,40,0,0,Dt,out _,out _); if(!first)Check(MathF.Abs(b-prev)<3f,$"turn bank jump {prev} -> {b} at el {el}"); prev=b; first=false; } Check(prev>90,$"bank {prev} for a target well below and beside"); }
    // 5c short of lift, target mostly sideways and a little high: bank for the turn, not for the climb; a true up-diagonal is untouched
    { float B(float az,float el,float room){ var s=new Law(130,0){_omegaMaxNow=.1f,_aoaRoomNow=room,_lvT=-9}; float b=0; for(int i=0;i<60;i++) b=s.LiftVector(s.t,L(az,el),130,60,0,0,Dt,out _,out _); return b; }
      Check(B(9,3,.4f)>B(9,3,1)+4,$"turn before climb: {B(9,3,.4f)} v {B(9,3,1)}"); Check(MathF.Abs(B(8,8.1f,.4f)-B(8,8.1f,1))<.5f,"up-diagonal changed by the lift-shortage rule"); }
    // 5e a still target far below and a few degrees to the side (hand-flown R108 recording 9, L59): one roll over, one back, no rocking
    foreach(var lag in new[]{0,6}) foreach(var c in new[]{(7f,-62f),(-7f,-45f),(3f,-35f)}){ var s=new Law(230,0){kp=2f,pmax=1.6f,tp=.5f,lag=lag}; for(int i=0;i<180;i++) s.Step(Dir(0,0));
      float hi=0,lo=0,cum=0,pb=s.bank,t3=99; int d=0,k=0; for(int i=0;i<900;i++){ s.Step(Dir(c.Item1*MathF.Min(1,i/18f),c.Item2*MathF.Min(1,i/18f))); cum+=Mathf.DeltaAngle(pb,s.bank); pb=s.bank; if(i>30&&s.off<3&&t3>90)t3=i*Dt;
        if(d>=0){hi=MathF.Max(hi,cum); if(hi-cum>=40){k++;d=-1;lo=cum;}} if(d<=0){lo=MathF.Min(lo,cum); if(cum-lo>=40){k++;d=1;hi=cum;}} }
      Check(k<=3&&t3<10,$"steep {c} lag {lag}: {k} bank swings, {t3:0.0} s to 3 deg"); Console.WriteLine($"steep {c} lag {lag}: {k} swings {t3:0.0} s"); }
    // 5f a target swept behind and round the other side: keep rolling the way it started, no swing back (R111 hand-steep, L60)
    { var s=new Law(230,0); for(int i=0;i<180;i++) s.Step(Dir(0,0)); float cum=0,pb=s.bank,ext=0,back=0; for(int i=0;i<150;i++){ float T=i*Dt; s.Step(Dir(-125-MathF.Min(90,45*T),-45+MathF.Min(25,12*T)));
        cum+=Mathf.DeltaAngle(pb,s.bank); pb=s.bank; ext=MathF.Min(ext,cum); back=MathF.Max(back,cum-ext); if(i==60)Check(cum<-70,$"astern: rolled only {cum:0} deg in 1 s"); }
      Check(back<30,$"astern: rolled back {back:0} deg"); Console.WriteLine($"astern: rolled {ext:0}, back {back:0}"); }
    // 5g a hand drags the marker down in bursts with pauses: roll over once and stay, not upright and back in each pause (R120 hand-down2 Fighter1)
    foreach(var V in new[]{190f,230f}){ var s=new Law(V,0); for(int i=0;i<180;i++) s.Step(Dir(0,0)); float el=0; int n=0; bool was=false;
      for(int i=0;i<330;i++){ if(i%66<14) el-=.6f; s.Step(Dir(-3,el)); if(i>30&&s.over!=was) n++; was=s.over; }
      Console.WriteLine($"bursts V{V}: {n} mode changes"); Check(n==0,$"bursts V{V}: {n} mode changes"); }
    // 5h a fast flick down that stops: what the law remembers of the marker's own rate is capped at what it may use, and gone in 3.5 s (2.9 when written, 5.6 before; R132 hand-down2, L75)
    { var s=new Law(230,0); for(int i=0;i<180;i++) s.Step(Dir(0,0)); float t0=0; for(int i=0;i<360;i++){ float k=MathF.Min(1,i/18f); s.Step(Dir(3*k,-30*k)); s._lvOver=true; if(s._lvSink<-.1f*s._omegaMaxNow) t0=i*Dt; }
      Console.WriteLine($"flick: marker rate remembered {t0:0.0} s"); Check(t0<3.5f,$"flick: marker rate remembered {t0:0.0} s"); }
    // 5i in a hard turn the turn's own pull fades in as the wanted lift drops through minLift: no switch that chatters (R135 obDR60lw, L75)
    { float prev=0,top=0; bool first=true; for(float el=3;el>-8;el-=.02f){ var s=new Law(230,70){_omegaMaxNow=.46f,_lvT=-9,_tBankSlewed=70,_aimAzRateFilt=5}; var m=Dir(25,el); s.LiftVector(s.t,new Vector3(Vector3.Dot(m,s.t.right),Vector3.Dot(m,s.t.up),Vector3.Dot(m,s.t.forward)),230,70,0,0,Dt,out _,out float w); if(!first) top=MathF.Max(top,MathF.Abs(w-prev)); prev=w; first=false; }
      Console.WriteLine($"turn pull: largest step {top:0.0000}"); Check(top<.01f,$"turn pull steps by {top:0.0000} rad/s"); }
    // 5j 4 deg from a still target it never starts a roll-over (a flatter turn does pass 90 deg, without a step) (R141 hand-down obDL16hd1b Fighter1, L77)
    { int n=0; for(int V=150;V<=250;V+=20) for(int b=-80;b<=80;b+=20) for(int k=0;k<12;k++){ float a=k*30*Mathf.Deg2Rad; var s=new Law(V,b){_omegaMaxNow=.4f,_lvT=9}; var m=Dir(4*MathF.Sin(a),4*MathF.Cos(a));
        s.LiftVector(s.t,new Vector3(Vector3.Dot(m,s.t.right),Vector3.Dot(m,s.t.up),Vector3.Dot(m,s.t.forward)),V,0,0,0,Dt,out _,out _); if(s._lvOver&&s._lvT<1) n++; }
      Console.WriteLine($"near roll-overs {n}"); Check(n==0,$"near roll-overs {n}"); }
    // 5k a marker climbing or sinking at 2.5 deg/s to the side is followed, not trailed (R146 drift legs, L79), and without rocking
    foreach(var (dy,lim) in new[]{(2.5f,1f),(-2.5f,5f)}){ var s=new Law(200,0); for(int i=0;i<180;i++) s.Step(Dir(0,-10*MathF.Sign(dy))); s._aimAzRateFilt=2.5f; float e=0,lo=999,hi=-999; int n=0;
      for(int i=0;i<720;i++){ s.Step(Dir(2.5f*i*Dt,-10*MathF.Sign(dy)+dy*i*Dt)); if(i>360){ e+=s.off; n++; lo=MathF.Min(lo,s.bank); hi=MathF.Max(hi,s.bank); } }
      Console.WriteLine($"follow {dy}: trails by {e/n:0.00} deg (el {MathF.Asin(Dir(0,-10*MathF.Sign(dy)+dy*12f).y)*Mathf.Rad2Deg-MathF.Asin(s.t.forward.y)*Mathf.Rad2Deg:0.00}), bank range {hi-lo:0}"); Check(e/n<lim&&hi-lo<25,$"follow {dy}: trails by {e/n:0.00} deg, bank range {hi-lo:0}"); }
    // 5l inverted on the target and the marker is flicked to the other side: the short way round (R154 t 268, L83)
    { var s=new Law(210,177){_tBankSlewed=72,_lvT=1}; float turned=0; for(int i=0;i<240&&(i<10||s.off>4);i++){ s.Step(Dir(-28,-14)); turned+=MathF.Abs(s.p)*Dt*Mathf.Rad2Deg; }
      Console.WriteLine($"flick across while inverted: rolls {turned:0} deg"); Check(turned<170,$"flick across while inverted: rolls {turned:0} deg"); }
    // 5m crash protection (L89) levels the wings before it is too late, into flat ground and into a hill, and leaves the pull to the pilot,
    // who here moves the marker up 2.5 s before impact
    { int[] hits=new int[2]; float[] tilt=new float[2]; int n=0; foreach(var on in new[]{false,true}) foreach(var V in new[]{170f,230f}) foreach(var h in new[]{300f,600f,1200f}) foreach(var hill in new[]{1e9f,2500f}) foreach(var c in new[]{(5f,-30f),(5f,-55f),(-30f,-20f),(60f,-15f),(120f,-20f)}){
        var s=new Law(V,0){guard=on,hillAt=hill}; for(int i=0;i<60;i++) s.Step(Dir(0,0)); s._radarAlt=h; s.z=0; float mn=9999,pullAt=-1,az=0; int k=on?1:0; n++;
        for(int i=0;i<900;i++){ if(pullAt<0&&s.Ray(s.v,out _)<2.5f*V){ pullAt=i; az=MathF.Atan2(s.t.forward.x,s.t.forward.z)*Mathf.Rad2Deg; tilt[k]+=MathF.Abs(s.bank); } s.Step(pullAt<0?Dir(c.Item1,c.Item2):Dir(az,20)); mn=MathF.Min(mn,s.Under); }
        if(mn<=0) hits[k]++; }
      Console.WriteLine($"pull-up 2.5 s before impact: bank {tilt[1]/n*2:0} deg with protection, {tilt[0]/n*2:0} without; hit {hits[1]} v {hits[0]} of {n/2}"); Check(tilt[1]<.3f*tilt[0]&&hits[1]<hits[0],"crash protection does not have the wings level in time"); }
    // 5q it never pulls up: a wings-level dive into the ground goes exactly as it does without it
    { float Low(bool on){ var s=new Law(200,0){guard=on}; for(int i=0;i<60;i++) s.Step(Dir(0,0)); s._radarAlt=700; for(int i=0;i<900&&s._radarAlt>0;i++) s.Step(Dir(0,-20)); return MathF.Asin(s.t.forward.y)*Mathf.Rad2Deg; }
      Console.WriteLine($"dive held into the ground: nose {Low(true):0.0} with protection, {Low(false):0.0} without"); Check(MathF.Abs(Low(true)-Low(false))<.5f,"crash protection pulled up by itself"); }
    // 5r on a slope it goes level with the ground, not with the horizon: falling away to the left, the left wing goes down (maintainer, 2026-12-23)
    foreach(var (deg,want) in new[]{(0f,0f),(20f,-20f),(-20f,20f),(40f,-40f)}){ var s=new Law(200,0){guard=true,side=deg*Mathf.Deg2Rad}; for(int i=0;i<60;i++) s.Step(Dir(0,0)); s._radarAlt=500; float b=0,half=0; int full=0; // read 1 s after full danger, and it must be on its way when that starts
      for(int i=0;i<900&&s._radarAlt>0;i++){ s.Step(Dir(0,-20)); if(s._cgDanger>=1) full++; if(full==1) half=s.bank; if(full==60){ b=s.bank; break; } }
      Console.WriteLine($"ground tilted {deg}: bank {b:0}, {half:0} at full danger"); Check(full==60&&MathF.Abs(b-want)<6&&MathF.Abs(half)>=.3f*MathF.Abs(want),$"ground tilted {deg}: bank {b:0}, want {want}"); }
    // 5s a tower ahead: steering clear of it banks and turns exactly as with nothing there, level and in a dive (maintainer, R181 t 269: held at 0 bank)
    foreach(var (el,far) in new[]{(0f,900f),(0f,1500f),(-20f,1200f)}) foreach(var az in new[]{-30f,30f,70f}){ float B(bool on,out float miss){ var s=new Law(200,0){guard=on}; for(int i=0;i<60;i++) s.Step(Dir(0,el)); s._radarAlt=1500; s.x=s.z=0; s.tower=far; float b=0; miss=0;
        for(int i=0;i<600&&s.z<far;i++){ s.Step(Dir(az,el)); if(i==60) b=s.bank; miss=MathF.Abs(s.x); } return b; }
      float a=B(true,out var m1),b0=B(false,out var m0); Console.WriteLine($"tower {far:0} m ahead, marker {az} deg aside: bank {a:0} v {b0:0}, passes {m1:0} v {m0:0} m off"); Check(MathF.Abs(a-b0)<2&&MathF.Abs(a)>25&&MathF.Abs(m1-m0)<20,$"tower {far} {az}: bank {a:0}, {b0:0} without protection"); }
    // 5o ordinary low flying is untouched: a target a little down and to the side, 150 m up, banks the same as at altitude (the maintainer, R176)
    foreach(var c in new[]{(-20f,-3f),(20f,-2f),(-8f,-2f),(40f,3f)}){ float B(bool on){ var s=new Law(200,0){guard=on}; for(int i=0;i<60;i++) s.Step(Dir(0,0)); s._radarAlt=150; float b=0; for(int i=0;i<90;i++){ s.Step(Dir(c.Item1,c.Item2)); b=MathF.Max(b,MathF.Abs(s.bank)); } return b; }
      Console.WriteLine($"low and ordinary {c}: bank {B(true):0} v {B(false):0}"); Check(MathF.Abs(B(true)-B(false))<3,$"low and ordinary {c}: bank {B(true):0} v {B(false):0} at altitude"); }
    // 5p more margin steps in higher up
    { float L2(float sec){ Cfg.CrashProtectionSeconds.Value=sec; var s=new Law(200,0){guard=true}; for(int i=0;i<60;i++) s.Step(Dir(0,0)); s._radarAlt=1200; float at=0; for(int i=0;i<900&&at==0;i++){ s.Step(Dir(0,-30)); if(s._cgDanger>0) at=s._radarAlt; } Cfg.CrashProtectionSeconds.Value=2; return at; }
      Console.WriteLine($"steps in at {L2(1):0}, {L2(2):0}, {L2(4):0} m for a margin of 1, 2, 4 s"); Check(L2(1)<L2(2)&&L2(2)<L2(4),"the margin setting does not move where it steps in"); }
    // 5n let go upside down: it stays that way on a target ahead, below or a little aside, also low; it rolls upright for one well above, or if the law did it
    foreach(var (az,el,hold) in new[]{(0f,0f,true),(5f,-15f,true),(6f,0f,true),(0f,12f,false),(35f,0f,false)}) foreach(var h in new[]{400f,1e6f}){ var s=new Law(200,170){_radarAlt=h}; s._engR=1; s.Step(Dir(0,0)); s._engR=0;
      for(int i=0;i<60;i++) s.Step(Dir(0,0)); Check(s._lvPilot&&s.t.up.y<-.9f,"left inverted, rolled out"); for(int i=0;i<300;i++) s.Step(Dir(az,el));
      Check(hold?s._lvPilot&&s.t.up.y<-.5f&&s.off<2:!s._lvPilot&&s.t.up.y>0,$"left inverted, target ({az},{el}) h {h}: up.y {s.t.up.y:0.00}, off {s.off:0.0}"); }
    // 5r an aircraft that answers late, a far too low learned roll response, 6 deg of bank to take out: the old rule swings it wider, the peaks do not (#102)
    { var sw=new float[2]; for(int k=0;k<2;k++){ Cfg.RollLearnPeak.Value=k; var s=new Law(220,6){_rollAuth=.7f,_rollSeen=.7f,kp=2.8f,pmax=2.8f,tp=.12f,lag=10}; for(int i=0;i<300;i++){ s.Step(Dir(0,0)); if(i>60) sw[k]=MathF.Max(sw[k],MathF.Abs(s.bank)); } }
      Cfg.RollLearnPeak.Value=1; Console.WriteLine($"late answer: swings to {sw[0]:0.0} deg by the old rule, {sw[1]:0.0} by the peaks"); Check(sw[0]>9&&sw[1]<6,$"roll learning: swings to {sw[0]:0.0} -> {sw[1]:0.0} deg"); }
    // 6 a slow roller still closes the diagonals
    foreach(var V in new[]{150f,190f}){ var r=Fly(V,0,20,-20,0,0,1.1f,1.1f,.7f); Check(r.t2<9&&r.stall<2,$"slow roller V{V}: t2 {r.t2:0.0} stall {r.stall:0.0} rock {r.rock:0}"); }
    Console.WriteLine($"worst time to 2 deg {worst:0.0} s at {at}; worst stall {stall:0.0} s; {fails} failure(s)"); return fails==0?0:1; }
}
"""

def method(src, sig):
    i = src.index(sig); j = src.index("{", i) if "=>" not in src[i:src.index("\n", i) + 1] else None
    if j is None: return src[i:src.index(";", i) + 1]
    d = 0
    for k in range(j, len(src)):
        d += (src[k] == "{") - (src[k] == "}")
        if d == 0: return src[i:k + 1]

def main():
    if shutil.which("dotnet") is None: sys.exit("SKIP is not a pass: dotnet not found")
    src = SRC.read_text(encoding="utf-8")
    code = "\n".join(method(src, s) for s in ("private float BankLead(", "private static float Covered(", "private void HeldRoll(", "private float LiftVector(Transform t", "private static float BodyAngle(", "private float HoldWrap(", "private void CrashGuard(", "private void ResetCrashGuard("))
    with tempfile.TemporaryDirectory(ignore_cleanup_errors=True) as d:
        (Path(d) / "lv.csproj").write_text(PROJ, encoding="utf-8")
        (Path(d) / "Program.cs").write_text(SHIM.replace("//METHODS", code), encoding="utf-8")
        r = subprocess.run(["dotnet", "run", "--project", d, "-v", "quiet", "--nologo"], capture_output=True, text=True)
    print((r.stdout + r.stderr).strip()[-6000:]); print("ok  LiftVector" if r.returncode == 0 else "FAILED")
    return r.returncode

if __name__ == "__main__": sys.exit(main())
