"""Which game text lines (cliloc numbers) the game shows, most seen first, so they can be rewritten in our own words.

    python textlist.py

Reads the server and client code for the numbers they use (messages, window text, menus, item names) and writes:
  TEXT-LIST.md                    numbers, where they're used and how often: no EA text (safe to commit)
  local/TEXT-LIST-reference.md    the same with EA's current wording, to know what each line says (never commit:
                                  local/ is git-ignored). Needs local/ea-cliloc.tsv (made by the clilocdump tool,
                                  see README.md).
Our wording goes in Clilocs.txt (number, a tab, our text). The client reads it after EA's file and ours wins.
Keep the ~1_NAME~ style placeholders: the game fills them in (names, amounts).
"""
import collections
import os
import re

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.dirname(os.path.dirname(HERE))
SERVER = os.path.join(REPO, "Projects", "UOContent")
CLIENT = os.path.join(os.path.dirname(REPO), "uo-shard-client", "classicuo-src", "src", "ClassicUO.Client")
EA = os.path.join(HERE, "local", "ea-cliloc.tsv")
OURS = os.path.join(HERE, "Clilocs.txt")

NUMBER = re.compile(r"(?<![\w.])(5\d{5}|10\d{5}|11\d{5}|30\d{5})(?![\w.])")
KINDS = [  # (kind, pattern in the line)
    ("message", re.compile(r"SendLocalizedMessage|LocalizedMessage|SendMessage|Say|Emote|OverheadMessage|Localized")),
    ("window", re.compile(r"AddHtmlLocalized|AddLabel|AddButton|Gump|AddTooltip")),
    ("menu", re.compile(r"ContextMenuEntry|MenuEntry|ContextMenu")),
    ("name", re.compile(r"LabelNumber|Name|TextDefinition|AddCraft|Title")),
    ("property", re.compile(r"list\.Add|AddProperty|Property")),
]
ITEM_BASE = re.compile(r"public\s+(\w+)\s*\([^)]*\)\s*:\s*base\(\s*(0x[0-9A-Fa-f]+|\d+)")


def scan(folder, side, uses):
    for root, _, files in os.walk(folder):
        parts = root.split(os.sep)
        if "Tests" in parts or "obj" in parts or "bin" in parts:
            continue
        for f in files:
            if not f.endswith(".cs"):
                continue
            for line in open(os.path.join(root, f), encoding="utf-8", errors="replace"):
                for m in NUMBER.finditer(line):
                    n = int(m.group(1))
                    kind = next((k for k, p in KINDS if p.search(line)), "other")
                    u = uses[n]
                    u["count"] += 1
                    u["kinds"][kind] += 1
                    u["sides"].add(side)
                    if len(u["files"]) < 3:
                        u["files"].add(os.path.splitext(f)[0])


def item_names(uses):
    """Default item names: 1020000 + graphic (1078872 + graphic for high graphics), for every item class."""
    for root, _, files in os.walk(os.path.join(SERVER, "Items")):
        for f in files:
            if f.endswith(".cs"):
                for m in ITEM_BASE.finditer(open(os.path.join(root, f), encoding="utf-8", errors="replace").read()):
                    gid = int(m.group(2), 0)
                    if 0 < gid < 0x10000:
                        n = 1020000 + gid if gid < 0x4000 else 1078872 + gid
                        u = uses[n]
                        u["count"] += 1
                        u["kinds"]["item name"] += 1
                        u["sides"].add("server")
                        if len(u["files"]) < 3:
                            u["files"].add(m.group(1))


def main():
    uses = collections.defaultdict(lambda: {"count": 0, "kinds": collections.Counter(), "sides": set(), "files": set()})
    scan(SERVER, "server", uses)
    scan(CLIENT, "client", uses)
    item_names(uses)

    ea = {}
    if os.path.exists(EA):
        for line in open(EA, encoding="utf-8"):
            n, _, text = line.rstrip("\n").partition("\t")
            ea[int(n)] = text
    ours = {}
    if os.path.exists(OURS):
        for line in open(OURS, encoding="utf-8"):
            s = line.strip()
            if s and not s.startswith("#"):
                n, _, text = s.replace("\t", " ", 1).partition(" ")
                ours[int(n)] = text.strip()

    rows = [(n, u) for n, u in uses.items() if not ea or n in ea]

    def rnd(n, u):
        kind = u["kinds"].most_common(1)[0][0]
        if "client" in u["sides"] or (kind in ("message", "menu") and u["count"] >= 3):
            return "A"
        if kind in ("message", "menu", "property"):
            return "B"
        if kind == "window":
            return "C"
        return "D"

    titles = {"A": "seen most: the client's own words, and messages and menus the game uses 3+ times",
              "B": "other messages, menu entries and item properties",
              "C": "text in windows (gumps)", "D": "item and creature names, titles, everything else"}
    by_round = collections.defaultdict(list)
    for n, u in rows:
        by_round[rnd(n, u)].append((n, u))

    def table(with_ea):
        out = []
        for r in "ABCD":
            lst = sorted(by_round[r], key=lambda x: (-x[1]["count"], x[0]))
            done = sum(1 for n, _ in lst if n in ours)
            out += [f"## Round {r}: {len(lst)} lines, {done} done ({titles[r]})", "",
                    "| Number | Kind | Uses | Where | Done |" + (" EA's wording (reference only) |" if with_ea else ""),
                    "|---|---|---|---|---|" + ("---|" if with_ea else "")]
            for n, u in lst:
                kind = ", ".join(k for k, _ in u["kinds"].most_common(2))
                where = ", ".join(sorted(u["files"]))
                line = f"| {n} | {kind} | {u['count']} | {where} | {'yes' if n in ours else ''} |"
                if with_ea:
                    line += " " + ea.get(n, "").replace("|", "/")[:160] + " |"
                out.append(line)
            out.append("")
        return out

    head = ["# Game text list", "",
            "Every game text line (cliloc number) the game shows, most seen first. Write our own wording for each in",
            "`Clilocs.txt` (number, a tab, the text); the client reads it after EA's file and ours wins. Keep the",
            "`~1_NAME~` placeholders, the game fills them in. EA's wording for reference is in",
            "`local/TEXT-LIST-reference.md` on this computer only (made by `textlist.py`; never commit it).", "",
            f"**{len(ours)} of {len(rows)} lines in our own words.**", ""]
    open(os.path.join(HERE, "TEXT-LIST.md"), "w", encoding="utf-8").write("\n".join(head + table(False)) + "\n")
    if ea:
        os.makedirs(os.path.join(HERE, "local"), exist_ok=True)
        open(os.path.join(HERE, "local", "TEXT-LIST-reference.md"), "w", encoding="utf-8").write(
            "\n".join(head + table(True)) + "\n")
    print(f"{len(rows)} text lines used: " + ", ".join(f"{r} {len(by_round[r])}" for r in "ABCD") +
          f"; {len(ours)} in our words")


if __name__ == "__main__":
    main()
