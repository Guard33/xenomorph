# Xenomorph

A top-down pixel-art game made in Unity. You're a lonely alien who crash-landed on Earth: befriend the townspeople with your brain-wave beam before they escape, then evolve and learn new powers.

Made by a team of four for **CSCI 3836 (Computer Game Design & Development)** at Saint Mary's University.

![Fort Maple at night](Docs/screenshots/level2_base.png)

## Gameplay

- **Befriend, don't fight.** Beam people to win them over. Anyone who notices you runs for the exits, and every escape counts against you.
- **Herd the crowd.** Scared people run along the roads and avoid an exit you're guarding, so you can steer them.
- **Watch the watchers.** Town lookouts watch a circle; soldiers, sentries and watchtower searchlights see in cones. Get spotted on a base and the alarm puts every guard on your trail, firing tranquilliser darts.
- **Evolve.** Fill the friendship meter to evolve and pick a new skill. Each level's new threat has an answer in the skill tree.
- **Combos and stars.** Befriend people quickly one after another for a combo bonus. A cleared level gets 1 to 3 stars: fewer escapes, more stars.

| | |
|---|---|
| ![Title screen](Docs/screenshots/title.png) | ![Level 1, Quiet Farm Town](Docs/screenshots/level1.png) |
| ![Evolve screen](Docs/screenshots/evolve.png) | ![Fort Maple town at night](Docs/screenshots/level2_town.png) |
| ![Crash site](Docs/screenshots/level2_crash.png) | ![Stage select](Docs/screenshots/stage_select.png) |

## Levels

| Level | Setting | New threat | Goal |
|---|---|---|---|
| 1. Quiet Farm Town | Daytime farm town (tutorial) | Lookouts ring an alarm | Befriend 10 of 20 |
| 2. Fort Maple | Town next to an army base, at night | Police, soldiers with tranquilliser rifles, watchtowers | Befriend 15 of 30, survive |
| 3. Fort Maple Command | The main army post, at night | **The General** (mini boss), sentries, 8 watchtowers, base alarm | Befriend 17 of 32, survive |
| 4. Maple Ridge Labs | Inside the army's secret research lab | Armoured security with stun rifles, security cameras, lockdowns, **the Security Chief** (mini boss in an exosuit) | Befriend 27 of 45, survive |

## Skills

The alien starts with **H: Small Beam** and picks one new skill on the Evolve screen after each level. Every evolution also gives +1 max HP, a longer beam and more speed.

| Key | Choices |
|---|---|
| H | Small Beam: befriend the first person in front of you |
| J | **Wide Wave**: 3 beams in a fan, one hit per person · **Calm Hum**: nearby people stop panicking and guards can't raise the alarm · **Friend Trap**: a trap that befriends everyone near it when someone walks by · **Lure Beacon**: a glowing orb that draws people in, calm |
| K | **Long Beam**: 2 hits, double range, through people · **Disguise**: look like a soldier, nobody notices · **Psi Shield**: 10 s field that soaks 3 hearts of damage and gives other skills +1 damage · **Blink**: teleport 4 tiles, dodge darts |
| L | **Tractor Beam**: pull everyone nearby in, 1 hit each · **Friend Army**: your friends block the nearest exit for 8 s · **EMP Burst**: fry cameras and jam guards for 5 s |

Everyone also has **Q: Dash** from the start: a quick rush 4 tiles the way the alien faces (stops at walls and people, 2.5 s cooldown).

## Story and parties

The game opens with Talia's **intro cutscene**: the alien mother sends her babies to befriend Earth. Her lines type out on screen and every letter makes its own alien sound (chirps for vowels, bleeps for consonants), so the sounds follow the words. Skip it with the button in the top right or Esc.

After every level the alien and everyone it befriended on that level **party on the mothership**: flashing dance floor, disco ball, sweeping lights, confetti and a chiptune beat. The party art is `Tools/make_party_art.py`, the scene is `Assets/Scripts/PartyScene.cs`, and all its sounds are made in code (`Assets/Scripts/Synth.cs`), so there are no audio files to license.

## Controls

| Key | Action |
|---|---|
| W A S D | Move |
| Q | Dash 4 tiles |
| H J K L | Skills |
| M | Mini map |
| R | Restart level |
| Tab | Controls page |
| Esc | Pause menu (resume, restart, controls, settings, main menu, quit) |
| S | Stage select (start screen) |

## Running it

