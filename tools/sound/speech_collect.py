"""Collects every spoken line of the game into lines.tsv, one row for each recording that is needed.

    python -I speech_collect.py [project folder] [lines.tsv] [folder with Resources, when the project has only a part of them]

Columns: key, voice id, way (plain, radio, phone, record, eerie), speaker as shown, text as the game gives it to the screen,
seconds it is shown today, file:line, and the words as they stand on the screen (UI/LookWords swaps some of them).
Next to it: lines_silent.txt, the lines that keep only their text, with the reason, and lines_talks.txt, who talks to whom.
A line with a changing part is taken in all its variants when there are at most 12.
"""
import glob
import json
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import speech_cast
import speech_csharp as cs
import speech_lines
import speech_words

V = cs.V


def clamp(v, a, b): return max(a, min(b, v))


# How long a line is shown today, before the pace of a recording is added.
def say(s): return clamp(1.6 + len(s) * 0.06, 2.5, 14.0)
def cast(s): return clamp(1.6 + len(s.split(" ")) * 0.3, 3.0, 7.5)
def event(s): return clamp(1.4 + len(s) * 0.055, 2.0, 7.0)
def ending(s): return clamp(1.3 + len(s) * 0.045, 2.4, 6.5)
def ring(s): return clamp(1.3 + len(s) * 0.05, 2.4, 4.5)
def fixed(n): return lambda s: n


# Methods that only pass a speaker and a line on to the screen: their callers are read instead (class, method).
PASS_ON = {("MissionContext", "Say"), ("StoryMissions", "Line"), ("Phone", "Say"), ("LookActor", "Say"), ("OutlandTraveller", "Say"), ("RingSystem", "Speak"), ("RingSystem", "Say"),
           ("RingSystem", "TickSay"), ("EventInstance", "SayLines"), ("CrystalWarSystem", "Taunt"), ("CampaignDirector", "Acknowledge"), ("VoicePlayer", "DebugSay"), ("VoicePlayer", "Parade"),
           ("Hud", "Subtitle")}
# Who says a line that a street person is told to say directly (file, method).
ACTORS = {("LookRoadStopView.cs", "GiveTonic"): ["Road cook"], ("LookRoadStopView.Trucks.cs", "GiveScrap"): ["Salvager", "Crew boss"], ("LookStripPlace.cs", "Tip"): ["Street musician"],
          ("LookRoadStopView.cs", "GiveHint"): ["Traveller", "Pilgrim", "Young pilgrim", "Lamp keeper", "Sign painter"], ("LookRoadStopView.Trucks.cs", ""): ["Truck driver"]}


