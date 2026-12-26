"""Turns the wav files of speech_make.py into ogg files for the game and writes the list of them. Runs inside Blender (its sound
library writes Vorbis; nothing else on this computer does):

    blender -b --factory-startup -t 2 -P speech_ogg.py -- wav_folder ogg_folder [--part 1/2] [--list]

The folder for the game is Assets/NeonSyndicate/Resources/Sound/Voices. What is up to date is skipped. index.txt has one row for
each recording: its key and its length in tenths of a second, rounded up. With --part only the files are written; run once more
with --list (or without --part) for the list. Files nobody asks for any more are named, never deleted.
"""
import glob
import math
import os
import sys
import wave


def seconds(path):
    with wave.open(path, "rb") as w: return w.getnframes() / float(w.getframerate())


def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:]
    part = args[args.index("--part") + 1] if "--part" in args else "1/1"
    src, dst = [a for a in args if not a.startswith("--") and a != part][:2]
    i, n = (int(x) for x in part.split("/"))
    os.makedirs(dst, exist_ok=True)
    wavs = sorted(glob.glob(os.path.join(src, "*.wav")))
    made = failed = 0
    if "--list" not in args:
        import aud
        for path in wavs[i - 1::n]:
            out = os.path.join(dst, os.path.splitext(os.path.basename(path))[0] + ".ogg")
            if os.path.exists(out) and os.path.getmtime(out) >= os.path.getmtime(path): continue
            try:
                # 80 kbit for one channel at 24000 Hz: Unity packs it once more, so this step must not be heard.
                aud.Sound(path).write(out + ".part", 24000, aud.CHANNELS_MONO, aud.FORMAT_FLOAT32, aud.CONTAINER_OGG, aud.CODEC_VORBIS, 80000, 4096)
                os.replace(out + ".part", out)
                made += 1
            except Exception as e:
                failed += 1; print("FAILED", path, e)
    if n == 1 or "--list" in args:
        rows, lost = [], []
        for path in wavs:
            key = os.path.splitext(os.path.basename(path))[0]
            if os.path.exists(os.path.join(dst, key + ".ogg")): rows.append("%s %d" % (key, max(1, math.ceil(seconds(path) * 10 - 1e-6))))
        known = {r.split()[0] for r in rows}
        lost = [o for o in glob.glob(os.path.join(dst, "*.ogg")) if os.path.splitext(os.path.basename(o))[0] not in known]
        with open(os.path.join(dst, "index.txt"), "w", encoding="ascii", newline="\n") as f: f.write("\n".join(rows) + "\n")
        print("list: %d recordings, %.1f minutes, %.1f MB" % (len(rows), sum(int(r.split()[1]) for r in rows) / 600.0, sum(os.path.getsize(o) for o in glob.glob(os.path.join(dst, "*.ogg"))) / 1e6))
        if lost: print("not in the wav folder any more: %d ogg files, for example %s" % (len(lost), lost[0]))
    print("ogg: %d made, %d failed" % (made, failed))


main()
