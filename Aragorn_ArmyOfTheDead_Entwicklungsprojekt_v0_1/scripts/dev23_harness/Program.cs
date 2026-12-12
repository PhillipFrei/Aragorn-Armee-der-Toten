using System;
using System.Linq;
using System.Collections.Generic;
using AragornArmy;
using Verse;
using RimWorld;
namespace HarmonyLib { public class HarmonyPatch:Attribute { public HarmonyPatch(Type t,string n){} } }
namespace UnityEngine {
 public struct Color { public float r,g,b; public Color(float r,float g,float b){this.r=r;this.g=g;this.b=b;} public static bool operator ==(Color a,Color b)=>a.r==b.r&&a.g==b.g&&a.b==b.b; public static bool operator !=(Color a,Color b)=>!(a==b); public override bool Equals(object o)=>o is Color c&&this==c;public override int GetHashCode()=>r.GetHashCode(); }
}
namespace Verse {
 public interface IExposable { void ExposeData(); }
 public enum LoadSaveMode { Inactive,Saving,LoadingVars,PostLoadInit }
 public enum LookMode { Deep }
 public static class Scribe { public static LoadSaveMode mode; public static Dictionary<string,object> data=new(); }
 public static class Scribe_Values { public static void Look<T>(ref T v,string key,T defaultValue=default(T),bool forceSave=false){if(Scribe.mode==LoadSaveMode.Saving)Scribe.data[key]=v;else if(Scribe.mode==LoadSaveMode.LoadingVars)v=Scribe.data.TryGetValue(key,out var x)?(T)x:defaultValue;} }
 public static class Scribe_References { public static void Look<T>(ref T v,string key){Scribe_Values.Look(ref v,key);} }
 public static class Scribe_Deep { public static void Look<T>(ref T v,string key){Scribe_Values.Look(ref v,key);} }
 public static class Scribe_Collections { public static void Look<T>(ref List<T> v,string key,LookMode mode){Scribe_Values.Look(ref v,key);} }
 public class ModSettings { public virtual void ExposeData(){} }
 public class Def { public string defName; }
 public class HediffDef:Def {public List<HediffStage> stages=new();}
 public class HairDef:Def {}
 public class HeadTypeDef:Def {}
 public class StuffCategoryDef:Def {}
 public class StuffProperties { public List<StuffCategoryDef> categories=new(); }
 public class BuildingProperties {public bool isNaturalRock;}
 public class RoofDef:Def {public bool isNatural;}
 public class ThingDef:Def {public BuildingProperties building; public bool MadeFromStuff; public List<StuffCategoryDef> stuffCategories=new();public StuffProperties stuffProps;public string layer; }
 public static class DefDatabase<T> where T:Def { public static List<T> AllDefsListForReading=new();public static T GetNamedSilentFail(string s)=>AllDefsListForReading.FirstOrDefault(d=>d.defName==s); }
 public class Hediff { public Pawn pawn;public HediffDef def;public float Severity=1;public virtual HediffStage CurStage { get { if(def.defName=="AR_QuestArmor")return new HediffStage {statOffsets=new(){new StatModifier {stat=StatDefOf.ArmorRating_Sharp,value=Severity>=.5f?10f:0f}}};return new(); } } }
 public class HediffWithComps:Hediff {}
 public class HediffStage { public float minSeverity; public List<StatModifier> statOffsets=new(); }
 public class HediffSet { public List<Hediff> hediffs=new();public Hediff GetFirstHediffOfDef(HediffDef d)=>hediffs.FirstOrDefault(h=>h.def==d);public void DirtyCache(){} }
 public class Health { public HediffSet hediffSet=new();public void AddHediff(Hediff h)=>hediffSet.hediffs.Add(h);public void RemoveHediff(Hediff h)=>hediffSet.hediffs.Remove(h); }
 public static class HediffMaker { public static Hediff MakeHediff(HediffDef d,Pawn p){Hediff h=d.defName=="AR_GhostClassArmor"?new Hediff_GhostClassArmor():new HediffWithComps();h.def=d;h.pawn=p;return h;} }
 public class Thing { public bool Spawned,Destroyed; public Map Map; public IntVec3 Position; public ThingDef def; }
 public enum Gender { Male,Female }
 public class RaceProps { public object body=new(); }
 public class Story { public object bodyType; public HeadTypeDef headType;public HairDef hairDef;public UnityEngine.Color skinColorOverride,HairColor; }
 public class Style { public object beardDef; }
 public class Renderer { public void SetAllGraphicsDirty(){} }
 public class Drawer { public Renderer renderer=new(); }
 public class Guest { public bool Recruitable=true; }
 public class ApparelTracker { public List<Apparel> WornApparel=new();public void Wear(Apparel a,bool dropReplacedApparel=true)=>WornApparel.Add(a); }
 public class EquipmentTracker { public object Primary; public int cleared; public void DestroyAllEquipment(){Primary=null;cleared++;} }
 public class Pawn:Thing { public EquipmentTracker equipment=new(); public PawnKindDef kindDef;public Health health=new();public bool Dead;public Gender gender;public Story story=new();public Style style=new();public Drawer Drawer=new();public ApparelTracker apparel=new();public RaceProps RaceProps=new();public Guest guest=new();public Faction Faction;public object lord;public void ExposeData(){}public void SpawnSetup(){} }
 public static class Log { public static int errors;public static void ErrorOnce(string s,int id)=>errors++;public static void Error(string s)=>errors++;public static void Warning(string s){}public static void WarningOnce(string s,int id){}public static void Message(string s){} }
 public struct IntVec3 { public int x,z;public bool IsValid;public IntVec3(int x,int y,int z){this.x=x;this.z=z;IsValid=true;}public static IntVec3 Invalid=>default;public bool InBounds(Map m)=>true;public bool Standable(Map m)=>!m.noCells;public Thing GetEdifice(Map m)=>m.rocks.TryGetValue((x,z),out var rock)?rock:null;public object GetDoor(Map m)=>null;public List<Thing> GetThingList(Map m){int cx=x,cz=z;return m.things.Where(t=>t.Position.x==cx&&t.Position.z==cz).ToList();}public float DistanceTo(IntVec3 b)=>(float)Math.Sqrt((x-b.x)*(x-b.x)+(z-b.z)*(z-b.z));public static IntVec3 operator +(IntVec3 a,IntVec3 b)=>new(a.x+b.x,0,a.z+b.z); }
 public class RoofGrid {public Dictionary<(int,int),RoofDef> roofs=new(); public RoofDef RoofAt(IntVec3 c)=>roofs.TryGetValue((c.x,c.z),out var r)?r:null;public void SetRoof(IntVec3 c,RoofDef r){if(r==null)roofs.Remove((c.x,c.z));else roofs[(c.x,c.z)]=r;}}
 public class FogGrid {public HashSet<(int,int)> revealed=new();public void Unfog(IntVec3 c)=>revealed.Add((c.x,c.z));}
 public class Map { public IntVec3 Center=new(40,0,35);public RoofGrid roofGrid=new();public FogGrid fogGrid=new();public Dictionary<(int,int),Thing> rocks=new();public object Parent;public List<Thing> things=new();public bool noCells;public Verse.AI.Reachability reachability=new();public Verse.AI.Group.LordManager lordManager=new(); }
 public static class GenRadial { public static IEnumerable<IntVec3> RadialCellsAround(IntVec3 p,float radius,bool center){for(int x=-18;x<=18;x++)for(int z=-18;z<=18;z++)yield return p+new IntVec3(x,0,z);} }
 public static class GenSpawn { public static int calls,failBefore,failAfter;public static void Spawn(Pawn p,IntVec3 c,Map m){calls++;if(failBefore>0){failBefore--;throw new Exception("before");}p.Spawned=true;p.Position=c;p.Map=m;m.things.Add(p);if(failAfter>0){failAfter--;throw new Exception("after");}} }
 public static class PawnGenerator { public static int calls;public static Pawn GeneratePawn(PawnKindDef k,Faction f){calls++;return new Pawn {kindDef=k,Faction=f};} }
 public class TickManager { public int TicksGame; }
 public static class Find { public static TickManager TickManager=new(); }
 public static class ThingMaker { public static int calls; public static Thing MakeThing(ThingDef d,ThingDef s){calls++;return new Apparel {def=d,Stuff=s};} }
}
namespace RimWorld {
 public class StatDef:Def {}
 public class StatModifier { public StatDef stat;public float value; }
 public static class StatDefOf {public static StatDef ArmorRating_Sharp=new(),ArmorRating_Blunt=new(),ArmorRating_Heat=new();}
 public class PawnKindDef:Def {}
 public static class BodyTypeDefOf { public static object Male=new(); }
 public static class BeardDefOf { public static object NoBeard=new(); }
 public static class ThingDefOf { public static ThingDef Cloth; }
 public class RoofDefOf {public static RoofDef RoofRockThick=new(){isNatural=true},RoofRockThin=new(){isNatural=true},RoofConstructed=new();}
 public class Apparel:Thing { public ThingDef Stuff; }
 public static class ApparelUtility { public static bool CanWearTogether(ThingDef a,ThingDef b,object body)=>a.layer!=b.layer; }
 public enum QuestState { Ongoing,Ended }
 public class Quest { public QuestState State; }
 public class Site { public Faction Faction; }
 public enum FactionRelationKind { Neutral,Hostile }
 public class FactionRelation { public Faction other;public FactionRelationKind kind;public int baseGoodwill;public FactionRelation(Faction other,FactionRelationKind kind){this.other=other;this.kind=kind;} }
 public class Faction {public bool Hidden;public string Name;public Dictionary<Faction,FactionRelation> relations=new();public void SetRelation(FactionRelation r)=>relations[r.other]=r;}
}
namespace Verse.AI {
 public enum PathEndMode { OnCell }
 public enum TraverseMode { PassDoors }
 public struct TraverseParms { public static TraverseParms For(TraverseMode m)=>new(); }
 public class Reachability { public bool CanReach(IntVec3 from,IntVec3 to,PathEndMode end,TraverseParms t)=>true; }
}
namespace Verse.AI.Group {
 public class LordJob_DefendPoint {public IntVec3 post; public float wander; public LordJob_DefendPoint(IntVec3 p,float wanderRadius,float defendRadius,bool isCaravanSendable,bool addFleeToil){post=p;wander=wanderRadius;}}
 public class Lord {public object LordJob;public List<Pawn> ownedPawns;}
 public class LordManager { public void RemoveLord(Lord l){foreach(var p in l.ownedPawns)p.lord=null;} }
 public static class LordMaker {public static void MakeNewLord(Faction f,LordJob_DefendPoint j,Map m,List<Pawn> p){var lord=new Lord{LordJob=j,ownedPawns=p};foreach(var v in p)v.lord=lord;} }
 public static class Extensions {public static Lord GetLord(this Pawn p)=>p.lord as Lord;}
}
namespace AragornArmy {
 public static class AragornMod {public static AragornSettings Config=new();}
 public static class ProfanedEncounterUtility {public static Faction enemy=new();public static Faction GetOrCreateFaction()=>enemy;}
 internal static class GhostDefinitions {
  public static bool IsGhost(Pawn p)=>p?.kindDef?.defName.StartsWith("AR_Ghost")==true;
  public static bool IsAragorn(Pawn p)=>p?.kindDef?.defName=="AR_Aragorn";
  public static void RemoveForeignQuestWard(Pawn p){}
  /* ENSURE_QUEST_ARMOR */
  /* KING_UNARMED */
 }
 public sealed partial class AragornForgeGame {
  private bool built=true,completed;private Quest quest=new();private Site site=new(){Faction=new(){Hidden=true,Name="Divine Order - Aragorn Forge"}};private Thing forge;private Pawn smith=new();
  private IntVec3 SmithStandCell=>forge.Position+new IntVec3(0,0,-2);private IntVec3 AragornStandCell=>forge.Position+new IntVec3(0,0,-5);
  public Map map;public AragornForgeGame(){map=new(){Parent=site};forge=new(){Spawned=true,Position=new(40,0,40),Map=map};}
  public void Run(){Find.TickManager.TicksGame+=600;EnsureForgeDefenders(map);}
  public List<ForgeDefenderSlot> Slots=>defenderSlots;
  public void Close(){quest.State=QuestState.Ended;}
  public void Save()=>ExposeDefenders();
  public bool RelationsOK=>site.Faction.relations[ProfanedEncounterUtility.enemy].kind==FactionRelationKind.Hostile&&ProfanedEncounterUtility.enemy.relations[site.Faction].kind==FactionRelationKind.Hostile;
 }
}
class Program {
 static int checks;
 static void Check(bool b,string text){checks++;if(!b)throw new Exception(text);}
 static void Near(float a,float b,string text)=>Check(Math.Abs(a-b)<.0001f,text+" "+a+" != "+b);
 static Pawn Pawn(string kind)=>new(){kindDef=new(){defName=kind}};
 static Hediff Add(Pawn p,string name,float severity){var d=DefDatabase<HediffDef>.GetNamedSilentFail(name);var h=HediffMaker.MakeHediff(d,p);h.Severity=severity;p.health.AddHediff(h);return h;}
 static HediffStage PatchedStage(Hediff effect){object[] args={effect,effect.CurStage};typeof(DisableLegacyGhostArmor).GetMethod("Postfix",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static).Invoke(null,args);return (HediffStage)args[1];}
 static void Main(){
  foreach(string n in new[]{"AR_QuestArmor","AR_GhostClassArmor","AI_IntrinsicArmorWear","Injury"})DefDatabase<HediffDef>.AllDefsListForReading.Add(new(){defName=n});
  DefDatabase<HediffDef>.GetNamedSilentFail("AR_GhostClassArmor").stages=new(){/* GHOST_ARMOR_STAGES */};
  string[] roles={"Sword","Archer","Grenadier","Axe","Captain","King"};int[] counts={3,3,2,2,2,1};float[] expected={512,450,450,555,575,600};
  for(int r=0;r<roles.Length;r++)for(int i=0;i<=counts[r];i++){
   string kind=i==0?"AR_Ghost"+roles[r]:"AR_GhostSpirit"+roles[r]+(r==5?"":i.ToString("00"));var p=Pawn(kind);
   Add(p,"AR_QuestArmor",1);Add(p,"AR_QuestArmor",1);var wear=Add(p,"AI_IntrinsicArmorWear",.4f);var injury=Add(p,"Injury",.8f);
   foreach(float f in Enumerable.Range(10,31).Select(n=>n/20f)){
    AragornMod.Config.ghostArmorEnabled=true;AragornMod.Config.ghostArmorMultiplier=f;
    for(int repeat=0;repeat<3;repeat++)GhostDefinitions.EnsureQuestArmor(p);
    Check(p.health.hediffSet.hediffs.Count(h=>h.def.defName=="AR_GhostClassArmor")==1,"single class armor");
    Check(!p.health.hediffSet.hediffs.Any(h=>h.def.defName=="AR_QuestArmor"),"legacy removed");
    var classArmor=p.health.hediffSet.hediffs.Single(h=>h.def.defName=="AR_GhostClassArmor");
    var stage=classArmor.CurStage;
    Check(object.ReferenceEquals(stage,classArmor.def.stages.Last(s=>s.minSeverity<=classArmor.Severity)),"native stage equals live stage");
    Near(classArmor.Severity,GhostArmorRules.StageIndex(p.kindDef.defName,true,f)+1,"native severity synchronized");
    Check(stage.statOffsets.Count==3,"all armor channels");foreach(var stat in stage.statOffsets)Near(stat.value,expected[r]*f/100,"class bonus");
    Near(wear.Severity,.4f,"wear unchanged");Near(injury.Severity,.8f,"injury unchanged");
    AragornMod.Config.ghostArmorEnabled=false;foreach(var stat in p.health.hediffSet.hediffs.Single(h=>h.def.defName=="AR_GhostClassArmor").CurStage.statOffsets)Near(stat.value,0,"live disable without refresh");
   }
  }
  // Exhaustively check live and native stage selection for 13 current + 6 legacy kinds.
  foreach(var kind in new[]{"AR_GhostSpiritSword01","AR_GhostSpiritSword02","AR_GhostSpiritSword03","AR_GhostSpiritArcher01","AR_GhostSpiritArcher02","AR_GhostSpiritArcher03","AR_GhostSpiritGrenadier01","AR_GhostSpiritGrenadier02","AR_GhostSpiritAxe01","AR_GhostSpiritAxe02","AR_GhostSpiritCaptain01","AR_GhostSpiritCaptain02","AR_GhostSpiritKing","AR_GhostSword","AR_GhostArcher","AR_GhostGrenadier","AR_GhostAxe","AR_GhostCaptain","AR_GhostKing"})
  {
   var p=Pawn(kind);
   var existingClassArmor=Add(p,"AR_GhostClassArmor",1);
   float expectedBase=kind.Contains("Sword")?512f:kind.Contains("Axe")?555f:kind.Contains("Captain")?575f:kind.Contains("King")?600f:450f;
   for(int step=10;step<=40;step++)
   {
    float f=step/20f;AragornMod.Config.ghostArmorEnabled=true;AragornMod.Config.ghostArmorMultiplier=f;
    GhostDefinitions.EnsureQuestArmor(p);
    var native=existingClassArmor.def.stages.Last(s=>s.minSeverity<=existingClassArmor.Severity);
    Check(object.ReferenceEquals(native,existingClassArmor.CurStage),"native stage reference");
    foreach(var stat in native.statOffsets)Near(stat.value,expectedBase*f/100f,"native class armor value");
    AragornMod.Config.ghostArmorEnabled=false;GhostDefinitions.EnsureQuestArmor(p);
    Near(existingClassArmor.Severity,1,"inactive native severity");foreach(var stat in existingClassArmor.CurStage.statOffsets)Near(stat.value,0,"disabled native offsets");
   }
  }
  var savedGhost=Pawn("AR_GhostSpiritKing");var oldArmor=Add(savedGhost,"AR_QuestArmor",1);
  object[] args={oldArmor,oldArmor.CurStage};typeof(DisableLegacyGhostArmor).GetMethod("Postfix",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static).Invoke(null,args);Check(((HediffStage)args[1]).statOffsets.Count==0,"legacy stage neutral before migration");
  Scribe.mode=LoadSaveMode.PostLoadInit;typeof(LoadGhostClassArmor).GetMethod("Postfix",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static).Invoke(null,new object[]{savedGhost});Scribe.mode=LoadSaveMode.Inactive;Check(savedGhost.health.hediffSet.hediffs.Single().def.defName=="AR_GhostClassArmor","unspawned load migration");
  foreach(float bad in new[]{float.NaN,float.PositiveInfinity,float.NegativeInfinity})Near(GhostArmorRules.NormalizeMultiplier(bad),1,"invalid setting");
  Near(GhostArmorRules.NormalizeMultiplier(-8),.5f,"min clamp");Near(GhostArmorRules.NormalizeMultiplier(8),2f,"max clamp");Near(GhostArmorRules.NormalizeMultiplier(1.13f),1.15f,"step");
  var enemy=Pawn("BotchJob_Profaned");var ew=Add(enemy,"AI_IntrinsicArmorWear",.7f);AragornMod.Config.questArmorEnabled=true;GhostDefinitions.EnsureQuestArmor(enemy);Near(enemy.health.hediffSet.hediffs.Last().CurStage.statOffsets[0].value,10,"Profaned unchanged");AragornMod.Config.questArmorEnabled=false;GhostDefinitions.EnsureQuestArmor(enemy);Near(enemy.health.hediffSet.hediffs.Last().CurStage.statOffsets[0].value,0,"Profaned off");Near(ew.Severity,.7f,"Profaned wear");
  Scribe.data=new(){{"questArmorEnabled",false}};Scribe.mode=LoadSaveMode.LoadingVars;var settings=new AragornSettings();settings.ExposeData();Check(settings.ghostArmorEnabled,"missing ghost switch independently defaults on");settings.ghostArmorEnabled=true;Scribe.mode=LoadSaveMode.Saving;settings.ExposeData();Scribe.mode=LoadSaveMode.LoadingVars;var settings2=new AragornSettings();settings2.ExposeData();Check(settings2.ghostArmorEnabled&&!settings2.questArmorEnabled,"separate bool roundtrip");Scribe.mode=LoadSaveMode.Inactive;
  foreach(string n in new[]{"BotchJob_DivineOrderKnight","BotchJob_DivineOrderSharpshooter"})DefDatabase<PawnKindDef>.AllDefsListForReading.Add(new(){defName=n});
  var forge=new AragornForgeGame();GenSpawn.failBefore=1;forge.Run();Check(forge.Slots.Count(s=>s.deployed)==9,"partial spawn");var pending=forge.Slots[0].pending;int generated=PawnGenerator.calls;forge.Run();Check(PawnGenerator.calls==generated&&forge.Slots[0].pawn==pending,"retry same pawn");Check(forge.Slots.Count(s=>s.deployed)==10&&forge.RelationsOK,"ten and both hostile relations");Check(forge.Slots.Count(s=>s.pawn.kindDef.defName.EndsWith("Knight"))==6,"six melee");Check(forge.Slots.All(s=>s.pawn.lord!=null&&!s.pawn.guest.Recruitable),"defend and unrecruitable");forge.Slots[0].pawn.Dead=true;int calls=GenSpawn.calls;forge.Run();Check(calls==GenSpawn.calls,"no resurrection");Scribe.data=new();Scribe.mode=LoadSaveMode.Saving;forge.Save();Scribe.mode=LoadSaveMode.LoadingVars;forge.Save();Scribe.mode=LoadSaveMode.Inactive;forge.Run();Check(calls==GenSpawn.calls,"save state no duplicate");
  var positions=new AragornForgeGame();positions.Run();
  Check(positions.Slots.All(s=>s.post.IsValid && s.postLordAssigned),"all posts assigned");
  Check(positions.Slots.Select(s=>(s.post.x,s.post.z)).Distinct().Count()==10,"unique posts");
  Check(positions.Slots.Any(s=>s.post.z>=48)&&positions.Slots.Any(s=>s.post.z<=22)&&positions.Slots.Any(s=>s.post.x<=25)&&positions.Slots.Any(s=>s.post.x>=55),"all four exterior approaches");
  Check(positions.Slots.All(s=>ForgeExteriorLayout.OutsideWall(s.post,positions.map.Center)),"every post beyond hall wall");
  Check(positions.Slots.All(s=>ForgeExteriorLayout.OutsideWall(s.pawn.Position,positions.map.Center)),"initial spawn outside hall");
  var roofMap=new Map();var open=new IntVec3(40,0,40);var border=new IntVec3(56,0,48);var naturalRock=new IntVec3(57,0,49);var playerRoof=new IntVec3(41,0,40);var outside=new IntVec3(58,0,35);
  roofMap.roofGrid.SetRoof(open,RoofDefOf.RoofRockThick);roofMap.roofGrid.SetRoof(border,RoofDefOf.RoofRockThin);
  roofMap.rocks[(57,49)]=new Thing{def=new ThingDef{building=new BuildingProperties{isNaturalRock=true}}};
  roofMap.roofGrid.SetRoof(naturalRock,RoofDefOf.RoofRockThick);roofMap.roofGrid.SetRoof(playerRoof,RoofDefOf.RoofConstructed);roofMap.roofGrid.SetRoof(outside,RoofDefOf.RoofRockThick);
  Check(ForgeExteriorLayout.RepairOpenRoofAndFog(roofMap)==2,"remove natural roofs only in cleared footprint");
  Check(roofMap.roofGrid.RoofAt(open)==null&&roofMap.roofGrid.RoofAt(border)==null,"roof strip removed");
  Check(roofMap.fogGrid.revealed.Contains((40,40))&&roofMap.fogGrid.revealed.Contains((56,48)),"cleared open cells visible");
  Check(roofMap.roofGrid.RoofAt(naturalRock)==RoofDefOf.RoofRockThick&&roofMap.roofGrid.RoofAt(playerRoof)==RoofDefOf.RoofConstructed&&roofMap.roofGrid.RoofAt(outside)==RoofDefOf.RoofRockThick,"intact rock constructed roof and external roof preserved");
  Check(!roofMap.fogGrid.revealed.Contains((57,49))&&!roofMap.fogGrid.revealed.Contains((41,40))&&!roofMap.fogGrid.revealed.Contains((58,35)),"no revealing protected roof cells");
  Check(ForgeExteriorLayout.RepairOpenRoofAndFog(roofMap)==0,"roof repair idempotent");
  foreach(var s in positions.Slots){
   var j=(Verse.AI.Group.LordJob_DefendPoint)((Verse.AI.Group.Lord)s.pawn.lord).LordJob;
   Check(j.post.x==s.post.x&&j.post.z==s.post.z&&j.wander==1.5f,"individual defend point");
   s.post=new IntVec3(40,0,40);s.postLordAssigned=true; // dev25 saved interior post with valid lord
  }
  var previous=positions.Slots.Select(s=>s.pawn).ToArray();calls=GenSpawn.calls;positions.Run();
  Check(positions.Slots.Select(s=>s.pawn).SequenceEqual(previous)&&GenSpawn.calls==calls,"old garrison migrated without spawn");
  Check(positions.Slots.All(s=>s.postLordAssigned&&ForgeExteriorLayout.OutsideWall(s.post,positions.map.Center)),"old interior lords migrated");
  var lords=positions.Slots.Select(s=>s.pawn.lord).ToArray();positions.Run();Check(positions.Slots.Select(s=>s.pawn.lord).SequenceEqual(lords),"stable lords after migration");
  foreach(string kind in new[]{"AR_GhostSpiritKing","AR_GhostKing","AR_GhostSpiritSword01","AR_Aragorn"}){
   var k=Pawn(kind);k.equipment.Primary=new object();GhostDefinitions.EnsureKingUnarmed(k);GhostDefinitions.EnsureKingUnarmed(k);
   bool king=kind.EndsWith("King");Check((k.equipment.Primary==null)==king&&k.equipment.cleared==(king?1:0),"only kings disarmed, idempotent");
  }
  var late=new AragornForgeGame();GenSpawn.failAfter=1;late.Run();late.Run();Check(late.map.things.Count==10,"throw after spawn no duplicate");var old=new AragornForgeGame();old.Close();calls=GenSpawn.calls;old.Run();Check(calls==GenSpawn.calls,"closed map no migration");
  var clothCat=new StuffCategoryDef();ThingDefOf.Cloth=new(){defName="Cloth",stuffProps=new(){categories=new(){clothCat}}};DefDatabase<ThingDef>.AllDefsListForReading.Add(ThingDefOf.Cloth);
  foreach(string n in new[]{"BotchJob_DivineOrderTunic","BotchJob_DivineOrderBreeches"})DefDatabase<ThingDef>.AllDefsListForReading.Add(new(){defName=n,MadeFromStuff=true,stuffCategories=new(){clothCat},layer=n});
  foreach(string n in new[]{"Long","Flowy","Custom"})DefDatabase<HairDef>.AllDefsListForReading.Add(new(){defName=n});
  var hero=Pawn("AR_Aragorn");AragornAppearance.Ensure(hero,true);Check(hero.apparel.WornApparel.Count==2&&hero.apparel.WornApparel.All(a=>a.Stuff==ThingDefOf.Cloth),"two fabric clothes");hero.story.hairDef=DefDatabase<HairDef>.GetNamedSilentFail("Custom");hero.apparel.WornApparel.Clear();AragornAppearance.Ensure(hero,false);Check(hero.apparel.WornApparel.Count==0&&hero.story.hairDef.defName=="Custom","no equipment or hair lock");
  var legacy=Pawn("AR_Aragorn");var armor=new Apparel{def=new(){defName="BotchJob_CrusaderArmor",layer="outer"}};legacy.apparel.WornApparel.Add(armor);AragornAppearance.Ensure(legacy,false);AragornAppearance.Ensure(legacy,false);Check(legacy.apparel.WornApparel.Count==3&&legacy.apparel.WornApparel.Contains(armor),"legacy gear retained idempotently");
  Scribe.data=new();Scribe.mode=LoadSaveMode.Saving;typeof(SaveAragornAppearance).GetMethod("Postfix",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static).Invoke(null,new object[]{hero});var restoredHero=Pawn("AR_Aragorn");restoredHero.story.hairDef=DefDatabase<HairDef>.GetNamedSilentFail("Custom");Scribe.mode=LoadSaveMode.LoadingVars;typeof(SaveAragornAppearance).GetMethod("Postfix",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static).Invoke(null,new object[]{restoredHero});Scribe.mode=LoadSaveMode.Inactive;AragornAppearance.Ensure(restoredHero,false);Check(restoredHero.apparel.WornApparel.Count==0&&restoredHero.story.hairDef.defName=="Custom","appearance state roundtrip");
  var marked=Pawn("BotchJob_Profaned");var markedWear=Add(marked,"AI_IntrinsicArmorWear",.73f);var markedInjury=Add(marked,"Injury",.42f);var marker=Add(marked,"AR_QuestArmor",.01f);Add(marked,"AR_QuestArmor",1);
  foreach(float factor in Enumerable.Range(10,31).Select(n=>n/20f)){
   AragornMod.Config.questArmorEnabled=true;AragornMod.Config.questArmorMultiplier=factor;AragornMod.Config.ghostArmorEnabled=false;AragornMod.Config.ghostArmorMultiplier=.5f;
   GhostDefinitions.EnsureQuestArmor(marked);GhostDefinitions.EnsureQuestArmor(marked);
   Check(marked.health.hediffSet.hediffs.Count(h=>h.def.defName=="AR_QuestArmor")==1,"Profaned marker deduplicated");
   foreach(var stat in PatchedStage(marker).statOffsets)Near(stat.value,10f*factor,"Profaned all 31 slider positions");
   Near(markedWear.Severity,.73f,"Profaned factor preserves wear");Near(markedInjury.Severity,.42f,"Profaned factor preserves injury");
   AragornMod.Config.questArmorEnabled=false;foreach(var stat in PatchedStage(marker).statOffsets)Near(stat.value,0f,"Profaned immediate off");
   AragornMod.Config.ghostArmorEnabled=true;AragornMod.Config.ghostArmorMultiplier=2f;var independent=Pawn("AR_GhostSpiritKing");GhostDefinitions.EnsureQuestArmor(independent);Near(independent.health.hediffSet.hediffs.Single().CurStage.statOffsets[0].value,12f,"ghost independent of disabled Profaned");
  }
  var unrelated=Pawn("BotchJob_Profaned");QuestArmorStages.RefreshExisting(unrelated);Check(unrelated.health.hediffSet.hediffs.Count==0,"ordinary Profaned never marked");
  var other=Add(unrelated,"Injury",.6f);object[] untouched={other,other.CurStage};var original=untouched[1];typeof(DisableLegacyGhostArmor).GetMethod("Postfix",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static).Invoke(null,untouched);Check(object.ReferenceEquals(original,untouched[1]),"unrelated stage untouched");
  Scribe.data=new(){{"questArmorEnabled",false},{"ghostArmorEnabled",true},{"ghostArmorMultiplier",1.5f}};Scribe.mode=LoadSaveMode.LoadingVars;var upgrade=new AragornSettings();upgrade.ExposeData();Near(upgrade.questArmorMultiplier,1f,"dev23 new Profaned default");Near(upgrade.ghostArmorMultiplier,1.5f,"dev23 ghost setting preserved");Check(!upgrade.questArmorEnabled&&upgrade.ghostArmorEnabled,"dev23 switches preserved");upgrade.questArmorMultiplier=2f;upgrade.ghostArmorMultiplier=.5f;Scribe.mode=LoadSaveMode.Saving;upgrade.ExposeData();Scribe.mode=LoadSaveMode.LoadingVars;var reload=new AragornSettings();reload.ExposeData();Near(reload.questArmorMultiplier,2f,"Profaned factor persisted");Near(reload.ghostArmorMultiplier,.5f,"ghost factor persisted");Scribe.mode=LoadSaveMode.Inactive;
  Console.WriteLine("PASS dev23/dev24/dev25/dev26: "+checks+" production-logic checks; engine doubles, not an in-game test.");
 }
}
