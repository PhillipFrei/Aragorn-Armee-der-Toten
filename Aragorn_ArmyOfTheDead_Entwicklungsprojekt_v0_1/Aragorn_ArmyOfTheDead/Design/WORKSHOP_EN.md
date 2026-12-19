# ARAGORN – ARMY OF THE DEAD
**English Workshop copy · v0.39.9-dev31**

## Description (ready to paste)

Rescue the lost heir, reforge Andúril and command the Army of the Dead. A nine-mission campaign takes you from a flooded prison fortress and a besieged golden forge to six distinct spirit trials and a final mechanoid stronghold.

**Features**
- Nine missions with individual encounter layouts and live objectives in RimWorld's native quest log.
- Thirteen summonable spectral warriors: 3 swordsmen, 3 archers, 2 bombardiers, 2 axemen, 2 captains and the King of the Dead.
- Defeat the Profaned, open the sarcophagi and defeat the awakened spirits. In the captain and king trials, clear three additional waves before opening the coffins. All fighters may help.
- Reforge Andúril, unleash its sweeping attack, summon and recall the spectral army, command royal lightning and unlock Aragorn's EMP storm in the final mission.
- Customize campaign danger, summon duration, separate spirit/Profaned armor, class armor scaling, King's Command, EMP damage, lightning damage and optional notifications.
- Native RimWorld letters, decision dialogs and quest navigation, with a coherent gold-and-turquoise identity.
- English and German localization. RimWorld 1.6 / 1.7.

**Required mods (declared in About.xml)**
Harmony, The Profaned, The Divine Order, Vanilla Expanded Framework.

**Update note**
The five design packages revise notifications, live quest objectives, ability descriptions and results, settings layout, and documentation. Dev29 adds a separate combat rebalance and quest-marker update. Existing campaign state is intended to be preserved; back up your save before upgrading. In-game verification of this development version remains pending.

## Presentation files
- Keep the approved `About/Preview.png` unchanged.
- `01_The_Campaign.png`: current nine missions, actual rewards and original assets.
- `02_Customizable_Gameplay.png`: all eleven options and actual ranges/defaults.
- `03_The_Army_of_the_Dead.png`: thirteen original south-facing sprites, six classes.
- Remove the old Chronicle UI concept from the current gallery. Replace it only with genuine game captures (native quest book, native attack letter, settings and forge progress). The three generated information graphics are presentation graphics, not screenshots.
- Use English language in captures, ensure UI text is readable, do not claim a runtime test or compatibility without evidence. See ABNAHME_DE.md.

Workshop item: https://steamcommunity.com/sharedfiles/filedetails/?id=3841061855
No publication or modification of the live Workshop page is performed by the GitHub build.

Dev24 compatibility candidate: separate builds for RimWorld 1.6 and 1.7. The dev21 initialization log was clean for this mod; final dev24 in-game and save compatibility verification remains pending. Required mods have independent compatibility status.

Dev23: normal spirit health scaling (1.0); own armor at 100%: archers/bombardiers 450%, swords 512%, axes 555%, captains 575%, king 600%. Scale 50–200% in 5-point steps. Ten one-time forge defenders (6 knights/4 sharpshooters), no replacements. New Aragorn wears a tunic and breeches, with Flowy Core hair. Existing gear of uncertain origin is preserved. Visual hair length and full runtime compatibility still require an in-game check.

Dev24 adds independent 50–200% scaling for marked Profaned quest enemies (default 100% = +1000 armor points) and extends spirit scaling to 200%. Both controls use 5-point steps; existing switches and saved settings are preserved.

Dev25: unarmed King of the Dead with unchanged lightning and command abilities; ten individual forge defense posts. Playtest pending.

Dev26: exterior guard positions outside the golden hall; one-time repair of residual natural roofs and fog in the cleared footprint. In-game verification pending.

Dev27: automatic wood-only stockpile near the bridge worksite, 500 wood and eight in-game hours at normal construction speed. Existing saves preserve paid materials and proportional progress. Runtime check pending.

Dev28: expanded decorative lantern placement on all nine newly generated mission maps, initially fueled Profaned braziers. Runtime verification pending.


Dev29 (AP 1–6): native staged spirit armor with independent controls; triple normal spirit attack damage without an extra penetration multiplier; 95% base melee accuracy and 99% base ranged aim with forced scatter removed (actual hits still depend on native conditions). Duplicate equipment drawing is suppressed within the normal render call. Nine unique world-map markers and migration of legacy tracked trial sites without resetting maps. The final mech fortress alone uses fourfold native threat points and a minimum target of 24 × the danger slider (12 at 50%, when generation succeeds; capped at 100). Existing battles are not repopulated. In-game verification is pending.


Dev30: quest danger 50–300%, default 100%, 25-point steps; old settings above 300% are clamped. Aragorn-only native threat query caps storyteller wealth at 1 million and threat scale at 220% before the native calculation. Budget = native points × quest danger × mission factor. Dynamic cap: 50 at 50%, 100 at 100%, 150 at 200%, 200–300 at 300%, with a continuous bonus above 200% based on wealth and storyteller scale (100–220%). Existing combat-capable enemies of the same faction count against the cap. The mech fortress retains its 4× budget, minimum 24 × slider and maximum 12 new defenders at 50%; freezes budget and cap at site creation. Existing battles and normal raids are not reset or changed. Runtime verification pending.


Dev31: Andúril is exclusive to its own quest; the obsolete king's staff has been removed.
