# Sound: recordings first, calm where one is missing

Owner's words (25 December 2026): the music and the sound effects were annoying and outdated, and the speech was not a
language. So the rule is: a recording takes the place of a sound the game made by itself as soon as its file is there. Where a
recording is missing the game is quiet: no murmured speech at all, no synthesized music, and the made effects are softer, rarer
and never nag.

## What is in the game (26 December 2026)

- **Effects**: 1,132 of the 1,133 sounds are recordings now (1,652 files). Only the heartbeat is still made. They are cut and
  layered from single recordings that their makers gave to the public domain.
- **Music**: 22 recorded pieces for day, night, the Strip, the wilds, the Frostline, the Veil, home, the Underheart, fights, bosses,
  breaches, the title, the endings and five radio stations.
- **Speech**: every spoken line in real English words, 1,908 recordings for 1,451 lines and 94 voices, spoken by a free speech
  program on this PC. No real person was recorded.
- **Silent on purpose**: the street musician and the player at the court. The song crystal in the rides skips its station Storm
  Break. The pieces meant for them carried another licence in their own labels, so they were left out.

How it was chosen: nobody has listened yet. The effects were picked by title, by the votes of the listeners of the collection and
by pictures of the sound, the music by title, length and measured endings, the voices by a speech recognizer that wrote down what
it heard. Only the owner's ears can say whether it sounds good.

**Something annoys you?** Pause, Settings, page **Sounds**. It lists what was just heard, in plain words. HEAR plays it again.
Switched from ON to OFF it stays quiet for good. This works for music as well (HEAR only in the pause menu). The choice stays on
the computer it was made on. The name in brackets is the name of the file, so a sound can be exchanged for a better one when the
owner names it.

**To exchange something**: an effect: change its row in `tools/sound/sound_hand.txt` or its factor in `Effects/levels.txt` (0.5 is
half as loud). A piece of music: change its row in `Music/tracks.txt`. A voice: change its row in `tools/sound/speech_voices.json`.

## Where the files go

All under `Assets/NeonSyndicate/Resources/Sound`. The `.ogg` files are art: they stay on the owner's PC like the other art files.
The lists are plain text and go to GitHub.

| What | Files | List |
|---|---|---|
| Effects | `Effects/<slug>.ogg`, more takes `<slug>__2.ogg` and so on | `Effects/index.txt` (slug, takes, seconds), `Effects/levels.txt` (slug, factor 0 to 2), `Effects/words.txt` (what a sound is for, in plain words) |
| Speech | `Voices/<key>.ogg`, one file for one spoken line | `Voices/index.txt` (key, tenths of a second) |
| Music | `Music/<slug>.ogg` | `Music/tracks.txt` (slug, roles, factor, seconds to skip at the start and at the end) |
| Credits | | `CREDITS.txt`: name, source and license of every piece |

A slug is the name of the made sound in small letters, everything else an underscore. The key of a spoken line comes from the
voice and the words (`SpokenLines.Key`), so a changed line looks for a new recording and an old one is never heard with new words.

## The code

- **Effects**: `Audio/Recorded`. Every bank asks `RecordedSounds.ClipOrMade(name, make)`. `SoundCalmRules` holds how loud and how
  often a made sound may be heard; a recording ignores it. One message sound in 2.5 seconds at most, none while somebody speaks. A small text at
  the edge of the screen (`Hud.Notify`) rings at most once in 12 seconds; the text itself always shows.
- **The page Sounds**: `UI/MenuSystem.Sounds.cs`, `RecordedSounds.Heard.cs` and the engine-free `SoundMemory`. All versions of a
  sound share one switch (all footsteps are "step"). Whoever starts a sound has to go through one of these, or the page does not
  know it and its factor in `levels.txt` is ignored: `RecordedSounds.Dress` for a single sound, `Weigh` for one that must keep its
  pitch, `LevelOf` for a loop whose loudness is set every frame, `Settle` for a loop whose loudness is set once.
