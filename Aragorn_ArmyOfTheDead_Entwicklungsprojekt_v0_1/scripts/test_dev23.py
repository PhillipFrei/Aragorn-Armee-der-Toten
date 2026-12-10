"""Run production dev23 logic against minimal engine doubles (not an in-game test)."""
from pathlib import Path
import tempfile,subprocess,os
root=Path(__file__).resolve().parents[1]
source=root/'Aragorn_ArmyOfTheDead/Source'
def block(text,signature):
 a=text.index(signature); i=text.index('{',a); depth=1;j=i+1
 while depth:
  depth += (text[j]=='{')-(text[j]=='}');j+=1
 return text[a:j]
with tempfile.TemporaryDirectory(prefix='aragorn-dev23-') as tmp:
 p=Path(tmp)
 for name in ('GhostArmor.cs','AragornAppearance.cs','AragornForgeDefenders.cs'):
  (p/name).write_text((source/name).read_text())
 settings=block((source/'AragornMod.cs').read_text(),'public sealed class AragornSettings')
 ensure=block((source/'GhostDefinitions.cs').read_text(),'public static void EnsureQuestArmor')
 (p/'Settings.cs').write_text('using Verse; namespace AragornArmy {'+settings+'}')
 doubles=(root/'scripts/dev23_harness/Program.cs').read_text().replace('/* ENSURE_QUEST_ARMOR */',ensure)
 (p/'Program.cs').write_text(doubles)
 (p/'Test.csproj').write_text('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><NuGetAudit>false</NuGetAudit></PropertyGroup></Project>')
 (p/'NuGet.Config').write_text('<configuration><packageSources><clear /></packageSources></configuration>')
 subprocess.run([os.environ.get('DOTNET_EXE','dotnet'),'run','--project',str(p/'Test.csproj'),'-c','Release','--verbosity','quiet'],check=True)
