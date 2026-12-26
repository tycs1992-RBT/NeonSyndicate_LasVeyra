"""Who speaks with which voice: the tables of Audio/Voices/SpeechCast*.cs, read from the sources, with the same rules.

The EditMode test SpeechCastTests.TheToolsCastTheSameWay holds what this file says about some names ("python speech_cast.py").
"""
import os
import re
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import speech_csharp as cs


def fnv32(s):
    h = 2166136261
    for c in s: h = ((h ^ ord(c)) * 16777619) & 0xFFFFFFFF
    return h


class Cast:
    def __init__(self, src):
        def table(name):
            f, a, b, _ = src.fields["SpeechCast"][name]
            return [t.v for t in f.t[a:b] if t.k == "str"]
        self.strangers = table("Strangers")
        self.spirits, self.papers, self.records, self.women, self.men, self.children, self.elders, self.crowd = (
            table(n) for n in ("Spirits", "Papers", "Records", "Women", "Men", "Children", "Elders", "Crowd"))
        self.ids, self.kinds, self.everybody = {}, {}, []
        for row in table("People"):
            r = row.split("|")
            self.everybody.append(r[0])
            for name in r[2:]: self.ids[name], self.kinds[name] = r[0], r[1]
        if len(self.everybody) < 40: raise SystemExit("SpeechCast has changed its shape: speech_cast.py must follow")

    @staticmethod
    def word(low, words):
        for w in words:
            at = low.find(w)
            if at < 0: continue
            e = at + len(w)
            if (at == 0 or not low[at - 1].isalpha()) and (e >= len(low) or not low[e].isalpha() or low[e] == "s"): return True
        return False

    @staticmethod
    def person(speaker):
        """The name without the hint in brackets, and how the voice comes."""
        s = speaker.strip()
        if s in ("Police Scanner", "Warden Horn", "Crystal Wardens", "Receiver A"): return s, "radio"
        if s.lower().endswith(", receiver"): return s[:-10].strip(), "radio"
        m = re.match(r"^(.+?)\s*\(([^(]*)\)$", s)
        if not m: return s, "plain"
        hint = m.group(2).strip().lower()
        way = {"radio": "radio", "dispatch": "radio", "receiver": "radio", "phone": "phone", "call": "phone", "log": "record", "record": "record", "recording": "record"}
        return m.group(1).strip(), way.get(hint, "plain")

    def female(self, low):
        if low in self.kinds: return self.kinds[low] in "wg"
        if self.word(low, self.women): return True
        if self.word(low, self.men): return False
        return None

    def turn(self, low): return 1 + fnv32(low) % 3

    def of(self, speaker, phone=False):
        """Voice id, way, named, quiet, when nothing is known about the body."""
        name, way = self.person(speaker)
        low = name.lower()
        if way == "plain" and phone: way = "phone"
        quiet = self.word(low, self.papers)
        if quiet: low = "malik"
        named = low in self.ids
        if named: vid = self.ids[low]
        elif self.word(low, self.children): vid = "child_1"
        else:
            sex = self.female(low)
            if sex is None: sex = (fnv32(low) & 64) != 0
            vid = ("elder_woman" if sex else "elder_man") if self.word(low, self.elders) else ("woman_" if sex else "man_") + str(self.turn(low))
        spirit = self.word(low, self.spirits) and not low.startswith("dj ")
        if way == "plain" and self.word(low, self.records): way = "record"
        if way == "plain" and spirit: way = "eerie"
        return vid, way, named, quiet

    def voices(self, speaker):
        """Every voice that may say a line under this name in the game."""
        vid, _, named, _ = self.of(speaker)
        name, way = self.person(speaker)
        low = name.lower()
        if named or way != "plain" or name != speaker.strip() or self.word(low, self.records): return [vid]
        if self.word(low, self.children): return ["child_1"]
        sex, out = self.female(low), []
        for woman in (False, True):
            if sex is not None and sex != woman: continue
            if self.word(low, self.elders): out.append("elder_woman" if woman else "elder_man"); continue
            only = 0 if self.word(low, self.crowd) else self.turn(low)
            out += [("woman_" if woman else "man_") + str(n) for n in (1, 2, 3) if only in (0, n)]
        return out


if __name__ == "__main__":
    c = Cast(cs.load(sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(os.path.abspath(__file__)), "../.."), ("QA/",)))
    for who in ("Traveller", "Market seller", "Neighbour", "Old neighbour", "Mother", "Uncle", "Child", "Guest", "Skewer cook", "Street musician", "Lamp keeper",
                "Workshop Log", "Tea Seller", "Night Courier", "Harlan's letter", "Mara (phone)", "Someone's Echo", "Receiver A"):
        print('            "%s|%s|%s|%s",' % (who, c.of(who)[0], c.of(who)[1], " ".join(c.voices(who))))
