"""Execute the production awakening helper with minimal game doubles (.NET 8)."""
from pathlib import Path
import os, subprocess, tempfile

root = Path(__file__).resolve().parents[1]
source = (root / 'Aragorn_ArmyOfTheDead/Source/AragornClassTrials.cs').read_text()
helper = source.split('        private bool TryAwakenArcher', 1)[1].split('        private void BreakTrialSeal', 1)[0]
helper = 'private bool TryAwakenArcher' + helper
populate = source.split('private void PopulateClassTrial', 1)[1].split('private bool LegacyTrial', 1)[0]
archer_case = populate.split('case 1:', 1)[1].split('case 2:', 1)[0]
assert 'SpawnQuestGhost' not in archer_case
assert 'cls == 0 || cls == 1 || cls == 3 ? 0' in populate
opening = source.split('private void BreakTrialSeal', 1)[1].split('private void BeginAxeDuel', 1)[0]
assert opening.index('TowerStillGuarded') < opening.index('TryAwakenArcher') < opening.index('MarkSarcophagusOpened')
assert '!TryAwakenArcher(target.index, grave.Position)) return;' in opening
assert 'cls == 1 && !LegacyTrial &&' in opening
program = r'''
using System;
using System.Collections.Generic;
class Pawn { public int Identity; public bool Dead; }
class Faction { }
struct IntVec3 { }
static class ProfanedEncounterUtility {
 public static Faction Faction = new Faction();
 public static Faction GetOrCreateFaction() => Faction;
}
class LordJob_DefendPoint {
 public LordJob_DefendPoint(IntVec3 spot, float wanderRadius, float defendRadius, bool isCaravanSendable, bool addFleeToil) { }
}
static class LordMaker {
 public static void MakeNewLord(Faction faction, LordJob_DefendPoint job, object map, List<Pawn> pawns) { }
}
static class Log { public static void Error(string text) { } }
class Harness {
 object trialMap = new object();
 List<Pawn> ghosts = new List<Pawn>();
 int calls; bool fail; bool throws;
 Pawn SpiritForSeal(int index) => ghosts.Find(p => p.Identity == 3 + index);
 Pawn SpawnQuestGhost(int index, IntVec3 spot, Faction faction) {
  calls++;
  if (throws) throw new Exception("simulated generation failure");
  if (fail) return null;
  var p = new Pawn { Identity = index }; ghosts.Add(p); return p;
 }
 HELPER
 static void Check(bool condition, string name) { if (!condition) throw new Exception(name); }
 static void Main() {
  var h = new Harness(); var pos = new IntVec3();
  foreach (int i in new[] {2, 0, 1}) {
   Check(h.TryAwakenArcher(i, pos), "open in arbitrary order");
   Check(h.SpiritForSeal(i)?.Identity == i + 3, "correct identity");
   Check(h.TryAwakenArcher(i, pos), "repeated opening");
  }
  Check(h.calls == 3 && h.ghosts.Count == 3, "no duplicates");
  var old = new Harness(); old.ghosts.Add(new Pawn { Identity = 4 });
  Check(old.TryAwakenArcher(1,pos) && old.calls == 0, "reuse dev10 pawn");
  old.ghosts[0].Dead = true;
  Check(old.TryAwakenArcher(1,pos) && old.calls == 0, "do not resurrect defeated pawn");
  var broken = new Harness { fail = true };
  Check(!broken.TryAwakenArcher(0,pos), "null spawn must not open seal");
  broken.fail = false; broken.throws = true;
  Check(!broken.TryAwakenArcher(0,pos), "exception must not open seal");
  broken.throws = false;
  Check(broken.TryAwakenArcher(0,pos) && broken.ghosts.Count == 1, "retry succeeds once");
  ProfanedEncounterUtility.Faction = null;
  Check(!broken.TryAwakenArcher(1,pos), "missing faction");
  Check(!broken.TryAwakenArcher(-1,pos) && !broken.TryAwakenArcher(3,pos), "invalid seals");
  Console.WriteLine("PASS: delayed spawning, identity, arbitrary opening order, duplicate prevention, dev10 reuse, defeated pawn preservation, failure/retry, missing faction and seal bounds.");
 }
}
'''.replace('HELPER', helper)
with tempfile.TemporaryDirectory(prefix='aragorn-archer-test-') as tmp:
 p=Path(tmp)
 (p/'Program.cs').write_text(program)
 (p/'Test.csproj').write_text('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><NuGetAudit>false</NuGetAudit></PropertyGroup></Project>')
 (p/'NuGet.Config').write_text('<configuration><packageSources><clear /></packageSources></configuration>')
 subprocess.run([os.environ.get('DOTNET_EXE','dotnet'),'run','--project',str(p/'Test.csproj'),'--configuration','Release','--verbosity','quiet'],check=True)
