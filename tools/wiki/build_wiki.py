"""Builds the shard's wiki: a static website (HTML, CSS, JS, images) for Cloudflare Pages or any static host.

Content comes from the game itself, so the wiki stays in step with it:
  - the in-game guide's topics   (Projects/UOContent/Custom/Misc/ShardGuide.cs)
  - player commands and hotkeys  (the "In-Game Commands.md" doc, player sections only; optional)
  - the bestiary                 (tools/animforge/models: every creature model, with a picture)
  - hand-written pages           (tools/wiki/pages/*.html, e.g. download and install)

Usage (from tools/wiki):
    ..\\.venv\\Scripts\\python.exe build_wiki.py [--out dist] [--name "Shardwalker"] [--download URL] [--commands PATH]
Then upload the dist folder to Cloudflare Pages (see README.md).
"""
import argparse
import html
import json
import os
import re
import shutil

from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, '..', '..'))
GUIDE = os.path.join(REPO, 'Projects', 'UOContent', 'Custom', 'Misc', 'ShardGuide.cs')
MODELS = os.path.join(REPO, 'tools', 'animforge', 'models')
SHOTS = os.path.join(HERE, 'screenshots')
DEFAULT_COMMANDS = os.path.join(os.path.expanduser('~'), 'OneDrive', 'Documents', 'UO Shard Docs', 'In-Game Commands.md')

# Sidebar sections: guide topics by title (anything not listed goes under "More").
SECTIONS = [
    ('Getting started', ['Start here', 'download', 'Playing with friends', 'The game screen', 'The Shard Hub']),
    ('Story and world', ['The story: three acts', 'The Eight Virtues', 'The world', 'Event dungeons (rifts)',
                         'Champions and power scrolls', 'Bosses and adventures', 'Town invasions', 'Paragons and contracts']),
    ('Your character', ['Classes and skills', 'Talismans, sigils and Class Trials', 'Your character',
                        'Boosts and skill gains', 'Crafting', 'PvP and murderers', 'Fun and trade']),
    ('Companions', ['Companions', 'Warbeasts', 'Other pets and mounts']),
    ('Tools', ['The built-in assistant', 'Scripts and macros', 'commands']),
    ('Reference', ['screenshots', 'bestiary']),
]


def slug(title):
    return re.sub(r'[^a-z0-9]+', '-', title.lower()).strip('-')


# ---------------------------------------------------------------- guide topics (from the game code)

def guide_topics():
    src = open(GUIDE, encoding='utf-8-sig').read()
    body = src[src.index('Topics ='):]
    body = body[body.index('{') + 1:body.index('\n    };')]
    topics = []
    for chunk in re.split(r'\n        new\(', '\n' + body)[1:]:
        literals = [l.replace('\\"', '"').replace('\\\\', '\\') for l in re.findall(r'"((?:[^"\\]|\\.)*)"', chunk)]
        if len(literals) >= 2:
            topics.append((literals[0], ''.join(literals[1:])))
    return topics


def uo_html(text):
    """The game's gump HTML to web HTML."""
    t = text
    t = re.sub(r'(?i)<BASEFONT[^>]*>|</BASEFONT>|</?CENTER>|</?DIV[^>]*>', '', t)
    t = re.sub(r'(?i)<BR>', '<br>', t)
    t = re.sub(r'(?i)<(/?)B>', r'<\1strong>', t)
    t = re.sub(r'(?i)<(/?)I>', r'<\1em>', t)
    # [command and -command words as code
    t = re.sub(r'(?<![\w>])(\[[a-z][a-z0-9]*(?: [a-z0-9<>\-]+)?)', lambda m: f'<code>{m.group(1)}</code>', t)
    t = re.sub(r'(?<=\s)(-frame)\b', r'<code>\1</code>', t)
    paras = [p.strip() for p in re.split(r'(?:<br>\s*){2,}', t) if p.strip()]
    out = []
    for p in paras:
        lines = [l.strip() for l in p.split('<br>') if l.strip()]
        if len(lines) > 1 and all(re.match(r'^\d+\.\s', l) for l in lines[1:] if l):
            head, items = (lines[0], lines[1:]) if not re.match(r'^\d+\.', lines[0]) else ('', lines)
            if head:
                out.append(f'<p>{head}</p>')
            out.append('<ol>' + ''.join(f'<li>{re.sub(r"^\d+\.\s*", "", l)}</li>' for l in items) + '</ol>')
        else:
            out.append('<p>' + '<br>'.join(lines) + '</p>')
    return '\n'.join(out)


