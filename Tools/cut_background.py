"""Вырезает непрозрачный фон (белый или нарисованную «шахматку») у картинок из ArtInbox.

Запуск: python -I Tools/cut_background.py file1.png file2.png ... — оригиналы копируются в ArtInbox/_original.
Фон — светлые малонасыщенные пиксели, связанные с краем картинки (заливка от краёв): контур предмета
останавливает заливку, поэтому белые детали внутри предмета (блики, лепестки) не трогаются.
Полупрозрачная кромка: пиксели рядом с фоном получают альфу по удалённости от цвета фона.
"""
import os
import shutil
import struct
import sys
import zlib
from collections import deque

INBOX = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'ArtInbox')


def load(path):
    data = open(path, 'rb').read()
    pos, w, h, ct, idat = 8, 0, 0, 0, b''
    while pos < len(data):
        ln = struct.unpack('>I', data[pos:pos + 4])[0]
        tag, body = data[pos + 4:pos + 8], data[pos + 8:pos + 8 + ln]
        pos += 12 + ln
        if tag == b'IHDR':
            w, h = struct.unpack('>II', body[:8])
            ct = body[9]
        elif tag == b'IDAT':
            idat += body
    bpp = 4 if ct == 6 else 3
    raw = zlib.decompress(idat)
    stride = w * bpp
    prev = bytearray(stride)
    i = 0
    px = []
    for _ in range(h):
        f = raw[i]
        line = bytearray(raw[i + 1:i + 1 + stride])
        i += 1 + stride
        for x in range(stride):
            a = line[x - bpp] if x >= bpp else 0
            b = prev[x]
            c = prev[x - bpp] if x >= bpp else 0
            if f == 1:
                line[x] = (line[x] + a) & 255
            elif f == 2:
                line[x] = (line[x] + b) & 255
            elif f == 3:
                line[x] = (line[x] + (a + b) // 2) & 255
            elif f == 4:
                p = a + b - c
                pa, pb, pc = abs(p - a), abs(p - b), abs(p - c)
                line[x] = (line[x] + (a if pa <= pb and pa <= pc else b if pb <= pc else c)) & 255
        prev = line
        for x in range(w):
            o = x * bpp
            px.append([line[o], line[o + 1], line[o + 2], line[o + 3] if bpp == 4 else 255])
    return w, h, px


def save(path, w, h, px):
    raw = b''.join(b'\x00' + bytes(v for p in px[y * w:(y + 1) * w] for v in p) for y in range(h))

    def chunk(tag, data):
        c = tag + data
        return struct.pack('>I', len(data)) + c + struct.pack('>I', zlib.crc32(c) & 0xffffffff)

    png = b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', struct.pack('>IIBBBBB', w, h, 8, 6, 0, 0, 0))
    png += chunk(b'IDAT', zlib.compress(raw, 9)) + chunk(b'IEND', b'')
    open(path, 'wb').write(png)


def is_background(p):
    """Светлый и почти серый: белый фон и обе клетки «шахматки»."""
    r, g, b = p[0], p[1], p[2]
    return min(r, g, b) >= 185 and max(r, g, b) - min(r, g, b) <= 22


def cut(path):
    w, h, px = load(path)
    background = bytearray(w * h)
    queue = deque()
    for x in range(w):
        for y in (0, h - 1):
            queue.append(y * w + x)
    for y in range(h):
        for x in (0, w - 1):
            queue.append(y * w + x)
    while queue:
        i = queue.popleft()
        if background[i] or not is_background(px[i]):
            continue
        background[i] = 1
        x, y = i % w, i // w
        if x > 0:
            queue.append(i - 1)
        if x < w - 1:
            queue.append(i + 1)
        if y > 0:
            queue.append(i - w)
        if y < h - 1:
            queue.append(i + w)

    for i in range(w * h):
        if background[i]:
            px[i][3] = 0

    # Кромка: светлые пиксели на границе с фоном — полупрозрачные (сглаживание без белого ореола).
    for i in range(w * h):
        if background[i]:
            continue
        x, y = i % w, i // w
        touches = any(0 <= x + dx < w and 0 <= y + dy < h and background[(y + dy) * w + x + dx]
                      for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))
        if not touches:
            continue
        lightness = min(px[i][0], px[i][1], px[i][2])
        if lightness > 150:
            px[i][3] = max(0, min(255, int((255 - lightness) * 2.5)))
    save(path, w, h, px)
    return sum(background) * 100 // (w * h)


if __name__ == '__main__':
    backup = os.path.join(INBOX, '_original')
    os.makedirs(backup, exist_ok=True)
    for name in sys.argv[1:]:
        path = os.path.join(INBOX, name)
        if not os.path.exists(os.path.join(backup, name)):
            shutil.copy(path, os.path.join(backup, name))
        print(name, 'фон', cut(path), '%', flush=True)
