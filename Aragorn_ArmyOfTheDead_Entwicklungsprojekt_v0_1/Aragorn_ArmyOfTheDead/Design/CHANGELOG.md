# v0.39.9-dev31

Andúril is quest-only: native trade, random item/weapon generation, other quest rewards and relic selection are disabled. The forge quest, completed-quest restoration and explicit development shortcut remain. The obsolete king's staff Def, translations and texture are removed entirely; old saves containing the staff may report a missing Def. Runtime validation pending.

# v0.39.9-dev30

Dev30: quest danger 50–300%, default 100%, 25-point steps; old settings above 300% are clamped. Aragorn-only native threat query caps storyteller wealth at 1 million and threat scale at 220% before the native calculation. Budget = native points × quest danger × mission factor. Dynamic cap: 50 at 50%, 100 at 100%, 150 at 200%, 200–300 at 300%, with a continuous bonus above 200% based on wealth and storyteller scale (100–220%). Existing combat-capable enemies of the same faction count against the cap. The mech fortress retains its 4× budget, minimum 24 × slider and maximum 12 new defenders at 50%; freezes budget and cap at site creation. Existing battles and normal raids are not reset or changed. Runtime verification pending.

# v0.39.9-dev29

Dev29 (AP 1–6): native staged spirit armor with independent controls; triple normal spirit attack damage without an extra penetration multiplier; 95% base melee accuracy and 99% base ranged aim with forced scatter removed (actual hits still depend on native conditions). Duplicate equipment drawing is suppressed within the normal render call. Nine unique world-map markers and migration of legacy tracked trial sites without resetting maps. The final mech fortress alone uses fourfold native threat points and a minimum target of 24 × the danger slider (12 at 50%, when generation succeeds; capped at 100). Existing battles are not repopulated. In-game verification is pending.

# v0.39.9-dev28

Nine mission-specific decorative lighting plans for newly populated maps. Original Profaned lanterns along room edges, gates and open areas, with safe placement and per-mission caps. Newly generated Profaned braziers (including darklight/blood variants) start with their native fuel capacity, as do lanterns if their loaded definition has a refuelable component. No global definition changes, automatic recurring refueling or retroactive decoration of completed map generation. Existing roof/fog, objectives and defenses preserved. Playtest pending.

# v0.39.9-dev27

Mission 1: automatically create a native wood-only critical-priority stockpile beside the bridge sign (capacity based on wood stack limit); existing suitable player zones respected. Bridge work increased from 10,000 to 20,000 (8 in-game hours at 100% ConstructionSpeed), wood remains 500, old paid status and relative progress preserved. Both languages updated. In-game verification pending.

# v0.39.9-dev26

All ten forge defenders spawn and defend posts at least three cells outside the main hall walls, with four exterior approaches covered. Existing defenders migrate without respawn; the king remains unarmed. Open forge roof/fog cleanup after construction and once after generation/load; repairs natural roofs only in the prepared footprint, preserves intact natural rock and constructed roofs. Runtime visual verification pending.

# v0.39.9-dev25

The King of the Dead is unarmed in both trials and summoning, including loaded living kings. Lightning and command buff unchanged; legacy staff Def/texture retained for save compatibility. Forge garrison uses ten distinct saved positions around the smithy and individual defense lords; migration preserves existing defenders and does not respawn casualties. Six knights, four sharpshooters and seven assault waves unchanged. In-game verification pending.

# v0.39.9-dev24

- Unabhängige Rüstungsfaktoren für Geister und markierte Profaned-Questgegner: 50–200 %, Schritt 5, Standard 100 %.
- 100 % bewahrt die bisherigen Klassenwerte bzw. den Profaned-Zusatz +1000 Prozentpunkte. Schalter bleiben unabhängig; Einstellungen und vorhandene Pawn-Markierungen werden erhalten.
- Der Profaned-Bonus wird als individueller Health-Stat-Wert vor externem Verschleiß berechnet, auch für alte gespeicherte HediffWithComps. Doppelte eigene Marker werden bereinigt, Verletzungen und fremder Verschleiß bleiben erhalten.
- Erweiterte Verhaltenstests für alle 31 Reglerpositionen, 13 + 6 Geister-IDs, getrennte Schalter/Faktoren, alte Einstellungen und unmarkierte Pawns. Gesamtabnahme weiterhin ohne behaupteten Ingame-Test.

# v0.39.9-dev23

- Alle 13 Geister mit Gesundheitsskalierung 1,0; Klassenrüstung 50–150 % mit separatem Schalter. Alte +1000-Geisterrüstung wird neutralisiert; Profaned bleiben unverändert.
- Einmalige Besatzung: 6 Divine-Order-Ritter und 4 Scharfschützen, getrennt vom Schmied; gespeicherte Plätze verhindern Ersatz gefallener Verteidiger.
- Neuer Aragorn mit Tunika/Hose aus erlaubtem Stoff und Core-Frisur Flowy. Bestehende Ausrüstung unklarer Herkunft bleibt erhalten. Keine wiederholte Haar-/Kleidungssperre.
- Beide Zielbuilds und automatisierte Prüfungen in GitHub; Ingame-Abnahme separat offen.