# ---------------------------------------------------------------- commands (from the commands doc, player parts only)

PLAYER_SECTIONS = ('Player commands', 'Assist hotkeys', 'Hero orders')


def md_inline(t):
    t = html.escape(t, quote=False)
    t = re.sub(r'`([^`]+)`', r'<code>\1</code>', t)
    t = re.sub(r'\*\*([^*]+)\*\*', r'<strong>\1</strong>', t)
    return t


def md_to_html(md):
    out, table, para = [], [], []

    def flush():
        if table:
            rows = [r for r in table if not re.match(r'^\|\s*-', r)]
            cells = [[c.strip() for c in r.strip().strip('|').split('|')] for r in rows]
            h = '<table><thead><tr>' + ''.join(f'<th>{md_inline(c)}</th>' for c in cells[0]) + '</tr></thead><tbody>'
            h += ''.join('<tr>' + ''.join(f'<td>{md_inline(c)}</td>' for c in r) + '</tr>' for r in cells[1:])
            out.append(h + '</tbody></table>')
            table.clear()
        if para:
            out.append('<p>' + md_inline(' '.join(para)) + '</p>')
            para.clear()

    lists = []
    for line in md.splitlines():
        if line.startswith('|'):
            if para:
                flush()
            table.append(line)
            continue
        if table:
            flush()
        if not line.strip():
            flush()
            if lists:
                out.append('<ul>' + ''.join(lists) + '</ul>')
                lists = []
            continue
        m = re.match(r'^(#{2,4})\s+(.*)', line)
        if m:
            flush()
            level = len(m.group(1))
            out.append(f'<h{level}>{md_inline(m.group(2))}</h{level}>')
        elif re.match(r'^\s*[-*]\s+', line):
            flush()
            lists.append('<li>' + md_inline(re.sub(r'^\s*[-*]\s+', '', line)) + '</li>')
        else:
            para.append(line.strip())
    flush()
    if lists:
        out.append('<ul>' + ''.join(lists) + '</ul>')
    return '\n'.join(out)


def commands_page(path):
    if not path or not os.path.exists(path):
        return None
    md = open(path, encoding='utf-8-sig').read()
    parts = re.split(r'(?m)^(?=## )', md)
    keep = [p for p in parts if p.startswith('## ') and p[3:].strip().startswith(PLAYER_SECTIONS)]
    return md_to_html('\n'.join(keep)) if keep else None


# ---------------------------------------------------------------- bestiary (creature models)

# Player bodies by class (heroes use them too), in the order they're shown.
CLASS_LOOKS = {
    'preclass-human': 'Before choosing a class',
    'archmage-player': 'Archmage (man)', 'archmage-player-female': 'Archmage (woman)',
    'bulwark-player': 'Bulwark (man)', 'bulwark-player-female': 'Bulwark (woman)',
    'warlord-player': 'Warlord (man)', 'warlord-player-female': 'Warlord (woman)',
    'cleric-player-male': 'Cleric (man)', 'cleric-player': 'Cleric (woman)',
    'hunter-player-male': 'Hunter (man)', 'hunter-player': 'Hunter (woman)',
    'assassin-player': 'Assassin (man)', 'assassin-player-female': 'Assassin (woman)',
    'bard-player': 'Bard (man)', 'bard-player-female': 'Bard (woman)',
    'beastmaster-player': 'Beastmaster (man)', 'beastmaster-player-female': 'Beastmaster (woman)',
    'shapeshifter-player-male': 'Shapeshifter (man)', 'shapeshifter-player': 'Shapeshifter (woman)',
    'summoner-player-male': 'Summoner (man)', 'lantern-summoner-people': 'Summoner (woman)',
}
COMPANION_LOOKS = {'cat': 'Cat', 'dog': 'Dog', 'warcat': 'Warcat', 'warhound': 'Warhound'}


