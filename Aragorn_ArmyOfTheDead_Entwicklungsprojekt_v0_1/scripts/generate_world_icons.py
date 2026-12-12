"""Generate the nine transparent, outlined AP5 world-map textures.
Run with Pillow 11.3.0 or later. Only writes the mod's WorldSites texture directory.
Geometry is authored on a 100x100 grid; source is retained for easy adjustments.
"""
from pathlib import Path
from PIL import Image, ImageDraw

P=Path(__file__).resolve().parents[1]/'Aragorn_ArmyOfTheDead'/'Textures'/'Aragorn'/'WorldSites'
P.mkdir(parents=True,exist_ok=True)
S='#152521'
icons={
'RescuePrison': ('#c9ae80', [ ('rect',[23,18,77,82]),('line',[(35,24),(35,76)],6),('line',[(50,24),(50,76)],6),('line',[(65,24),(65,76)],6),('line',[(25,43),(75,43)],5),('line',[(25,62),(75,62)],5)]),
'AndurilForge': ('#e5bd63',[('poly',[(12,29),(87,29),(74,45),(62,48),(57,55),(57,66),(74,74),(74,81),(26,81),(26,74),(43,66),(43,55),(32,48),(22,46)])]),
'SwordGraves': ('#70c8b7',[('poly',[(12,78),(12,47),(16,38),(23,34),(30,38),(34,47),(34,78)]),('poly',[(39,78),(39,34),(43,25),(50,21),(57,25),(61,34),(61,78)]),('poly',[(66,78),(66,47),(70,38),(77,34),(84,38),(88,47),(88,78)]),('line',[(10,82),(90,82)],5),('cutline',[(23,46),(23,63)],3),('cutline',[(17,52),(29,52)],3),('cutline',[(50,33),(50,50)],3),('cutline',[(44,39),(56,39)],3),('cutline',[(77,46),(77,63)],3),('cutline',[(71,52),(83,52)],3)]),
'ArcherBow': ('#70c8b7',[('line',[(26,18),(43,28),(55,39),(59,50),(55,61),(43,72),(26,82)],7),('line',[(26,18),(40,50),(26,82)],3),('line',[(15,50),(85,50)],5),('poly',[(70,40),(87,50),(70,60),(74,50)])]),
'BombardierFlame': ('#70c8b7',[('poly',[(50,12),(60,27),(57,40),(64,49),(72,34),(83,51),(86,62),(81,75),(70,84),(50,88),(32,82),(20,69),(21,54),(35,37),(34,52),(44,46),(47,30)]),('cutpoly',[(50,53),(59,65),(61,74),(55,81),(47,82),(41,75),(43,65)])]),
'AxeOath': ('#70c8b7',[('line',[(50,19),(50,87)],7),('poly',[(46,30),(25,18),(17,27),(13,42),(20,55),(33,49),(46,43)]),('poly',[(54,30),(75,18),(83,27),(87,42),(80,55),(67,49),(54,43)])]),
'CaptainBanner': ('#70c8b7',[('line',[(25,13),(25,87)],6),('poly',[(29,19),(77,19),(77,72),(53,60),(29,72)]),('cutline',[(53,29),(53,52)],4),('cutline',[(43,39),(63,39)],4)]),
'KingCrown': ('#70c8b7',[('poly',[(15,29),(34,44),(50,20),(66,44),(85,29),(76,73),(24,73)]),('line',[(26,82),(74,82)],5),('cutpoly',[(50,48),(56,55),(50,62),(44,55)])]),
'MechSilence': ('#d48d80',[('line',[(50,12),(50,24)],5),('poly',[(28,21),(72,21),(84,41),(84,65),(68,81),(32,81),(16,65),(16,41)]),('cutpoly',[(27,41),(43,41),(43,53),(27,53)]),('cutpoly',[(57,41),(73,41),(73,53),(57,53)]),('cutline',[(38,66),(62,66)],4)])
}
scale=10
for name,(color,shapes) in icons.items():
 im=Image.new('RGBA',(100*scale,100*scale)); d=ImageDraw.Draw(im)
 def pts(a):return [(round(x*scale),round(y*scale)) for x,y in a]
 def line(a,w,fill):
  p=pts(a); w=round(w*scale);d.line(p,fill=fill,width=w,joint='curve')
  for x,y in (p[0],p[-1]): d.ellipse((x-w//2,y-w//2,x+w//2,y+w//2),fill=fill)
 for typ,g,*w in shapes:
  if typ.startswith('cut'):continue
  if typ=='rect':
   x,y,X,Y=g; d.rectangle((int((x-2)*scale),int((y-2)*scale),int((X+2)*scale),int((Y+2)*scale)),fill=S)
  elif typ=='poly':d.polygon(pts(g),fill=S);line(g+[g[0]],4,S)
  else:line(g,w[0]+4,S)
 for typ,g,*w in shapes:
  if typ=='rect':
   x,y,X,Y=g;d.rectangle(tuple(int(v*scale) for v in [x,y,X,Y]),outline=color,width=6*scale)
   d.rectangle(tuple(int(v*scale) for v in [x+6,y+6,X-6,Y-6]),fill=S)
  elif typ=='poly':d.polygon(pts(g),fill=color)
  elif typ=='line':line(g,w[0],color)
  elif typ=='cutline':line(g,w[0],S)
  elif typ=='cutpoly':d.polygon(pts(g),fill=S)
 im=im.resize((256,256),Image.Resampling.LANCZOS)
 im=im.quantize(colors=48,method=Image.Quantize.FASTOCTREE,dither=Image.Dither.NONE).convert('RGBA')
 im.save(P/(name+'.png'),optimize=True)
print('AP5: generated 9 transparent 256x256 quest icons')