- **Speech**: `Audio/Voices`. `VoicePlayer` plays the recording of a line and holds the line on the screen at least as long.
  `SpeechCast` says who speaks with which voice. A line in the middle of the play goes through `Hud.SubtitleAfter` (rules in
  `LineQueue`): it waits until the one before it is out and a breath of quiet has passed, 16 seconds at most, so nobody is cut off.
  Calls of a mission, the wardens, the captains and the ring keeper do this. `Hud.Subtitle` speaks at once and is for answers to
  something the player did. The wardens' advice comes with the first trouble and then at most every four minutes.
- **Music**: `Audio/FootMusic`. `TuneMind` decides what kind of piece fits (day, night, wilds, home, fight, boss, breach, and so on)
  and when it is simply quiet: one to three minutes of rest after a calm piece. Fight music only in a real fight.
- **Loudness**: `Audio/SoundCeiling.cs` sits beside the listener and holds the whole mix just under full scale (the numbers are in
  `SoundCeilingRules`). In a big fight so many effects met that their sum crackled. What is quieter than the ceiling is not touched.
- **How loud one effect gets** (`RecordedSounds.Room.cs`, rules in `SoundRoomRules`): its level, then three things.
  - *It ends.* The engine lets a sound fall with the distance only up to its end and keeps it at that loudness for ever after.
    A street battle more than a kilometre away was 18 decibels louder than everything around the player. Now a sound fades
    out over the last third of its way and does not even start beyond it. `Dress` answers false when nobody would hear it. A
    new loop with a place in the world needs `RecordedSounds.Fit(source)` after its two distances are set.
  - *A crowd makes room.* What was just heard leaves less room for the next sound (`SoundCrowd`). His own hands and the
    warning before an enemy strikes step back least.
  - *A voice comes first.* While somebody speaks to him, effects keep 38 percent (`VoicePlayer.EffectShare`), and in a fight
    the voice is 1.6 times as loud.
- **Import**: `Scripts/Editor/SoundImportDefaults.cs` sets short effects, speech and music the right way when the files come in.

## The tools (`tools/sound`)

- `speech_collect.py` finds every spoken line in the quests, events and the code. `speech_make.py` speaks them with a free voice
  program on this PC, `speech_ogg.py` turns them into game files. `speech_voices.json` holds the cast and how names are said.
- `music_make.py` cuts, levels and writes the chosen pieces.
- `sound_sources.py` holds the kinds of recordings the effects need (107) and says which wish is made from which.
  `sound_pick.py` chooses free recordings by title and tags; `sound_hand.txt` names the ones chosen by hand, and those win.
  `sound_mix.py` takes the background noise away, cuts single hits out of them and layers them into the effects, as loud to
  the ear as the made ones and not later than those (`--made` is the folder of the made sounds). Rare sounds in a loop are
  strewn unevenly, a loop is taken from the most even stretch of a recording. A loop the player stays in takes the longest
  calm stretch of its recording (a room 24 seconds, wind 15, an engine 9), because a short one comes round like a clock; every
  loop has a speed of its own, so that two of one recording never sound hollow together. A beam, a horn, a fuse or sliding
  tires stay short. `sound_ogg.py` packs them, `sound_credits.py` writes who made what.
- `sound_words.py` writes `words.txt`. `sound_even.py` measures the loudest fifth of a second of every effect and turns down in
  `levels.txt` what stands out: the four crystal families of one kind are about equally loud, and nothing but an explosion or a
  boss is louder than the rest. It only turns down, and a factor set by hand stays.
- Three ways of speaking are treated: radio, phone and old record keep a third of the plain voice, because a recognizer understood
  only 5 words of 100 without it and 81 with it. A far or ghostly voice has a quiet second voice and a soft echo.

## Checking it in the game

`VoicePlayer.DebugAll()`, `VoicePlayer.DebugSilent()`, `FootMusic.DebugLine()`, `FootMusic.DebugPlay("fight")`,
`RecordedSounds.DebugLine()`, `RecordedSounds.DebugPlay("UIClick")`. Loudness is under Pause, Settings: Master, Music, Effects, Voices.
