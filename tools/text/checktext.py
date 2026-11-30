"""Checks Clilocs.txt against the game's text: every line's ~placeholders~ and <tags> must match the line it
replaces (otherwise the game shows a raw ~1_AMOUNT~), numbers must be whole, no duplicates.

    python checktext.py          (needs local/ea-cliloc.tsv for the placeholder check)
"""
import os
import re
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
PLACE = re.compile(r"~\d+_[A-Za-z0-9_]*~")
TAG = re.compile(r"<[^>]+>")


def main():
    ea = {}
    path = os.path.join(HERE, "local", "ea-cliloc.tsv")
    if os.path.exists(path):
        for line in open(path, encoding="utf-8"):
            n, _, t = line.rstrip("\n").partition("\t")
            ea[int(n)] = t
    seen, problems = set(), 0
    for i, line in enumerate(open(os.path.join(HERE, "Clilocs.txt"), encoding="utf-8"), 1):
        s = line.strip()
        if not s or s.startswith("#"):
            continue
        num, _, text = s.replace("\t", " ", 1).partition(" ")
        if not num.isdigit():
            print(f"line {i}: '{num}' is not a number")
            problems += 1
            continue
        n = int(num)
        if n in seen:
            print(f"line {i}: {n} is there twice")
            problems += 1
        seen.add(n)
        if n in ea:
            want, got = sorted(PLACE.findall(ea[n])), sorted(PLACE.findall(text))
            if want != got:
                print(f"line {i}: {n} placeholders {got} should be {want}")
                problems += 1
            if sorted(TAG.findall(ea[n])) != sorted(TAG.findall(text)):
                print(f"line {i}: {n} keeps different <tags> than the original")
                problems += 1
    print(f"{len(seen)} lines checked: " + ("ok" if not problems else f"{problems} problem(s)"))
    sys.exit(1 if problems else 0)


if __name__ == "__main__":
    main()
