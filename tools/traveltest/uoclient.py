"""A headless stand-in for our ClassicUO build, for testing character travel between two worlds.

It logs in like the real client (seed, account login, server pick, game login, Huffman-compressed game stream),
creates or plays a character, speaks commands, and handles the travel messages exactly like
ClassicUO.Client/Game/Managers/ShardTravel.cs: it keeps travel files in <client dir>/Travel/<id>.json, answers the
world's hello with a newer copy, and brings the selected character to a fresh one.
"""
import gzip
import json
import os
import re
import socket
import struct
import time

VERSION = (7, 0, 108, 0)
HERE = os.path.dirname(os.path.abspath(__file__))

# ------------------------------------------------------------------ packet lengths (ClassicUO's table, 7.0.108)
_src = open(r'C:\Users\jmsbl\uo-shard-client\classicuo-src\src\ClassicUO.Client\Network\PacketsTable.cs').read()
_arr = _src[_src.index('_packetsTable =') :]
_arr = _arr[_arr.index('{') + 1 : _arr.index('};')]
_arr = re.sub(r'//[^\n]*', '', _arr)
LENGTHS = [int(v.strip(), 0) for v in _arr.split(',') if v.strip()]
LENGTHS += [-1] * (0x100 - len(LENGTHS))
assert len(LENGTHS) == 0x100, len(LENGTHS)
for k, v in {0x0B: 7, 0x16: -1, 0x31: -1, 0xE1: -1, 0xE3: -1, 0xE6: 5, 0xE7: 0x0C, 0xE8: 0x0D, 0xE9: 0x4B, 0xEA: 3,
             0x08: 0x0F, 0x25: 0x15, 0xF1: 9, 0xB9: 5, 0xEE: 0x0A, 0xEF: 0x15, 0x24: 9, 0x99: 0x1E, 0xBA: 0x0A,
             0xF3: 0x1A, 0xF2: 0x19, 0x00: 0x6A, 0xFA: 1, 0xFB: 2, 0xD5: 9, 0xFD: 2}.items():
    LENGTHS[k] = v

# ------------------------------------------------------------------ Huffman (ModernUO NetworkCompression table)
_net = open(r'C:\Users\jmsbl\uo-shard\Projects\Server\Network\NetworkCompression.cs').read()
_start = _net.index('rawTable = [')
_raw = _net[_start + len('rawTable = [') : _net.index('];', _start)]
_nums = [int(v, 16) for v in re.findall(r'0x[0-9A-Fa-f]+', _raw)]
CODES = {(_nums[i * 2], _nums[i * 2 + 1]): i for i in range(257)}


class Huffman:
    def __init__(self):
        self.code = 0
        self.len = 0

    def feed(self, data):
        out = bytearray()
        for byte in data:
            for bit in range(7, -1, -1):
                self.code = (self.code << 1) | ((byte >> bit) & 1)
                self.len += 1
                sym = CODES.get((self.len, self.code))
                if sym is None:
                    if self.len > 16:
                        raise ValueError('bad huffman stream')
                    continue
                self.code = self.len = 0
                if sym == 256:
                    break  # terminal: the rest of this byte is padding
                out.append(sym)
        return bytes(out)


class LoginRejected(Exception):
    pass


def fixed(s, n):
    b = s.encode('cp1252')[:n]
    return b + b'\0' * (n - len(b))


