"""End-to-end character travel test: World A (port 2601) and World B (port 2602), one player client.

1. A: account 'test' (owner after a restart) makes 'Traveller' and gives it a cat (level 30), a Mage hero, gear and
   stats; the client gets its travel file.
2. B: a friend's world. Account 'friend' (also owner there, for the edits in step 3) makes a fresh character and
   the client brings Traveller over.
3. B: Traveller makes progress (Int 55, cat level 40); the client gets the newer file.
4. A: Traveller logs in at home again; the client sends the newer file and A takes the progress.
"""
import json
import os
import shutil
import subprocess
import sys
import time

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from uoclient import Client, LoginRejected  # noqa: E402

HERE = os.path.dirname(os.path.abspath(__file__))
DOTNET = r'C:\Users\jmsbl\uo-shard\client-package\build\Shardwalker-Game\dotnet\dotnet.exe'
PORTS = {'A': 2601, 'B': 2602}
CLIENT = os.path.join(HERE, 'client')
procs = {}
results = []


def log(s):
    print(s, flush=True)


def check(name, ok, detail=''):
    results.append((name, ok, detail))
    log(f'{"PASS" if ok else "FAIL"}: {name} {detail}')


def start(w):
    srv = os.path.join(HERE, w, 'Server')
    out = open(os.path.join(HERE, f'server-{w}.log'), 'a', encoding='utf-8')
    procs[w] = subprocess.Popen([DOTNET, 'ModernUO.dll'], cwd=srv, stdin=subprocess.DEVNULL, stdout=out,
                                stderr=subprocess.STDOUT)
    path = os.path.join(HERE, f'server-{w}.log')
    start_size = os.path.getsize(path)
    for _ in range(600):
        time.sleep(1)
        text = open(path, encoding='utf-8', errors='replace').read()[start_size:]
        if f':{PORTS[w]}' in text and 'Listening' in text:
            log(f'World {w} up')
            time.sleep(2)
            return
        if procs[w].poll() is not None:
            raise RuntimeError(f'World {w} exited:\n{text[-3000:]}')
    raise RuntimeError(f'World {w} did not start')


def wait_save(w):
    """Waits for the next autosave (every 30 s in the test worlds), then a little more."""
    acc = os.path.join(HERE, w, 'Server', 'Saves', 'Accounts')
    def stamp():
        return max((os.path.getmtime(os.path.join(r, f)) for r, _, fs in os.walk(acc) for f in fs), default=0)
    s0 = stamp()
    for _ in range(90):
        time.sleep(1)
        if stamp() > s0:
            time.sleep(3)
            return
    raise RuntimeError(f'World {w} never saved')


def stop(w):
    procs[w].kill()
    procs[w].wait()
    log(f'World {w} stopped')


FRIEND = dict(password=f'TESTKEY1|pw', source='127.0.0.2')  # World B is hosted with join key TESTKEY1


def session(port, user, char, actions, seconds=8, password='pw', source='127.0.0.1'):
    c = Client(CLIENT, log)
    c.login(port, user, password, char, source=source)
    for a in actions:
        if isinstance(a, (int, float)):
            c.pump(a)
        else:
            log(f'  > {a}')
            c.say(a)
            c.pump(1.5)
    c.pump(seconds)
    c.close()
    return c


def items(o):
    out = []
    for it in o.get('items') or []:
        out.append((it['t'].split('.')[-1], it.get('name'), it['amt'], it['hue']))
        out += items(it)
    return out


def summary(f):
    hero = f.get('hero') or {}
    return {
        'name': f['name'], 'stats': f['stats'], 'skills': sorted(map(tuple, f['skills'])),
        'items': sorted(items(f), key=str), 'pets': [(p['t'], p['name'], p['level']) for p in f['pets']],
        'hero': (hero.get('name'), hero.get('role'), hero.get('level')) if hero else None,
        'parts': sorted(k for k, v in f['parts'].items() if v is not None),
    }