def bestiary(out_dir):
    if not os.path.isdir(MODELS):
        return None
    img_dir = os.path.join(out_dir, 'img', 'bestiary')
    os.makedirs(img_dir, exist_ok=True)
    groups = {}
    order = list(CLASS_LOOKS) + [c for b in COMPANION_LOOKS for c in (b, b + '-saddled')]
    folders = [f for f in order if os.path.isdir(os.path.join(MODELS, f))] + \
              [f for f in sorted(os.listdir(MODELS)) if f not in order]
    for folder in folders:
        meta = os.path.join(MODELS, folder, 'model.json')
        if not os.path.exists(meta):
            continue
        info = json.load(open(meta, encoding='utf-8-sig'))
        kind = info.get('kind', 'monster')
        if kind == 'people' and folder not in CLASS_LOOKS:
            continue  # townsfolk: not creatures
        frame = None
        for action in ('stand', 'walk', 'fidget1'):
            for d in ('downleft', 'down', 'left'):
                p = os.path.join(MODELS, folder, action, d)
                if os.path.isdir(p):
                    pngs = sorted(f for f in os.listdir(p) if f.endswith('.png'))
                    if pngs:
                        frame = os.path.join(p, pngs[0])
                        break
            if frame:
                break
        if not frame:
            continue
        im = Image.open(frame).convert('RGBA')
        box = im.getbbox()
        if not box:
            continue
        im = im.crop(box)
        scale = 2 if max(im.size) < 90 else 1
        im = im.resize((im.width * scale, im.height * scale), Image.NEAREST)
        im.save(os.path.join(img_dir, folder + '.png'), optimize=True)
        if folder in CLASS_LOOKS:
            groups.setdefault('Class looks', []).append((CLASS_LOOKS[folder], folder))
        elif folder.split('-saddled')[0] in COMPANION_LOOKS:
            base = folder.split('-saddled')[0]
            label = COMPANION_LOOKS[base] + (' (saddled, level 50)' if folder.endswith('-saddled') else '')
            groups.setdefault('Companions', []).append((label, folder))
        else:
            groups.setdefault('Animals' if kind == 'animal' else 'Monsters', []).append((info.get('name', folder), folder))

    h = ['<p>Every creature, companion and class in the game has its own model, drawn for this shard. '
         f'{sum(len(v) for v in groups.values())} so far.</p>',
         '<input id="beast-filter" class="filter" placeholder="Filter..." autocomplete="off">']
    intro = {
        'Class looks': 'Your character takes the look of the class you choose, as a man or a woman. Hero companions '
                       'wear them too: a Warden is a Bulwark or Warlord, a Lifekeeper a Cleric, a Spellwright an '
                       'Archmage and a Ranger a Hunter.',
        'Companions': 'Tame a cat or a dog and it grows with you; after level 25 it awakens into a Warbeast, and from '
                      'level 50 it carries you into battle (see <a href="warbeasts.html">Warbeasts</a>).',
    }
    for group in ('Class looks', 'Companions', 'Monsters', 'Animals'):
        items = groups.get(group, [])
        items = items if group in ('Class looks', 'Companions') else sorted(items)
        if not items:
            continue
        h.append(f'<h2>{group}</h2>' + (f'<p>{intro[group]}</p>' if group in intro else '') + '<div class="beasts">')
        for name, folder in items:
            h.append(f'<figure class="beast" data-name="{html.escape(name.lower())}"><div class="pic">'
                     f'<img loading="lazy" src="img/bestiary/{folder}.png" alt="{html.escape(name)}"></div>'
                     f'<figcaption>{html.escape(name)}</figcaption></figure>')
        h.append('</div>')
    return '\n'.join(h)


# ---------------------------------------------------------------- planned screenshots

