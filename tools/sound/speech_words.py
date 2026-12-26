"""The words a player reads: the same swaps as LookWords.Shown in the game (UI/LookWords*.cs), so a voice says what stands on
the screen. The key of a line is made from the text before the swaps, as it is given to Hud.Subtitle."""
import re

import speech_csharp as cs

LETTER = re.compile(r"[A-Za-z]+")


class Words:
    def __init__(self, src):
        table = lambda name: self.pairs(src, name)
        self.whole = dict(table("Whole"))
        self.whole.update(dict(table("CityWhole")))
        self.parts, self.names, self.terms = table("Parts"), table("Names"), dict(table("Terms"))
        if min(len(self.whole), len(self.parts), len(self.names), len(self.terms)) < 5: raise SystemExit("LookWords has changed its shape: speech_words.py must follow")

    @staticmethod
    def pairs(src, name):
        f, a, b, _ = src.fields["LookWords"][name]
        words = [src.text(cs.Ctx(f, "LookWords"), i, i + 1)[0].t for i in range(a, b) if f.t[i].k == "str"]
        return list(zip(words[::2], words[1::2]))

    def shown(self, text):
        if text in self.whole: return self.whole[text]
        for a, b in self.parts: text = text.replace(a, b)
        capitals = re.search("[A-Z]", text) is not None and re.search("[a-z]", text) is None
        for a, b in self.names: text = text.replace(a.upper(), b.upper()) if capitals else text.replace(a, b)
        if not capitals and text.endswith(" Slots"): text = text[:-6] + " Fortunes"
        return LETTER.sub(lambda m: self.word(text, m), text)

    def word(self, text, m):
        w, i, e = m.group(0), m.start(), m.end()
        if not 3 <= len(w) <= 10: return w
        before, after = text[i - 1] if i else " ", text[e] if e < len(text) else " "
        if before == "." and i >= 2 and re.match("[A-Za-z]", text[i - 2]): return w
        if before in "<{#/_" or after in "_=" or before.isdigit() or after.isdigit(): return w
        to = self.terms.get(w.lower())
        if to is None: return w
        return to.upper() if w.isupper() else to[0].upper() + to[1:] if w[0].isupper() else to
