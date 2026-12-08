#!/usr/bin/env python3
"""Checks the translations (Scripts/Core/Lang): every text shown through Loc.T / Loc.F / Loc.N in the code has an entry
in each language's tables, the entries' placeholders ({0}, {1:0.0}) match the English ones, and no key is given two
different translations. Texts passed through Loc as a variable (Loc.T(kind.Name)) cannot be seen here: mark where they
are written with Loc.N("...").

  tools/lang_check.py [--lang=nl] [--unused] [--quiet]

Exits 1 when something is missing or wrong."""
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SCRIPTS = os.path.join(ROOT, "Scripts")
LANG_DIR = os.path.join(SCRIPTS, "Core", "Lang")

LIT = r'"((?:[^"\\\n]|\\.)*)"'
CALL = re.compile(r'\bLoc\.([TFN])\(')
PAIR = re.compile(r'\(\s*' + LIT + r'\s*,\s*' + LIT + r'\s*\)')
PH = re.compile(r'\{(\d+)(?:[,:][^}]*)?\}')


def first_arg(src, i):
    """The text of a call's first argument, from just after its '('."""
    depth, j, n = 0, i, len(src)
    while j < n:
        c = src[j]
        if c == '"':
            j += 1
            while j < n and src[j] != '"':
                j += 2 if src[j] == '\\' else 1
        elif c == "'":
            j += 1
            while j < n and src[j] != "'":
                j += 2 if src[j] == '\\' else 1
        elif c in '([{':
            depth += 1
        elif c in ')]}':
            if depth == 0:
                return src[i:j]
            depth -= 1
        elif c == ',' and depth == 0:
            return src[i:j]
        j += 1
    return src[i:]


def used_keys():
    keys = {}   # key -> [where]
    problems = []
    for dp, _, files in os.walk(SCRIPTS):
        for f in files:
            if not f.endswith(".cs"):
                continue
            path = os.path.join(dp, f)
            if os.path.dirname(path) == LANG_DIR:
                continue
            src = open(path, encoding="utf-8").read()
            for m in CALL.finditer(src):
                arg = first_arg(src, m.end())
                line = src.count("\n", 0, m.start()) + 1
                where = f"{os.path.relpath(path, ROOT)}:{line}"
                if '$"' in arg or '$@"' in arg:
                    problems.append(f"{where}: an interpolated string passed to Loc.{m.group(1)} (use Loc.F with {{0}})")
                    continue
                for lit in re.finditer(LIT, arg):
                    s = lit.group(1)
                    if s == "" or not re.search(r'[A-Za-z]', s):
                        continue
                    # a literal just before a '+' or after it is part of a sum: that sum is no key
                    before = arg[:lit.start()].rstrip()
                    after = arg[lit.end():].lstrip()
                    if before.endswith('+') or after.startswith('+'):
                        problems.append(f"{where}: a sum of strings passed to Loc.{m.group(1)}: \"{s}\"")
                        continue
                    keys.setdefault(s, []).append(where)
    return keys, problems


def tables(lang):
    entries = {}   # key -> (value, where)
    problems = []
    prefix = f"{lang}."
    for f in sorted(os.listdir(LANG_DIR)):
        if not (f.startswith(prefix) and f.endswith(".cs")):
            continue
        path = os.path.join(LANG_DIR, f)
        src = open(path, encoding="utf-8").read()
        for m in PAIR.finditer(src):
            en, tr = m.group(1), m.group(2)
            line = src.count("\n", 0, m.start()) + 1
            where = f"{f}:{line}"
            if en in entries and entries[en][0] != tr:
                problems.append(f"{where}: \"{en}\" is translated twice: \"{entries[en][0]}\" ({entries[en][1]}) and \"{tr}\"")
            entries[en] = (tr, where)
            if sorted(set(PH.findall(en))) != sorted(set(PH.findall(tr))):
                problems.append(f"{where}: the placeholders differ: \"{en}\" -> \"{tr}\"")
    return entries, problems


def main():
    lang = next((a.split("=", 1)[1] for a in sys.argv[1:] if a.startswith("--lang=")), "nl")
    quiet = "--quiet" in sys.argv
    keys, p1 = used_keys()
    entries, p2 = tables(lang)
    missing = sorted(k for k in keys if k not in entries)
    for p in p1 + p2:
        print("!", p)
    for k in missing:
        if not quiet:
            print(f"missing [{lang}] \"{k}\"  ({keys[k][0]}{' +' + str(len(keys[k]) - 1) if len(keys[k]) > 1 else ''})")
    if "--unused" in sys.argv:
        for k in sorted(entries):
            if k not in keys:
                print(f"unused [{lang}] \"{k}\"  ({entries[k][1]})")
    print(f"{len(keys)} texts shown through Loc, {len(entries)} {lang} entries, {len(missing)} missing, {len(p1) + len(p2)} problems")
    return 1 if missing or p1 or p2 else 0


if __name__ == "__main__":
    sys.exit(main())
