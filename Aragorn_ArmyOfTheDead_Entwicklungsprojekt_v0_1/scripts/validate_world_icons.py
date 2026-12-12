"""Validate AP5 generated assets, identical quest mechanics and native migration."""
from pathlib import Path
import xml.etree.ElementTree as ET
import hashlib, subprocess, sys
from PIL import Image
root=Path(__file__).resolve().parents[1]
mod=root/'Aragorn_ArmyOfTheDead'
subprocess.run([sys.executable,str(root/'scripts/generate_world_icons.py')],check=True)
parts={el.findtext('defName'):el for el in ET.parse(mod/'Defs/AragornRescueQuest.xml').getroot().findall('SitePartDef')}
ids=["AR_GhostTrialSwordCamp","AR_GhostTrialArcherCamp","AR_GhostTrialBombardierCamp","AR_GhostTrialAxeCamp","AR_GhostTrialCaptainCamp","AR_GhostTrialKingCamp"]
icons=["SwordGraves","ArcherBow","BombardierFlame","AxeOath","CaptainBanner","KingCrown"]
mapping=dict(zip(ids,icons))
mapping.update({'AR_RescueCamp':'RescuePrison','AR_AndurilForgeSite':'AndurilForge','AR_MechSilenceFortress':'MechSilence'})
hashes=set()
for name,icon in mapping.items():
 part=parts[name]
 path='Aragorn/WorldSites/'+icon
 assert part.findtext('siteTexture')==path and part.findtext('expandingIconTexture')==path,name
 assert part.findtext('applyFactionColorToSiteTexture')=='false',name
 png=mod/'Textures'/(path+'.png')
 with Image.open(png) as picture:
  assert picture.size==(256,256) and picture.mode=='RGBA',name
  assert picture.getchannel('A').getextrema()==(0,255),name
  assert picture.getpixel((0,0))[3]==0 and picture.getpixel((255,255))[3]==0,name
  assert picture.getchannel('A').getbbox() is not None,name
  hashes.add(hashlib.sha256(picture.tobytes()).hexdigest())
 assert part.findtext('workerClass'),name
assert len(hashes)==9
legacy=parts['AR_GhostTrialCamp']
excluded={'defName','label','description','siteTexture','expandingIconTexture','applyFactionColorToSiteTexture'}
def mechanics(part):return {e.tag:ET.tostring(e).strip() for e in part if e.tag not in excluded}
for name in ids:assert mechanics(parts[name])==mechanics(legacy),name
assert parts['AR_MechSilenceFortress'].findtext('forceExitAndRemoveMapCountdownDurationDays')=='6'
for lang in ('German','English'):
 keys={e.tag for e in ET.parse(mod/'Languages'/lang/'DefInjected/SitePartDef/Aragorn.xml').getroot()}
 for name in mapping:assert name+'.label' in keys and name+'.description' in keys,(lang,name)
source=(mod/'Source/QuestWorldIcons.cs').read_text(encoding='utf-8')
assert all(source.count('"'+name+'"')==1 for name in ids)
game=(mod/'Source/AragornGame.cs').read_text(encoding='utf-8')
assert 'QuestWorldIcons.TrialPart(groupIndex)' in game
assert 'QuestWorldIcons.MigrateLegacyTrial(trialSite, ClassNumber(trialIndex))' in game
assert 'part.def = replacement' in source and 'SiteMaker.MakeSite' not in source
print('PASS AP5: nine unique RGBA world markers, both texture assignments, identical six trial mechanics, DE/EN labels, legacy def and migration wiring.')
