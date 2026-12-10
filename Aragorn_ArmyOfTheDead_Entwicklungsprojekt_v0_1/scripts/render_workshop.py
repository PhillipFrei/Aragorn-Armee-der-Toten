#!/usr/bin/env python3
"""Render English information graphics from the shipped mod's original sprites.
These are promotional infographics, never screenshots of RimWorld.
Output is separate from the playable mod. Pillow is a build-only dependency.
"""
from pathlib import Path
import shutil
import xml.etree.ElementTree as ET
from PIL import Image, ImageDraw, ImageFont

root = Path(__file__).resolve().parents[1]
mod = root / "Aragorn_ArmyOfTheDead"
out = root / "dist" / "Workshop"
out.mkdir(parents=True, exist_ok=True)
keys = {e.tag: e.text for e in ET.parse(mod / "Languages/English/Keyed/AragornArmy.xml").getroot()}
W, H = 1920, 1080
BG, PANEL, HEADER, BORDER = "#192321", "#1C2C28", "#263832", "#647C70"
GOLD, MINT, LIGHT, MUTED = "#E1CF9D", "#97CFBB", "#E5E9EF", "#B1C2B9"
fonts = {
    "serif": ["C:/Windows/Fonts/georgia.ttf", "/usr/share/fonts/truetype/dejavu/DejaVuSerif.ttf", "/System/Library/Fonts/Supplemental/Georgia.ttf", "DejaVuSerif.ttf"],
    "regular": ["C:/Windows/Fonts/segoeui.ttf", "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf", "/System/Library/Fonts/Supplemental/Arial.ttf", "DejaVuSans.ttf"],
    "bold": ["C:/Windows/Fonts/segoeuib.ttf", "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf", "/System/Library/Fonts/Supplemental/Arial Bold.ttf", "DejaVuSans-Bold.ttf"]
}
def font(size, kind="regular"):
    for path in fonts[kind]:
        try:
            return ImageFont.truetype(path, size)
        except OSError:
            pass
    return ImageFont.load_default(size=size)

def fitted(draw, value, max_width, size, kind="regular", minimum=19):
    for n in range(size, minimum-1, -1):
        f = font(n, kind)
        if draw.textlength(value, font=f) <= max_width:
            return f
    raise ValueError("Text does not fit: " + value)

def text(draw, xy, value, size=28, fill=LIGHT, kind="regular", max_width=None, anchor="lt"):
    f = font(size,kind) if max_width is None else fitted(draw,value,max_width,size,kind)
    draw.text(xy,value,font=f,fill=fill,anchor=anchor)
    return f

def wrap(draw, value, f, max_width):
    lines=[]
    for paragraph in value.split("\n"):
        line=""
        for word in paragraph.split():
            test=(line+" "+word).strip()
            if draw.textlength(test,font=f)>max_width and line:
                lines.append(line)
                line=word
            else:
                line=test
        lines.append(line)
    return lines

def paragraph(draw, xy, value, width, size=27, fill=MUTED, max_lines=3):
    f=font(size)
    lines=wrap(draw,value,f,width)
    assert len(lines)<=max_lines, (value,lines)
    for i,line in enumerate(lines):
        draw.text((xy[0],xy[1]+i*(size+9)),line,font=f,fill=fill,anchor="lt")

