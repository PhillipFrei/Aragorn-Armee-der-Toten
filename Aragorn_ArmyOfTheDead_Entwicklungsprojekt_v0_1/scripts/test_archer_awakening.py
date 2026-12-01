"""Execute production six-class opening, migration, completion and damage rules.
Minimal game doubles replace rendering, faction creation and actual pawn generation.
"""
from pathlib import Path
import os, subprocess, tempfile, re
root=Path(__file__).resolve().parents[1]
source=(root/'Aragorn_ArmyOfTheDead/Source/AragornClassTrials.cs').read_text()
def method(signature):
 a=source.index(signature); start=source.index('{',a); depth=1; i=start+1
 while depth:
  if source[i]=='{': depth+=1
  elif source[i]=='}': depth-=1
  i+=1
 return source[a:i]
def expression(signature):
 a=source.index(signature); return source[a:source.index(';',a)+1]
methods='\n'.join(method(s) for s in [
 'private static int ClassNumber(', 'private void TickTrialPreparation()', 'private IEnumerable<(int index, Thing grave)> SealedSarcophagi()',
 'private void MarkSarcophagusOpened(', 'private int TrialSpiritId(', 'private Pawn SpiritForSeal(',
 'private bool TryAwakenTrialSpirit(', 'private void OpenTrialSarcophagus(',
 'private void RecordDefeatedTrialSpirits()', 'private bool MigrateSimpleTrial()'])
methods+='\n'+'\n'.join(expression(s) for s in [
 'private int TrialSpiritCount =>', 'private static bool Cleared(', 'private bool TrialGuardsCleared =>', 'private bool TrialHasWaves =>', 'private bool TrialReadyToOpen =>','private int RemainingMarkers =>', 'private bool MarkerActivated(',
 'public bool IsQuestSarcophagus(', 'public string TrialDamageBlockReason(', 'private bool SimpleTrialComplete =>'])
