# Levels

How the levels are built and what is in each one.

## How levels are made

Levels are generated, not hand-edited. Each level's map (ground, roads, objects, people, exits, patrol routes) is a data file, and an editor script builds the scene from it.

| | Level 1 | Level 2 |
|---|---|---|
| Map data | `Assets/Scripts/Level1Data.cs` | `Assets/Scripts/Level2Data.cs` (written by `Tools/level2_design.py`) |
| Scene | `Assets/Scenes/Level1.unity` | `Assets/Scenes/Level2.unity` |
| Rebuild | menu **Alien Game > Build Level 1** | menu **Alien Game > Build Level 2** |

Level 3 works the same way: `Assets/Scripts/Level3Data.cs`, written by `Tools/level3_design.py`, menu **Alien Game > Build Level 3**. `Tools/make_level3_art.py` makes the General sprite and the Psi Shield icon.

Level 4 too: `Assets/Scripts/Level4Data.cs`, written by `Tools/level4_design.py`, menu **Alien Game > Build Level 4**. `Tools/make_level4_art.py` makes all the lab art (floors, walls, furniture, scientists, security, the Security Chief) in `Assets/Art/Level4Pieces`. `Tools/make_cover_art.py` draws the cover from the bosses' charged shots: rubble for Level 3, barricades and tipped tables for Level 4.

- The builder is `Assets/Editor/LevelBuilder.cs`. Rebuilding overwrites the scene, so change the data file, not the scene.
- `Tools/level2_design.py` checks the Level 2 layout (no overlaps, nothing on roads or water, everyone can reach an exit, patrol routes on open ground), prints a text map and writes `Level2Data.cs`:
  ```
  python Tools/level2_design.py Assets/Scripts/Level2Data.cs
  ```
- `Tools/make_level2_art.py` makes the Level 2 street lamp, floodlight, soldier and asphalt road sprites.

To play: open `Assets/Scenes/StartScreen.unity`, press Play, then Enter. **Stage select** (button on the start screen, or Tab) jumps to any built level and lets you pick the skills the alien would have evolved by then.

## Level 1: Quiet Farm Town (tutorial)

- 40 x 26 tile farm town. The alien starts at its UFO in the corn field.
- 5-step tutorial at the top of the screen: move, beam, exits, lookouts, goal.
- 18 townspeople walk around. When the alien gets close they run along the roads to an exit, and they avoid an exit the alien is guarding.
- 2 lookouts (Town Crier, Mayor) with a yellow watch circle. Stay in it about a second and they ring the alarm: everyone within 7 tiles runs. Beam them first.
- 2 exits: the east bridge and the south road.
- Befriend 10 (100 EXP) to fill the meter. If 11 escape, it's game over. The level ends when nobody is left.
- The alien has 5 HP but can't die in the tutorial (`LevelManager.alienCanDie`).

## Level 2: Fort Maple (night)

