"""The key of a spoken line, the same as Audio/Voices/SpokenLines.cs in the game.

key = FNV-1a with 64 bits over: voice id, "|", the words of the line. Words: lower case, only a to z and 0 to 9, every run
of other signs is one space. The recording of a line has its key as name. Run this file to test it with the examples that
the EditMode test SpokenLinesTests uses too.
"""
import re

BREATH = 0.35      # a line stays on the screen this much longer than its recording
LETTERS = 15.0     # letters a voice speaks in a second (for estimates)

VECTORS = [
    ("malik", "We are home.", "we are home"),
    ("malik", "  WE are,   home!! ", "we are home"),
    ("luma", "Dad... they heard it.", "dad they heard it"),
    ("woman_2", "Don't stop at 22:45 (not now).", "don t stop at 22 45 not now"),
    ("third_eye", "FATHER-BOND DETECTED.", "father bond detected"),
    ("malik", "", ""),
]


def plain(text):
    """The words of a line as the key sees them."""
    return re.sub(r"[^a-z0-9]+", " ", "".join(chr(ord(c) + 32) if "A" <= c <= "Z" else c for c in text)).strip()


def number(voice, text):
    h = 14695981039346656037
    for b in (voice + "|" + plain(text)).encode("ascii"):
        h = ((h ^ b) * 1099511628211) & 0xFFFFFFFFFFFFFFFF
    return h


def key(voice, text):
    return "%016x" % number(voice, text)


def letters(text):
    """Letters and digits without the spaces and signs."""
    return len(re.sub(r"[^A-Za-z0-9]", "", text))


if __name__ == "__main__":
    for voice, text, words in VECTORS:
        assert plain(text) == words, (text, plain(text))
        print(key(voice, text), voice, "|", words)
