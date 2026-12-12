"""Exercise production BridgeSupplyLayout with minimal game API doubles, not an actual playtest."""
from pathlib import Path
import tempfile, subprocess, os
root = Path(__file__).resolve().parents[1]
src = root / "Aragorn_ArmyOfTheDead/Source/BridgeSupplyLayout.cs"
with tempfile.TemporaryDirectory(prefix="aragorn-bridge-") as tmp:
    p = Path(tmp)
    (p / "BridgeSupplyLayout.cs").write_text(src.read_text(encoding="utf-8"), encoding="utf-8")
    (p / "Test.csproj").write_text('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><NuGetAudit>false</NuGetAudit></PropertyGroup></Project>')
    (p / "NuGet.Config").write_text('<configuration><packageSources><clear /></packageSources></configuration>')
    (p / "Program.cs").write_text(r'''
using System;
using System.Collections.Generic;
using System.Linq;
using Verse;
using RimWorld;
using AragornArmy;
namespace Verse {
 public struct IntVec3 {
  public int x,y,z;
  public IntVec3(int x,int y,int z){this.x=x;this.y=y;this.z=z;}
  public static IntVec3 operator +(IntVec3 a,IntVec3 b)=>new(a.x+b.x,a.y+b.y,a.z+b.z);
  public static bool operator ==(IntVec3 a,IntVec3 b)=>a.Equals(b);
  public static bool operator !=(IntVec3 a,IntVec3 b)=>!a.Equals(b);
  public override bool Equals(object o)=>o is IntVec3 v && x==v.x && y==v.y && z==v.z;
  public override int GetHashCode()=>HashCode.Combine(x,y,z);
  public float DistanceTo(IntVec3 b)=>(float)Math.Sqrt((x-b.x)*(x-b.x)+(z-b.z)*(z-b.z));
  public bool InBounds(Map m)=>Math.Abs(x)<=30&&Math.Abs(z)<=30;
  public bool Standable(Map m)=>!m.blocked.Contains(this);
  public bool Fogged(Map m)=>m.fog.Contains(this);
  public TerrainDef GetTerrain(Map m)=>new(){IsWater=m.water.Contains(this)};
  public List<Thing> GetThingList(Map m)=>m.things.TryGetValue(this,out var l)?l:new();
 }
 public class TerrainDef {public bool IsWater;}
 public enum ThingCategory { Item, Building }
 public class ThingDef {public bool CanOverlapZones=true;public int stackLimit=75;public ThingCategory category=ThingCategory.Item;}
 public class Thing {public ThingDef def=new();}
 public class Building:Thing {}
 public class Map {
  public HashSet<IntVec3> blocked=new(),water=new(),fog=new(),unreachable=new();
  public Dictionary<IntVec3,List<Thing>> things=new();
  public ZoneManager zoneManager=new();
  public Verse.AI.Reachability reachability;
  public Map(){reachability=new(this);}
 }
 public static class GenAdj {public static IntVec3[] CardinalDirections={new(1,0,0),new(-1,0,0),new(0,0,1),new(0,0,-1)};}
 public static class GenRadial {
  public static IEnumerable<IntVec3> RadialCellsAround(IntVec3 center,float radius,bool include){
   int r=(int)Math.Ceiling(radius);
   for(int x=-r;x<=r;x++)for(int z=-r;z<=r;z++){var c=center+new IntVec3(x,0,z);if(c.DistanceTo(center)<=radius&&(include||c!=center))yield return c;}
  }
 }
 public class ZoneManager {
  public List<RimWorld.Zone_Stockpile> AllZones=new();
  public RimWorld.Zone_Stockpile ZoneAt(IntVec3 c)=>AllZones.FirstOrDefault(z=>z.Cells.Contains(c));
  public void RegisterZone(RimWorld.Zone_Stockpile z)=>AllZones.Add(z);
 }
 public static class Log {public static void WarningOnce(string s,int k){}public static void Message(string s){}}
}
namespace Verse.AI {
 public enum PathEndMode{OnCell}
 public enum TraverseMode{PassDoors}
 public class TraverseParms{public static TraverseParms For(TraverseMode m)=>new();}
 public class Reachability {Map m;public Reachability(Map m){this.m=m;} public bool CanReach(IntVec3 a,IntVec3 b,PathEndMode p,TraverseParms t)=>!m.unreachable.Contains(b);}
}
namespace RimWorld {
 public static class ThingDefOf {public static ThingDef WoodLog=new();}
 public enum StorageSettingsPreset {DefaultStockpile}
 public enum StoragePriority{Normal,Critical}
 public class ThingFilter {public HashSet<ThingDef> allowed=new();public void SetDisallowAll()=>allowed.Clear();public void SetAllow(ThingDef t,bool v){if(v)allowed.Add(t);else allowed.Remove(t);}}
 public class StorageSettings {public ThingFilter filter=new();public StoragePriority Priority;public bool AllowedToAccept(ThingDef d)=>filter.allowed.Contains(d);}
 public class Zone_Stockpile {
  ZoneManager manager; public List<IntVec3> Cells=new();public int CellCount=>Cells.Count;public string label;StorageSettings settings=new();
  public Zone_Stockpile(StorageSettingsPreset p,ZoneManager m){manager=m;}
  public StorageSettings GetStoreSettings()=>settings;
  public void AddCell(IntVec3 c){if(manager.ZoneAt(c)!=null)throw new Exception("overlap");Cells.Add(c);}
  public void Delete(bool sound)=>manager.AllZones.Remove(this);
 }
}
namespace AragornArmy {public static class AragornText {public static string T(string k)=>k;}}
class Program {
 static void Check(bool v,string m){if(!v)throw new Exception(m);}
 static void Main(){
  var sign=new IntVec3(2,0,0);var bank=new IntVec3(0,0,0);
  Check(BridgeSupplyLayout.CellsRequired(500,75)==9,"normal reserve");
  Check(BridgeSupplyLayout.CellsRequired(500,25)==20,"modified small stacks");
  Check(BridgeSupplyLayout.CellsRequired(500,500)==9,"large stack reserve");
  int work=2500;float frac=.25f;BridgeSupplyLayout.MigrateWork(ref work,ref frac,10000,20000);
  Check(work==5000&&Math.Abs(frac-.5f)<.001f,"legacy partial progress");
  work=10000;frac=0;BridgeSupplyLayout.MigrateWork(ref work,ref frac,10000,20000);Check(work==20000,"legacy completed");
  work=0;BridgeSupplyLayout.MigrateWork(ref work,ref frac,10000,20000);Check(work==0,"legacy unstarted");
  var map=new Map();
  var blocked=new IntVec3(3,0,0);var fog=new IntVec3(2,0,-1);var water=new IntVec3(4,0,-1);var unreachable=new IntVec3(3,0,-2);
  map.blocked.Add(blocked);map.fog.Add(fog);map.water.Add(water);map.unreachable.Add(unreachable);
  var prior=new Zone_Stockpile(StorageSettingsPreset.DefaultStockpile,map.zoneManager);
  prior.label="player";map.zoneManager.RegisterZone(prior);prior.AddCell(new IntVec3(2,0,-2));
  Check(BridgeSupplyLayout.TryCreate(map,sign,bank,500),"automatic stockpile");
  Check(map.zoneManager.AllZones.Count==2&&prior.label=="player"&&prior.CellCount==1&&prior.GetStoreSettings().Priority==StoragePriority.Normal,"manual zone preserved");
  var z=map.zoneManager.AllZones[1];
  Check(z.CellCount>=9&&z.CellCount*ThingDefOf.WoodLog.stackLimit>=500,"capacity");
  Check(z.GetStoreSettings().Priority==StoragePriority.Critical&&z.GetStoreSettings().filter.allowed.SetEquals(new[]{ThingDefOf.WoodLog}),"wood only critical");
  Check(z.Cells.All(c=>c.DistanceTo(sign)<=5&&c.z<=bank.z&&Math.Abs(c.x-bank.x)>1&&c!=sign&&!map.blocked.Contains(c)&&!map.water.Contains(c)&&!map.fog.Contains(c)&&!map.unreachable.Contains(c)&&!prior.Cells.Contains(c)),"valid reachable cells");
  Check(BridgeSupplyLayout.SelectCells(z.Cells,sign,z.CellCount).Count==z.CellCount,"contiguous");
  Check(BridgeSupplyLayout.TryCreate(map,sign,bank,500)&&map.zoneManager.AllZones.Count==2,"no duplicate");
  var full=new Map();foreach(var c in GenRadial.RadialCellsAround(sign,5,true))full.blocked.Add(c);
  Check(!BridgeSupplyLayout.TryCreate(full,sign,bank,500)&&full.zoneManager.AllZones.Count==0,"no destructive fallback");
  Console.WriteLine("PASS bridge stockpile: capacity, placement, wood-only filter, priority, no duplicates, old zones, blocked shore, doubled work migration");
 }
}
''', encoding="utf-8")
    subprocess.run([os.environ.get("DOTNET_EXE","dotnet"),"run","--project",str(p/"Test.csproj"),"-c","Release","--verbosity","quiet"],check=True)
