using System;
using System.Reflection;
using AragornArmy;
using RimWorld;
using Verse;
namespace HarmonyLib {
 public class HarmonyPatch:Attribute {
  public HarmonyPatch(Type t,string n){}
  public HarmonyPatch(Type t,string n,Type[] args){}
 }
 public static class AccessTools {
  public static FieldInfo Field(Type t,string n)=>t.GetField(n,BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance);
 }
}
namespace Verse {
 public class Thing {public Pawn Owner;}
 public class Pawn:Thing {public string Kind;}
 public class Verb {}
 public class VerbProperties {
  public float GetHitChanceFactor(Thing equipment,float dist)=>.4f;
  public float GetForceMissFactorFor(Thing equipment,Pawn caster)=>1f;
 }
 public struct LocalTargetInfo {}
 public struct ShotReport {
  private float forcedMissRadius;
  public float cover,weather,smoke,size;
  public float Scatter=>forcedMissRadius;
  public ShotReport(float scatter,float cover,float weather,float smoke,float size){forcedMissRadius=scatter;this.cover=cover;this.weather=weather;this.smoke=smoke;this.size=size;}
  public static ShotReport HitReportFor(Thing caster,Verb verb,LocalTargetInfo target)=>default;
  public static float HitFactorFromShooter(Thing caster,float distance,float? acc=null)=>.2f;
 }
 public static class Log {public static void WarningOnce(string s,int id){throw new Exception(s);}}
}
namespace RimWorld {
 public class StatDef {public string defName;}
 public struct StatRequest {public Thing Thing;}
 public class StatWorker {public float GetValue(StatRequest req,bool applyPostProcess)=>0;}
}
namespace AragornArmy {
 internal static class GhostDefinitions {public static bool IsGhost(Pawn pawn)=>pawn?.Kind?.StartsWith("AR_Ghost",StringComparison.Ordinal)==true;}
 internal static class GhostAttackDamage {public static Pawn EquipmentOwner(Thing equipment)=>equipment?.Owner;}
}
static class Test {
 static int count;
 static void Near(float actual,float expected,string label){count++;if(Math.Abs(actual-expected)>1e-6f)throw new Exception(label+": "+actual+" != "+expected);}
 static float Stat(Thing thing,string name,float value){
  GhostAccuracyStats.Postfix(new StatRequest{Thing=thing},new StatDef{defName=name},ref value);return value;
 }
 static void Main(){
  var kinds=new[]{"AR_GhostSpiritSword01","AR_GhostSpiritSword02","AR_GhostSpiritSword03","AR_GhostSpiritArcher01","AR_GhostSpiritArcher02","AR_GhostSpiritArcher03","AR_GhostSpiritGrenadier01","AR_GhostSpiritGrenadier02","AR_GhostSpiritAxe01","AR_GhostSpiritAxe02","AR_GhostSpiritCaptain01","AR_GhostSpiritCaptain02","AR_GhostSpiritKing","AR_GhostSword","AR_GhostArcher","AR_GhostGrenadier","AR_GhostAxe","AR_GhostCaptain","AR_GhostKing"};
  foreach(var kind in kinds){
   var p=new Pawn{Kind=kind};
   var weapon=new Thing{Owner=p};
   Near(Stat(p,"MeleeHitChance",.25f),.95f,"melee "+kind);
   Near(Stat(p,"ShootingAccuracyPawn",.8f),1f,"per-cell accuracy");
   foreach(var distance in new[]{"Touch","Short","Medium","Long"})Near(Stat(p,"ShootingAccuracyFactor_"+distance,.3f),.99f,"distance "+distance);
   Near(Stat(p,"MeleeDodgeChance",.15f),.15f,"dodge unaffected");
   Near(Stat(p,"ArmorRating_Sharp",4.5f),4.5f,"AP1 unaffected");
   foreach(float distance in new[]{1f,3f,12f,25f,40f,80f}){
    float aim=(float)Math.Pow(.8f,distance);
    GhostShooterAccuracy.Postfix(p,ref aim);Near(aim,.99f,"aim distance "+distance);
    float equipment=.45f;GhostWeaponAccuracy.Postfix(weapon,ref equipment);Near(equipment,1f,"weapon factor");
    Near(aim*equipment,.99f,"neutral target aim");
    Near(aim*equipment*.7f*.8f*.5f,.2772f,"cover weather smoke remain");
   }
   foreach(float radius in new[]{0f,1f,1.9f,5f}){
    float scatter=1f;GhostForcedScatter.Postfix(p,ref scatter);Near(radius*scatter,0f,"effective scatter");
    var report=new ShotReport(radius,.5f,.8f,.7f,1f);
    var original=report;GhostAccuracyReport.Postfix(p,ref report);
    Near(report.Scatter,0f,"readout scatter");
    Near(original.Scatter,radius,"original report unchanged");
    Near(report.cover,.5f,"cover preserved");Near(report.weather,.8f,"weather preserved");Near(report.smoke,.7f,"smoke preserved");Near(report.size,1f,"size preserved");
   }
   weapon.Owner=null;float dropped=.45f;GhostWeaponAccuracy.Postfix(weapon,ref dropped);Near(dropped,.45f,"dropped weapon unchanged");
  }
  foreach(var kind in new[]{"AR_Aragorn","BotchJob_Profaned","BotchJob_DivineOrderKnight","Mechanoid"}){
   var p=new Pawn{Kind=kind};var w=new Thing{Owner=p};
   Near(Stat(p,"MeleeHitChance",.4f),.4f,"ordinary melee");
   float aim=.2f;GhostShooterAccuracy.Postfix(p,ref aim);Near(aim,.2f,"ordinary aim");
   float equipment=.4f;GhostWeaponAccuracy.Postfix(w,ref equipment);Near(equipment,.4f,"ordinary weapon");
   float scatter=1f;GhostForcedScatter.Postfix(p,ref scatter);Near(scatter,1f,"ordinary scatter");
   var report=new ShotReport(1.9f,.5f,.8f,.7f,1f);GhostAccuracyReport.Postfix(p,ref report);Near(report.Scatter,1.9f,"ordinary report");
  }
  Near(Stat(null,"MeleeHitChance",.2f),.2f,"abstract stat untouched");
  Console.WriteLine("PASS AP3: "+count+" checks; all 19 kinds, range-independent accuracy, scatter and readout, unchanged cover/dodge/weather and ordinary pawns.");
 }
}
