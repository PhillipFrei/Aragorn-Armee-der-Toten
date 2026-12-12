using System;
using System.Collections.Generic;
using System.Linq;
using AragornArmy;
namespace AragornArmy { internal static class AragornThreat { internal const int MaxEnemies=300; } }
class Mech { public int Id; public string Kind; }
static class Test {
 static int count, nextId;
 static void Check(bool ok,string s){count++;if(!ok)throw new Exception(s);}
 static void Near(float a,float b,string s)=>Check(Math.Abs(a-b)<.001f,s);
 static IEnumerable<Mech> Group(int n){for(int i=0;i<n;i++)yield return new Mech{Id=++nextId,Kind=i%2==0?"Vanilla":"Modded"};}
 static void Main(){
  var values=new[]{12,24,36,48,60,72,72,72,72,72};
  for(int i=0;i<values.Length;i++)Check(MechFortressThreat.MinimumCount((i+1)*.5f)==values[i],"slider "+i);
  Near(MechFortressThreat.Points(500),2000,"50 percent budget");
  Near(MechFortressThreat.Points(2500),10000,"4x budget");
  Near(MechFortressThreat.Points(100000),100000,"global points cap");
  Check(MechFortressThreat.Capacity(0,12,50)==12,"exact at minimum");
  Check(MechFortressThreat.Capacity(45,12,50)==5,"existing hostiles consume cap");
  Check(MechFortressThreat.Capacity(101,24,100)==0,"already capped");
  Check(MechFortressThreat.Capacity(5,24,100)==95,"higher level native group allowed");
  Check(MechFortressThreat.CanUpgrade(false,false,false,false,0,false,-1),"unvisited legacy upgrade");
  Check(!MechFortressThreat.CanUpgrade(true,false,false,false,0,false,-1),"completed protected");
  Check(!MechFortressThreat.CanUpgrade(false,true,false,false,0,false,-1),"visited protected");
  Check(!MechFortressThreat.CanUpgrade(false,false,true,false,0,false,-1),"populated protected");
  Check(!MechFortressThreat.CanUpgrade(false,false,false,true,0,false,-1),"built protected");
  Check(!MechFortressThreat.CanUpgrade(false,false,false,false,1,false,-1),"saved roster protected");
  Check(!MechFortressThreat.CanUpgrade(false,false,false,false,0,true,-1),"tracked defender protected");
  Check(!MechFortressThreat.CanUpgrade(false,false,false,false,0,false,12),"new budget frozen");
  Check(QuestThreatPolicy.Cap(.5f,1000000,2.2f)==50,"50%");
  Check(QuestThreatPolicy.Cap(1f,1000000,2.2f)==100,"100%");
  Check(QuestThreatPolicy.Cap(2f,1000000,2.2f)==150,"200%");
  Check(QuestThreatPolicy.Cap(3f,1000000,2.2f)==300,"max");
  Check(QuestThreatPolicy.Cap(3f,40000000,5f)==300,"over-limit input");
  Check(QuestThreatPolicy.Cap(3f,500000,2.2f)==250,"half wealth");
  Check(QuestThreatPolicy.Cap(3f,1000000,1.55f)==246,"blood and dust");
  Check(QuestThreatPolicy.Cap(3f,1000000,1f)==200,"normal");
  Check(QuestThreatPolicy.Cap(2.5f,1000000,2.2f)==225,"intermediate");
  for(int w=0;w<=1000000;w+=100000)for(int s=0;s<=50;s++){
   int prev=0;for(int d=2;d<=12;d++){int c=QuestThreatPolicy.Cap(d*.25f,w,s*.1f);Check(c>=prev&&c<=300,"monotonic");prev=c;}
  }
  Check(QuestThreatPolicy.Danger(float.NaN)==1f&&QuestThreatPolicy.Danger(5f)==3f,"migration");
  Near(QuestThreatPolicy.Budget(1000,2,1.25f),2500,"native budget once");
  Check(QuestThreatPolicy.Count(20,2500,100)==50,"count reference");
  Check(QuestThreatPolicy.Count(20,35,100)==1,"small colony");
  Check(QuestThreatPolicy.Slots(300,290)==10&&QuestThreatPolicy.Slots(100,120)==0,"slots");
  Check(MechFortressThreat.Capacity(5,72,300)==295,"dynamic fortress cap");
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