class Collector:
    def __init__(self, root, resources):
        self.src = cs.load(root, ("QA/",))
        self.cast, self.words = speech_cast.Cast(self.src), speech_words.Words(self.src)
        self.res = resources
        self.rows, self.silent, self.clash, self.count, self.together = {}, [], [], {}, set()

    # ------------------------------------------------------------ taking a line

    def add(self, speakers, texts, seconds, f, n, kind, phone=False, voices=None):
        """Speakers and texts are lists of the ways each can come out."""
        place = "%s:%d" % (f, n)
        for who in speakers:
            for v in texts:
                if who.bad or v.bad:
                    self.silent.append((place, who.t, v.t, who.bad or v.bad)); continue
                text = v.t
                if not speech_lines.plain(text) or not who.t: continue
                self.count.setdefault((who.t, text), kind)
                for vid in voices or self.cast.voices(who.t):
                    way = self.cast.of(who.t, phone)[1]
                    key = speech_lines.key(vid, text)
                    row = [key, vid, way, who.t, text, seconds(text), place, self.words.shown(text)]
                    old = self.rows.get(key)
                    if old is None: self.rows[key] = row; continue
                    old[5] = min(old[5], row[5])
                    if old[2] != way:
                        self.clash.append((place, who.t, text, old[2] + " and " + way))
                        if way == "plain": row[5] = old[5]; self.rows[key] = row

    def pair(self, f, ctx, a, b, seconds, n, kind, phone=False):
        """A speaker expression and a text expression that belong together."""
        s, t = self.src, f.t
        # "who.Name, who.Talk": the members of one table row are read together.
        if a[1] - a[0] >= 3 and b[1] - b[0] >= 3 and t[a[1] - 2].v == "." and t[b[1] - 2].v == "." and [x.v for x in t[a[0]:a[1] - 2]] == [x.v for x in t[b[0]:b[1] - 2]]:
            own = s.value(ctx, a[0], a[1] - 2, 0)
            if own[0] == "obj":
                if own[1] == "DialogueLine": return True          # the quest and event files are read below
                rows = s.made(own[1])
                for o in rows:
                    x, y = o.get(t[a[1] - 1].v), o.get(t[b[1] - 1].v)
                    if x and y: self.add(s.text(*x), s.text(*y), seconds, x[0].f.name, x[0].f.t[y[1]].n, kind, phone)
                if rows: return True
        who, what = s.text(ctx, *a), s.text(ctx, *b)
        if not who or not what: self.silent.append(("%s:%d" % (f.name, n), "?", "?", "the reader found no text here"))
        self.add(who, what, seconds, f.name, n, kind, phone)
        return bool(what)

    def talk(self, names):
        """These people speak in one conversation: their voices must not be alike (speech_make.py --check)."""
        names = sorted({n for n in names if n})
        for i, a in enumerate(names):
            for b in names[i + 1:]:
                for x in self.cast.voices(a):
                    for y in self.cast.voices(b):
                        if x != y: self.together.add((min(x, y), max(x, y)))

    # ------------------------------------------------------------ the sources

    def code(self):
        s = self.src
        seen = set()
        for f, ctx, i, args in s.calls(("Talk", "Cinematic", "Say", "Line", "Subtitle", "Speak")):
            name, n, cls = f.t[i].v, f.t[i].n, ctx.cls
            dot = f.t[i - 1].v == "."
            owner = (cls, ctx.method.name if ctx.method else "")
            if name == "Subtitle":
                if not dot or owner in PASS_ON or cls == "VoicePlayer": continue
                if len(args) != 3: continue
                if cls in ("CampaignDirector", "CrystalWarSystem"): continue            # the cast and the captains, read below
                sec = s.text(ctx, *args[2])
                self.pair(f, ctx, args[0], args[1], fixed(float(sec[0].t)) if sec and not sec[0].bad else say, n, "shown directly", owner == ("NextStepSystem", "Go") or cls == "Phone")
            elif name in ("Talk", "Cinematic"):
                skip = 3 if name == "Cinematic" else 0
                if not dot or len(args) < skip + 2 or f.name.endswith("CampaignDirector.Givers.cs"): continue
                pairs = args[skip:]
                self.talk([v.t for k in range(0, len(pairs) - 1, 2) for v in s.text(ctx, *pairs[k]) if not v.bad])
                for k in range(0, len(pairs) - 1, 2): self.pair(f, ctx, pairs[k], pairs[k + 1], say, f.t[pairs[k][0]].n, "missions")
            elif name == "Line":
                if len(args) == 3 and (dot and f.t[i - 2].v == "StoryMissions" or not dot and cls == "StoryMissions"):
                    sec = s.text(ctx, *args[2])
                    self.pair(f, ctx, args[0], args[1], fixed(float(sec[0].t)) if sec and not sec[0].bad else say, n, "missions")
            elif cls == "Phone" and not dot and len(args) == 2: self.pair(f, ctx, args[0], args[1], fixed(5.0), n, "phone", True)
            elif cls == "RingSystem" and not dot and owner not in PASS_ON:
                self.add([V("Ser Brannoch")], s.text(ctx, *args[0]), ring, f.name, n, "the ring")
            elif cls == "OutlandTraveller" and not dot and owner != ("OutlandTraveller", "OnTick") and args:
                self.add([V("Oren Tallow"), V("Sela Varn")], s.text(ctx, *args[0]), fixed(4.6), f.name, n, "outer lands")
            elif "World/LookLife" in f.name and dot and len(args) == 2:
                file = os.path.basename(f.name)
                who = ACTORS.get((file, owner[1])) or (ACTORS.get((file, "")) if f.t[i - 2].v == "_driver" else None)
                if who is None: self.silent.append(("%s:%d" % (f.name, n), "?", "?", "speech_collect.ACTORS does not know who says this")); continue
                texts = s.text(ctx, *args[0]) if owner[1] != "GiveTonic" or f.t[args[0][0]].k == "str" else [x for _, c, _, more in s.calls(("GiveTonic",)) for x in s.text(c, *more[1])]
                self.add([V(w) for w in who], texts, fixed(float(s.text(ctx, *args[1])[0].t)), f.name, n, "street people")
            elif dot and len(args) == 2 and f.name.startswith("Gameplay/") and f.t[i - 2].v in ("c", "ctx", "Ctx", "mission", "m") : self.pair(f, ctx, args[0], args[1], say, n, "missions")

    def people(self):
        """The tables of lines that street people and the camps of the outer lands say when spoken to."""
        s = self.src
        for f, ctx, i, args in s.calls(("Person", "Spawn")):
            if not (f.name.startswith("World/LookLife") or f.name.startswith("World/Outlands")) or f.t[i - 1].k == "id" and f.t[i - 1].v == "LookActor": continue
            best = None
            for m in s.byname.get(f.t[i].v, []):
                names = [p[1] for p in m.params]
                if "lines" in names and m.f.name.startswith("World/") and (best is None or m.cls == ctx.cls or m.cls == f.t[i - 2].v): best = m
            if best is None: continue
            names = [p[1] for p in best.params]
            w, l = names.index("who") if "who" in names else names.index("name"), names.index("lines")
            if len(args) <= max(w, l) or ctx.method and ctx.method.name in ("Person", "Spawn"): continue
            self.table(ctx, args[w], args[l], f, f.t[i].n)
        for o in s.objects("OutlandCampSpot"):
            if "Who" in o and "Lines" in o: self.table(o["Who"][0], o["Who"][1:], o["Lines"][1:], o["Who"][0].f, o["Who"][0].f.t[o["Who"][1]].n, "outer lands")
        # A person who gets another table later on.
        for cls, field, who in (("LookRoadStopView", "ThanksLines", "Truck driver"),):
            f, a, b, _ = s.fields[cls][field]
            for e in s.list(cs.Ctx(f, cls), a, b): self.add([V(who)], e, fixed(4.5), f.name, f.t[a].n, "street people")
        # The two travellers: the lines inside "if (First)" are Oren's.
        for f, ctx, i, args in s.calls(("Enqueue",)):
            if ctx.cls != "OutlandTraveller": continue
            first = [(j + 4, f.m.get(j + 4, 0)) for j in range(ctx.method.a, i) if [x.v for x in f.t[j:j + 5]] == ["if", "(", "First", ")", "{"]]
            who = "Oren Tallow" if any(a < i < b for a, b in first) else "Sela Varn"
            self.add([V(who)], s.text(ctx, *args[0]), fixed(4.6), f.name, f.t[i].n, "outer lands")

    def table(self, ctx, who, lines, f, n, kind="street people"):
        names = self.src.text(ctx, *who)
        for e in self.src.list(ctx, *lines): self.add(names, e, fixed(4.5), f.name, n, kind)

    def underheart(self):
        """The cast at their posts: first meeting, greetings, what they remember."""
        s = self.src
        rows = []
        for o in s.objects("CastDef04E"):
            if "Name" not in o: continue
            ctx = o["Name"][0]
            who = s.text(*o["Name"])
            ident = ctx.f.t[o["Id"][2] - 1].v
            if o["Name"][2] - o["Name"][1] > 1 and ctx.f.t[o["Name"][1]].v == "CastIds04E": who = self.cast_name(ident)
            rows.append((ident, who))
            for part in ("Intro", "Greeting"):
                if part in o: self.add(who, s.text(*o[part]), cast, ctx.f.name, ctx.f.t[o[part][1]].n, "the cast")
        names = dict(rows)
        for field, who in (("RefugeContain", "RefugeKeeper"), ("RefugeShutdown", "RefugeKeeper"), ("GardensContain", "GardensKeeper"), ("GardensRelocate", "GardensKeeper")):
            f, a, b, _ = s.fields["OutcomeLines04E"][field]
            self.add(names.get(who, [cs.hole(who)]), s.text(cs.Ctx(f, "OutcomeLines04E"), a, b), cast, f.name, f.t[a].n, "the cast")
        m = s.methods["SagaDirection04L"]["Acknowledgement"][0]
        t, who = m.f.t, None
        for i in range(m.a, m.b):
            if t[i].v == "speaker" and t[i + 1].v == "==": who = t[i + 2].v
            elif t[i].k == "str" and who and t[i - 1].v != "==": self.add([V(who)], [V(t[i].v)], cast, m.f.name, t[i].n, "the cast")
        # What a keeper says after certain quests: the condition before each line names the people.
        for m in s.byname.get("OnGiver", []) + [x for x in s.home.get("Gameplay/Guidance04E/CampaignDirector.Givers.cs", [])]:
            t = m.f.t
            for i in range(m.a, m.b - 2):
                if t[i].v == "greeting" and t[i + 1].v == "=" and t[i + 2].k == "str":
                    j, who = i, []
                    while j > m.a and t[j].v != ";":
                        if t[j].v == "CastIds04E" and t[j + 1].v == ".": who += names.get(t[j + 2].v, [])
                        j -= 1
                    self.add(who, [V(t[i + 2].v)], say, m.f.name, t[i].n, "the cast")
                if t[i].v == "greeting" and t[i + 1].v == "," and t[i + 2].v == "Malik":
                    self.add([V("Malik")], s.text(cs.Ctx(m.f, m.cls, m), i + 4, i + 5), say, m.f.name, t[i].n, "the cast")

    def cast_name(self, ident):
        """CastIds04E.Name(id): the case of that id."""
        s = self.src
        for m in s.byname.get("Name", []):
            if m.cls != "CastIds04E": continue
            t = m.f.t
            for i in range(m.a, m.b):
                if t[i].v == "case":
                    j = i + 1
                    while t[j].v != ":": j += 1
                    if t[j - 1].v == ident and t[j + 1].v == "return" and t[j + 2].k == "str": return [V(t[j + 2].v)]
        return [cs.hole("name of " + ident)]

    def film(self):
        """The ending."""
        s = self.src
        for f in s.files:
            if not f.name.startswith("Gameplay/StoryEndingText"): continue
            for i in range(len(f.t) - 2):
                if f.t[i].k != "id" or f.t[i + 1].v != "(" or i + 1 not in f.m: continue
                args = s.split(f, i + 2, f.m[i + 1], ",")
                if f.t[i].v == "EndingLine" and f.t[i - 1].v == "new" and len(args) == 2:
                    c = s.where(f, i)
                    if f.t[args[0][0]].k == "str": self.add(s.text(c, *args[0]), s.text(c, *args[1]), ending, f.name, f.t[i].n, "the ending")
                elif f.t[i].v == "L" and f.t[i - 1].k != "id" and f.t[i - 1].v != "]":
                    for a in args: self.add([V("Luma")], s.text(cs.Ctx(f, "StoryEndingText"), *a), ending, f.name, f.t[i].n, "the ending")

    # ------------------------------------------------------------ the data files

    def data(self):
        for folder, seconds in (("Quests", say), ("Events", event)):
            for path in sorted(glob.glob(os.path.join(self.res, folder, "*.json"))):
                with open(path, encoding="utf-8-sig") as f: text = f.read()
                self.json(json.loads(text), text, seconds, folder + "/" + os.path.basename(path), folder.lower())
        path = os.path.join(self.res, "CrystalWar", "keeps_catalog.json")
        if not os.path.exists(path): print("NOTE: no", path); return
        with open(path, encoding="utf-8-sig") as f: text = f.read()
        def walk(o):
            if isinstance(o, dict):
                if o.get("captain") and o.get("taunt"): self.add([V(o["captain"])], [V(o["taunt"])], fixed(5.0), "CrystalWar/keeps_catalog.json", line_of(text, o["taunt"]), "keeps")
                for x in o.values(): walk(x)
            elif isinstance(o, list):
                for x in o: walk(x)
        walk(json.loads(text))

    def json(self, o, text, seconds, name, kind):
        if isinstance(o, dict):
            if set(o) >= {"Speaker", "Text"} and isinstance(o["Text"], str): self.add([V(o["Speaker"])], [V(o["Text"], "a mark in braces" if "{" in o["Text"] else "")], seconds, name, line_of(text, o["Text"]), kind)
            for x in o.values(): self.json(x, text, seconds, name, kind)
        elif isinstance(o, list):
            self.talk([x["Speaker"] for x in o if isinstance(x, dict) and "Speaker" in x])
            for x in o: self.json(x, text, seconds, name, kind)

    def rival(self):
        """The rival at the Proving Ring (RivalRules.Words) and the keeper's three calls for him."""
        s = self.src
        for cls, field, who in (("RivalRules", "Words", "Ilven Sarrow"), ("RingSystem", "RivalCalls", "Ser Brannoch")):
            f, a, b, _ = s.fields[cls][field]
            for e in s.list(cs.Ctx(f, cls), a, b): self.add([V(who)], e, say, f.name, f.t[a].n, "the ring")

    def own(self):
        """The slider's sample line and the row of voices for the ear (VoicePlayer.DebugAll)."""
        s = self.src
        f, a, b, _ = s.fields["VoicePlayer"]["SampleLine"]
        self.add([V("Malik")], s.text(cs.Ctx(f, "VoicePlayer"), a, b), fixed(3.0), f.name, f.t[a].n, "menu")
        f, a, b, _ = s.fields["VoicePlayer"]["ShowLine"]
        line = s.text(cs.Ctx(f, "VoicePlayer"), a, b)
        g, c, d, _ = s.fields["VoicePlayer"]["Show"]
        for e in s.list(cs.Ctx(g, "VoicePlayer"), c, d): self.add(e, line, fixed(6.0), f.name, f.t[a].n, "menu")