1. Install **Unity 6000.6.3f1** (2D URP) and [Git LFS](https://git-lfs.com), then run `git lfs install` once.
2. Clone the repo:
   ```
   git clone https://github.com/Guard33/xenomorph.git
   ```
3. In Unity Hub: **Add > Add project from disk**, and pick the cloned folder.
4. Open `Assets/Scenes/StartScreen.unity` and press **Play**.

## How it's built

- **Levels from data.** Each level's map lives in a C# data file, and an editor script (`Assets/Editor/LevelBuilder.cs`) builds the scene from it. Level 2's layout is written and validated by `Tools/level2_design.py`. See [Docs/Levels.md](Docs/Levels.md).
- **Pathfinding.** People path on the tile grid with one cost map per exit (roads are cheaper than grass). While running, they recheck the way ahead and switch exits if the alien blocks it.
- **Pixel UI in code.** The HUD, menus, speech bubbles and wooden signs use a 5x7 pixel font and pixel panels drawn with `OnGUI` (`Assets/Scripts/Hud.cs`, `PixelFont.cs`).
- **Night lighting** with URP 2D lights: street lamps, floodlights and sweeping searchlights.
- **Upgrade path** data and the Evolve screen: `Assets/Scripts/Upgrades/`. Design notes: [Docs/UpgradePath.md](Docs/UpgradePath.md).

```
Assets/
  Art/        sprites (Level1Pieces, Level2Pieces, Military, Alien, TownFolkSprites)
  Editor/     scene builders and the pixel-art import rule
  Scenes/     CutScene, StartScreen, Level1-4, Party, UpgradeScreen, GameOver
  Scripts/    gameplay, AI, HUD, level data
Docs/         level, progression and upgrade design notes
Tools/        Python scripts for the Level 2 layout and art
```

## Team

| | |
|---|---|
| Hemanth ([@Guard33](https://github.com/Guard33)) | Project lead, repo and tooling, Level 1 rework, Level 2, AI and pathfinding, pixel UI |
| Danesh ([@daneshelahi](https://github.com/daneshelahi)) | Original Level 1 map and builder, start / game over screens, mini map, upgrade path and Evolve screen, aim arrow, scoreboard, star rating and combos |
| Jory ([@JustDory](https://github.com/JustDory)) | Progression and difficulty design ([Docs/Progression.md](Docs/Progression.md)), Level 1 soundtrack ("Quiet Farm Town") |
| Talia ([@Talia123456789](https://github.com/Talia123456789)) | All of the game's assets: found the art packs and the alien, made the military base sprites, the intro cutscene and the alien mother |

Want to contribute? Read [CONTRIBUTING.md](CONTRIBUTING.md) first.

## Credits

All art and sound effects were found or made by **Talia**. The Level 1 soundtrack was made by **Jory**.

- **Tiny Tile Town** by Aleksandr Makarov ([@IknowKingRabbit](https://twitter.com/IknowKingRabbit)): town tiles, buildings and props. Only the pieces used in the game are included; the asset pack itself is not redistributed here.
- **Town Folk Sprites** by freezepops (CC0).
- **Military sprites** made by Talia.
- **Alien sprite** found by Talia.
- **Sound effects** from [Pixabay](https://pixabay.com/sound-effects/) (Pixabay Content License), found by Talia: [lasergun](https://pixabay.com/sound-effects/film-special-effects-lasergun-35817/), [footsteps in mud](https://pixabay.com/sound-effects/household-footsteps-mud-68694/), ["wow"](https://pixabay.com/sound-effects/people-056022-quotwowquot-43887/), ["yay"](https://pixabay.com/sound-effects/film-special-effects-teenage-girl-says-yay-185316/), [gasp](https://pixabay.com/sound-effects/people-gasp-7063/), [facility siren](https://pixabay.com/sound-effects/city-facility-siren-loopable-100687/), [mouse click](https://pixabay.com/sound-effects/film-special-effects-mouse-click-351398/), [level up](https://pixabay.com/sound-effects/film-special-effects-level-up-191997/).
- **Level 1 music:** "Quiet Farm Town" by Jory, looping in the background of Level 1 (`Assets/Resources/Music/level1.wav`).
- **Made in code:** the alien mother's voice, the party music and the dash whoosh (`Assets/Scripts/Synth.cs`).

Full list: [Assets/Art/Credits.txt](Assets/Art/Credits.txt).

No license has been chosen yet, so all rights are reserved by the authors. Third-party art stays under its own license.