# Pages that should have a picture: (page, file name, what it shows). Until the file is in tools/wiki/screenshots,
# the page shows a placeholder saying what goes there. SHOTLIST.md (written on every build) lists what's missing.
SHOT_PLAN = [
    ('start-here', 'start-here-1', "Arriving in Kaelin's Sanctum: Kaelin, the red moongate and the Talisman Shrine"),
    ('the-game-screen', 'the-game-screen-1', 'The whole game screen: the world in the middle, the panels around it'),
    ('the-game-screen', 'the-game-screen-2', 'Your player bar up close: bars, stats with their locks, info and buttons'),
    ('the-game-screen', 'the-game-screen-3', 'Edit layout: moving the panels around'),
    ('the-shard-hub', 'the-shard-hub-1', 'The Shard Hub buttons and the command bar over the world'),
    ('the-story-three-acts', 'the-story-three-acts-1', 'Kaelin briefing you on an act, with the quest tracker'),
    ('the-story-three-acts', 'the-story-three-acts-2', 'An act boss fight'),
    ('the-eight-virtues', 'the-eight-virtues-1', 'The Virtue Errands window'),
    ('classes-and-skills', 'classes-and-skills-1', 'Choosing a class at the Talisman Shrine'),
    ('talismans-sigils-and-class-trials', 'talismans-sigils-and-class-trials-1', 'The Class Trials window'),
    ('companions', 'companions-1', 'A cat or dog companion following you, with its nameplate'),
    ('companions', 'companions-2', 'The companion window: level, trait and orders'),
    ('companions', 'companions-3', 'A hero companion with its window and talents'),
    ('warbeasts', 'warbeasts-1', 'A Warcat or Warhound in the world'),
    ('warbeasts', 'warbeasts-2', 'Riding your Warbeast (level 50)'),
    ('the-built-in-assistant', 'the-built-in-assistant-1', 'The assistant window ([assist)'),
    ('scripts-and-macros', 'scripts-and-macros-1', 'The scripts window ([scripts)'),
    ('the-world', 'the-world-1', 'A town in the redrawn world (Britain is a good one)'),
    ('event-dungeons-rifts', 'event-dungeons-rifts-1', 'Inside a rift or one of the custom dungeons'),
    ('champions-and-power-scrolls', 'champions-and-power-scrolls-1', 'A champion spawn: the altar and its creatures'),
    ('town-invasions', 'town-invasions-1', 'A town under invasion'),
    ('crafting', 'crafting-1', 'A Guild Artisan or a crafting window'),
    ('playing-with-friends', 'playing-with-friends-1', 'The join-code window when you host a game'),
    ('playing-with-friends', 'playing-with-friends-2', "Choosing which character to bring when you join"),
]


# ---------------------------------------------------------------- screenshots

def screenshots(out_dir):
    """tools/wiki/screenshots/<page-slug>[-N].png (or .jpg): shown on that page. A <same name>.txt next to an image
    is its caption. Returns {slug: [(file, caption)]}."""
    shots = {}
    if not os.path.isdir(SHOTS):
        return shots
    dst = os.path.join(out_dir, 'img', 'shots')
    for f in sorted(os.listdir(SHOTS)):
        base, ext = os.path.splitext(f)
        if ext.lower() not in ('.png', '.jpg', '.jpeg', '.webp'):
            continue
        page_slug = re.sub(r'-\d+$', '', base)
        cap_file = os.path.join(SHOTS, base + '.txt')
        caption = open(cap_file, encoding='utf-8').read().strip() if os.path.exists(cap_file) else ''
        os.makedirs(dst, exist_ok=True)
        im = Image.open(os.path.join(SHOTS, f)).convert('RGB')
        if im.width > 1600:  # keep pages light
            im = im.resize((1600, round(im.height * 1600 / im.width)), Image.LANCZOS)
        name = base + '.jpg'
        im.save(os.path.join(dst, name), quality=86, optimize=True)
        shots.setdefault(page_slug, []).append((name, caption))
    return shots


