using System;
using System.Reflection;
using System.Collections.Generic;
using AragornArmy;
using Verse;
using UnityEngine;

namespace HarmonyLib {
 public class HarmonyPatch:Attribute {public HarmonyPatch(Type t,string n,Type[] args){}}
 public class HarmonyPriority:Attribute {public HarmonyPriority(int n){}}
 public static class Priority {public const int First=800,Last=0;}
 public class Traverse {
  object target;string field;
  public static Traverse Create(object o)=>new Traverse{target=o};
  public Traverse Field(string s){field=s;return this;}
  public T GetValue<T>()=>(T)target.GetType().GetField(field,BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public).GetValue(target);
 }
}
namespace UnityEngine {
 public struct Vector3 {
  public float x,y,z;
  public Vector3(float x,float y,float z){this.x=x;this.y=y;this.z=z;}
  public static Vector3 operator +(Vector3 a,Vector3 b)=>new Vector3(a.x+b.x,a.y+b.y,a.z+b.z);
  public static Vector3 operator -(Vector3 a,Vector3 b)=>new Vector3(a.x-b.x,a.y-b.y,a.z-b.z);
  public float MagnitudeHorizontalSquared()=>x*x+z*z;
  public float AngleFlat()=>(float)(Math.Atan2(x,z)*180/Math.PI);
  public Vector3 RotatedBy(float degrees){double r=degrees*Math.PI/180;return new Vector3((float)(x*Math.Cos(r)+z*Math.Sin(r)),y,(float)(z*Math.Cos(r)-x*Math.Sin(r)));}
 }
}
namespace Verse {
 public enum Rot4 {North,East,South,West}
 public class Thing {public Vector3 DrawPos;}
 public class ThingWithComps:Thing {}
 public class Equipment {public ThingWithComps Primary;}
 public class JobDef {public bool neverShowWeapon;}
 public class Job {public JobDef def=new JobDef();}
 public class Stance_Busy {public bool neverAimWeapon;public Target focusTarg;}
 public class Stances {public object curStance;}
 public struct Cell {public Vector3 Pos;public Vector3 ToVector3Shifted()=>Pos;}
 public struct Target {public bool IsValid;public bool HasThing;public Thing Thing;public Cell Cell;}
 public class Map {public bool Hidden;}
 public struct IntVec3 {public bool Fogged(Map map)=>map?.Hidden==true;}
 public class Pawn:Thing {
  public IntVec3 Position; public Map Map=>new Map{Hidden=Hidden};
  public string Kind;public bool Spawned=true,Dead,Hidden;public Rot4 Rotation;
  public Equipment equipment=new Equipment();public Job CurJob=new Job();public Stances stances=new Stances();
 }
 public class PawnRenderer {
  private Pawn pawn;public PawnRenderer(Pawn p){pawn=p;}
  public void RenderPawnAt(Vector3 drawLoc,Rot4? rotOverride,bool neverAimWeapon){}
 }
 public static class PawnRenderUtility {
  public static List<(Thing weapon,Vector3 pos,float angle)> Draws=new();
  public static void DrawEquipmentAiming(Thing eq,Vector3 drawLoc,float aimAngle){
   if(DrawGhostWeaponOnce.Prefix(eq))Draws.Add((eq,drawLoc,aimAngle));
  }
 }
}
namespace AragornArmy {
 internal static class GhostDefinitions {
  internal static bool IsGhost(Pawn p)=>p?.Kind?.StartsWith("AR_Ghost",StringComparison.Ordinal)==true;
  internal static bool IsKing(Pawn p)=>p?.Kind=="AR_GhostKing"||p?.Kind=="AR_GhostSpiritKing";
 }
}
static class Test {
 static int count;
 static void Check(bool ok,string s){count++;if(!ok)throw new Exception(s);}
 static void Near(float a,float b,string s)=>Check(Math.Abs(a-b)<.0001f,s);
 static List<(Thing weapon,Vector3 pos,float angle)> Draws=>PawnRenderUtility.Draws;
 static void Draw(Pawn p,Rot4? facing=null,bool neverAim=false,int native=0,Action middle=null){
  var renderer=new PawnRenderer(p);
  RenderMissingGhostWeapons.Prefix(renderer,out var prior);
  try{
   for(int i=0;i<native;i++)PawnRenderUtility.DrawEquipmentAiming(p.equipment.Primary,new Vector3(4,5,6),80f);
   middle?.Invoke();
   RenderMissingGhostWeapons.Postfix(renderer,new Vector3(0,0,0),facing,neverAim);
  }finally{RenderMissingGhostWeapons.Finalizer(prior,null);}
 }
 static Pawn Make(string k)=>new Pawn{Kind=k,equipment=new Equipment{Primary=new ThingWithComps()}};
 static void Main(){
  var kinds=new[]{"AR_GhostSpiritSword01","AR_GhostSpiritSword02","AR_GhostSpiritSword03","AR_GhostSpiritArcher01","AR_GhostSpiritArcher02","AR_GhostSpiritArcher03","AR_GhostSpiritGrenadier01","AR_GhostSpiritGrenadier02","AR_GhostSpiritAxe01","AR_GhostSpiritAxe02","AR_GhostSpiritCaptain01","AR_GhostSpiritCaptain02","AR_GhostSword","AR_GhostArcher","AR_GhostGrenadier","AR_GhostAxe","AR_GhostCaptain"};
  foreach(var kind in kinds){
   var p=Make(kind);
   foreach(Rot4 facing in Enum.GetValues(typeof(Rot4))){
    p.Rotation=facing;
    p.stances.curStance=null;
    Draws.Clear();Draw(p);Check(Draws.Count==1,"idle fallback "+kind+facing);
    Near(Draws[0].angle,facing==Rot4.West?217:143,"idle angle");
    Near(Draws[0].pos.x,facing==Rot4.East?.2f:facing==Rot4.West?-.2f:0,"idle x");
    Near(Draws[0].pos.z,facing==Rot4.North?-.11f:-.22f,"idle z");
    p.stances.curStance=new Stance_Busy{focusTarg=new Target{IsValid=true,HasThing=true,Thing=new Thing{DrawPos=new Vector3(2,0,0)}}};
    Draws.Clear();Draw(p,native:1);Check(Draws.Count==1,"native only");Near(Draws[0].angle,80,"native animation preserved");Near(Draws[0].pos.x,4,"native position preserved");
    Draws.Clear();Draw(p,native:3);Check(Draws.Count==1,"duplicate calls filtered");
    Draws.Clear();Draw(p);Check(Draws.Count==1,"attack fallback");Near(Draws[0].angle,90,"attack aim");
    Draws.Clear();Draw(p,Rot4.West,true);Check(Draws.Count==1,"never aim fallback");Near(Draws[0].angle,217,"never aim honored");
    Draws.Clear();Draw(p,native:1);Draw(p,native:1);Check(Draws.Count==2,"two legitimate renders same frame");
   }
  }
  var ghost=Make(kinds[0]);var normal=Make("AR_Aragorn");var other=Make(kinds[1]);
  Draws.Clear();Draw(ghost,native:1,middle:()=>Draw(normal,native:2));Check(Draws.Count==3,"nested normal unmodified");
  Draws.Clear();Draw(ghost,native:1,middle:()=>Draw(other,native:2));Check(Draws.Count==2,"nested ghost isolated");
  Draws.Clear();Draw(ghost,native:1,middle:()=>PawnRenderUtility.DrawEquipmentAiming(normal.equipment.Primary,new Vector3(),0));Check(Draws.Count==2,"other equipment untouched");
  Draws.Clear();Draw(normal,native:2);Check(Draws.Count==2,"ordinary pawn untouched");
  Draws.Clear();foreach(var k in new[]{"AR_GhostKing","AR_GhostSpiritKing"}){var king=Make(k);Draw(king,native:2);Draw(king);}Check(Draws.Count==0,"king always unarmed");
  Draws.Clear();ghost.Hidden=true;Draw(ghost);ghost.Hidden=false;ghost.Spawned=false;Draw(ghost);ghost.Spawned=true;ghost.Dead=true;Draw(ghost);ghost.Dead=false;ghost.CurJob.def.neverShowWeapon=true;Draw(ghost);ghost.CurJob.def.neverShowWeapon=false;Check(Draws.Count==0,"no hidden/dead/unspawned/forbidden fallback");
  Draws.Clear();try{Draw(ghost,middle:()=>throw new InvalidOperationException());}catch(InvalidOperationException){};PawnRenderUtility.DrawEquipmentAiming(ghost.equipment.Primary,new Vector3(),0);PawnRenderUtility.DrawEquipmentAiming(ghost.equipment.Primary,new Vector3(),0);Check(Draws.Count==2,"exception restores scope");
  Draws.Clear();ghost.equipment.Primary=null;Draw(ghost);Check(Draws.Count==0,"unarmed fallback absent");
  Console.WriteLine("PASS AP4: "+count+" checks; all armed current and legacy ghosts, four facings, native/fallback deduplication, nested renders, hidden and unarmed king.");
 }
}
