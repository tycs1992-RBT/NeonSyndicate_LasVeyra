"""The words, texts and signs of a C# source, one after the other (used by speech_csharp.py)."""

OPEN = {"(": ")", "[": "]", "{": "}"}
OPS = ("=>", "==", "!=", "<=", ">=", "&&", "||", "??", "?.", "++", "--", "+=", "-=", "*=", "/=", "::", "<<")
ESC = {"n": "\n", "t": "\t", "r": "\r", "0": "\0", '"': '"', "'": "'", "\\": "\\", "a": "", "b": "", "f": "", "v": ""}


class Tok:
    __slots__ = ("k", "v", "n")

    def __init__(self, k, v, n):
        self.k, self.v, self.n = k, v, n

    def __repr__(self):
        return "%s:%r" % (self.k, self.v)


def lex(s):
    """The tokens of a source: id, str, fmt (text with holes), chr, num and op."""
    out, i, n, line = [], 0, len(s), 1
    while i < n:
        c = s[i]
        if c == "\n":
            line += 1; i += 1
        elif c in " \t\r\ufeff":
            i += 1
        elif s.startswith("//", i):
            i = s.find("\n", i); i = n if i < 0 else i
        elif s.startswith("/*", i):
            e = s.find("*/", i + 2); e = n if e < 0 else e + 2
            line += s.count("\n", i, e); i = e
        elif c == "#" and s[s.rfind("\n", 0, i) + 1:i].strip() == "":
            i = s.find("\n", i); i = n if i < 0 else i
        elif c == '"' or (c in "@$" and i + 1 < n and (s[i + 1] == '"' or (s[i + 1] in "@$" and i + 2 < n and s[i + 2] == '"'))):
            start = line
            head = i
            while s[i] != '"': i += 1
            kind = s[head:i]; i += 1
            verb, form = "@" in kind, "$" in kind
            parts, cur = [], []
            while i < n:
                ch = s[i]
                if ch == '"':
                    if verb and i + 1 < n and s[i + 1] == '"': cur.append('"'); i += 2; continue
                    i += 1; break
                if ch == "\\" and not verb:
                    e = s[i + 1]
                    if e == "u": cur.append(chr(int(s[i + 2:i + 6], 16))); i += 6
                    elif e == "x":
                        j = i + 2
                        while j < i + 6 and s[j] in "0123456789abcdefABCDEF": j += 1
                        cur.append(chr(int(s[i + 2:j], 16))); i = j
                    else: cur.append(ESC.get(e, e)); i += 2
                    continue
                if form and ch in "{}":
                    if i + 1 < n and s[i + 1] == ch: cur.append(ch); i += 2; continue
                    if ch == "{":
                        depth, j = 1, i + 1
                        while j < n and depth:
                            depth += {"{": 1, "}": -1}.get(s[j], 0); j += 1
                        parts.append("".join(cur)); cur = []
                        parts.append(lex(s[i + 1:j - 1].split(":")[0])); i = j; continue
                if ch == "\n": line += 1
                cur.append(ch); i += 1
            parts.append("".join(cur))
            out.append(Tok("fmt", parts, start) if form else Tok("str", parts[0], start))
        elif c == "'":
            j = i + 1
            if s[j] == "\\":
                if s[j + 1] == "u": v = chr(int(s[j + 2:j + 6], 16)); j += 6
                else: v = ESC.get(s[j + 1], s[j + 1]); j += 2
            else: v = s[j]; j += 1
            out.append(Tok("chr", v, line)); i = j + 1
        elif c.isdigit() or (c == "." and i + 1 < n and s[i + 1].isdigit()):
            j = i + 1
            while j < n and (s[j].isalnum() or s[j] == "_" or (s[j] == "." and j + 1 < n and s[j + 1].isdigit()) or (s[j] in "+-" and s[j - 1] in "eE" and not s[i:j].lower().startswith("0x"))): j += 1
            out.append(Tok("num", s[i:j], line)); i = j
        elif c.isalpha() or c == "_" or c == "@":
            j = i + 1
            while j < n and (s[j].isalnum() or s[j] == "_"): j += 1
            out.append(Tok("id", s[i:j].lstrip("@"), line)); i = j
        else:
            for op in OPS:
                if s.startswith(op, i): break
            else: op = c
            out.append(Tok("op", op, line)); i += len(op)
    return out
