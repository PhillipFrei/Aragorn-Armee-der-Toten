"""Run production dev23 logic against minimal engine doubles (not an in-game test)."""
from pathlib import Path
import tempfile,subprocess,os,xml.etree.ElementTree as ET
root=Path(__file__).resolve().parents[1]
source=root/'Aragorn_ArmyOfTheDead/Source'
def block(text,signature):
 a=text.index(signature); i=text.index('{',a); depth=1;j=i+1
 while depth:
  depth += (text[j]=='{')-(text[j]=='}');j+=1
 return text[a:j]
with tempfile.TemporaryDirectory(prefix='aragorn-dev23-') as tmp:
 p=Path(tmp)
 for name in ('GhostArmor.cs','AragornAppearance.cs','AragornForgeDefenders.cs','AragornForgeExterior.cs','QuestThreatPolicy.cs'):
  (p/name).write_text((source/name).read_text())
 settings=block((source/'AragornMod.cs').read_text(),'public sealed class AragornSettings')
 ensure=block((source/'GhostDefinitions.cs').read_text(),'public static void EnsureQuestArmor')
 (p/'Settings.cs').write_text('using Verse; namespace AragornArmy {'+settings+'}')
 # Verify the real XML stage table and inject it into the engine double.
 armor=ET.parse(root/'Aragorn_ArmyOfTheDead/Defs/PawnsAndHediff.xml').find("./HediffDef[defName='AR_GhostClassArmor']")
 stages=armor.findall('./stages/li')
 expected=[0]+[base*step/2000 for base in (450,512,555,575,600) for step in range(10,41)]
 assert len(stages)==len(expected)==156
 assert float(armor.findtext('maxSeverity'))==156
 stage_code=[]
 for i,(stage,value) in enumerate(zip(stages,expected)):
  minimum=0 if i==0 else i+1
  assert float(stage.findtext('minSeverity'))==minimum
  channels=('Sharp','Blunt','Heat')
  for channel in channels:
   assert abs(float(stage.findtext('statOffsets/ArmorRating_'+channel))-value)<1e-6
  mods=','.join('new StatModifier {stat=StatDefOf.ArmorRating_'+channel+',value='+str(value)+'f}' for channel in channels)
  stage_code.append('new HediffStage {minSeverity='+str(minimum)+'f,statOffsets=new(){'+mods+'}}')
 doubles=(root/'scripts/dev23_harness/Program.cs').read_text().replace('/* ENSURE_QUEST_ARMOR */',ensure)
 doubles=doubles.replace('/* GHOST_ARMOR_STAGES */',','.join(stage_code))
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