def with_shots(body, shots):
    """Puts a page's screenshots after its first paragraph (the rest at the end). A shot with no file yet
    (name None) is a placeholder."""
    if not shots:
        return body
    figs = [(f'<figure class="shot"><a href="img/shots/{n}"><img loading="lazy" src="img/shots/{n}" alt="{html.escape(c or "Screenshot")}"></a>'
             + (f'<figcaption>{html.escape(c)}</figcaption>' if c else '') + '</figure>') if n else
            f'<figure class="shot placeholder"><div><span>Screenshot coming soon</span>{html.escape(c)}</div></figure>'
            for n, c in shots]
    cut = body.find('</p>')
    if cut < 0:
        return figs[0] + body + ''.join(figs[1:])
    cut += 4
    return body[:cut] + figs[0] + body[cut:] + ''.join(figs[1:])


# ---------------------------------------------------------------- site

def page(site, title, slug_, body, nav, description=''):
    return f'''<!doctype html>
<html lang="en">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>{html.escape(title)} - {html.escape(site)} Wiki</title>
<meta name="description" content="{html.escape(description or title)}">
<link rel="stylesheet" href="style.css">
<link rel="icon" href="favicon.svg" type="image/svg+xml">
</head>
<body>
<header class="top">
  <button class="menu" aria-label="Menu" onclick="document.body.classList.toggle('nav-open')">&#9776;</button>
  <a class="brand" href="index.html"><span class="gem">&#9670;</span> {html.escape(site)} <small>Wiki</small></a>
  <div class="search"><input id="q" type="search" placeholder="Search the wiki..." autocomplete="off"><div id="results"></div></div>
</header>
<div class="wrap">
<nav class="side">{nav(slug_)}</nav>
<main>
<article>
<h1>{html.escape(title)}</h1>
{body}
</article>
<footer>{html.escape(site)} is a fan-made game built on ModernUO and ClassicUO. Ultima Online is a trademark of
Electronic Arts; this project is not affiliated with or endorsed by EA.</footer>
</main>
</div>
<script src="search.js"></script>
</body>
</html>
'''


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('--out', default=os.path.join(HERE, 'dist'))
    ap.add_argument('--name', default='Shardwalker')
    ap.add_argument('--download', default='', help='where players download the installer (shown on the install page)')
    ap.add_argument('--commands', default=DEFAULT_COMMANDS)
    a = ap.parse_args()

    out = a.out
    if os.path.isdir(out):
        shutil.rmtree(out)
    os.makedirs(out)
    for f in ('style.css', 'search.js', 'favicon.svg', '_headers'):
        shutil.copy(os.path.join(HERE, 'static', f), os.path.join(out, f))

    pages = {}  # slug -> (title, html body, plain text)
    for title, raw in guide_topics():
        if title == 'Player commands':
            continue  # the Commands page covers it
        pages[slug(title)] = (title, uo_html(raw))

    for f in sorted(os.listdir(os.path.join(HERE, 'pages'))):
        if f.endswith('.html'):
            text = open(os.path.join(HERE, 'pages', f), encoding='utf-8').read()
            m = re.match(r'<!--\s*title:\s*(.*?)\s*-->', text)
            body = text.replace('{{SITE}}', html.escape(a.name)).replace(
                '{{DOWNLOAD}}', html.escape(a.download) if a.download else '#download-link-coming-soon')
            pages[f[:-5]] = (m.group(1) if m else f[:-5], body)

    cmds = commands_page(a.commands)
    if cmds:
        pages['commands'] = ('Commands', cmds)
    beasts = bestiary(out)
    if beasts:
        pages['bestiary'] = ('Bestiary', beasts)

    shots = screenshots(out)
    # Planned shots not taken yet: placeholders, and a list of what to take.
    taken = {os.path.splitext(n)[0] for list_ in shots.values() for n, _ in list_}
    missing = []
    planned = {}
    for page_slug, name, what in SHOT_PLAN:
        if name in taken:
            # use the plan's caption when the shot has none of its own
            shots[page_slug] = [(n, c or (what if os.path.splitext(n)[0] == name else c)) for n, c in shots[page_slug]]
        else:
            planned.setdefault(page_slug, []).append((None, what))
            missing.append((name, what))
    for page_slug, list_ in planned.items():
        shots.setdefault(page_slug, []).extend(list_)
    with open(os.path.join(HERE, 'SHOTLIST.md'), 'w', encoding='utf-8') as fh:
        fh.write('# Screenshots still to take\n\nSave each as tools/wiki/screenshots/<file>.png, then rebuild.\n\n'
                 '| File | What to show |\n|---|---|\n' + ''.join(f'| {n}.png | {w} |\n' for n, w in missing))

    for s_, list_ in shots.items():
        if s_ in pages:
            pages[s_] = (pages[s_][0], with_shots(pages[s_][1], list_))
    real = {s_: [(n, c) for n, c in l if n] for s_, l in shots.items()}
    real = {s_: l for s_, l in real.items() if l}
    if real:
        gallery = ''.join(
            f'<figure class="shot"><a href="{s_}.html"><img loading="lazy" src="img/shots/{n}" alt="{html.escape(c)}"></a>'
            f'<figcaption>{html.escape(c or pages.get(s_, (s_,))[0])}</figcaption></figure>'
            for s_, list_ in real.items() for n, c in list_)
        pages['screenshots'] = ('Screenshots', '<p>Pictures from the game. Click one to read about it.</p><div class="gallery">'
                                + gallery + '</div>')

    # Sidebar
    by_title = {t: s for s, (t, _) in pages.items()}
    placed = set()
    groups = []
    for name, entries in SECTIONS:
        links = []
        for e in entries:
            s = e if e in pages else by_title.get(e)
            if s and s in pages:
                links.append(s)
                placed.add(s)
        groups.append((name, links))
    rest = [s for s in pages if s not in placed and s != 'index']
    if rest:
        groups.append(('More', rest))

    def nav(current):
        h = []
        for name, links in groups:
            if not links:
                continue
            h.append(f'<h4>{html.escape(name)}</h4><ul>')
            for s in links:
                cls = ' class="on"' if s == current else ''
                h.append(f'<li><a{cls} href="{s}.html">{html.escape(pages[s][0])}</a></li>')
            h.append('</ul>')
        return ''.join(h)

    # Home
    cards = []
    for name, links in groups:
        if links:
            cards.append(f'<section class="card"><h3>{html.escape(name)}</h3><ul>' +
                         ''.join(f'<li><a href="{s}.html">{html.escape(pages[s][0])}</a></li>' for s in links) + '</ul></section>')
    home = f'''<p class="lead">Mondain is dead and his Gem of Immortality lies shattered. Each world is one shard of it,
and you are a <strong>Shardwalker</strong>. {html.escape(a.name)} is a single-player Ultima Online-style adventure you can
share with friends: a story in three acts, classes and talismans, companions who grow into Warbeasts, and a world
redrawn from the ground up.</p>
<p><a class="button" href="download.html">Download and install</a> <a class="button ghost" href="start-here.html">Start here</a></p>
<div class="cards">{''.join(cards)}</div>'''
    open(os.path.join(out, 'index.html'), 'w', encoding='utf-8').write(page(a.name, 'Welcome', 'index', home, nav))

    index = []
    for s, (title, body) in pages.items():
        open(os.path.join(out, s + '.html'), 'w', encoding='utf-8').write(page(a.name, title, s, body, nav))
        text = re.sub(r'<[^>]+>', ' ', body)
        index.append({'t': title, 'u': s + '.html', 'x': re.sub(r'\s+', ' ', html.unescape(text)).strip()[:4000]})
    json.dump(index, open(os.path.join(out, 'search-index.json'), 'w', encoding='utf-8'))

    notfound = '<p>That page isn\'t here. Try the search, or go back to the <a href="index.html">front page</a>.</p>'
    open(os.path.join(out, '404.html'), 'w', encoding='utf-8').write(page(a.name, 'Page not found', '404', notfound, nav))

    total = sum(len(fs) for _, _, fs in os.walk(out))
    print(f'Wiki: {len(pages) + 1} pages, {total} files -> {out}')


if __name__ == '__main__':
    main()