def line_of(text, words):
    at = text.find(json.dumps(words, ensure_ascii=False)[1:-1])
    return text.count("\n", 0, at) + 1 if at >= 0 else 0


def main():
    args = [a for a in sys.argv[1:] if not a.startswith("-")]
    root = args[0] if args else os.path.join(HERE, "../..")
    out = args[1] if len(args) > 1 else os.path.join(root, "Builds/LookTools/sound/lines.tsv")
    c = Collector(root, args[2] if len(args) > 2 else os.path.join(root, "Assets/NeonSyndicate/Resources"))
    c.data(); c.code(); c.people(); c.underheart(); c.film(); c.rival(); c.own()
    os.makedirs(os.path.dirname(os.path.abspath(out)), exist_ok=True)
    rows = sorted(c.rows.values(), key=lambda r: (r[1], r[6], r[4]))
    with open(out, "w", encoding="utf-8", newline="\n") as f:
        f.write("key\tvoice\tway\tspeaker\ttext\tseconds\tplace\tscreen\n")
        for r in rows: f.write("\t".join([r[0], r[1], r[2], r[3], clean(r[4]), "%.2f" % r[5], r[6], clean(r[7])]) + "\n")
    # One row for each line of the source: how many ways it can come out, one of them, and why nobody can record it.
    ways, silent = {}, []
    for place, who, text, why in sorted(set(c.silent)): ways.setdefault((place, why.split(":")[0]), []).append((who, text, why))
    for (place, _), v in sorted(ways.items()): silent.append((place, v[0][0], "%d ways" % len(v), v[0][1], v[0][2]))
    with open(os.path.splitext(out)[0] + "_silent.txt", "w", encoding="utf-8", newline="\n") as f:
        for s in silent: f.write("\t".join(clean(x) for x in s) + "\n")
    with open(os.path.splitext(out)[0] + "_talks.txt", "w", encoding="utf-8", newline="\n") as f:
        for a, b in sorted(c.together): f.write(a + " " + b + "\n")
    said = sum(speech_lines.letters(r[7]) for r in rows)
    print("%d recordings for %d lines, %d voices" % (len(rows), len(c.count), len({r[1] for r in rows})))
    print("%d letters, about %.0f minutes at %.0f letters a second" % (said, said / speech_lines.LETTERS / 60, speech_lines.LETTERS))
    kinds = {}
    for k in c.count.values(): kinds[k] = kinds.get(k, 0) + 1
    print("lines by place:", ", ".join("%s %d" % x for x in sorted(kinds.items(), key=lambda x: -x[1])))
    print("%d places keep only their text (see %s_silent.txt)" % (len({s[0] for s in silent}), os.path.splitext(out)[0]))
    print("%d recordings are wanted in two ways (the plain one is kept)" % len(c.clash))
    for x in c.clash[:10]: print("   ", x)
    names = sorted({r[3] for r in rows if not c.cast.of(r[3])[2]})
    print("strangers:", ", ".join(names))


def clean(s): return s.replace("\t", " ").replace("\r", " ").replace("\n", " ")


if __name__ == "__main__": main()
