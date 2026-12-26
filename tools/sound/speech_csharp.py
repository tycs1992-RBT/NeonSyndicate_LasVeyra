"""A small reader for the C# sources of the game: it finds the words that stand in string literals.

It knows comments, all kinds of string literals, constants, tables, fields of new objects, + between texts, "a ? b : c",
string.Format, and methods that return a text. Everything else is a hole: a part of a line that only the running game knows.
No C# compiler is needed; the reader is only as clever as the spoken lines of this game need it to be.
"""
import glob
import os

from speech_lex import OPEN, lex

MOST = 12          # a line with a changing part is spoken in all its variants when there are at most this many


class V:
    """One way a text can come out. bad: "" for a text that is fully known, else why it cannot be spoken."""
    __slots__ = ("t", "bad")

    def __init__(self, t, bad=""): self.t, self.bad = t, bad


def hole(what): return V("{" + what + "}", "changing part: " + what)


def unique(vs):
    seen, out = set(), []
    for v in vs:
        if (v.t, v.bad) not in seen: seen.add((v.t, v.bad)); out.append(v)
    return out


class File:
    def __init__(self, path, name):
        with open(path, encoding="utf-8-sig") as f: self.t = lex(f.read())
        self.name = name
        self.m = {}
        stack = []
        for i, t in enumerate(self.t):
            if t.k != "op": continue
            if t.v in OPEN: stack.append(i)
            elif t.v in ")]}" and stack:
                j = stack.pop(); self.m[j] = i; self.m[i] = j


class Method:
    def __init__(self, f, cls, name, ret, params, a, b, expr, at):
        self.f, self.cls, self.name, self.ret, self.params, self.a, self.b, self.expr, self.at = f, cls, name, ret, params, a, b, expr, at
        self.types = {p[1]: p[0] for p in params}


class Ctx:
    def __init__(self, f, cls, method=None, binds=None):
        self.f, self.cls, self.method, self.binds = f, cls, method, binds or {}