def board(title,subtitle):
    im=Image.new("RGBA",(W,H),BG)
    d=ImageDraw.Draw(im)
    d.rectangle((19,19,W-20,H-20),outline=BORDER,width=2)
    d.rectangle((25,25,W-26,H-26),outline="#344C43",width=1)
    text(d,(W//2,43),title,61,GOLD,"serif",W-120,"mt")
    text(d,(W//2,120),subtitle,29,MINT,max_width=W-120,anchor="mt")
    d.line((72,177,W-72,177),fill=BORDER,width=2)
    d.line((72,H-80,W-72,H-80),fill=BORDER,width=2)
    text(d,(W//2,H-58),"ARAGORN  /  ARMY OF THE DEAD   •   Original mod artwork  •  Information graphic",23,MINT,max_width=W-120,anchor="mt")
    return im,d

def panel(d,box,title):
    x,y,x2,y2=box
    d.rounded_rectangle(box,radius=10,fill=PANEL,outline=BORDER,width=2)
    d.rectangle((x+1,y+1,x2-1,y+49),fill=HEADER)
    text(d,(x+18,y+12),title,25,GOLD,"bold",x2-x-36)

def asset(im,rel,box):
    p=mod/rel
    assert p.is_file(), p
    with Image.open(p) as original:
        a=original.convert("RGBA")
    if a.getbbox():
        a=a.crop(a.getbbox())
    x,y,w,h=box
    a.thumbnail((w,h),Image.Resampling.LANCZOS)
    im.alpha_composite(a,(x+(w-a.width)//2,y+(h-a.height)//2))

def spirit(i):
    return f"Textures/Aragorn/Spirits/AR_Ghost_{i:02d}_south.png"

def icon(name):
    return f"Textures/Aragorn/Gizmos/{name}.png"

def save(im,name):
    p=out/name
    im.convert("RGB").save(p,optimize=True)
    with Image.open(p) as check:
        assert check.size==(W,H)
        check.verify()

# Actual localized quest titles, objective summaries and rewards.
missions=[
 ("RESCUE",keys["AR_Rescue_Title"],"Build the crossing. Defeat the guards.","Free Aragorn.","Textures/Aragorn/Buildings/BridgeWorksite.png"),
 ("REFORGE",keys["AR_Forge_Title"],"Guard the forge through seven attack waves.","Reforge Andúril.","Textures/Aragorn/Weapons/Anduril_Reforged.png"),
 ("CLASS TRIAL",keys["AR_Class_Title0"],"Clear guards. Open 3 coffins. Defeat spirits.","Unlock 3 swordsmen.",spirit(1)),
 ("CLASS TRIAL",keys["AR_Class_Title1"],"Clear guards. Open 3 coffins. Defeat spirits.","Unlock 3 archers.",spirit(4)),
 ("CLASS TRIAL",keys["AR_Class_Title2"],"Clear guards. Open 2 coffins. Defeat spirits.","Unlock 2 bombardiers.",spirit(7)),
 ("CLASS TRIAL",keys["AR_Class_Title3"],"Clear guards. Open 2 coffins. Defeat spirits.","Unlock 2 axemen.",spirit(9)),
 ("CLASS TRIAL",keys["AR_Class_Title4"],"Clear guards and 3 waves. Open 2 coffins; defeat spirits.","Unlock 2 captains.",spirit(11)),
 ("CLASS TRIAL",keys["AR_Class_Title5"],"Clear guards and 3 waves. Open coffin; defeat king.","Unlock the King of the Dead.",spirit(13)),
 ("FINALE",keys["AR_Mech_QuestTitle"],"Defeat the mechanoid defenders.","Unlock the EMP storm.",icon("EmpStorm")),
]
im,d=board("THE CAMPAIGN","Nine missions  ·  Six class trials  ·  One spectral army")
for i,(category,title,goal,reward,picture) in enumerate(missions):
    x=72+(i%3)*600
    y=198+(i//3)*260
    panel(d,(x,y,x+576,y+244),f"{i+1:02d}   {category}")
    text(d,(x+18,y+63),title,29,LIGHT,"bold",540)
    d.line((x+18,y+104,x+558,y+104),fill="#3C554A",width=1)
    paragraph(d,(x+18,y+120),goal,400,22,MUTED,3)
    text(d,(x+18,y+209),reward,25,GOLD,"bold",422)
    asset(im,picture,(x+446,y+115,112,112))
save(im,"01_The_Campaign.png")

im,d=board("CUSTOMIZABLE GAMEPLAY","Eleven options  ·  Four settings sections  ·  Native controls")
groups=[
 ("CAMPAIGN","QuestBook",[
  ("Quest danger","×0.5 – ×5","Default ×2 · scales campaign encounters")]),
 ("SPIRIT ARMY","SummonGhosts",[
  ("Summon duration","6–13 h","Default 6 in-game hours"),
  ("Spirit armor","ON / OFF","Default ON · class-based natural armor"),
  ("Class armor scale","50–200%","Default 100% · steps of 5 percentage points"),
  ("Profaned armor","ON / OFF","Default ON · marked quest enemies only"),
  ("Profaned armor scale","50–200%","Default 100% · +500 to +2000 armor points"),
  ("King's Command","×1.5 – ×3","Default ×2")]),
 ("ABILITIES","EmpStorm",[
  ("EMP base damage","0–300","Default 100 · hostile mechanoids"),
  ("Royal lightning base damage","5–100","Default 20 · per targeted hit")]),
 ("NOTIFICATIONS","Notifications",[
  ("Quest offer letters","ON / OFF","Default ON · quests remain available"),
  ("Optional progress messages","ON / OFF","Default ON · important alerts remain")])
]
for i,(title,picture,rows) in enumerate(groups):
    x=72+(i%2)*900
    y=198+(i//2)*390
    panel(d,(x,y,x+876,y+372),title)
    asset(im,icon(picture),(x+820,y+6,38,38))
    yy=y+60
    for j,(name,value,help) in enumerate(rows):
        if j and len(rows)<=3: d.line((x+23,yy-5,x+850,yy-5),fill="#3C554A",width=1)
        text(d,(x+23,yy),name,27,LIGHT,"bold",540)
        text(d,(x+847,yy-2),value,32,MINT,"bold",250,"rt")
        text(d,(x+23,yy+30),help,19,MUTED,max_width=820)
        yy+=49 if len(rows)>3 else 97
text(d,(95,382),"BASE SPIRIT ARMOR AT 100%",24,GOLD,"bold",820)
text(d,(95,426),"Archers / Bombardiers: 450%     Swordsmen: 512%",23,MINT,max_width=820)
text(d,(95,466),"Axemen: 555%     Captains: 575%     King: 600%",23,MINT,max_width=820)
text(d,(95,510),"Own bonus before wear and external modifiers",21,MUTED,max_width=820)
save(im,"02_Customizable_Gameplay.png")

im,d=board("THE ARMY OF THE DEAD","13 unlockable spirits  ·  Six combat classes")
# Each figure is the shipped original sprite, not an AI redraw.
army=[
 (72,220,780,350,[1,2,3],"3  ·  SPECTRAL SWORDSMEN"),
 (876,220,1680,350,[4,5,6],"3  ·  SPECTRAL ARCHERS"),
 (72,594,482,350,[7,8],"2  ·  BOMBARDIERS"),
 (506,594,916,350,[9,10],"2  ·  SPECTRAL AXEMEN"),
 (940,594,1350,350,[11,12],"2  ·  CURSED CAPTAINS"),
 (1374,594,1848,350,[13],"1  ·  KING OF THE DEAD")
]
# Use the full available top row, with the same widths for the two large groups.
army[0]=(72,220,948,350,[1,2,3],"3  ·  SPECTRAL SWORDSMEN")
army[1]=(972,220,1848,350,[4,5,6],"3  ·  SPECTRAL ARCHERS")
for x,y,x2,h,ids,label in army:
    d.rounded_rectangle((x,y,x2,y+h),radius=10,fill=PANEL,outline=BORDER,width=2)
    step=(x2-x-24)//len(ids)
    for j,idx in enumerate(ids):
        asset(im,spirit(idx),(x+12+j*step,y+14,step,275))
    text(d,((x+x2)//2,y+302),label,27,GOLD if ids==[13] else MINT,"bold",x2-x-30,"mt")
save(im,"03_The_Army_of_the_Dead.png")

shutil.copy2(mod/"About/Preview.png",out/"00_Approved_Cover.png")
shutil.copy2(mod/"Design/WORKSHOP_EN.md",out/"WORKSHOP_EN.md")
print("Workshop package generated: approved cover, three information graphics and English copy.")