## Historische Einträge (unverändert)

# Development history

## v0.39.9-dev22 – RimWorld 1.6 / 1.7

Dual-target installable package, explicit version-specific load folders, net472 for 1.6 and net10.0 for 1.7 (RimRef 1.7.5028, Harmony 3.0.0-rc.7). Original gameplay, assets, IDs and dependencies preserved. The earlier dev21 log confirms initialization on 1.7; the new dev22 DLL still needs runtime acceptance. Workshop publication remains manual.

## v0.39.9-dev21

Compact zoom-aware forge progress map label. Smaller native text, adaptive width and padding, thin gold progress bar and abbreviated distant label. Full status on hover. No gameplay changes; in-game zoom and text readability verification pending.

## v0.39.9-dev20 – Design package 5

Current English mod description, neutral gameplay reference, installation guide, workshop copy and explicit Mac acceptance checklist. Historical quest drafts marked as such, old README/test plan superseded. Current native UI supersedes the former Chronicle concept; new separate campaign, settings and army infographics use shipped artwork. No gameplay or asset changes to the playable mod (except version log and corrected EMP briefing wording). Existing Workshop identity and cover unchanged. Full technical validation in Actions; runtime acceptance and actual Workshop publication remain pending.

## v0.39.9-dev19 – Design package 4

Shared layout spacing, native typography and responsive settings geometry, explicit notification toggle states and corrected setting descriptions. Forge progress panel uses dynamic text height, shared fill styling and screen bounds. Distinct book and notification icons; shared icon lookup. All gameplay settings, save keys, quest mechanics and Workshop identity unchanged. Native game UI retained. Mac runtime visual verification pending.

## v0.39.9-dev18 – Design package 3

Unified native ability tooltips and cooldown formatting; own EMP icon. Summon and recall report observed presence/removal. Sword sweep and targeted lightning report actual damage results; EMP distinguishes new and existing stun immediately after the attempt and reports actual direct damage, without promising stun duration. King buff comparison estimates labeled as such. Existing damage, cooldowns, targeting, reward logic and save state unchanged. Ingame verification required.

## v0.39.9-dev17 – Design package 2

Native quest book objectives, state-specific next steps, actual tracked counts and rewards, forge pause reasons, mission briefings for all six unified trials, distinction between triggered and cleared waves, live visible objective look targets through the existing quest part. Class completion reports the actual newly unlocked count. Historical descriptions and gameplay/save state unchanged. Native UI runtime validation pending.

## v0.39.9-dev16 – Design package 1

Semantic native notification policy, structured event sections and actual highlighted values, valid native targets, grouped optional progress, dedicated technical/regular failure paths, no redundant rescue initialization or already-reported trial termination. Native explicit developer offer remains available even when automatic offers are disabled. No changes to mission objectives, combat, reward logic, balance, quest-book UI, graphics or Workshop identity. Runtime validation still required.

## v0.39.9-dev15

Native RimWorld notification and quest-book redesign on dev14. Remove custom letter and status windows; native decision dialogue and letter targets; concise accepted confirmations; consolidate encounter and completion reports; attack letters per real wave; optional permanent quest-offer and routine progress notifications with separate settings. Quest descriptions are augmented during native quest rendering and restored. Forge progress is rendered by native GUI widgets without the old world materials, using the existing saved progress and paused/running state. No change to combat rules, rewards, quest timing or Workshop identity. Saved one-hour optional progress grouping, actual goodwill delta reports, and state-specific quest-book objectives. Runtime validation required.

## v0.39.9-dev14

Captain and king reinforcement waves materialize directly around the interior center, preferring distinct empty floor cells within eight tiles, with spectral arrival effects. Local five-tile spawn fallback stays near the same center. Preserve wave counts, preparation gates and normal spirit vulnerability. Already-spawned units are not relocated. In-game verification remains required.

## v0.39.9-dev13

Restore preparation before coffin opening: defeat all active Profaned on the trial map; captains require three total guard waves, the king his initial royal guards plus three reinforcement waves. Apply checks to both the command and its action. Save preparation and wave progress; never re-lock already-opened old-save coffins or apply ritual immunity to emerged spirits. Normal armor and shared spirit spawning remain unchanged.

## v0.39.9-dev12

All six trials share one opening/spawn path: open each coffin and defeat its spirit. Remove pawn ritual immunity, exclusive axe duels, seal dependencies, timed ritual lightning and reinforcement-wave gates. Initial guards and normal armor remain. Existing spawned spirits are reused and their coffins count as opened; defeat progress is saved independently of corpse references. Quest coffins remain indestructible. In-game macOS validation remains required.

## v0.39.9-dev11

Spawn each archer spirit only when its own sarcophagus is unsealed. Reuse existing dev10 trial archers by stable PawnKind, including defeated spirits, to avoid duplicates. Leave the seal closed if creation fails; preserve legacy layouts, armor, other class rituals and save keys. Runtime validation on macOS is still required.

