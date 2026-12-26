# Sound: recordings first, calm where one is missing

Owner's words (25 December 2026): the music and the sound effects were annoying and outdated, and the speech was not a
language. So the rule is: a recording takes the place of a sound the game made by itself as soon as its file is there. Where a
recording is missing the game is quiet: no murmured speech at all, no synthesized music, and the made effects are softer, rarer
and never nag.

## Where the files go

All under `Assets/NeonSyndicate/Resources/Sound`. The `.ogg` files are art: they stay on the owner's PC like the other art files.
The lists are plain text and go to GitHub.

| What | Files | List |
|---|---|---|
| Effects | `Effects/<slug>.ogg`, more takes `<slug>__2.ogg` and so on | `Effects/index.txt` (slug, takes, seconds), `Effects/levels.txt` (slug, factor 0 to 2) |
| Speech | `Voices/<key>.ogg`, one file for one spoken line | `Voices/index.txt` (key, seconds) |
| Music | `Music/<slug>.ogg` | `Music/tracks.txt` (slug, roles, seconds) |
| Credits | | `CREDITS.txt`: name, source and license of every piece |

A slug is the name of the made sound in small letters, everything else an underscore. The key of a spoken line comes from the
voice and the words (`SpokenLines.Key`), so a changed line looks for a new recording and an old one is never heard with new words.

## The code

- **Effects**: `Audio/Recorded`. Every bank asks `RecordedSounds.ClipOrMade(name, make)`. `SoundCalmRules` holds how loud and how
  often a made sound may be heard; a recording ignores it. One message sound in 2.5 seconds at most, none while somebody speaks.
- **Speech**: `Audio/Voices`. `VoicePlayer` plays the recording of a line and holds the line on the screen at least as long.
  `SpeechCast` says who speaks with which voice.
- **Music**: `Audio/FootMusic`. `TuneMind` decides what kind of piece fits (day, night, wilds, home, fight, boss, breach, and so on)
  and when it is simply quiet: one to three minutes of rest after a calm piece. Fight music only in a real fight.
- **Loudness**: `Audio/SoundCeiling.cs` sits beside the listener and holds the whole mix just under full scale (the numbers are in
  `SoundCeilingRules`). In a big fight so many effects met that their sum crackled. What is quieter than the ceiling is not touched.
- **Import**: `Scripts/Editor/SoundImportDefaults.cs` sets short effects, speech and music the right way when the files come in.

## The tools (`tools/sound`)

- `speech_collect.py` finds every spoken line in the quests, events and the code. `speech_make.py` speaks them with a free voice
  program on this PC, `speech_ogg.py` turns them into game files. `speech_voices.json` holds the cast and how names are said.
- `music_make.py` cuts, levels and writes the chosen pieces.
- `sound_sources.py` holds the kinds of recordings the effects need (107) and says which wish is made from which. `sound_pick.py`
  chooses free recordings by title and tags, `sound_mix.py` cuts single hits out of them and layers them into all 1129 effects as
  loud as the made ones, `sound_ogg.py` packs them, `sound_credits.py` writes who made what. Tried with stand-in files only:
  no recording is on this PC yet.

## Checking it in the game

`VoicePlayer.DebugAll()`, `VoicePlayer.DebugSilent()`, `FootMusic.DebugLine()`, `FootMusic.DebugPlay("fight")`,
`RecordedSounds.DebugLine()`, `RecordedSounds.DebugPlay("UIClick")`. Loudness is under Pause, Settings: Master, Music, Effects, Voices.
