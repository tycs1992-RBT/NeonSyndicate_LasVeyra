"""Packs the effects of sound_mix.py for the game and writes their list. Runs inside Blender (its sound library writes Vorbis):

    blender -b --factory-startup -t 2 -P sound_ogg.py -- wav_folder ogg_folder [--part 1/2] [--list]

The folder for the game is Assets/NeonSyndicate/Resources/Sound/Effects. index.txt gets one row for each sound: slug, takes and
seconds of the first take. What is up to date is skipped. With --part only the files are written; run once more with --list (or
without --part) for the list. Files nobody asks for any more are named, never deleted."""
import glob
import os
import re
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
    wavs = sorted(glob.glob(os.path.join(src, "*.wav"))); made = failed = 0
    if "--list" not in args:
        import aud
        for path in wavs[i - 1::n]:
            out = os.path.join(dst, os.path.splitext(os.path.basename(path))[0] + ".ogg")
            if os.path.exists(out) and os.path.getmtime(out) >= os.path.getmtime(path): continue
            try:
                # 128 kbit for one channel: Unity packs it once more, so this step must not be heard.
                aud.Sound(path).write(out + ".part", 44100, aud.CHANNELS_MONO, aud.FORMAT_FLOAT32, aud.CONTAINER_OGG, aud.CODEC_VORBIS, 128000, 4096)
                os.replace(out + ".part", out); made += 1
            except Exception as e: failed += 1; print("FAILED", path, e)
    if n == 1 or "--list" in args:
        takes, first = {}, {}
        for path in wavs:
            key = os.path.splitext(os.path.basename(path))[0]
            if not os.path.exists(os.path.join(dst, key + ".ogg")): continue
            m = re.match(r"^(.*)__(\d+)$", key); slug = m.group(1) if m else key
            takes[slug] = takes.get(slug, 0) + 1
            if not m: first[slug] = seconds(path)
        with open(os.path.join(dst, "index.txt"), "w", encoding="ascii", newline="\n") as f:
            f.write("# slug, takes, seconds: written by tools/sound/sound_ogg.py\n" + "".join("%s %d %.2f\n" % (s, takes[s], first[s]) for s in sorted(first)))
        lost = [o for o in glob.glob(os.path.join(dst, "*.ogg")) if re.sub(r"__\d+$", "", os.path.splitext(os.path.basename(o))[0]) not in first]
        print("list: %d sounds, %d files, %.1f MB" % (len(first), sum(takes.values()), sum(os.path.getsize(o) for o in glob.glob(os.path.join(dst, "*.ogg"))) / 1e6))
        if lost: print("not in the wav folder any more: %d ogg files, for example %s" % (len(lost), lost[0]))
    print("ogg: %d made, %d failed" % (made, failed))


main()