def main():
    shutil.rmtree(CLIENT, ignore_errors=True)

    # ---- 1. World A: make the character
    log('== World A: first login makes the account and character')
    start('A')
    session(PORTS['A'], 'test', 'Traveller', [], 3)
    wait_save('A')
    stop('A')
    start('A')  # 'test' is promoted to owner now
    log('== World A: set the character up')
    c = session(PORTS['A'], 'test', 'Traveller', [
        '[travelkit', 3, '[self set RawStr 77 RawInt 41', '[self set Hue 0x83F0', '[travelsave'], 6)
    check('A sends a travel file', bool(c.received_files))
    fa = c.received_files[-1]
    sa = summary(fa)
    log('  A copy: ' + json.dumps(sa)[:900])
    check('A copy has the cat', any(p[0] == 'cat' and p[2] == 30 for p in sa['pets']), str(sa['pets']))
    check('A copy has the hero', bool(sa['hero']), str(sa['hero']))
    check('A copy has the blade and bag', any(i[1] == "Traveller's Blade" for i in sa['items']) and
          any(i[1] == 'Travel Bag' for i in sa['items']))
    check('A copy has the stats', fa['stats'][0] == 77 and fa['stats'][2] == 41, str(fa['stats']))
    wait_save('A')
    stop('A')

    # ---- 2. World B: bring the character to a fresh one
    log('== World B: the host\'s join key')
    start('B')
    for label, pw in (('no key', 'pw'), ('a wrong key', 'WRONGKEY|pw')):
        try:
            session(PORTS['B'], 'stranger', 'Stranger', [], 1, password=pw, source='127.0.0.2')
            check(f'B turns away a login from outside with {label}', False)
        except LoginRejected as e:
            check(f'B turns away a login from outside with {label}', True, str(e))
    try:
        session(PORTS['B'], 'hostself', 'Hostself', [], 1)
        check('B lets the host in from its own computer without the key', True)
    except LoginRejected as e:
        check('B lets the host in from its own computer without the key', False, str(e))

    log('== World B: friend account and fresh character')
    session(PORTS['B'], 'friend', 'Newbie', [], 3, **FRIEND)
    wait_save('B')
    stop('B')
    start('B')  # 'friend' is an owner on B (test config), for the edits in step 3
    open(os.path.join(CLIENT, 'Travel', 'selected.txt'), 'w').write(fa['id'])
    c = session(PORTS['B'], 'friend', 'Newbie', [10], 4, **FRIEND)
    check('client sends the chosen file on a fresh character', bool(c.sent_files))
    check('B welcomes the traveller', any('arrives from another world' in m for m in c.messages))
    check('B sends its own copy back', bool(c.received_files))
    if c.received_files:
        fb = c.received_files[-1]
        sb = summary(fb)
        log('  B copy: ' + json.dumps(sb)[:900])
        check('same travel id', fb['id'] == fa['id'])
        check('newer stamp', fb['stamp'] > fa['stamp'])
        for k in ('name', 'stats', 'skills', 'items', 'pets', 'parts'):
            check(f'B copy matches A copy: {k}', sb[k] == sa[k], '' if sb[k] == sa[k] else f'\n   A={sa[k]}\n   B={sb[k]}')
        check('B copy matches A copy: hero', sb['hero'] == sa['hero'], f'A={sa["hero"]} B={sb["hero"]}')
        check('look carried', (fb['hue'], fb['body'], fb['female']) == (fa['hue'], fa['body'], fa['female']),
              f"A={(fa['hue'], fa['body'])} B={(fb['hue'], fb['body'])}")

    # ---- 3. World B: progress
    log('== World B: progress in the friend\'s world')
    c = session(PORTS['B'], 'friend', 'Newbie', ['[self set RawInt 55', '[setcomplevel 40', '[travelsave'], 4, **FRIEND)
    fb2 = c.received_files[-1] if c.received_files else None
    check('B progress saved to the client', bool(fb2) and fb2['stats'][2] == 55, str(fb2 and fb2['stats']))
    wait_save('B')
    stop('B')

    # ---- 4. World A: home again
    log('== World A: home again')
    start('A')
    c = session(PORTS['A'], 'test', 'Traveller', [8], 2)
    check('client sends the newer file home', bool(c.sent_files))
    check('A welcomes the character home', any('come home with them' in m for m in c.messages))
    c = session(PORTS['A'], 'test', 'Traveller', ['[travelsave'], 4)
    if c.received_files and fb2:
        fh = c.received_files[-1]
        sh, s2 = summary(fh), summary(fb2)
        check('home: Int from B', fh['stats'][2] == 55, str(fh['stats']))
        check('home: cat level from B', any(p[2] == 40 for p in sh['pets']), str(sh['pets']))
        check('home: one cat, one hero', len(sh['pets']) == 1 and bool(sh['hero']))
        check('home: items match B (no duplicates)', sh['items'] == s2['items'],
              '' if sh['items'] == s2['items'] else f'\n   B={s2["items"]}\n   A={sh["items"]}')
    stop('A')

    log('\n==== %d passed, %d failed' % (sum(r[1] for r in results), sum(not r[1] for r in results)))
    for n, ok, d in results:
        if not ok:
            log(f'FAILED: {n} {d}')


try:
    main()
finally:
    for p in procs.values():
        if p.poll() is None:
            p.kill()
