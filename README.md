
# ![AsuMech](images/icon6464.png) AsuMech

*FFXIV raid mechanics simulator, from Savage to Ultimate, with a Learn mode*

---

AsuMech simulates FFXIV raid mechanics client-side, so you can practice them solo or with friends. Go to any Inn, open
the plugin with `/asumech` (or `/asu`) and start practicing!

Questions, strats and bug reports: join the [AsuMech Discord](https://discord.gg/y6kTkdaXjz).

**WARNING!!!**

**You are cut off from server traffic while in the sim zone.** To keep the
fake zone stable, the plugin firewalls incoming packets from the server.  
While simulating:
  * Players joining or leaving your party will not appear in the party list
  until you leave the sim zone.
  * Ready checks will not pop.

## Features

**Fights**
- Ultimates: Dancing Mad, Futures Rewritten, The Omega Protocol, The Epic of Alexander, Dragonsong's Reprise,
  The Weapon's Refrain and The Unending Coil of Bahamut.
- Savage: AAC Heavyweight M1–M4 (M9S, M10S, M11S, M12S).
- See [Currently implemented](#currently-implemented) for every phase and strat.

**Practice**
- A full fake party: bots play the strat you pick, or practice solo where a scenario offers it.
- Streak and best streak, speed control, and Watch mode, where the strat's AI plays your seat slowed down, outside the
  streak.
- Multiplayer through the AsuMech relay.

**Learn mode** (still being built; the lessons are drafts)
- Strats as lessons (not yet for TEA or the new TOP phases), step by step, at four levels: **Observe** (watch the strat
  play out), **Guided** (the sim slows down and shows your spot and the rule for your seat), **Assisted** (the hints fade
  as you get each step right) and **Exam** (no help; counts toward your streak).
- The strat's own picture (toolbox, raidplan.io, Strategy Board or XIVPlan) beside each step, with a 👍/👎 on every
  step so bad text or pictures get fixed.
- Step drills that repeat just the part you keep failing, a report after each run, and a roll selector that pins the
  variation you fail most.
- Overlays: the areas about to resolve drawn on the ground, the next casts with a timer, and a bot inspector that
  says which strat call sent a bot where.
- Mitigation training against a mit plan (sheets and WTFDIG), with bots that use the planned mits.

**Interface**
- One window: search and browse fights by expansion and category, with your recent fights at hand.

**Other plugins**
- Splatoon layouts and scripts for the fight work inside a run: during a stay AsuMech reports the fight's zone,
  combat (dropped for a moment on a restart, so scripts reset), duty, and the phase scene the scripts check (TOP P1/P5/P6,
  DSR P2/P3/P5, FRU P1, Dancing Mad P1–P3). The doppels are in the party list, so priority lists with *Fill automatically*
  resolve them. Toggle it in the settings.

**Feedback from inside the game**
- Report a problem during a run (a solo run pauses while you write); the run's details go with it.
- Scenario and strat requests without a GitHub account, and a link to the Discord.
- Optional recording of your real Savage/Ultimate pulls, used to check the sims against the real fight.

**Bots**
- They plan routes around hazards and arena walls instead of walking straight lines.

## Installation

Add this custom repository in Dalamud (`/xlsettings` → Experimental → Custom Plugin Repositories), then install AsuMech
from the plugin installer:

```
https://raw.githubusercontent.com/Asunnya/AsuMech/asunnya-release/pluginmaster.json
```

## Coming from AnoMech <!-- rename:keep -->

AsuMech started as a fork of [AnoMech](https://github.com/anomek/AnoMech) by Anomek and keeps taking in its new <!-- rename:keep -->
scenarios.
- Only one of the two plugins can be installed at a time: uninstall AnoMech first. Its settings (relay, streaks, <!-- rename:keep -->
  recent fights) are imported the first time AsuMech starts.
- The old `/anomech` and `/ano` commands still open AsuMech. <!-- rename:keep -->
- AnoMech's own plugin repository: https://github.com/anomek/MyDalamudPlugins <!-- rename:keep -->

## Beta: Advanced Simulation Resolution

The simulator now includes a beta feature that properly resolves most skills, triggers, and gauges during simulation.
As this feature is still in beta, some edge cases and less common interactions may not yet resolve correctly.


## Currently implemented 
All using default NA pf strats unless noted otherwise:
- KR strats (KR · 09STOP or KR in the strat menu) for every ultimate and AAC Heavyweight (Savage), next to the ones below
- Dancing Mad (Ultimate)
    - EU · LPDU strats for every phase ([LPDU raidplans](https://raidplan.io/plan/_5FyPYATLhNYkq8S)); P2 Trines, P3 Limit Cut, P4 and P5 run the same way as the default strat
    - JP · Yan strats for every phase ([guide](https://yan-flash.com/ultimate/yosei-ranbu), [in English](https://kitten-erp-guides.moe/ultimates/dmu))
    - P1 Opening _merry-go-round_
    - P1 Tele-trouncing _by [Evernow](https://github.com/Evernow)_
    - P2 Forsaken
      - NA
        - [Kroxy-Rinon 341 (Center/N Stacks) melee adjust](https://raidplan.io/plan/UATE__aDcw1-bgVv)
        - [South Adjust 341](https://raidplan.io/plan/uq7zdjvuu7uuw8fj)
        - diamond markers or week one positions
      - EU _by [Wydox](https://github.com/Wydox)_
        - [EU · LPDU (Buddies)](https://raidplan.io/plan/142oXOZpPc_jh3dd)
        - [\[Old\] p3Z Buddy Meow](https://raidplan.io/plan/lZWqxfxvyhF9sp3Z)
        - [\[Old\] zP6 South adjust](https://raidplan.io/plan/rtc1FcuZFMuyBzP6)
      - JP _by [altair9x](https://github.com/altair9x)_
        - [Yan](https://yan-flash.com/ultimate/yosei-ranbu#ult-phase-2)
    - P2 Trines _[party first CW, tanks near and far](https://raidplan.io/plan/apkh6ytq72w8pt3v)_
    - P3 Bowels of Agony _tank LB3 BoA_
    - P3 Limit Cut _by [Evernow](https://github.com/Evernow)_
    - P3 Black Hole _old bh (single tethers, n/s stomps)_
      - D>S>A
      - S>D>A _by [Evernow](https://github.com/Evernow)_
    - P4 Kefka Says
      - kefkabin
      - kefkabin, gazes: supports N / DPS S _by [Evernow](https://github.com/Evernow)_
    - P5 Flood _by [Evernow](https://github.com/Evernow)_
    - P5 Exaflares _by [Wydox](https://github.com/Wydox)_
    - P5 Celestriad _by [RoarkGit](https://github.com/RoarkGit)_
    - P5 Maddening Orchestra _both times it comes_
    - P5 Forsaken _the four before the enrage_
- Futures Rewritten (Ultimate) _by [grayparser](https://github.com/grayparser)_
    - EU · LPDU strats for P1 to P5 _by [Venti](https://github.com/taningereksizisler)_
    - P1 Utopian Sky
    - P1 Turn of the Heavens
    - P1 Fall of Faith
    - P2 Quadruple Slap
    - P2 Diamond Dust 
    - P2 Mirror, Mirror
    - P2 Light Rampant
    - Intermission Ice Veil
    - P3 Ultimate Relativity
    - P3 Apocalypse 
    - P4 Materialization
    - P4 Darklit Dragonsong
      - NA
      - NA, you take Somber Dance
    - P4 Crystallize Time 
    - P5 Fulgent Blade
    - P5 Paradise Regained 
    - P5 Pandora's Box (tank LB3)
    - P5 Fulgent Blade II, Paradise Regained II, Fulgent Blade III
    - P5 Paradise Lost (enrage)
- The Omega Protocol (Ultimate)
    - P1 Program Loop _by [Evernow](https://github.com/Evernow)_
      - NA, NA (automarkers)
      - LPDU, LPDU (automarkers) _by [Venti](https://github.com/taningereksizisler)_
    - P1 Pantokrator
      - NA
      - LPDU
    - P2 Opener
      - LPDU
    - P2 Party Synergy
      - NA pf
      - LPDU _by [Quantumlyy](https://github.com/Quantumlyy)_
    - P2 Limitless Synergy
    - P3 Intermission _by [Evernow](https://github.com/Evernow)_
      - NA, NA (automarkers)
      - LPDU, LPDU (automarkers) _by [Venti](https://github.com/taningereksizisler)_
    - P3 Hello World _by [Evernow](https://github.com/Evernow)_
      - NA
      - LPDU
    - P3 Monitors _by [Evernow](https://github.com/Evernow)_
      - NA, NA (automarkers)
      - LPDU, LPDU (automarkers) _by [Venti](https://github.com/taningereksizisler)_
    - P4 Blue Screen _by [Evernow](https://github.com/Evernow)_
      - NAUR
      - LPDU
    - P5 Delta
      - Standard
      - Tuufless (Elemental) _by [AppleCronch](https://github.com/AppleCronch)_
      - LPDU
    - P5 Sigma
      - Standard (LPDU runs it the same way)
      - Tuufless (Elemental) _by [AppleCronch](https://github.com/AppleCronch)_
    - P5 Omega
      - Standard (LPDU runs it the same way)
    - P6 Exasquares / Wave Cannon 2
    - P6 Alpha Omega (whole phase) _by [Evernow](https://github.com/Evernow)_
      - NAUR
      - LPDU _by [Venti](https://github.com/taningereksizisler)_
- The Epic of Alexander (Ultimate) _by [Evernow](https://github.com/Evernow)_
    - EU · LPDU strats for every phase, from the [LPDU toolboxes](https://ff14.toolboxgaming.space/?id=205867198660661) of 2022-2023; Limit Cut and P2 run like the NA strats
    - P1 Living Liquid
    - Limit Cut
    - P2 Brute Justice and Cruise Chaser
      - NAUR
      - Tuufless (Elemental), Tollgate
    - Temporal Stasis
    - P3 Alexander Prime
    - P4 Perfect Alexander
- The Weapon's Refrain (Ultimate)
    - EU · LPDU strats for every part _by [Venti](https://github.com/taningereksizisler)_; Predation, Suppression and Primal Roulette run the same way as the default strat
    - P1 Garuda _by [Asunnya](https://github.com/Asunnya)_
    - P2 Ifrit _by [Asunnya](https://github.com/Asunnya)_
    - P3 Titan _by [Asunnya](https://github.com/Asunnya)_
    - P3 Titan Gaols (drill) _by [Asunnya](https://github.com/Asunnya)_
    - Ultimate Predaction _by [WorstAquaPlayer](https://github.com/WorstAquaPlayer)_
    - Ultimate Annihilation _by [Asunnya](https://github.com/Asunnya)_
    - Ultimate Suppression _by [WorstAquaPlayer](https://github.com/WorstAquaPlayer)_
    - Primal Roulette _by [Asunnya](https://github.com/Asunnya)_
- The Unending Coil of Bahamut (Ultimate) _by [RoarkGit](https://github.com/RoarkGit)_
    - P1 Twintania (Plummet, Twister, Fireball stacks, Death Sentence tank swaps, Liquid Hell baits, Neurolinks and Hatches) _by [Asunnya](https://github.com/Asunnya)_
    - P2 Nael deus Darnus (Heavensfall, Thermionic Burst slices, Meteor Streams, Dalamud Dive, Nael's quotes, fire/ice, Thunderstruck, Doom and Wings of Salvation, Ravensbeak, then the push or, optionally, the divebombs, which can also be practised on their own) _by [Asunnya](https://github.com/Asunnya)_
    - P3 Bahamut Prime _by [Asunnya](https://github.com/Asunnya)_
      - Seventh Umbral Era (Bahamut Prime lands: knockback raidwide, Calamitous Flames and Blaze, Flare Breath, Flatten)
      - Quickmarch Trio (dives, Twisters, Megaflare spreads and stack, Earth Shakers, Tempest Wing, Flare Breath)
      - Blackfire Trio (Liquid Hell, Thermionic Beam, Megaflare towers and stack, Hypernovas, Gigaflare)
      - Fellruin Trio (Nael's quote, Tempest Wing, Aetheric Profusion in the Neurolinks, Meteor Streams)
      - Heavensfall Trio (towers, Heavensfall knockback, Thermionic Burst slices, Hypernovas, Fireball)
      - Tenstrike Trio (Hatches in the Neurolinks, Meteor Streams, two sets of Earth Shakers)
      - Grand Octet (eight dives in turn, Megaflare towers and stacks, with or without tank LB3)
    - P4 Adds (Twintania and Nael together: Plummet, Liquid Hell, Hatches, Twisters, Nael's triple quotes, Megaflare, tank swap) _by [Asunnya](https://github.com/Asunnya)_
    - P5 Phoenix Transition (the revive and Bahamut turning golden) _by [Asunnya](https://github.com/Asunnya)_
    - P5 Golden Bahamut (Morn Afah stacks, Akh Morn with tank invulns, Exaflares) _by [Asunnya](https://github.com/Asunnya)_
    - Exaflares
- Dragonsong's Reprise (Ultimate) _by [Asunnya](https://github.com/Asunnya)_
    - P1 Knights (pull to Thordan: Hyperdimensional Slash, Shining Blade, Playstation, Holiest Hallowing interrupts, Pure of Heart)
      - PF toolbox
      - LPDU
      - OCE
    - P2 Thordan (Strength of the Ward, Sanctity of the Ward with its meteors, Broad Swing)
      - NAUR
      - LPDU
      - OCE
    - P3 Nidhogg (Dive from Grace, Darkdragon Dive towers, Soul Tethers)
      - NAUR (Westhogg)
      - LPDU (Easthogg)
      - OCE (Easthogg)
    - P4 The Eyes (Hatebound orbs, Mirage Dive snake swaps)
      - NA PF
      - LPDU (group 1 swaps north)
      - OCE
    - P4 Rewind (Planar Prison, tank LB3 and heals to save Haurchefant)
      - NA PF
      - LPDU
      - OCE
    - P5 Wrath of the Heavens (twisters, dragoon tethers, proteans, Eruptions / Liquid Heaven baits, Chain Lightning)
      - NA PF
      - LPDU
      - OCE
    - P5 Death of the Heavens (dooms and cleansing puddles, static dives, earthquakes, playstation knockback, gazes)
      - NAUR (dooms north)
      - LPDU (dooms north)
      - OCE (dooms south)
    - P6 Wyrmsbreath to Wroth Flames (fire/ice tether pairs, tank breaths, Mortal Vow passes, Akh Afah, Hallowed Wings with Nidhogg's dive, orb crosses with Akh Morn and Hraesvelgr's dive, Hot Wing/Tail spreads and stacks)
    - P6 Hallowed Wings 2 to Cauterize (second Akh Afah, Hallowed Wings with Hot Wing/Tail, static Wyrmsbreath 2, Pyretic/Deep Freeze cleansed by the dragons' dives, Touchdown, last Mortal Vow passes)
      - NA PF, LPDU, OCE (both P6 parts)
      - NA PF (automarkers) for Wroth Flames
    - P7 Dragon-king Thordan (Exaflare's, Akh Morn's and Gigaflare's Edge with Flames/Ice of Ascalon, Trinity tank swaps and nearest baits, up to Morn Afah's Edge)
      - Static south exaflare, 3/3/2 then 6/1/1
      - LPDU (3/3/2 every Akh Morn)
      - OCE (3/3/2 every Akh Morn)
- AAC Heavyweight M1 (Savage) — M9S _by [Asunnya](https://github.com/Asunnya)_
    - Vamp Stomp, Hell in a Cell, Aetherletting, Coffinmaker, Undead Deathmatch, Flails, Vamp Stomp 2, Final
- AAC Heavyweight M2 (Savage) — M10S _by [Asunnya](https://github.com/Asunnya)_
    - Flame Floater to Pyrotation (Hot Impact, Flame Floater tether charges, Alley-oop Inferno spreads, Cutback Blaze, Pyrotation)
    - Sickest Take-off to Deep Impact (Sick Swell wave and Deep Blue's lane, orb stacks or spreads, Reverse/Double-dip proteans, Deep Impact)
    - Xtreme Spectacular to Insane Air (multi-hit raidwide, both surfboards' four stops with proteans, light party stacks and tank busters)
    - Fire/Watersnaking to Hot Impact (fire/water split by distance, Deep Blue's corner proteans, Alley-oop Inferno spreads, Sick Swell's wave, shared tank buster)
    - Deep Varial to Deep Impact (wide fan with small-wave stack or spreads, Alley-oop Inferno, Steam Burst, Hot Aerial's four jumps, Sickest Take-off with the wave's push, Cutback Blaze, Deep Impact)
    - Deep Aerial (tower into the Watery Grave, six rounds of fire and water wave tethers that must stretch, fire through the prison and water around it, Scathing Steam)
- AAC Heavyweight M3 (Savage) — M11S _by [Asunnya](https://github.com/Asunnya)_
    - Raw Steel Trophy to Void Stardust (axe or scythe Raw Steel, Trophy Weapons into Assault Evolved twice, Void Stardust comets ending in a stack or spreads)
    - Dance of Domination to One and Only (raidwides into pair stacks between six lines, second Raw Steel Trophy, Charybdistopia, Ultimate Trophy Weapons' six strikes leaving Maelstroms, tornado gust baits)
    - Great Wall of Fire to Orbital Omen (two line tank busters leaving walls that explode, four pairs of portal lines with Fire and Fury's front and back cones)
    - Meteorain to Triple Tyrannhilation (proximity-baited meteors, shade tethers for the tanks, Fearsome Fireball lines blown into meteors, hiding from three shockwaves behind the last meteors)
    - Arena Split (Flatliner's knockback onto two platforms, towers that knock back, Meteowrath tethers to stretch, Fire Breath, chasing puddles and portal meteor lines twice, Massive Meteor stacks, last towers and Arcadion Avalanche)
    - Ecliptic Stampede to Heartbreak Kick (Mammoth Meteors, Atomic Impact puddles at the walls while the group baits meteors round the boss, one- and two-player towers, tethers to the corners, Two-way Fireball line stacks, Heartbreak Kick towers)
- AAC Heavyweight M4 (Savage) — M12S _by [Asunnya](https://github.com/Asunnya)_
    - The Fixer to Mortal Slayer (eight orbs in pairs, each on the player closest to the boss on its side; Roles Mortal Slayer)
    - Grotesquerie: Act 1 (spread or stack debuffs with an arrow cleave each, four chasing Phagocyte Spotlights, Ravenous Reach, blood vessel Bursts with tank busters and a healer stack, The Fixer)
    - Grotesquerie: Act 2 (four blobs, Cruel Coil's spinning ring, four α/β chains stretched through the gap, blob and chain towers, Constrictor, Splattershed)
    - Grotesquerie: Act 3 (growth arrows, snakes dropping the floor to cardinal or intercardinal platforms, Metamitosis towers thrown onto the next platform under spread bursts, Split Scourge line busters, Venomous Scourge spreads, The Fixer)
    - Curtain Call (chasing puddles, Rotting Flesh cured in the dragon head's cleave while Bursting Grotesquerie spreads outside it, support–DPS chains broken apart, blood vessels bursting, Splattershed)
    - Slaughtershed (Mortal Slayer's eight orbs, three Slaughtersheds with stack and spreads by role, blood vessels, half-room cleaves or corner knockbacks, Refreshing Overkill)
    - Replication 1 (Arcadia Aflame, two sets of Lindschrat clones with narrow cleaves, a fire partner stack and two dark baits, Snaking Kick's half-room cleave, Double Sobat's tank buster with its turning follow-up and Esoteric Finisher)
    - Replication 2 (player clones, boss clone tethers to pick up, Firefall Splash with thin cleaves, defamations, light party stacks and facing cones, Snaking Kick, Netherwrath partner stacks while the clones replay in order)
    - Mutating Cells to Double Sobat (α/β mutations twice, Blood Mana orbs popped into the black holes' second wave, Blood Wakening's two waves, Netherworld stack, Arcadia Aflame, Double Sobat's turned repeat and Esoteric Finisher)
    - Idyllic Dream (player clone tethers, Replication's remembered cleaves, defamation and stack tethers to grab, light spreads and element towers on two platforms, portents, Reenactment from the player clones and the platform and tear clones)
    - Finale (second Idyllic Dream, Double Sobat, Esoteric Finisher on both tanks, Replication into two Arcadian Hells)

## Details

* Spawns fake party members and boss NPCs into the live game client
* Drives their positions, cast bars, tethers, and VFX so mechanics play out visually
* Your fake party members are full fledged bots that will do mechanics.  
  Some scanarios also have solo mode where you can practice without disctractions.


## How to help
1. Please provide feedback and report any issues in scenarios: bad timing, damage, config not working at it supposed
2. Bot AI currently only covers strategies from my region. Adding strategies for other regions requires little coding.
   Feel free to create pull request or contact me.
3. Adding new scenario is more involved. `tools/parser.py` generates a baseline scenario from a log, which still
   needs randomization, mechanic-failure logic and bot AI added by hand.
4. Plugin-development or reverse-engineering help, and improvement ideas, are also welcome.


## Known issues
* Visuals should closely match retail, but damage snapshot timings are best guesses
* In scenarios for Top Omega Protocol (Ultimate):
  * Tether distance threshold are very rough estimations
* Not all skills will resolve properly

## Support

AsuMech is free. If it helps you, you can support it on [Ko-fi](https://ko-fi.com/asunnya) or with Pix (key
`1286e0e5-ab51-4a73-9b3a-ec20e94b5da9`). The ♥ button in the plugin's window has both, with a Pix QR code.

#  Acknowledgments

Thanks to [Anomek](https://github.com/anomek) for [AnoMech](https://github.com/anomek/AnoMech), the plugin AsuMech is built on. <!-- rename:keep -->
The engine, the zone and the sim core, and most of the scenarios, all started there.

Thanks for contributors:
* [WorstAquaPlayer](https://github.com/WorstAquaPlayer) - rewriting core & fixing crashes, extra scenarios
* [Wydox](https://github.com/Wydox) - core improvements, extra scenarios and strategies
* [Evernow](https://github.com/Evernow) - multiplayer (WIP), core improvements, extra scenarios and strategies, TEA, TOP P1 / P3 / P4 / P6
* [AlexisLynd](https://github.com/AlexisLynd) - files that make TEA look like the real fight
* [Ziggycuff](https://github.com/Ziggycuff) - job actions (MNK, VPR, BRD, RDM, NIN and more)
* [AppleCronch](https://github.com/AppleCronch) - Tuufless strategies for TOP P5 Delta and Sigma
* [RoarkGit](https://github.com/RoarkGit) - win streaks, extra scenarios
* [grayparser](https://github.com/grayparser) - core improvements, extra scenarios
* [altair9x](https://github.com/altair9x) - extra strategies
* [Quantumlyy](https://github.com/Quantumlyy) - extra strategies
* [Linqx](https://github.com/Linqx) - success/failure checkmarks
* [Asunnya](https://github.com/Asunnya) - M9S, M10S, M11S, UWU P1 Garuda / P2 Ifrit / P3 Titan / Ultimate Annihilation, DSR P1 Knights / P2 Thordan / P3 Nidhogg / P4 Eyes / P5 Wrath / P5 Death / P6 Double Dragons / P7 Dragon-king, UCOB P1 Twintania / P2 Nael

AsuMech leans heavily on the work of other Dalamud plugins. Huge thanks to their authors!  
Without them, the following would not be possible:

AsuMech's zone changes are built on **Hyperborea**, which served as the baseline for loading a solo duty arena.                                                                                                                                                                                   
[Evernow](https://github.com/Evernow) has since improved that code and made it safer to use.                                                                                                                                                                                                      

**FFXIV-RaidsRewritten** and **bossmod** were the initial inspiration for the project, though neither is part of the                                                                                                                                                                              
codebase anymore.
