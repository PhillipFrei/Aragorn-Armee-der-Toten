"""Execute production AP6 threat and bounded group-fill rules with fake groups.
The actual RimWorld group maker, spawn cells and save lifecycle require in-game testing."""
from pathlib import Path
import tempfile,subprocess,os
root=Path(__file__).resolve().parents[1]
source=root/'Aragorn_ArmyOfTheDead/Source'
with tempfile.TemporaryDirectory(prefix='aragorn-ap6-') as tmp:
 p=Path(tmp)
 (p/'MechFortressThreat.cs').write_text((source/'MechFortressThreat.cs').read_text(encoding='utf-8'),encoding='utf-8')
 (p/'QuestThreatPolicy.cs').write_text((source/'QuestThreatPolicy.cs').read_text(encoding='utf-8'),encoding='utf-8')
 (p/'Program.cs').write_text((root/'scripts/ap6_harness/Program.cs').read_text(encoding='utf-8'),encoding='utf-8')
 (p/'Test.csproj').write_text('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><NuGetAudit>false</NuGetAudit></PropertyGroup></Project>')
 (p/'NuGet.Config').write_text('<configuration><packageSources><clear /></packageSources></configuration>')
 q=(source/'AragornMechQuest.cs').read_text(encoding='utf-8')
 assert 'Scribe_Values.Look(ref frozenMinimumCount, "arMechMinimumCount", -1)' in q
 assert 'frozenMinimumCount = -1;\n            frozenCap = -1;\n            abandonedSinceTick' in q
 assert 'MechFortressThreat.Points(AragornThreat.Points(2.5f))' in q
 assert 'MechFortressThreat.Fill<Pawn>' in q and 'part.parms.threatPoints = frozenThreatPoints' in q
 subprocess.run([os.environ.get('DOTNET_EXE','dotnet'),'run','--project',str(p/'Test.csproj'),'-c','Release','--verbosity','quiet'],check=True)
