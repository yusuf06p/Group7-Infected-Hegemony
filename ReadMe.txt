INFECTED HEGEMONY
SENG216 Introduction to Game Design & Development - Milestone 3
Group 7

GROUP MEMBERS
  Yusuf Ali Mertyürek
  Buğra Güngör
  Öykü İlbaş
  Nehir Arseven
  Irmak Konak

UNITY VERSION   6000.6.8f1, Windows x64
UNITY PROJECT   https://github.com/yusuf06p/Group7-Infected-Hegemony

HOW TO RUN
  Build:    extract the whole zip, then open InfectedHegemony.exe.
  Project:  open the folder in Unity 6000.6.8f1, load
            Assets/Scenes/ZeminKat.unity and press Play.


1. THE GAME
A 2.5D retro sci-fi boomer shooter. You are the last super soldier, sent to
the Veyra facility to find out why its Beacon went dark. Explore, fight,
find access cards and restore power to open the way. In-game text is Turkish.

HOW TO WIN    Clear the ground floor, defeat the Watcher, collect the three
              Beacon requirements on the research floor (cooling, Level 3
              card, KÂHYA approval), try to start the Beacon, then use the
              deep elevator. The end screen marks the end of the prototype.
HOW TO LOSE   You die when health (Öz) reaches zero. Continue from the last
              checkpoint, if there is one, or start again.


2. CONTROLS
  W A S D           Move
  Mouse             Look
  Shift             Dash (2 charges)
  Space             Jump
  E                 Interact / read
  Left click        Fire
  Right click       Pistol: electric arc, powers sockets
                    Shotgun: hold and release for a double or triple blast
  1 2 3 / wheel     Select weapon        0   Lower weapon
  N                 Night vision
  Tab               Map
  Esc               Pause / close
  Prologue: Space moves on, holding it for one second skips.
  The same list is in the main menu under KONTROLLER.


3. ASSETS WE DID NOT CREATE
Sounds from Freesound
  Blood splash      "blood squirt gob splash sponge" by kyles, CC0
                    https://freesound.org/s/453769/
  Headshot          "Headshot 2" by SilverIllusionist, CC BY 4.0
                    https://freesound.org/s/470586/
  Soldier pain      "Ugh Ouch Pain Male Voice" by qubodup, CC BY 4.0, edited
                    https://freesound.org/s/804621/
  Shotgun pump      "shotgun.wav" by hiramjustus, CC0, edited
                    https://freesound.org/s/55341/
  Creature hit      "Hit02" by pdfpxf520, CC0
                    https://freesound.org/s/784771/
  CC BY 4.0: https://creativecommons.org/licenses/by/4.0/

Sounds from Pixabay (Pixabay Content License)
  Creature giggle   creature 01, by brvhrtz
                    https://pixabay.com/sound-effects/creature-01-brvhrtz-232041/
  Creature scare    flying monster screech 02, by dogwolf123
                    https://pixabay.com/sound-effects/flying-monster-screech-02-461220/
  Creature death    monster roar 1, by u_88mxldp72k
                    https://pixabay.com/sound-effects/monster-roar-1-226801/
  Soldier death     demon voice growling, by phatphrogstudio
                    https://pixabay.com/sound-effects/demon-voice-growling-503874/
  Soldier scream    pain/anger scream 5, by thellywellyn
                    https://pixabay.com/sound-effects/painanger-scream-5-370536/
  Rifle shot        single gunshot 54, by freesound_community
                    https://pixabay.com/sound-effects/single-gunshot-54-40780/
  Falling casing    shell hitting ground 36, by freesound_community
                    https://pixabay.com/sound-effects/shell-hitting-ground-36-39821/
  Radar beep        beep, by u_edtmwfwu7c
                    https://pixabay.com/sound-effects/beep-329314/

Fonts (SIL Open Font License)
  VT323             https://fonts.google.com/specimen/VT323
  Doto              https://fonts.google.com/specimen/Doto
  Audiowide         https://fonts.google.com/specimen/Audiowide
  Chakra Petch      https://fonts.google.com/specimen/Chakra+Petch
  DSEG7 Classic     https://github.com/keshikan/DSEG

All other sounds and the music were made by our group with AI tools.


4. GENERATIVE AI
  Claude and OpenAI Codex   much of the C# and shader code, the Unity
                            implementation, build checks and document drafts
  AI image generators,      sprites, textures, posters and prologue images
  including Nano Banana
  AI-assisted sound tools   the sounds not listed above, and the music
The team chose the design, story and rules, directed this work and tested
the results.


5. OUTSIDE HELP, TUTORIALS AND WEBSITES
  Help from people outside the group:  None.
  Tutorials or videos:                 None. We used the SENG216 course notes.
  Websites:                            Freesound, Pixabay and Google Fonts,
                                       linked above.


6. KNOWN LIMITATIONS
  - The Harvest floor and the story ending are not in this prototype.
  - A full playthrough takes longer than 5-10 minutes. Checkpoints save
    progress automatically, so it can be played in parts.
  - Damage is clear from the visor and sound, but its direction is not shown.
  - There is one save slot. Reaching a checkpoint in a new game overwrites it.
  - The game is Turkish only and was built for Windows.


7. NOTES FOR THE INSTRUCTOR
Please look at these while grading:

  Sound       You are a super soldier in advanced armor, and the sound is
              designed to make you feel its weight. Walking, jumping,
              landing, dashing and taking damage each have their own suit
              sounds. Every enemy type has its own footsteps and voice, so
              you can often tell what is coming before you see it.
              Headphones are recommended.

  Visor       You see the world from inside a helmet. The display is
              slightly curved, and it cracks, glitches and gets dirty as
              you are hurt.

  Art and     The game is a boomer shooter for players who like fast arcade
  pace        combat. 3D rooms with 2D pixel sprites are a deliberate retro
              choice. Please judge the visuals and speed with that in mind.

  Story       The story is told through the environment so that it never
              stops the action. Every note, record and propaganda poster is
              there for a reason. Please read some of them and look at the
              details, because they change what the regime tells you.

  Atmosphere  The hero never speaks, so the player can take his place.
              Silence, darkness and distant sounds are meant to make you
              feel alone and tense.

  Probability Following your suggestion, we used probability to keep play
              varied but fair, in both the rules and the animations:
              - Dice: a health drop gives 13 + 2d6 (15-25, average 20).
              - Weights: scarce supplies drop more often. At 30 health or
                less, the next standard drop is always health.
              - Bernoulli: 25% drop chance per 10% health the Watcher loses.
              - Gaussian: its volleys scatter around the player, so keep
                moving.
              - Poisson: number of reinforcements, limited to 3-7 per call.
              - Uniform: shell ejection patterns never repeat in a row.
              - Not random: its damage rises up to 1.35x as health falls.
              Values: Assets/Resources/Port/balance.json

  Puzzles     On the research floor, power, cooling and access depend on
              each other. The clock puzzle in the archive reveals why the
              Beacon went dark.

  Commits     We joined our work on one computer and moved to GitHub late,
              so the history shows one account. Individual contributions are
              listed in the design summary.
