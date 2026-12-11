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
 for name in ('GhostArmor.cs','AragornAppearance.cs','AragornForgeDefenders.cs','AragornForgeExterior.cs'):
  (p/name).write_text((source/name).read_text())
 settings=block((source/'AragornMod.cs').read_text(),'public sealed class AragornSettings')
 ensure=block((source/'GhostDefinitions.cs').read_text(),'public static void EnsureQuestArmor')
 (p/'Settings.cs').write_text('using Verse; namespace AragornArmy {'+settings+'}')
 doubles=(root/'scripts/dev23_harness/Program.cs').read_text().replace('/* ENSURE_QUEST_ARMOR */',ensure)
 king_source=(source/'GhostDefinitions.cs').read_text()
 king_rule=king_source[king_source.index('public static bool IsKing(Pawn pawn)'):king_source.index('public static void EnsureKingUnarmed')]
 king_clear=block(king_source,'public static void EnsureKingUnarmed')
 doubles=doubles.replace('/* KING_UNARMED */',king_rule+king_clear)
 assert 'null // King is unarmed' in king_source
 assert 'EnsureKingUnarmed(pawn);' in block(king_source,'public static bool EnsureGhostWeapon')
 assert 'GhostDefinitions.EnsureKingUnarmed(pawn);' in (source/'AragornGame.cs').read_text()
 assert 'if (GhostDefinitions.IsKing(__instance.pawn)) return false;' in (source/'CombatOnlyPatches.cs').read_text()
 forge_source=(source/'AragornForgeQuest.cs').read_text()
 assert 'Scribe_Values.Look(ref forgeExteriorVerified, "arForgeExteriorVerified", false)' in forge_source
 assert forge_source.count('forgeExteriorVerified = false;') >= 3
 assert 'VerifyForgeExteriorAfterGeneration(site.Map);' in forge_source
 assert 'ForgeExteriorLayout.RepairOpenRoofAndFog(map);' in block(forge_source,'public void PopulateForgeMap')
 (p/'Program.cs').write_text(doubles)
 (p/'Test.csproj').write_text('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><NuGetAudit>false</NuGetAudit></PropertyGroup></Project>')
 (p/'NuGet.Config').write_text('<configuration><packageSources><clear /></packageSources></configuration>')
 subprocess.run([os.environ.get('DOTNET_EXE','dotnet'),'run','--project',str(p/'Test.csproj'),'-c','Release','--verbosity','quiet'],check=True)
