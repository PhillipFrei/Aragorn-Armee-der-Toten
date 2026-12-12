"""Exercise production light placement with engine doubles, not an actual playtest."""
from pathlib import Path
import tempfile, subprocess, os
root = Path(__file__).resolve().parents[1]
src = root / "Aragorn_ArmyOfTheDead/Source"
for filename, hook in {
 "AragornCryptInteriors.cs":"InitializeNewLight(objectToBuild)",
 "AragornSwordCryptLayout.cs":"InitializeNewLight(thing)",
 "AragornBombardierCryptLayout.cs":"InitializeNewLight(thing)",
 "ProfanedEncounterUtility.cs":"InitializeNewLight(decoration)",
 "AragornClassTrials.cs":"AragornQuestLighting.Trial(map, trialFortCenter, cls,",
 "AragornRescueQuest.cs":"AragornQuestLighting.Rescue(map, prisoner.Position",
 "AragornForgeQuest.cs":"AragornQuestLighting.Forge(map, SmithStandCell",
 "AragornMechQuest.cs":"AragornQuestLighting.Mech(map, center)"
}.items():
    assert hook in (src / filename).read_text(encoding="utf-8"), filename
with tempfile.TemporaryDirectory(prefix="aragorn-lights-") as tmp:
    p=Path(tmp)
    (p/"AragornQuestLighting.cs").write_text((src/"AragornQuestLighting.cs").read_text(encoding="utf-8"),encoding="utf-8")
    (p/"Test.csproj").write_text('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><NuGetAudit>false</NuGetAudit></PropertyGroup></Project>')
    (p/"NuGet.Config").write_text('<configuration><packageSources><clear /></packageSources></configuration>')
    (p/"Program.cs").write_text(r'''
using System;
using System.Collections.Generic;
using System.Linq;
using Verse;
using RimWorld;
using AragornArmy;
namespace Verse {
 public struct IntVec3 {
  public int x,y,z;
  public IntVec3(int a,int b,int c){x=a;y=b;z=c;}
  public bool IsValid=>x!=int.MinValue;
  public static IntVec3 operator +(IntVec3 a,IntVec3 b)=>new(a.x+b.x,a.y+b.y,a.z+b.z);
  public override bool Equals(object o)=>o is IntVec3 v && x==v.x&&y==v.y&&z==v.z;
  public override int GetHashCode()=>HashCode.Combine(x,y,z);
  public bool InBounds(Map m)=>Math.Abs(x)<=90&&Math.Abs(z)<=90;
  public float DistanceTo(IntVec3 c)=>(float)Math.Sqrt((x-c.x)*(x-c.x)+(z-c.z)*(z-c.z));
  public bool Standable(Map m)=>!m.blocked.Contains(this)&&!GetThingList(m).Any(t=>t is Building);
  public TerrainDef GetTerrain(Map m)=>new(){IsWater=m.water.Contains(this)};
  public List<Thing> GetThingList(Map m){var cell=this;return m.things.Where(t=>t.Position.Equals(cell)).ToList();}
  public Building GetDoor(Map m)=>m.doors.Contains(this)?new Building():null;
 }
 public struct IntVec2 {public int x,z;public IntVec2(int a,int b){x=a;z=b;}}
 public class TerrainDef {public bool IsWater;}
 public enum Traversability {Standable,PassThroughOnly,Impassable}
 public enum WipeMode {Vanish}
 public class ThingDef {
  public string defName;public IntVec2 size=new(1,1);public bool MadeFromStuff;public Traversability passability=Traversability.PassThroughOnly;
 }
 public class Thing {
  public ThingDef def;public bool Spawned;public IntVec3 Position;public CompRefuelable fuel;
  public T TryGetComp<T>() where T:class => typeof(T)==typeof(CompRefuelable)?fuel as T:new CompGlower() as T;
 }
 public class Building:Thing {}
 public class CompGlower {}
 public class Map {
  public IntVec3 Center=new(0,0,0);public List<Thing> things=new();
  public HashSet<IntVec3> blocked=new(),water=new(),doors=new(),zones=new();
  public ListerThings listerThings; public ZoneManager zoneManager;
  public Map(){listerThings=new(this);zoneManager=new(this);}
 }
 public class ListerThings{Map m;public ListerThings(Map m){this.m=m;}public List<Thing> ThingsOfDef(ThingDef d)=>m.things.Where(t=>t.def==d).ToList();}
 public class ZoneManager{Map m;public ZoneManager(Map m){this.m=m;}public object ZoneAt(IntVec3 c)=>m.zones.Contains(c)?this:null;}
 public static class GenAdj{public static IntVec3[] CardinalDirections={new(1,0,0),new(-1,0,0),new(0,0,1),new(0,0,-1)};}
 public static class GenRadial{
  public static IEnumerable<IntVec3> RadialCellsAround(IntVec3 c,float r,bool center){
   for(int x=-(int)r;x<=r;x++)for(int z=-(int)r;z<=r;z++){
    var p=c+new IntVec3(x,0,z);if(p.DistanceTo(c)<=r&&(center||x!=0||z!=0))yield return p;}
  }
 }
 public static class DefDatabase<T> where T:class {public static T value;public static T GetNamedSilentFail(string s)=>value;}
 public static class ThingMaker{public static Thing MakeThing(ThingDef d,ThingDef s)=>new Building{def=d};}
 public static class GenSpawn{public static void Spawn(Thing t,IntVec3 c,Map m,WipeMode w){
  if(c.GetThingList(m).Count!=0)throw new Exception("overwrite"); t.Position=c;t.Spawned=true;m.things.Add(t);
 }}
 public static class Log{public static void WarningOnce(string s,int k){}public static void Message(string s){}}
}
namespace RimWorld {
 public static class ThingDefOf{public static ThingDef Steel=new();}
 public class CompProperties_Refuelable{public float fuelCapacity;}
 public class CompRefuelable{public float Fuel;public CompProperties_Refuelable Props=new();public int fills;
  public void Refuel(float n){Fuel=Math.Min(Props.fuelCapacity,Fuel+n);fills++;}
 }
}
namespace AragornArmy {
 public static class AragornSwordCryptLayout{
  public static IntVec3 Cell(Map m,int x,int y)=>m.Center+new IntVec3(x-32,0,21-y);
 }
}
class Program{
 static void Check(bool b,string s){if(!b)throw new Exception(s);}
 static void Main(){
  var def=new ThingDef{defName=AragornQuestLighting.LanternName};
  DefDatabase<ThingDef>.value=def;
  foreach(string name in new[]{"BotchJob_ProfanedBrazier","BotchJob_ProfanedBrazierDarklight","BotchJob_ProfanedBrazierBlood","BotchJob_ProfanedLantern"}){
   var t=new Building{def=new ThingDef{defName=name},Spawned=true,fuel=new CompRefuelable{Fuel=2}};
   t.fuel.Props.fuelCapacity=37; AragornQuestLighting.InitializeNewLight(t);
   Check(t.fuel.Fuel==37,"native capacity "+name);
  }
  var other=new Thing{def=new ThingDef{defName="Campfire"},Spawned=true,fuel=new CompRefuelable{Fuel=2}};
  other.fuel.Props.fuelCapacity=37;AragornQuestLighting.InitializeNewLight(other);Check(other.fuel.Fuel==2,"unrelated fire unchanged");
  var unspawned=new Thing{def=new ThingDef{defName="BotchJob_ProfanedBrazier"},fuel=new CompRefuelable{Fuel=2}};
  unspawned.fuel.Props.fuelCapacity=37;AragornQuestLighting.InitializeNewLight(unspawned);Check(unspawned.fuel.Fuel==2,"only spawned");
  var lantern=new Thing{def=def,Spawned=true};AragornQuestLighting.InitializeNewLight(lantern);
  var reserved=new[]{new IntVec3(-5,0,-3),new IntVec3(5,0,-3),new IntVec3(0,0,0)};
  Action<Map>[] plans={
   m=>AragornQuestLighting.Rescue(m,m.Center,new IntVec3(0,0,-30)),
   m=>AragornQuestLighting.Forge(m,reserved[0],reserved[1],reserved),
   m=>AragornQuestLighting.Trial(m,m.Center,0,reserved),
   m=>AragornQuestLighting.Trial(m,m.Center,1,reserved),
   m=>AragornQuestLighting.Trial(m,m.Center,2,reserved),
   m=>AragornQuestLighting.Trial(m,m.Center,3,reserved),
   m=>AragornQuestLighting.Trial(m,m.Center,4,reserved),
   m=>AragornQuestLighting.Trial(m,m.Center,5,reserved),
   m=>AragornQuestLighting.Mech(m,m.Center)
  };
  int[] caps={40,20,32,30,30,26,32,34,20};
  for(int i=0;i<plans.Length;i++){
   var m=new Map();var occupied=new IntVec3(-11,0,-9);
   var existing=new Building{def=new ThingDef{defName="Sarcophagus"},Position=occupied,Spawned=true};
   m.things.Add(existing);m.zones.Add(new IntVec3(9,0,9));m.doors.Add(new IntVec3(0,0,-10));m.water.Add(new IntVec3(-25,0,-19));
   plans[i](m);
   var lights=m.things.Where(t=>t.def==def).ToList();
   Check(lights.Count>0&&lights.Count<=caps[i],"plan count "+i);
   Check(lights.Select(t=>t.Position).Distinct().Count()==lights.Count,"no duplicates");
   Check(m.things.Contains(existing)&&lights.All(t=>t.Position.DistanceTo(occupied)>2&&!m.zones.Contains(t.Position)&&!m.water.Contains(t.Position)&&m.doors.All(d=>d.DistanceTo(t.Position)>2)),"protect objects/zone/doors/water");
   if(i>=1&&i<=7)Check(lights.All(t=>reserved.All(c=>c.DistanceTo(t.Position)>2)),"protected posts");
   Check(lights.All(t=>lights.All(u=>t==u||t.Position.DistanceTo(u.Position)>=3.5f)),"spacing");
   int count=lights.Count;plans[i](m);var after=m.things.Where(t=>t.def==def).ToList();Check(after.Count<=caps[i]&&after.Select(t=>t.Position).Distinct().Count()==after.Count,"safe retry "+i);
   Console.WriteLine("Mission "+(i+1)+" on synthetic empty terrain: "+count+" lanterns");
  }
  def.passability=Traversability.Impassable;var blocked=new Map();AragornQuestLighting.Mech(blocked,blocked.Center);Check(blocked.things.Count==0,"reject blocking modified def");
  DefDatabase<ThingDef>.value=null;AragornQuestLighting.Mech(new Map(),new IntVec3(0,0,0));
  Console.WriteLine("PASS nine lighting plans, protected cells, initial fuel, optional missing def");
 }
}
''',encoding="utf-8")
    subprocess.run([os.environ.get("DOTNET_EXE","dotnet"),"run","--project",str(p/"Test.csproj"),"-c","Release","--verbosity","quiet"],check=True)