ghost_source=(root/'Aragorn_ArmyOfTheDead/Source/GhostDefinitions.cs').read_text()
a=ghost_source.index('public static readonly string[] PawnKinds'); kinds=ghost_source[a:ghost_source.index(';',a)+1]
program=r'''
using System; using System.Linq; using System.Collections.Generic;
struct IntVec3 {
 public int x,z; public bool IsValid;
 public IntVec3(int x,int y,int z) { this.x=x; this.z=z; IsValid=true; }
 public static IntVec3 operator +(IntVec3 a,IntVec3 b)=>new IntVec3(a.x+b.x,0,a.z+b.z);
 public bool InBounds(Map m)=>true; public bool Standable(Map m)=>true; public object GetEdifice(Map m)=>null; public List<Thing> GetThingList(Map m)=>new List<Thing>();
 public float DistanceTo(IntVec3 b)=>(float)Math.Sqrt((x-b.x)*(x-b.x)+(z-b.z)*(z-b.z));
}
static class GenRadial { public static IEnumerable<IntVec3> RadialCellsAround(IntVec3 c,float radius,bool useCenter){yield return c;yield return c+new IntVec3(1,0,0);} }
static class RandomOrder { public static IEnumerable<T> InRandomOrder<T>(this IEnumerable<T> items)=>items; }
class MapPawns { public List<Pawn> AllPawnsSpawned=new List<Pawn>(); }
class Map { public MapPawns mapPawns=new MapPawns(); public IntVec3 Center = new IntVec3(50,0,50); }
class Thing { public bool Spawned=true,Destroyed; public Map Map; public IntVec3 Position; public IntVec3 DrawPos=>Position; }
class RaceProps { public bool Humanlike=true; }
class Kind { public string defName; }
class Pawn:Thing { public bool Dead,Downed; public Kind kindDef; public Faction Faction; public RaceProps RaceProps=new RaceProps(); }
class FactionDef { public string defName="BotchJob_ProfanedFaction"; }
class Faction { public FactionDef def=new FactionDef(); public static Faction OfPlayer = new Faction(); }
static class ProfanedEncounterUtility { public static Faction Value=new Faction(); public static Faction GetOrCreateFaction()=>Value;
 public static Harness Active; public static IntVec3 LastCenter; public static List<IntVec3> LastCells;
 public static List<Pawn> SpawnThemedGuards(Map map,IntVec3 center,Faction faction,int count,string role,List<IntVec3> positions){
  LastCenter=center;LastCells=positions;var result=new List<Pawn>();if(!Active.failGuards)result.Add(Active.AddGuard(false));return result;
 } }
static class GhostDefinitions { KINDS public static bool IsGhost(Pawn p)=>p?.kindDef?.defName.StartsWith("AR_Ghost")==true; }
class Color { public Color(float a,float b,float c){} }
static class FleckMaker { public static void ThrowDustPuffThick(IntVec3 p,Map m,float f,Color c){} }
static class Log { public static void Message(string s){} public static void Error(string s){} }
class LordJob_DefendPoint { public LordJob_DefendPoint(IntVec3 p,float wanderRadius,float defendRadius,bool isCaravanSendable,bool addFleeToil){} }
static class LordMaker { public static void MakeNewLord(Faction f,LordJob_DefendPoint j,Map m,List<Pawn> p){} }
static class AragornText { public static string T(string s)=>s; public static string F(string s,params object[] values)=>s; }
static class MessageTypeDefOf { public static object ThreatBig; }
static class AragornNotificationUI { public static void CombatFeedback(string s,Thing p){} public static void Reject(string s,Thing p){} public static void Attack(string s,Thing p,object q){} public static string Body(params string[] p)=>string.Join("\n",p); public static string Section(string a,string b)=>a+b; public static string Value(string a,string b)=>a+b; }
class Harness {
 static readonly int[] TrialBeginnings={0,3,6,8,10,12}, TrialEnds={3,6,8,10,12,13};
 int trialIndex,trialGravesOpened; bool trialCampaignActive=true,trialSimpleRulesApplied;
 List<Pawn> trialGhosts=new List<Pawn>(); List<Thing> trialMarkers=new List<Thing>();
 List<int> trialActivatedSarcophagi=new List<int>(),trialOpenedGraveIndices=new List<int>(),trialDefeatedSpiritIndices=new List<int>();
 object trialQuest; Map trialMap=new Map(); IntVec3 trialFortCenter; Pawn trialDuelChampion,trialDuelEnemy;
 int spawnCalls; bool failSpawn,throwSpawn;
 int Ticks,trialWavesSpawned=3,trialNextWaveTick;
 bool trialPreparationComplete,retry; public bool failGuards;
 List<Pawn> trialGuards=new List<Pawn>();
 void QueueTrialRetry(bool technical=false){retry=true;trialCampaignActive=false;}
 void AddDefenders(IntVec3 p,Faction f,int amount,string role){if(!failGuards)AddGuard();}
 void GuardMission(Faction f,bool includeGhosts){}
 public Pawn AddGuard(bool registered=true){var p=new Pawn{Map=trialMap,Faction=ProfanedEncounterUtility.Value,kindDef=new Kind{defName="ProfanedGuard"}};trialMap.mapPawns.AllPawnsSpawned.Add(p);if(registered)trialGuards.Add(p);return p;}
 void DefeatGuards(){foreach(var p in trialMap.mapPawns.AllPawnsSpawned)p.Downed=true;}

 Pawn SpawnQuestGhost(int id,IntVec3 p,Faction f) {
  spawnCalls++; if(throwSpawn)throw new Exception("generation failed"); if(failSpawn)return null;
  var g=new Pawn{kindDef=new Kind{defName=GhostDefinitions.PawnKinds[id]},Position=p,Map=trialMap,Faction=f};trialGhosts.Add(g);return g;
 }
 Thing AddTrialMarker(IntVec3 p) {var t=new Thing{Position=p,Map=trialMap};trialMarkers.Add(t);return t;}
 METHODS
 static void Check(bool b,string s){if(!b)throw new Exception(s);}
 static Harness New(int cls){var h=new Harness{trialIndex=TrialBeginnings[cls]};for(int i=0;i<h.TrialSpiritCount;i++)h.AddTrialMarker(new IntVec3(i*10,0,0));return h;}
 Pawn ColonistAt(int i)=>new Pawn{Map=trialMap,Faction=Faction.OfPlayer,Position=trialMarkers[i].Position};
 static void Main(){
  for(int cls=0;cls<6;cls++) {
   var h=New(cls); Check(h.MigrateSimpleTrial(),"new map migration");
   Check(h.trialGhosts.Count==0&&!h.SimpleTrialComplete,"no premature spawn/completion");
   for(int i=h.TrialSpiritCount-1;i>=0;i--) {
    var p=h.ColonistAt(i);h.OpenTrialSarcophagus(p);
    var g=h.SpiritForSeal(i);Check(g!=null&&h.MarkerActivated(i),"open each class in reverse order");
    Check(g.kindDef.defName==GhostDefinitions.PawnKinds[TrialBeginnings[cls]+i],"correct ghost");
    Check(h.TrialDamageBlockReason(g,null)==null,"no pawn ward");
    Check(h.TrialDamageBlockReason(h.trialMarkers[i],g)!=null,"coffin protected");
    h.OpenTrialSarcophagus(p);Check(h.spawnCalls==h.TrialSpiritCount-i,"repeat opening no duplicate");
    g.Spawned=false;h.RecordDefeatedTrialSpirits();Check(!h.trialDefeatedSpiritIndices.Contains(i),"despawn is not victory");
    g.Spawned=true;g.Downed=true;h.RecordDefeatedTrialSpirits();
   }
   Check(h.SimpleTrialComplete,"complete all six after preparation");
   // Saved defeat flags survive loss of corpse references and retain completion.
   string saved=System.Text.Json.JsonSerializer.Serialize(h.trialDefeatedSpiritIndices);
   h.trialDefeatedSpiritIndices=System.Text.Json.JsonSerializer.Deserialize<List<int>>(saved);h.trialGhosts.Clear();
   Check(h.SimpleTrialComplete,"defeat ledger survives reload/corpse loss");
   Check(h.TryAwakenTrialSpirit(0,h.trialMap.Center)&&h.spawnCalls==h.TrialSpiritCount,"no resurrection");
   var old=New(cls);
   for(int i=old.TrialSpiritCount-1;i>=0;i--)old.SpawnQuestGhost(TrialBeginnings[cls]+i,old.trialMap.Center,ProfanedEncounterUtility.Value);
   old.trialGhosts[0].Dead=true;
   Check(old.TrialDamageBlockReason(old.trialGhosts[0],null)==null,"old sealed pawn immediately damageable");
   Check(old.MigrateSimpleTrial()&&old.RemainingMarkers==0,"old pawns mark own coffins open");
   Check(old.spawnCalls==old.TrialSpiritCount,"migration no duplicates");
   Check(old.MigrateSimpleTrial()&&old.spawnCalls==old.TrialSpiritCount,"migration idempotent");
  }
  // Every class checks guards in the actual opening action, including
  // Profaned units that were not in the original registered guard list.
  for(int cls=0;cls<6;cls++){
   var h=New(cls);var guard=h.AddGuard(false);
   h.OpenTrialSarcophagus(h.ColonistAt(0));Check(h.spawnCalls==0,"living Profaned block opening");
   guard.Downed=true;h.OpenTrialSarcophagus(h.ColonistAt(0));Check(h.spawnCalls==1,"defeated guards permit opening");
   h.AddGuard();Check(h.TrialReadyToOpen,"preparation remains complete");
   Check(h.TrialDamageBlockReason(h.SpiritForSeal(0),null)==null,"new enemies never restore immunity");
  }
  foreach(int cls in new[]{4,5}){
   var h=New(cls);ProfanedEncounterUtility.Active=h;h.trialWavesSpawned=cls==4?1:0;h.AddGuard();
   h.TickTrialPreparation();Check(h.trialNextWaveTick==0,"no wave before guards defeated");
   while(h.trialWavesSpawned<3){
    h.DefeatGuards();h.TickTrialPreparation();int old=h.trialWavesSpawned;
    h.OpenTrialSarcophagus(h.ColonistAt(0));Check(h.spawnCalls==0,"waiting wave blocks action");
    // Round-trip the saved counter and scheduled tick, then resume.
    string save=System.Text.Json.JsonSerializer.Serialize(new[]{h.trialWavesSpawned,h.trialNextWaveTick});
    int[] state=System.Text.Json.JsonSerializer.Deserialize<int[]>(save);h.trialWavesSpawned=state[0];h.trialNextWaveTick=state[1];
    h.Ticks=h.trialNextWaveTick-1;h.TickTrialPreparation();Check(h.trialWavesSpawned==old,"delay respected");
    h.Ticks++;h.TickTrialPreparation();Check(h.trialWavesSpawned==old+1,"one wave spawned");
    Check(ProfanedEncounterUtility.LastCenter.DistanceTo(h.trialMap.Center)==0,"wave uses interior center");
    Check(ProfanedEncounterUtility.LastCells.All(c=>c.DistanceTo(h.trialMap.Center)<=8),"arrival slots stay inside complex");
    h.TickTrialPreparation();Check(h.trialWavesSpawned==old+1,"no duplicate wave");
   }
   h.OpenTrialSarcophagus(h.ColonistAt(0));Check(h.spawnCalls==0,"last wave must be defeated");
   h.DefeatGuards();h.TickTrialPreparation();h.OpenTrialSarcophagus(h.ColonistAt(0));Check(h.spawnCalls==1,"three completed waves unlock spirit");
  }
  var failedWave=New(4);ProfanedEncounterUtility.Active=failedWave;failedWave.trialWavesSpawned=1;failedWave.failGuards=true;
  failedWave.TickTrialPreparation();failedWave.Ticks=240;failedWave.TickTrialPreparation();Check(failedWave.retry&&!failedWave.trialPreparationComplete,"failed reinforcement never unlocks coffins");
  var oldOpen=New(5);oldOpen.trialWavesSpawned=0;oldOpen.MarkSarcophagusOpened(0);oldOpen.AddGuard();
  oldOpen.TickTrialPreparation();Check(oldOpen.trialPreparationComplete&&oldOpen.trialWavesSpawned==0,"old opened coffins not relocked");
  var failed=New(1);failed.failSpawn=true;failed.OpenTrialSarcophagus(failed.ColonistAt(0));Check(!failed.MarkerActivated(0),"failed spawn preserves seal");
  failed.failSpawn=false;failed.throwSpawn=true;failed.OpenTrialSarcophagus(failed.ColonistAt(0));Check(!failed.MarkerActivated(0),"exception preserves seal");
  failed.throwSpawn=false;failed.OpenTrialSarcophagus(failed.ColonistAt(0));Check(failed.MarkerActivated(0),"retry");
  var partial=New(2);partial.trialMarkers[0]=null;Check(partial.MigrateSimpleTrial()&&partial.trialMarkers.Count==2&&partial.trialMarkers.All(t=>t!=null),"repair missing marker without shifting identity");
  var extra=New(5);extra.AddTrialMarker(extra.trialMap.Center);extra.AddTrialMarker(extra.trialMap.Center);Check(extra.MigrateSimpleTrial()&&extra.trialMarkers.Count==1,"legacy extra markers");
  var shortMap=New(1);shortMap.trialMarkers.RemoveAt(2);Check(shortMap.MigrateSimpleTrial()&&shortMap.trialMarkers.Count==3,"legacy missing slot");
  var invalid=New(3);Check(!invalid.TryAwakenTrialSpirit(-1,invalid.trialMap.Center)&&!invalid.TryAwakenTrialSpirit(2,invalid.trialMap.Center),"bounds");
  var far=invalid.ColonistAt(0);far.Position=new IntVec3(100,0,100);invalid.OpenTrialSarcophagus(far);Check(invalid.spawnCalls==0,"distance check");
  var enemy=invalid.ColonistAt(0);enemy.Faction=ProfanedEncounterUtility.Value;invalid.OpenTrialSarcophagus(enemy);Check(invalid.spawnCalls==0,"faction check");
  ProfanedEncounterUtility.Value=null;Check(!invalid.TryAwakenTrialSpirit(0,invalid.trialMap.Center),"missing faction");
  Console.WriteLine("PASS: all 6 classes / 13 identities, opening order, normal pawn damage, coffin protection, duplicate prevention, saved defeat ledger, dev10/11 migration, legacy marker repair, spawn failure/retry action guards, map-wide Profaned gating, captain/king wave sequencing, wait persistence and old-save grandfathering.");
 }
}
'''.replace('KINDS',kinds).replace('METHODS',methods)
with tempfile.TemporaryDirectory(prefix='aragorn-trial-test-') as tmp:
 p=Path(tmp);(p/'Program.cs').write_text(program)
 (p/'Test.csproj').write_text('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><NuGetAudit>false</NuGetAudit></PropertyGroup></Project>')
 (p/'NuGet.Config').write_text('<configuration><packageSources><clear /></packageSources></configuration>')
 subprocess.run([os.environ.get('DOTNET_EXE','dotnet'),'run','--project',str(p/'Test.csproj'),'-c','Release','--verbosity','quiet'],check=True)
