using System;
using System.Collections.Generic;
using System.Linq;
using AragornArmy;
namespace AragornArmy { internal static class AragornThreat { internal const int MaxEnemies=100; } }
class Mech { public int Id; public string Kind; }
static class Test {
 static int count, nextId;
 static void Check(bool ok,string s){count++;if(!ok)throw new Exception(s);}
 static void Near(float a,float b,string s)=>Check(Math.Abs(a-b)<.001f,s);
 static IEnumerable<Mech> Group(int n){for(int i=0;i<n;i++)yield return new Mech{Id=++nextId,Kind=i%2==0?"Vanilla":"Modded"};}
 static void Main(){
  var values=new[]{12,24,36,48,60,72,84,96,100,100};
  for(int i=0;i<values.Length;i++)Check(MechFortressThreat.MinimumCount((i+1)*.5f)==values[i],"slider "+i);
  Near(MechFortressThreat.Points(500),2000,"50 percent budget");
  Near(MechFortressThreat.Points(2500),10000,"4x budget");
  Near(MechFortressThreat.Points(100000),100000,"global points cap");
  Check(MechFortressThreat.Capacity(0,12)==12,"exact at minimum");
  Check(MechFortressThreat.Capacity(95,12)==5,"existing hostiles consume cap");
  Check(MechFortressThreat.Capacity(101,24)==0,"already capped");
  Check(MechFortressThreat.Capacity(5,24)==95,"higher level native group allowed");
  Check(MechFortressThreat.CanUpgrade(false,false,false,false,0,false,-1),"unvisited legacy upgrade");
  Check(!MechFortressThreat.CanUpgrade(true,false,false,false,0,false,-1),"completed protected");
  Check(!MechFortressThreat.CanUpgrade(false,true,false,false,0,false,-1),"visited protected");
  Check(!MechFortressThreat.CanUpgrade(false,false,true,false,0,false,-1),"populated protected");
  Check(!MechFortressThreat.CanUpgrade(false,false,false,true,0,false,-1),"built protected");
  Check(!MechFortressThreat.CanUpgrade(false,false,false,false,1,false,-1),"saved roster protected");
  Check(!MechFortressThreat.CanUpgrade(false,false,false,false,0,true,-1),"tracked defender protected");
  Check(!MechFortressThreat.CanUpgrade(false,false,false,false,0,false,12),"new budget frozen");
  List<Mech> placed=new(), discarded=new(); List<float> budgets=new(); List<Exception> errors=new();
  Func<Mech,bool> put=m=>{placed.Add(m);return true;};
  int Run(int min,int cap,Func<float,IEnumerable<Mech>> gen,Func<Mech,bool> place=null){
   placed.Clear();discarded.Clear();budgets.Clear();errors.Clear();
   return MechFortressThreat.Fill<Mech>(2000,min,cap,b=>{budgets.Add(b);return gen(b);},place??put,discarded.Add,errors.Add);
  }
  Check(Run(12,12,_=>Group(3))==12,"undersized native group filled");
  Check(budgets.Count==4,"four batches of three");Near(budgets[0],2000,"full initial budget");
  Check(placed.Select(p=>p.Kind).Distinct().Count()==2,"modded type retained");
  Check(Run(12,12,_=>Group(40))==12 && discarded.Count==28,"oversized minimum group clipped and cleaned");
  Check(Run(24,100,_=>Group(45))==45,"higher difficulty permits native extra enemies");
  Check(Run(100,100,_=>Group(130))==100 && discarded.Count==30,"hard cap");
  Check(Run(96,96,_=>Group(1))==96 && budgets.Count==96,"very expensive groups filled within bound");
  Check(Run(0,100,_=>Group(3))==3 && budgets.Count==1,"legacy native generation preserved");
  Check(Run(12,0,_=>Group(99))==0 && budgets.Count==0,"no slots no generation");
  Check(Run(12,12,_=>Group(0))==0 && budgets.Count==3,"empty generator bounded");
  Check(Run(12,12,_=>throw new Exception("mod error"))==0 && errors.Count==3,"generator errors bounded");
  int tries=0;
  Check(Run(12,12,_=>Group(3),m=>{tries++;return tries%2==0&&put(m);})==12,"spawn failures topped up");
  Check(discarded.Count>0 && placed.Count==12,"failed spawns cleaned");
  Check(Run(12,12,_=>Group(4),m=>false)==0 && discarded.Count==12,"blocked spawn bounded");
  var duplicate=new Mech();
  Check(Run(12,12,_=>new[]{duplicate,duplicate})==1 && placed.Count==1,"duplicate pawn reference never counted twice");
  Console.WriteLine("PASS AP6: "+count+" checks; exact minimum setting, 4x budget, higher count scaling, cap, native modded groups, bounded retries, cleanup and old battle protection.");
 }
}