## v0.39.9-dev10

Improve Chronicle UI clarity with RimWorld's native pixel-aligned text rendering, larger setting labels/value readouts and single-pass native sliders. Extend Chronicle styling to mod-owned quest offers and native completion/failure letters; tint compact messages by urgency, organize all mod-owned gizmo descriptions and disabled reasons, and align progress and inspect displays. Keep quest acceptance, message targets, native archive behavior, all setting values, save keys, gameplay, Workshop identity and cover unchanged. Runtime UI validation on macOS is still required.

## v0.39.9-dev9

GitHub-built workshop-ready package. Restore the exact approved dev8 cover; retain workshop item 3841061855 and package ID aragorn.armyofthedead; use the existing English workshop title and concise English in-game mod description. Enforce identity, preview integrity, size, version and package structure at build time. No gameplay or settings changes.

## v0.39.9-dev8

Local presentation package based on the dev7 DLL: new square title artwork and durable design guide. Reconciled into GitHub in dev9.

## Archived About.xml development notes (dev7 and earlier)

v0.39.9-dev7: Themed single-page scrollable settings, shared Chronicle palette, localized value readouts and range labels, existing settings and developer tools retained. Development test build.

v0.39.9-dev6: Live Chronicle mission and spirit army overview, consolidated completion notifications. Development test build.

v0.39.9-dev5: Themed Chronicle windows for mod-owned standard letters and smith confirmation; scrollable mission text, map/quest navigation, native archive and letter severity retained. Development test build.

v0.39.9-dev4: Chronicle UI foundation; structured mission objectives, localized dynamic spirit and duel feedback, forge guidance and ability tooltips. Native letters and quest navigation retained. Development test build.

v0.39.9-dev3: Shared abstract race and PawnKind definitions for all thirteen spirits, unchanged concrete IDs and role stats. Scope Scourge Knight aura suppression to mission combatants; preserve original equipment and shared switchable armor. Restored Anduril graphic from v0.26 design. Development test build.

v0.39.9-dev2: Persistent on/off checkbox for quest armor; inactive Hediff has no stat offsets, existing marked combatants follow the setting, armor wear is preserved. Removed obsolete armor slider settings; apply armor after ghost health initialization. Development test build.

v0.39.9-dev1: Shared AR_QuestArmor Hediff for all spirits and explicitly spawned Profaned quest combatants; ordinary stat offsets, no custom armor override, no ritual invulnerability. Native Profaned armor is retained. Development test build.

v0.39.8-dev2: Stable PawnKind-to-seal mapping for individual spirits, explicit shared ritual and duel protection, diagnostic logging of blocked and admitted hits. Natural 1000% base armor is defined in all 13 spirit races so armor wear is not overwritten. Removed obsolete bridge JobDef field. Development test build.

v0.39.8-dev1: Set fixed natural armor to 1000% for all allied and hostile spirits; remove armor slider while preserving legacy settings and quest seal protection. Development test build.

v0.39.7-dev2: Direct deep-water bridge placement with a hidden solid foundation fallback confined to the 21 crossing cells; verify wooden surface and traversability. Development test build.

v0.39.7-dev1: Dedicated south-bank sign, 500 wood in pretravel quest notice, persisted material and work, construction-speed-scaled work, wooden-only 3x7 crossing with rollback on failure. Development test build.

v0.39.6-dev1: Shape sword crypt terrain separately from obstacle clearance, verify constructed roof cells and keep roof supports away from sword graves; scope rescue fog to keep, reveal moat and crossing, stop bridge worksite from refogging or rebuilding roofs on old maps. Development test build.

v0.39.5-dev3: Preserve already built rescue sites, generated guard groups and existing smithy; never bypass protected-object clearance with fallback builders.

v0.39.5-dev2: Protected-object clearance checks and staged mech fortress recovery. Development test build.

v0.39.5-dev1: Structural priority over optional cover in archer and king trials; quest enemy relation generation disabled; startup version log. Development test build.

v0.39.4: Wooden bridge construction costs 500 wood and four in-game hours; persistent worksite, supported roofs, corrected interior fog and shaped sword-crypt terrain. | RimWorld 1.6 | HOTFIX: indestructible SteamGeyser map objects are despawned during trial/fortress footprint preparation so quest construction does not abort and leave an empty map. Previous v0.39.2 recovery logic is retained.  resolves empty quest maps after terrain/roof exceptions. Rescue-map construction now logs stages, generates a basic but usable two-ring emergency prison if the deep-water fortress builder fails, and automatically retries unfinished rescue encounters on already-generated maps instead of leaving a permanent empty clearing. An existing captive Aragorn is reused. The Anduril forge likewise recovers missing workbenches or smiths on existing sites, clears its mountain-obstructed construction footprint, validates the workstation and retries unfinished construction automatically. Existing rescue and forge quest state, six ghost classes, 13 indestructible sarcophagi, Profaned danger scaling, saved Gizmos and all graphics remain unchanged.