- 62 x 32 map. A UFO crash-lands in a farmer's corn field outside a small town next to an army base. Every area has a job (the story is at the top of `Tools/level2_design.py`):
  - **Crash farm** (start, south-east): farmhouse, barn, pasture, three people nearby.
  - **Town** (west): main street shops, church, police station, and the fountain square that both lookouts watch. Exit A is the road west out of town.
  - **Town farm** (north-west) on the farm lane, and the **Maple woods** behind town, which give cover up to the base fence.
  - **Army base** (north-east, Talia's military sprites drawn at 2x): main gate and barracks, HQ with a floodlit parade ground, airfield, supply depot and motor pool by the rear gate (Exit B), ammo dump.
- Night lighting (URP 2D lights): dim blue sky, street lamps, base floodlights, two sweeping searchlights.
- 30 people: 18 townspeople, 2 lookouts, 6 base staff, 1 police officer and 3 soldiers.
- Police and soldiers patrol around the base, take 3 hits, and raise the alarm if the alien gets inside their circle.
- Befriend 15 to fill the meter.
- Played after Level 1 and the Evolve screen. Pressing Play in `Level2.unity` directly gives J = Wide Wave.

## Guards and the base alarm (Levels 2 and 3)

- Soldiers, sentries, police and the General see in a **vision cone** (buildings and vehicles block it). Town lookouts in Levels 1 and 2 still use their watch circle.
- **Soldiers and sentries** carry tranquilliser rifles: 1 damage per dart and a short slow. The alien can be defeated in Levels 2 and 3.
- Spotting the alien raises the **BASE ALARM** for every guard on the map: soldiers leave their routes and hunt the last place the alien was seen, sentries look that way, searchlights sweep faster, and staff near the alien run. It ends 12 s after the alien was last seen.
- **Watchtowers**: the searchlight raises the alarm if the alien stays in its beam for a moment, then locks on (red) and follows it.
- **A guard who is hit and still standing reacts at once**, even if the alien snuck up from behind: they turn to face it, soldiers, sentries, lab security and the bosses raise the alarm (LOCKDOWN in the lab) and shoot back quickly, police blow the whistle and town lookouts ring their alarm. An EMP-jammed guard can't.
- Police (town) still blow a whistle instead of shooting. Disguise fools everyone; Psi Shield soaks darts (up to 3 hearts).

## Level 3: Fort Maple Command (mini boss)

- 96 x 58 map of the main army post, at night, laid out like a real installation. The story is at the top of `Tools/level3_design.py`:
  - **Perimeter** fence and road, with **8 watchtowers** whose searchlights sweep the base.
  - **South gate** (start, entry control point); the main avenue runs north to **HQ** and the north gate (Exit A).
  - **Cantonment**: barracks rows around a quad, dining hall, gym. **Clinic** with a helipad. **Training range**.
  - **HQ** facing the **parade field** (flagpole), flag offices, command centre, bunker. **Cemetery** (NE): rows of headstones.
  - **Motor pool** (fenced yard, vehicles in rows), **ammunition supply point** (own fence, bunkers between berms), **airfield** (hangars, apron, control tower, helipads, fuel, runway). Exit B is the east gate.
- **The General** (mini boss) paces the parade field. Drawn at 2x, 12 hits, health bar at the top of the screen. Bosses wear armour: no single hit does more than 2 damage.
  - He sees in a cone 7.5 tiles long and shoots tranquilliser darts (1 damage each). Buildings stop darts and block his view.
  - Below 2/3 health he sounds the base alarm and fires 3-dart spreads; below 1/3 he alarms again and fires faster.
  - Disguise hides the alien from him; Psi Shield soaks his darts (up to 3 hearts).
  - **Charged shot**: every 8 s (6.5 s in phase 2, 5 s in phase 3) while he can see the alien, he stops and charges for 1.5 s. A **red line** shows where it will go; it follows the alien, then **locks** for the last 0.45 s (turns white and flashes). Then a big blast flies down the line and does **3 damage**. Step out of the line or duck behind cover. An EMP fizzles the charge; Psi Shield blocks it.
  - **Rubble** (8 piles of broken concrete and brick on the parade field) is cover: it blocks walking, sight and every shot, so the red line stops short at it.
  - **Cover breaks** (rubble here, barricades and tables in Level 4): it has 6 health. Darts and stun bolts take 1, a charged shot 3, the Security Chief slamming into it with his dash 2. It darkens as it wears; when it breaks it collapses into debris on the floor and the tiles open up for walking, seeing and shooting through. So hiding is a breather, not a fortress.
- The alien **can be defeated** in this level (7 HP at stage 3). Game over says the General's darts knocked it out.
- 32 people: 18 base staff (clerks, cooks, medics, mechanics, pilots, groundskeeper), 5 sentries (2 hits), 8 patrolling soldiers (3 hits) and the General.
- Befriend 17 to fill the meter. Played after Level 2 and the second Evolve screen (the K skill). Pressing Play in `Level3.unity` directly gives J = Wide Wave and K = Long Beam.

## Level 4: Maple Ridge Labs (indoors, mini boss)

- The alien hides in a supply truck and ends up **inside** the army's secret research lab. The whole 72 x 50 map is one building: rooms off two long corridors, doors between them, and **walls that block walking, sight and beams**. The story is at the top of `Tools/level4_design.py`:
  - **Loading dock** (start, SW): crates, a forklift, dock workers. **Lobby** (S): reception, a security scanner and the main entrance (Exit C). **Cafeteria**. **Robotics & chemistry** lab.
  - **Offices** (W), the **central atrium**, the **biology lab** (E).
  - **Containment** (NW): specimen tanks (one of the alien's own kind floats in one) and cryo pods. **Security control** (N) with the monitor wall and the north emergency exit (Exit A). **Server room** (NE). The east emergency exit (Exit B) is at the end of the north corridor.
- **Security has state-of-the-art gear** (stronger than the army in Levels 2-3):
  - **Armoured patrols** (8): 4 hits, long-range visors (7-tile cone), quicker on their feet, and **stun rifles** that fire every 1 s. Stun bolts are fast, do 1 damage and slow the alien for 1.6 s.
  - **Security guards** (7) on post: 3 hits, 7.5-tile visors, scan faster, stun rifles.
  - **Security cameras** (10) on the walls sweep the rooms. Half a second in view and the lab goes into **LOCKDOWN** (the map-wide alarm: every guard hunts the alien). Cameras can't be befriended, but **any beam that hits a camera fries it** for 12 s.
  - **The Security Chief** (mini boss) paces the atrium in a powered exosuit: 16 hits, 8.5-tile sight, a stun cannon that fires faster than the General's darts, 3-shot spreads below 2/3 health. He has the same **charged shot** as the General (3 damage), charging a little faster (1.25 s) and more often.
  - **Two phases.** Below half health his exosuit goes into **OVERDRIVE** (red glow, health bar says so): fires every second, walks 1.7x faster, charges every 4.5 s and dashes twice as often.
  - **Exosuit dash.** When the alien is within 7 tiles he crouches (0.55 s, 0.4 s in overdrive) while a **cyan band** shows his path, locked to where the alien stood, then thrusts up to 6 tiles along it. Running into the alien **rams it for 2 hearts** and knocks it back. Cover stops the dash, but he slams into it. Every 7 s, every 3.5 s in overdrive. Afterwards he walks back to the nearest corner of his loop, around anything in the way.
  - **Calls the guards.** Once he has taken any damage, every 1.5 s he radios the alien's position to every guard on the map (the LOCKDOWN follows it) while it is within 20 tiles of him.
  - **Cover** in the atrium: 10 steel security barricades and lab tables knocked on their side, inside and outside his loop. They block walking, sight and shots, until they break (below).
- The alien **can be defeated** (8 HP at stage 4). Disguise makes it look like a scientist; Psi Shield blocks stun bolts.
- 45 people: 29 staff (scientists, hazmat techs, technicians, office staff, dock workers, a cook), 7 security guards, 8 armoured patrols and the Security Chief. **Befriend 27** to fill the meter. It's the last level: finishing it shows "You beat the game!".
- Played after Level 3 and the third Evolve screen (the L skill). Pressing Play in `Level4.unity` directly gives J = Wide Wave, K = Long Beam, L = Tractor Beam.

Guards on every level (police, soldiers, sentries, lab security) move and shoot 1.3x faster than the values saved in the scenes: `PolicePatrol.SpeedBoost` and `FireBoost`, applied when each guard spawns. The two mini bosses are not changed.

## Controls

| Key | Action |
|---|---|
| W A S D | move |
| Q | dash 4 tiles the way the alien faces (stops at walls and people, 2.5 s cooldown) |
| H | Small Beam: befriends the first person in front of the alien |
| J | skill picked on the Evolve screen (Wide Wave, Calm Hum, Friend Trap or Lure Beacon) |
| K | skill picked on the second Evolve screen (Long Beam, Disguise, Psi Shield or Blink) |
| L | skill picked on the third Evolve screen (Tractor Beam, Friend Army or EMP Burst) |
| M | show / hide the mini map |
| R | restart the level |
| Tab | controls page (every key and how to play); also on the start screen |
| Esc | pause menu: resume, restart, controls, settings (volume, fullscreen, mini map size, and the size of the friends board, friend meter, skill bar, tips and menus), main menu, quit |
| S | stage select (start screen) |