class Source:
    """All C# files below a folder, with their classes, fields, methods and calls."""

    def __init__(self, folder, skip=()):
        self.files, self.fields, self.methods, self.byname, self.news, self.home, self.index = [], {}, {}, {}, {}, {}, None
        for p in sorted(glob.glob(folder + "/**/*.cs", recursive=True)):
            p = p.replace("\\", "/")
            name = p[len(folder):].lstrip("/")
            if any(x in name for x in skip): continue
            f = File(p, name)
            self.files.append(f)
            self.scope(f, 0, len(f.t), "")
        for c in self.methods:
            for name, ms in self.methods[c].items(): self.byname.setdefault(name, []).extend(ms)

    # ---------------------------------------------------------------- classes and members

    def scope(self, f, a, b, cls):
        t, i, start = f.t, a, a
        while i < b:
            x = t[i]
            if x.k == "id" and x.v in ("class", "struct", "interface", "enum") and i + 1 < b and t[i + 1].k == "id":
                kind, name = x.v, t[i + 1].v
                while i < b and t[i].v != "{": i += 1
                e = f.m.get(i, b)
                if kind != "enum":
                    self.fields.setdefault(name, {}); self.methods.setdefault(name, {})
                    self.scope(f, i + 1, e, name)
                i = e + 1; start = i
            elif x.k == "id" and x.v == "namespace":
                while i < b and t[i].v not in "{;": i += 1
                if i < b and t[i].v == "{": self.scope(f, i + 1, f.m.get(i, b), cls); i = f.m.get(i, b)
                i += 1; start = i
            elif x.k != "op": i += 1
            elif x.v == "[": i = f.m.get(i, i) + 1
            elif x.v == "(" and cls and i > start and t[i - 1].k == "id":
                i = self.method(f, cls, start, i, b); start = i
            elif x.v == "=" and cls and i > start and t[i - 1].k == "id":
                # "string Says = "", Praise = "";" declares two fields of the same type.
                k = i - 1
                while k - 2 > start and t[k - 1].v == ",": k -= 2
                kind = self.type(f, start, k)
                for j in range(k, i - 1, 2): self.fields[cls].setdefault(t[j].v, (f, i, i, kind))
                while True:
                    e = self.end(f, i + 1, b, ",;")
                    self.fields[cls][t[i - 1].v] = (f, i + 1, e, kind)
                    if e < b and t[e].v == "," and e + 2 < b and t[e + 2].v == "=": i = e + 2; continue
                    break
                i = e + 1; start = i
            elif x.v == "=>" and cls and i > start:
                e = self.end(f, i + 1, b, ";")
                self.method_add(f, cls, t[i - 1].v, self.type(f, start, i - 1), [], i + 1, e, True, i - 1)
                i = e + 1; start = i
            elif x.v == "{":
                e = f.m.get(i, b)
                if cls and i > start and t[i - 1].k == "id":
                    self.method_add(f, cls, t[i - 1].v, self.type(f, start, i - 1), [], i + 1, e, False, i - 1)
                i = e + 1; start = i
            elif x.v == ";":
                if cls and i > start and t[i - 1].k == "id":
                    # "public string Says, Praise;" declares two fields.
                    k = i - 1
                    while k - 2 > start and t[k - 1].v == ",": k -= 2
                    for j in range(k, i, 2): self.fields[cls].setdefault(t[j].v, (f, i, i, self.type(f, start, k)))
                i += 1; start = i
            else: i += 1

    def type(self, f, a, i):
        """The type written before the name at i: "string", "CastDef04E", "List" for List<...>."""
        t = f.t
        j = i - 1
        if j < a: return ""
        if t[j].v == "]": j = f.m.get(j, j) - 1; return t[j].v + "[]"
        if t[j].v == "?": j -= 1
        if t[j].v == ">":
            d = 0
            while j >= a:
                d += {">": 1, "<": -1}.get(t[j].v, 0); j -= 1
                if d == 0: break
        return t[j].v if j >= a else ""

    def method(self, f, cls, start, i, b):
        t, close = f.t, f.m.get(i, b)
        params = []
        for a, e in self.split(f, i + 1, close, ","):
            d = self.find(f, a, e, "=")
            last = (d if d is not None else e) - 1
            if last > a: params.append((self.type(f, a, last), t[last].v, t[a].v))
        j = close + 1
        while j < b and t[j].v not in ("{", ";", "=>"):
            j = f.m[j] + 1 if t[j].v == "(" and j in f.m else j + 1
        if j >= b: return b
        if t[j].v == ";": return j + 1
        e = f.m.get(j, b) if t[j].v == "{" else self.end(f, j + 1, b, ";")
        self.method_add(f, cls, t[i - 1].v, self.type(f, start, i - 1), params, j + 1, e, t[j].v == "=>", i - 1)
        return e + 1

    def method_add(self, f, cls, name, ret, params, a, b, expr, at):
        m = Method(f, cls, name, ret, params, a, b, expr, at)
        self.methods[cls].setdefault(name, []).append(m)
        self.home.setdefault(f.name, []).append(m)

    # ---------------------------------------------------------------- walking tokens

    @staticmethod
    def skip(f, i, v):
        """The place after a token, after its bracket, or after the types in Name<A, B>."""
        if v in OPEN: return f.m.get(i, i) + 1
        if v == "<" and f.t[i - 1].k == "id":
            d, j = 0, i
            while j < len(f.t) and (f.t[j].k == "id" or f.t[j].v in ("<", ">", ",", ".", "[", "]", "?")):
                d += {"<": 1, ">": -1}.get(f.t[j].v, 0); j += 1
                if d == 0: return j
        return i + 1

    def end(self, f, a, b, stops):
        i = a
        while i < b:
            v = f.t[i].v if f.t[i].k == "op" else ""
            if v and v in stops: return i
            i = self.skip(f, i, v)
        return b

    def find(self, f, a, b, op):
        i = a
        while i < b:
            v = f.t[i].v if f.t[i].k == "op" else ""
            if v == op: return i
            i = self.skip(f, i, v)
        return None

    def split(self, f, a, b, op):
        out = []
        while a < b:
            e = self.find(f, a, b, op)
            e = b if e is None else e
            out.append((a, e)); a = e + 1
        return out

    def calls(self, names):
        """Every call of a method with one of these names: file, context, index of the name, argument spans."""
        if self.index is None:
            self.index = {}
            for f in self.files:
                owner = [None] * len(f.t)
                for m in sorted(self.home.get(f.name, []), key=lambda m: m.a - m.b): owner[m.a:m.b] = [m] * (m.b - m.a)
                t = f.t
                for i in range(len(t) - 1):
                    if t[i].k == "id" and t[i + 1].v == "(" and t[i + 1].k == "op": self.index.setdefault(t[i].v, []).append((f, owner[i], i))
        for name in names:
            for f, m, i in self.index.get(name, []):
                ctx = Ctx(f, m.cls, m) if m is not None else self.where(f, i)
                if m is None and f.t[i - 1].k == "id" and f.t[i - 1].v not in ("return", "new", "in", "else"): continue
                yield f, ctx, i, self.split(f, i + 2, f.m.get(i + 1, i + 2), ",")

    def objects(self, kind):
        """Every "new Kind { A = x, B = y }" as a dictionary of member to (context, a, b), with the file and line."""
        out = []
        for f in self.files:
            for i in range(len(f.t) - 2):
                if f.t[i].k == "id" and f.t[i].v == "new" and f.t[i + 1].v == kind:
                    j = i + 2
                    if f.t[j].v == "(": j = f.m.get(j, j) + 1
                    if j >= len(f.t) or f.t[j].v != "{": continue
                    ctx = self.where(f, i)
                    d = {"": (ctx, i, f.m[j])}
                    for a, b in self.split(f, j + 1, f.m[j], ","):
                        if b - a > 2 and f.t[a].k == "id" and f.t[a + 1].v == "=": d[f.t[a].v] = (ctx, a + 2, b)
                    out.append(d)
        return out

    def where(self, f, i):
        """The class and method around a place."""
        best = None
        for c in self.methods:
            for ms in self.methods[c].values():
                for m in ms:
                    if m.f is f and m.a <= i < m.b and (best is None or m.b - m.a < best.b - best.a): best = m
        if best: return Ctx(f, best.cls, best)
        for c in self.fields:
            for v in self.fields[c].values():
                if v[0] is f and v[1] <= i < v[2]: return Ctx(f, c)
        return Ctx(f, "")

    # ---------------------------------------------------------------- what a text can be

    def text(self, ctx, a, b, d=0):
        """All ways the text between two tokens can come out."""
        f = ctx.f
        t = f.t
        while b - a >= 2 and t[a].k == "op" and t[a].v == "(" and f.m.get(a) == b - 1: a += 1; b -= 1
        if a >= b: return []
        if d > 14: return [hole("too deep")]
        q = self.find(f, a, b, "?")
        if q is not None:
            depth, i = 0, q + 1
            while i < b:
                v = t[i].v if t[i].k == "op" else ""
                if v == "?": depth += 1
                elif v == ":":
                    if depth == 0: break
                    depth -= 1
                i = f.m.get(i, i) + 1 if v in OPEN else i + 1
            return unique(self.text(ctx, q + 1, i, d + 1) + self.text(ctx, i + 1, b, d + 1))
        q = self.find(f, a, b, "??")
        if q is not None: return unique(self.text(ctx, a, q, d + 1) + self.text(ctx, q + 1, b, d + 1))
        parts = self.split(f, a, b, "+")
        if len(parts) > 1 and any(p[1] > p[0] for p in parts):
            return self.join([self.text(ctx, x, y, d + 1) for x, y in parts])
        x = t[a]
        if b - a == 1:
            if x.k in ("str", "chr"): return [V(x.v)]
            if x.k == "num": return [V(x.v.rstrip("fFdDmMuUlL"))]
            if x.k == "fmt":
                bits = []
                for p in x.v:
                    if isinstance(p, str): bits.append([V(p)])
                    else: bits.append([hole("value")])
                return self.join(bits)
            if x.v in ("null", "default"): return []
        v = self.value(ctx, a, b, d + 1)
        if v[0] == "str": return v[1]
        if v[0] == "arr": return unique([y for e in v[1] for y in e])
        return [hole(v[1])]

    def join(self, parts):
        parts = [p if p else [V("")] for p in parts]
        n = 1
        for p in parts: n *= len(p)
        if n > MOST * 40: return [V("".join(p[0].t if len(p) == 1 else "{one of %d}" % len(p) for p in parts), "changing part: %d variants" % n)]
        out = [V("")]
        for p in parts: out = [V(o.t + v.t, o.bad or v.bad) for o in out for v in p]
        out = unique(out)
        good = [v for v in out if not v.bad]
        if len(good) > MOST:
            out = [v for v in out if v.bad] + [V(v.t, "changing part: %d variants" % len(good)) for v in good]
        return out

    def list(self, ctx, a, b, d=0):
        """The elements of a table of texts, each with all ways it can come out."""
        v = self.value(ctx, a, b, d)
        return v[1] if v[0] == "arr" else []

    def value(self, ctx, a, b, d):
        f = ctx.f
        t = f.t
        if a >= b: return ("unk", "nothing")
        if t[a].v == "new":
            j = a + 1
            while j < b and t[j].v != "{": j = f.m[j] + 1 if t[j].v in OPEN and j in f.m else j + 1
            if j < b: return ("arr", [self.text(ctx, x, y, d + 1) for x, y in self.split(f, j + 1, f.m[j], ",")])
            return ("unk", "new object")
        if t[a].v == "{": return ("arr", [self.text(ctx, x, y, d + 1) for x, y in self.split(f, a + 1, f.m.get(a, b), ",")])
        if t[a].k == "op" and t[a].v == "(" and f.m.get(a, b) < b - 1:
            # A bracket with something behind it: a cast, or (a ? b : c).ToLower().
            e = f.m[a]
            if t[e + 1].k != "op": return self.value(ctx, e + 1, b, d + 1)
            cur, i = ("str", self.text(ctx, a + 1, e, d + 1)), e + 1
        elif t[a].k == "str": cur, i = ("str", [V(t[a].v)]), a + 1
        elif t[a].k == "id":
            name, i = t[a].v, a + 1
            if i < b and t[i].v == "(" and name not in ("nameof", "typeof"):
                cur = self.call(ctx, ctx.cls, name, self.split(f, i + 1, f.m.get(i, b), ","), d); i = f.m.get(i, b) + 1
            else: cur = self.name(ctx, name, d)
        else: return ("unk", " ".join(str(x.v) for x in t[a:b][:6]))
        while i < b:
            v = t[i].v
            if v in (".", "?.") and i + 1 < b and t[i + 1].k == "id":
                member, i = t[i + 1].v, i + 2
                if i < b and t[i].v == "<":
                    j = i
                    while j < b and t[j].v != ">": j += 1
                    if j + 1 < b and t[j + 1].v == "(": i = j + 1
                if i < b and t[i].v == "(":
                    args = self.split(f, i + 1, f.m.get(i, b), ","); i = f.m.get(i, b) + 1
                    cur = self.on(ctx, cur, member, args, d)
                else: cur = self.member(ctx, cur, member, d)
            elif v == "[":
                cur = ("str", unique([y for e in cur[1] for y in e])) if cur[0] == "arr" else ("unk", str(cur[1])[:40] + "[]")
                i = f.m.get(i, b) + 1
            elif v == "!": i += 1
            else: return ("unk", " ".join(str(x.v) for x in t[a:b][:8]))
        return cur

    def name(self, ctx, name, d):
        if name in ctx.binds: return ctx.binds[name]
        m = ctx.method
        if m is not None:
            got = self.local(ctx, name, d)
            if got is not None: return got
            if name in m.types: return self.given(ctx, m, name, d)
        v = self.field(ctx.cls, name, d)
        if v is not None: return v
        if name in ("string", "String"): return ("cls", "string")
        if name in self.fields: return ("cls", name)
        return ("unk", name)

    def field(self, cls, name, d):
        got = self.fields.get(cls, {}).get(name)
        if got is not None:
            f, a, b, kind = got
            if b > a and kind in ("string", "string[]", ""):
                return ("arr", self.list(Ctx(f, cls), a, b, d + 1)) if kind == "string[]" else ("str", self.text(Ctx(f, cls), a, b, d + 1))
            return ("obj", kind, name)
        for m in self.methods.get(cls, {}).get(name, []):
            if not m.params: return self.run(m, [], None, d) if m.ret == "string" else ("obj", m.ret, name)
        return None

    def local(self, ctx, name, d):
        """What a name inside a method was set to: every place that sets it, a foreach over a table, an "out" of another method."""
        f, m, t = ctx.f, ctx.method, ctx.f.t
        got, table, kind = [], None, ""
        for i in range(m.a, m.b - 1):
            if t[i].k != "id" or t[i].v != name or t[i - 1].v in (".", "?."): continue
            nx = t[i + 1].v if t[i + 1].k in ("op", "id") else ""
            if t[i - 1].k in ("id", "op") and t[i - 1].v in ("]",) or t[i - 1].k == "id": kind = kind or self.type(f, m.a, i)
            if nx == "=":
                e = self.end(f, i + 2, m.b, ",;)")
                if t[i + 2].v == "null": got = got or []; continue
                v = self.value(ctx, i + 2, e, d + 1) if t[i + 2].v in ("new", "{") or kind.endswith("[]") else None
                if v is not None and v[0] == "arr": table = (table or []) + v[1]
                else: got += self.text(ctx, i + 2, e, d + 1) if kind in ("string", "") else []
            elif nx == "+=": got.append(hole(name + " grows"))
            elif nx == "in" and kind not in ("",):
                e = f.m.get(self.back(f, i, m.a), i + 2)
                v = self.value(ctx, i + 2, e, d + 1)
                if v[0] == "arr": got += [y for x in v[1] for y in x]
            elif t[i - 1].v == "out" or (t[i - 1].k == "id" and t[i - 2].v == "out"):
                got += self.outs(ctx, i, d)
        if table is not None: return ("arr", table)
        if got: return ("str", unique(got))
        return ("obj", kind, name) if kind and kind not in ("return", "string", "var", "out", "in", "is") else None

    def back(self, f, i, a):
        while i > a:
            i -= 1
            if f.t[i].v == "(" and f.t[i].k == "op": return i
            if f.t[i].v in ")]}" and i in f.m: i = f.m[i]
        return a

    def outs(self, ctx, i, d):
        """The texts a method hands back through the "out" argument at i."""
        f = ctx.f
        op = self.back(f, i, ctx.method.a)
        name = f.t[op - 1].v
        at = [k for k, (x, y) in enumerate(self.split(f, op + 1, f.m.get(op, op + 1), ",")) if x <= i < y]
        got = []
        for m in self.byname.get(name, []):
            if at and at[0] < len(m.params) and m.params[at[0]][2] == "out" and m.params[at[0]][0] == "string":
                v = self.local(Ctx(m.f, m.cls, m), m.params[at[0]][1], d + 1)
                if v and v[0] == "str": got += v[1]
        return got or [hole(name)]

    def given(self, ctx, m, name, d):
        """What callers hand in for a parameter (only looked for when the method belongs to few callers)."""
        kind = m.types[name]
        if kind not in ("string", "string[]"): return ("obj", kind, name)
        if d > 6: return ("unk", name)
        at = [p[1] for p in m.params].index(name)
        got, table, n = [], [], 0
        for f, c, i, args in self.calls((m.name,)):
            if c.cls != m.cls or at >= len(args) or c.method is m: continue
            n += 1
            if n > 40: return ("unk", name)
            v = self.value(c, args[at][0], args[at][1], d + 2) if kind == "string[]" else None
            if v is not None: table += v[1] if v[0] == "arr" else []
            else: got += self.text(c, args[at][0], args[at][1], d + 2)
        if kind == "string[]": return ("arr", table) if table else ("unk", name)
        return ("str", unique(got)) if got else ("unk", name)

    def member(self, ctx, cur, name, d):
        if cur[0] == "cls":
            v = self.field(cur[1], name, d)
            return v if v is not None else ("unk", cur[1] + "." + name)
        if cur[0] == "obj":
            v = self.field(cur[1], name, d)
            kind = v[1] if v is not None and v[0] == "obj" else "string"
            made = [o[name] for o in self.made(cur[1]) if name in o]
            if made and kind == "string": return ("str", unique([y for c, a, b in made for y in self.text(c, a, b, d + 1)]))
            if made and kind == "string[]": return ("arr", [e for c, a, b in made for e in self.list(c, a, b, d + 1)])
            if v is not None and v[0] == "obj": return v
        return ("unk", str(cur[-1] if cur[0] == "obj" else cur[1])[:40] + "." + name)

    def made(self, kind):
        if kind not in self.news: self.news[kind] = self.objects(kind)
        return self.news[kind]

    def on(self, ctx, cur, name, args, d):
        """A method called on something."""
        f = ctx.f
        if cur[0] == "cls" and cur[1] == "string":
            if name == "Format" and args:
                forms = self.text(ctx, args[0][0], args[0][1], d + 1)
                vals = [self.text(ctx, x, y, d + 1) for x, y in args[1:]]
                out = []
                for v in forms:
                    bits, s, i = [], v.t, 0
                    while i < len(s):
                        j = s.find("{", i)
                        e = s.find("}", j) if j >= 0 else -1
                        num = s[j + 1:e].split(":")[0] if e > 0 else ""
                        if num.isdigit() and int(num) < len(vals): bits += [[V(s[i:j])], vals[int(num)]]; i = e + 1
                        else: bits.append([V(s[i:])]); break
                    out += self.join(bits) if not v.bad else [v]
                return ("str", unique(out))
            return ("unk", "string." + name)
        if cur[0] == "str":
            if name in ("ToLowerInvariant", "ToLower"): return ("str", [V(v.t.lower(), v.bad) for v in cur[1]])
            if name in ("ToUpperInvariant", "ToUpper"): return ("str", [V(v.t.upper(), v.bad) for v in cur[1]])
            if name == "Trim": return ("str", [V(v.t.strip(), v.bad) for v in cur[1]])
            if name == "ToString": return cur
            if name == "Replace" and len(args) == 2:
                x, y = self.text(ctx, *args[0], d + 1), self.text(ctx, *args[1], d + 1)
                if len(x) == 1 and len(y) == 1: return ("str", [V(v.t.replace(x[0].t, y[0].t), v.bad) for v in cur[1]])
            return ("unk", name)
        if cur[0] == "cls": return self.call(ctx, cur[1], name, args, d)
        if cur[0] == "obj" and name in self.methods.get(cur[1], {}): return self.call(ctx, cur[1], name, args, d)
        homes = {m.cls for m in self.byname.get(name, []) if m.ret == "string"}
        if len(homes) == 1: return self.call(ctx, homes.pop(), name, args, d)
        return ("unk", str(cur[1])[:30] + "." + name + "()")

    def call(self, ctx, cls, name, args, d):
        ms = [m for m in self.methods.get(cls, {}).get(name, []) if m.ret == "string" and len(m.params) >= len(args)]
        if not ms: return ("unk", name + "()")
        m = min(ms, key=lambda x: len(x.params))
        return self.run(m, args, ctx, d)

    def run(self, m, args, ctx, d):
        if d > 9: return ("unk", m.name + "()")
        binds = {}
        for (kind, name, _), (a, b) in zip(m.params, args):
            if kind == "string": binds[name] = ("str", self.text(ctx, a, b, d + 1))
            elif kind == "string[]": binds[name] = ("arr", self.list(ctx, a, b, d + 1))
            else: binds[name] = ("obj", kind, name)
        inner = Ctx(m.f, m.cls, m, binds)
        if m.expr: return ("str", self.text(inner, m.a, m.b, d + 1))
        got, t = [], m.f.t
        for i in range(m.a, m.b):
            if t[i].k == "id" and t[i].v == "return" and t[i - 1].v != "yield" and t[i + 1].v != ";":
                got += self.text(inner, i + 1, self.end(m.f, i + 1, m.b, ";"), d + 1)
        return ("str", unique(got)) if got else ("unk", m.name + "()")


def load(root, skip=()): return Source(os.path.join(root, "Assets/NeonSyndicate/Scripts/Runtime").replace("\\", "/"), skip)
