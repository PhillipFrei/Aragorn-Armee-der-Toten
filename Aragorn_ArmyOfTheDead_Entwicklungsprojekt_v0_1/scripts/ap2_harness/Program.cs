using System;
using System.Collections.Generic;
using System.Text;
using AragornArmy;
using Verse;

namespace HarmonyLib {
 public class HarmonyPatch:Attribute {
  public HarmonyPatch(Type type,string name){}
  public HarmonyPatch(Type type,string name,Type[] args){}
 }
}
namespace UnityEngine {public struct Vector3 {}}
namespace RimWorld {}
namespace Verse {
 public class Thing { public object ParentHolder; }
 public class Pawn:Thing {public string Kind;}
 public class Pawn_EquipmentTracker {public Pawn pawn;}
 public class Tool {}
 public class HediffComp_VerbGiver {}
 public class ThingDef {}
 public struct LocalTargetInfo {}
 public enum ProjectileHitFlags {All}
 public class VerbProperties {
  public float AdjustedMeleeDamageAmount(Tool tool,Pawn attacker,Thing equipment,HediffComp_VerbGiver hediffCompSource)=>0;
  public float AdjustedArmorPenetration(Tool tool,Pawn attacker,Thing equipment,HediffComp_VerbGiver hediffCompSource)=>0;
 }
 public class ProjectileProperties { public int GetDamageAmount(Thing weapon,StringBuilder explanation)=>0; }
 public class Projectile:Thing {
  public Thing Launcher;
  public void Launch(Thing launcher,UnityEngine.Vector3 origin,LocalTargetInfo usedTarget,LocalTargetInfo intendedTarget,ProjectileHitFlags flags,bool preventFriendlyFire,Thing equipment,ThingDef targetCoverDef){Launcher=launcher;}
  public void ExposeData(){}
 }
 public enum LoadSaveMode {Inactive,Saving,LoadingVars}
 public static class Scribe {public static LoadSaveMode mode;public static Dictionary<string,bool> Data=new();}
 public static class Scribe_Values {public static void Look(ref bool value,string key,bool defaultValue=false){if(Scribe.mode==LoadSaveMode.Saving){if(value!=defaultValue)Scribe.Data[key]=value;}else if(Scribe.mode==LoadSaveMode.LoadingVars)value=Scribe.Data.TryGetValue(key,out bool x)?x:defaultValue;}}
}
namespace AragornArmy {
 internal static class GhostDefinitions { public static bool IsGhost(Pawn pawn)=>pawn?.Kind?.StartsWith("AR_Ghost",StringComparison.Ordinal)==true; }
}
static class Test {
 static int count;
 static void Check(bool ok,string name){count++;if(!ok)throw new Exception(name);}
 static float Melee(Pawn pawn,Thing eq,float value){GhostMeleeDamage.Postfix(pawn,eq,ref value);return value;}
 static int Display(Thing eq,int value){GhostProjectileDisplay.Postfix(eq,null,ref value);return value;}
 static int Shot(Projectile shot,Thing weapon,int value){
  GhostProjectileDamage.Prefix();
  try {value=Display(weapon,value);GhostProjectileDamage.Postfix(shot,ref value);return value;}
  finally {GhostProjectileDamage.Finalizer(null);}
 }
 static void Main(){
  var kinds=new[]{"AR_GhostSpiritSword01","AR_GhostSpiritSword02","AR_GhostSpiritSword03","AR_GhostSpiritArcher01","AR_GhostSpiritArcher02","AR_GhostSpiritArcher03","AR_GhostSpiritGrenadier01","AR_GhostSpiritGrenadier02","AR_GhostSpiritAxe01","AR_GhostSpiritAxe02","AR_GhostSpiritCaptain01","AR_GhostSpiritCaptain02","AR_GhostSpiritKing","AR_GhostSword","AR_GhostArcher","AR_GhostGrenadier","AR_GhostAxe","AR_GhostCaptain","AR_GhostKing"};
  var normal=new Pawn{Kind="BotchJob_Profaned"};
  var aragorn=new Pawn{Kind="AR_Aragorn"};
  var normalWeapon=new Thing{ParentHolder=new Pawn_EquipmentTracker{pawn=normal}};
  foreach(string kind in kinds){
   var ghost=new Pawn{Kind=kind};
   var weapon=new Thing{ParentHolder=new Pawn_EquipmentTracker{pawn=ghost}};
   Check(Melee(ghost,weapon,56)==168,kind+" armed melee");
   Check(Melee(ghost,null,10)==30,kind+" unarmed melee");
   Check(Melee(null,weapon,56)==168,kind+" equipped melee display");
   Check(Melee(normal,weapon,56)==56,kind+" explicit non-ghost attacker");
   PreserveGhostMeleePenetration.Prefix();
   try {Check(Melee(ghost,weapon,56)==56,kind+" original penetration input");
    PreserveGhostMeleePenetration.Prefix();try{Check(Melee(ghost,weapon,56)==56,"nested penetration");}finally{PreserveGhostMeleePenetration.Finalizer(null);}
    Check(Melee(ghost,weapon,56)==56,"outer penetration");
   }finally{PreserveGhostMeleePenetration.Finalizer(null);}
   Check(Melee(ghost,weapon,56)==168,"scope restored");
   Check(Display(weapon,10)==30,"arrow display");
   Check(Display(weapon,35)==105,"grenade display");
   var shot=new Projectile{Launcher=ghost};
   RememberGhostProjectile.Postfix(shot,ghost);
   Check(Shot(shot,weapon,10)==30,"arrow no double multiplication");
   Check(Shot(shot,weapon,35)==105,"explosion no double multiplication");
   Check(Shot(shot,weapon,34)==102,"captain projectile no double multiplication");
   shot.Launcher=null;weapon.ParentHolder=null;
   Check(Shot(shot,weapon,35)==105,"delayed projectile after ghost removed");
   Scribe.Data.Clear();Scribe.mode=LoadSaveMode.Saving;SaveGhostProjectile.Postfix(shot);
   var loaded=new Projectile();Scribe.mode=LoadSaveMode.LoadingVars;SaveGhostProjectile.Postfix(loaded);Scribe.mode=LoadSaveMode.Inactive;
   Check(Shot(loaded,null,35)==105,"delayed projectile save/load");
   Check(Display(weapon,35)==35,"dropped weapon original damage");
   Check(Shot(new Projectile{Launcher=ghost},null,10)==30,"legacy in-flight projectile with launcher");
   Check(Shot(new Projectile{Launcher=normal},normalWeapon,10)==10,"non-ghost projectile");
  }
  Check(Melee(normal,normalWeapon,56)==56,"Profaned unchanged");
  Check(Melee(aragorn,null,56)==56,"Aragorn unchanged");
  Check(Melee(null,null,56)==56,"shared abstract view unchanged");
  Check(Display(normalWeapon,35)==35,"normal weapon display");
  Check(Shot(new Projectile(),null,35)==35,"unattributed explosion unchanged");
  Check(GhostAttackDamage.Scale(0)==0 && GhostAttackDamage.Scale(-1)==-1 && GhostAttackDamage.Scale(int.MaxValue)==int.MaxValue,"edge cases");
  var failure=new Exception("scope");
  PreserveGhostMeleePenetration.Prefix();Check(ReferenceEquals(PreserveGhostMeleePenetration.Finalizer(failure),failure),"exception preserved");
  GhostProjectileDamage.Prefix();Check(ReferenceEquals(GhostProjectileDamage.Finalizer(failure),failure),"projectile exception preserved");
  Console.WriteLine("PASS AP2: "+count+" checks; all 19 kinds, melee/projectile damage, native display, penetration scope, delayed and saved shots, ordinary weapons unchanged.");
 }
}
