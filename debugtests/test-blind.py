#!/usr/bin/env python3
"""Compiles the BLIND-PAIRS region of BlindTest.cs and checks the vote bookkeeping. Exit 1 on a failure."""
import os, re, subprocess, sys, tempfile
HERE = os.path.dirname(os.path.abspath(__file__))
src = open(os.path.join(HERE, "..", "BlindTest.cs"), encoding="utf-8").read()
body = re.search(r"// <BLIND-PAIRS>.*?\n(.*?)// </BLIND-PAIRS>", src, re.S).group(1)
MAIN = """
static class T { static int Main(){ int f=0,first=0; void C(bool ok,string w){ if(!ok){f++;System.Console.WriteLine("FAIL "+w);} }
  for(int s=0;s<400;s++){ var p=new BlindPairs(new System.Random(s)); int n=0;
    while(p.Pair<BlindPairs.Total){ C(!p.Second&&!p.CanVote,"a pair starts on side 1 and cannot be voted yet"); bool one=p.NewLaw; if(one)first++;
      p.Swap(); C(p.NewLaw!=one,"swap changes the law"); C(p.CanVote,"votable once both are flown"); if(s%2==0){ p.Swap(); C(p.NewLaw==one,"swap back"); } bool now=p.NewLaw;
      if(p.Pair<7){ C(p.Vote(now?1:-1).EndsWith("new"),"a vote for the new side counts for the new law"); n++; }
      else if(p.Pair==7) C(p.Vote(now?-1:1).EndsWith("old"),"old"); else C(p.Vote(0).EndsWith("same"),"same"); }
    C(p.Result.Contains("new steering better 7, old better 1, same 2"),p.Result); }
  C(first>1850&&first<2150,"new law first in "+first+" of 4000"); System.Console.WriteLine(f==0?"ok  blind pairs":f+" failure(s)"); return f==0?0:1; } }
"""
with tempfile.TemporaryDirectory() as d:
    open(os.path.join(d, "t.csproj"), "w").write('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework></PropertyGroup></Project>')
    open(os.path.join(d, "t.cs"), "w", encoding="utf-8").write(body + MAIN)
    r = subprocess.run(["dotnet", "run", "--project", d], capture_output=True, text=True)
print((r.stdout + r.stderr).strip()[-2000:]); sys.exit(r.returncode)