class Client:
    def __init__(self, folder, log=print):
        self.dir = os.path.join(folder, 'Travel')
        os.makedirs(self.dir, exist_ok=True)
        self.log = log
        self.sock = None
        self.huff = None
        self.buf = b''
        self.serial = None
        self.backpack = None
        self.messages = []
        self.incoming = None
        self.received_files = []
        self.sent_files = []

    # ------------------------------------------------------------ connection
    def _recv_raw(self, timeout):
        self.sock.settimeout(timeout)
        try:
            data = self.sock.recv(65536)
        except socket.timeout:
            return None
        if not data:
            raise ConnectionError('disconnected')
        return self.huff.feed(data) if self.huff else data

    def packets(self, seconds):
        """Yields server packets for a while."""
        end = time.time() + seconds
        while time.time() < end:
            while True:
                p = self._take()
                if p is None:
                    break
                self._handle(p)
                yield p
            data = self._recv_raw(max(0.05, min(0.5, end - time.time())))
            if data:
                self.buf += data

    def wait_for(self, pid, seconds=15):
        for p in self.packets(seconds):
            if p[0] == pid:
                return p
        raise TimeoutError(f'no packet 0x{pid:02X}')

    def pump(self, seconds):
        for _ in self.packets(seconds):
            pass

    def _take(self):
        if not self.buf:
            return None
        n = LENGTHS[self.buf[0]]
        if n == -1:
            if len(self.buf) < 3:
                return None
            n = struct.unpack('>H', self.buf[1:3])[0]
        if n <= 0:
            raise ValueError(f'unknown packet 0x{self.buf[0]:02X}')
        if len(self.buf) < n:
            return None
        p, self.buf = self.buf[:n], self.buf[n:]
        return p

    def send(self, data):
        self.sock.sendall(data)

    # ------------------------------------------------------------ login
    def login(self, port, user, password, char_name, create=True, source='127.0.0.1'):
        """source: the address to connect from; 127.0.0.2 counts as 'from outside' for the host's join key."""
        s = socket.create_connection(('127.0.0.1', port), timeout=10, source_address=(source, 0))
        self.sock, self.huff, self.buf = s, None, b''
        self.send(b'\xEF' + struct.pack('>iiiii', 0x7F000001, *VERSION))
        self.send(b'\x80' + fixed(user, 30) + fixed(password, 30) + b'\xFF')
        try:
            for p in self.packets(15):
                if p[0] == 0x82:
                    raise LoginRejected(f'login rejected (reason {p[1]})')
                if p[0] == 0xA8:
                    break
            else:
                raise TimeoutError('no server list')
        except ConnectionError:
            raise LoginRejected('disconnected at login')
        self.send(b'\xA0\x00\x00')
        relay = self.wait_for(0x8C)
        key = relay[7:11]
        s.close()

        s = socket.create_connection(('127.0.0.1', port), timeout=10, source_address=(source, 0))
        self.sock, self.huff, self.buf = s, Huffman(), b''
        self.send(key)
        self.send(b'\x91' + key + fixed(user, 30) + fixed(password, 30))
        chars = self.wait_for(0xA9)
        count = chars[3]
        names = [chars[4 + i * 60 : 4 + i * 60 + 30].split(b'\0')[0].decode('cp1252') for i in range(count)]
        slot = next((i for i, n in enumerate(names) if n), None)
        if slot is not None:
            self.log(f'  playing {names[slot]} (slot {slot})')
            self.send(b'\x5D' + b'\xED' * 4 + fixed(names[slot], 30) + b'\0\0' + struct.pack('>I', 0x1F) +
                      b'\0' * 24 + struct.pack('>i', slot) + b'\x7F\0\0\x01')
        elif create:
            self.log(f'  creating {char_name}')
            p = bytearray(b'\xF8' + b'\xED' * 4 + b'\xFF' * 4 + b'\0' + fixed(char_name, 30) + b'\0\0' +
                          struct.pack('>I', 0x1F) + b'\0' * 8 + b'\0' + b'\0' * 15 + bytes([2]) + bytes([45, 35, 10]) +
                          bytes([25, 30, 40, 30, 5, 30, 17, 30]) + struct.pack('>HhhhhBB', 0x83EA, 0x203B, 0x44E, 0, 0, 0, 0)
                          + b'\0' * 8 + struct.pack('>hh', 0x2D, 0x38))
            assert len(p) == 106, len(p)
            self.send(bytes(p))
        else:
            raise RuntimeError('no character')
        self.wait_for(0x1B, 20)
        self.pump(2)

    def close(self):
        if self.sock:
            self.sock.close()
            self.sock = None

    def say(self, text):
        t = text.encode('utf-16-be') + b'\0\0'
        n = 12 + len(t)
        self.send(b'\xAD' + struct.pack('>HBHH', n, 0, 0x34, 3) + b'ENU\0' + t)

    # ------------------------------------------------------------ handlers
    def _handle(self, p):
        pid = p[0]
        if pid == 0x1B:
            self.serial = struct.unpack('>I', p[1:5])[0]
        elif pid == 0xBD:
            v = b'%d.%d.%d.%d\0' % VERSION
            self.send(b'\xBD' + struct.pack('>H', 3 + len(v)) + v)
        elif pid == 0x73:
            self.send(p[:2])
        elif pid == 0x78 and self.serial is not None and struct.unpack('>I', p[3:7])[0] & 0x7FFFFFFF == self.serial:
            i = 19
            while i + 4 <= len(p):
                ser = struct.unpack('>I', p[i : i + 4])[0]
                if ser == 0:
                    break
                if p[i + 6] == 0x15:
                    self.backpack = ser
                i += 9
        elif pid == 0x1C:
            self._msg(p[44:].split(b'\0')[0].decode('cp1252', 'replace'))
        elif pid == 0xAE:
            self._msg(p[48:].decode('utf-16-be', 'replace').rstrip('\0'))
        elif pid == 0xC1:
            self._msg(f'cliloc {struct.unpack(">I", p[14:18])[0]}')
        elif pid == 0xBF and len(p) >= 6 and struct.unpack('>H', p[3:5])[0] == 0x5EB4:
            self._travel(p[5:])

    def _msg(self, text):
        self.messages.append(text)
        self.log(f'  [world] {text}')

    # ------------------------------------------------------------ travel (mirrors ShardTravel.cs)
    def _travel(self, body):
        kind = body[0]
        if kind == 0:
            gid = body[1:17]
            # .NET Guid.ToByteArray layout -> "N" string
            d1, d2, d3 = struct.unpack('<IHH', gid[:8])
            gid_n = f'{d1:08x}{d2:04x}{d3:04x}' + gid[8:].hex()
            stamp = struct.unpack('>q', body[17:25])[0]
            fresh = body[25] != 0
            self.log(f'  hello: id={gid_n} stamp={stamp} fresh={fresh}')
            if gid_n != '0' * 32:
                f = os.path.join(self.dir, gid_n + '.json')
                if os.path.exists(f) and json.load(open(f, encoding='utf-8'))['stamp'] > stamp:
                    self._send_file(f)
                return
            if fresh:
                sel = os.path.join(self.dir, 'selected.txt')
                if os.path.exists(sel):
                    chosen = open(sel).read().strip()
                    os.remove(sel)
                    f = os.path.join(self.dir, chosen + '.json')
                    if os.path.exists(f):
                        self._send_file(f)
        elif kind == 1:
            index, count = struct.unpack('>HH', body[1:5])
            if index == 0 or self.incoming is None or self.incoming[0] != count:
                self.incoming = (count, bytearray())
            self.incoming[1].extend(body[5:])
            if index == count - 1:
                data = gzip.decompress(bytes(self.incoming[1]))
                self.incoming = None
                doc = json.loads(data)
                path = os.path.join(self.dir, doc['id'] + '.json')
                open(path, 'wb').write(data)
                self.received_files.append(doc)
                self.log(f'  travel file received: {doc["name"]} stamp={doc["stamp"]} ({len(data)} bytes, {count} chunk(s))')

    def _send_file(self, f):
        data = gzip.compress(open(f, 'rb').read())
        size = 3500
        count = (len(data) + size - 1) // size
        for i in range(count):
            chunk = data[i * size : (i + 1) * size]
            n = 9 + len(chunk)
            self.send(b'\xBF' + struct.pack('>HHHH', n, 0xEE, i, count) + chunk)
        self.sent_files.append(f)
        self.log(f'  sent travel file {os.path.basename(f)} ({count} chunk(s))')
