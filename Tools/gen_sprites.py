"""Процедурный greybox-арт Фруктовой фабрики: фрукты и силуэты, 5 цехов × 4 состояния, рука подсказки,
червяк и ведро, 6 бесшовных фонов.

Запуск: python -I Tools/gen_sprites.py [fruits] [stations] [ui] [backgrounds] (без аргументов — всё). Только стандартная библиотека (zlib + struct → PNG).
Фрукты различаются формой (проверка «различимы в оттенках серого»), ступень — в бейдже справа внизу.
Файлы фруктов перезаписываются на месте: guid в .meta сохраняется, ссылки в FruitData не меняются.
"""
import math
import os
import struct
import sys
import zlib

HERE = os.path.dirname(os.path.abspath(__file__))
ART = os.path.join(HERE, '..', 'Assets', '_Project', 'Art', 'Sprites', 'Greybox')
SS = 3  # субсэмплов на ось для сглаживания


# ---------- PNG ----------

def save_png(path, w, h, px):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    raw = bytearray()
    for y in range(h):
        raw.append(0)
        for x in range(w):
            r, g, b, a = px[y * w + x]
            raw += bytes((clamp8(r), clamp8(g), clamp8(b), clamp8(a)))

    def chunk(tag, data):
        c = tag + data
        return struct.pack('>I', len(data)) + c + struct.pack('>I', zlib.crc32(c) & 0xffffffff)

    png = b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', struct.pack('>IIBBBBB', w, h, 8, 6, 0, 0, 0))
    png += chunk(b'IDAT', zlib.compress(bytes(raw), 9)) + chunk(b'IEND', b'')
    with open(path, 'wb') as f:
        f.write(png)


def clamp8(v):
    return max(0, min(255, int(round(v * 255))))


# ---------- фигуры: inside(x, y, grow) ----------

def circle(cx, cy, r):
    return lambda x, y, g=0: (x - cx) ** 2 + (y - cy) ** 2 <= (r + g) ** 2


def ellipse(cx, cy, rx, ry, angle=0.0):
    ca, sa = math.cos(angle), math.sin(angle)

    def f(x, y, g=0):
        dx, dy = x - cx, y - cy
        u, v = dx * ca + dy * sa, -dx * sa + dy * ca
        return (u / (rx + g)) ** 2 + (v / (ry + g)) ** 2 <= 1
    return f


def seg_dist(px, py, ax, ay, bx, by):
    vx, vy = bx - ax, by - ay
    t = max(0.0, min(1.0, ((px - ax) * vx + (py - ay) * vy) / (vx * vx + vy * vy or 1)))
    return math.hypot(px - ax - t * vx, py - ay - t * vy)


def polygon(points):
    def inside(x, y):
        c = False
        n = len(points)
        for i in range(n):
            x1, y1 = points[i]
            x2, y2 = points[(i + 1) % n]
            if (y1 > y) != (y2 > y) and x < (x2 - x1) * (y - y1) / (y2 - y1) + x1:
                c = not c
        return c

    def f(x, y, g=0):
        if inside(x, y):
            return True
        if g <= 0:
            return False
        n = len(points)
        return any(seg_dist(x, y, *points[i], *points[(i + 1) % n]) <= g for i in range(n))
    return f


def line(ax, ay, bx, by, width):
    return lambda x, y, g=0: seg_dist(x, y, ax, ay, bx, by) <= width / 2 + g


def rect(x0, y0, x1, y1, radius=0):
    def f(x, y, g=0):
        qx = max(x0 + radius - x, 0, x - (x1 - radius))
        qy = max(y0 + radius - y, 0, y - (y1 - radius))
        return math.hypot(qx, qy) <= radius + g
    return f


def union(*shapes):
    return lambda x, y, g=0: any(s(x, y, g) for s in shapes)


def minus(a, b):
    return lambda x, y, g=0: a(x, y, g) and not b(x, y, 0)


def star(cx, cy, r_out, r_in, n=5, rot=-math.pi / 2):
    pts = []
    for i in range(n * 2):
        r = r_out if i % 2 == 0 else r_in
        a = rot + i * math.pi / n
        pts.append((cx + r * math.cos(a), cy + r * math.sin(a)))
    return polygon(pts)


# ---------- холст ----------

class Canvas:
    def __init__(self, w, h):
        self.w, self.h = w, h
        self.px = [(0.0, 0.0, 0.0, 0.0)] * (w * h)

    def fill(self, shape, color, grow=0.0, alpha=1.0, bbox=None):
        """Закрасить фигуру; coverage по SS×SS субпикселям, обычное альфа-смешивание."""
        r, g, b = color
        x0, y0, x1, y1 = bbox or (0, 0, self.w, self.h)
        offs = [(i + 0.5) / SS for i in range(SS)]
        for y in range(max(0, int(y0)), min(self.h, int(y1) + 1)):
            for x in range(max(0, int(x0)), min(self.w, int(x1) + 1)):
                # Пиксель далеко от фигуры — субпиксели не считаем.
                if not shape(x + 0.5, y + 0.5, grow + 0.75):
                    continue
                hit = sum(1 for oy in offs for ox in offs if shape(x + ox, y + oy, grow))
                if not hit:
                    continue
                a = alpha * hit / (SS * SS)
                pr, pg, pb, pa = self.px[y * self.w + x]
                out_a = a + pa * (1 - a)
                if out_a <= 0:
                    continue
                self.px[y * self.w + x] = (
                    (r * a + pr * pa * (1 - a)) / out_a,
                    (g * a + pg * pa * (1 - a)) / out_a,
                    (b * a + pb * pa * (1 - a)) / out_a,
                    out_a)

    def paste(self, src, sw, sh, x0, y0):
        """Наложить картинку (пиксели 0–255) с переносом через края — для бесшовных плиток."""
        for y in range(sh):
            for x in range(sw):
                r, g, b, a = src[y * sw + x]
                if not a:
                    continue
                a /= 255
                i = (y0 + y) % self.h * self.w + (x0 + x) % self.w
                pr, pg, pb, pa = self.px[i]
                out_a = a + pa * (1 - a)
                self.px[i] = tuple((c / 255 * a + pc * pa * (1 - a)) / out_a
                                   for c, pc in ((r, pr), (g, pg), (b, pb))) + (out_a,)

    def save(self, path):
        save_png(path, self.w, self.h, self.px)


def shade(c, k):
    return tuple(max(0.0, min(1.0, v * k)) for v in c)


def mixc(c1, c2, t):
    return tuple(a + (b - a) * t for a, b in zip(c1, c2))


def gray(c):
    v = 0.3 * c[0] + 0.59 * c[1] + 0.11 * c[2]
    return (v, v, v)


# ---------- цифры 5×7 ----------

DIGITS = {
    '0': ['01110', '10001', '10011', '10101', '11001', '10001', '01110'],
    '1': ['00100', '01100', '00100', '00100', '00100', '00100', '01110'],
    '2': ['01110', '10001', '00001', '00010', '00100', '01000', '11111'],
    '3': ['11110', '00001', '00001', '01110', '00001', '00001', '11110'],
    '4': ['00010', '00110', '01010', '10010', '11111', '00010', '00010'],
    '5': ['11111', '10000', '11110', '00001', '00001', '10001', '01110'],
    '6': ['00110', '01000', '10000', '11110', '10001', '10001', '01110'],
    '7': ['11111', '00001', '00010', '00100', '01000', '01000', '01000'],
    '8': ['01110', '10001', '10001', '01110', '10001', '10001', '01110'],
    '9': ['01110', '10001', '10001', '01111', '00001', '00010', '01100'],
}


def text_shape(text, cx, cy, cell):
    rects = []
    width = len(text) * 5 * cell + (len(text) - 1) * cell
    x0 = cx - width / 2
    y0 = cy - 3.5 * cell
    for k, ch in enumerate(text):
        for row, bits in enumerate(DIGITS[ch]):
            for col, bit in enumerate(bits):
                if bit == '1':
                    bx = x0 + k * 6 * cell + col * cell
                    by = y0 + row * cell
                    rects.append(rect(bx, by, bx + cell, by + cell, cell * 0.35))
    return union(*rects)


# ---------- фрукты (холст 128, y вниз) ----------

OUTLINE = (0.16, 0.1, 0.07)
LEAF = (0.3, 0.62, 0.22)
STEM = (0.42, 0.27, 0.13)


def fruit_parts(level, tint):
    """[(фигура, цвет)] — тело и детали; первая группа — силуэт."""
    dark, light = shade(tint, 0.72), mixc(tint, (1, 1, 1), 0.35)
    if level == 1:  # вишня: две ягоды на черешках
        body = union(circle(44, 84, 25), circle(86, 88, 25))
        stems = union(line(44, 62, 70, 20, 5), line(86, 66, 70, 20, 5))
        return body, [(stems, STEM), (ellipse(84, 22, 16, 8, -0.4), LEAF), (body, tint),
                      (ellipse(37, 77, 7, 5, -0.6), light), (ellipse(79, 81, 7, 5, -0.6), light)]
    if level == 2:  # клубника: «капля» вниз, семечки, зелёная звезда
        body = union(ellipse(64, 56, 44, 30), polygon([(22, 60), (106, 60), (64, 116)]))
        seeds = union(*(ellipse(x, y, 2.5, 4) for x, y in
                        ((46, 60), (64, 58), (82, 60), (54, 78), (74, 78), (64, 96), (40, 70), (88, 70))))
        return body, [(body, tint), (seeds, (1.0, 0.86, 0.45)), (star(64, 30, 26, 11, 6), LEAF)]
    if level == 3:  # слива: вытянутый овал с бороздкой
        body = ellipse(64, 68, 40, 48, 0.25)
        crease = line(58, 26, 52, 108, 3)
        return body, [(body, tint), (crease, dark), (line(64, 22, 70, 10, 5), STEM),
                      (ellipse(46, 50, 9, 15, 0.25), light)]
    if level == 4:  # лимон: эллипс с носиками
        body = union(ellipse(64, 66, 50, 36), ellipse(14, 66, 8, 7), ellipse(114, 66, 8, 7))
        return body, [(body, tint), (ellipse(48, 52, 18, 7, -0.2), light)]
    if level == 5:  # апельсин: круг с порами и листиком
        body = circle(64, 68, 47)
        pores = union(*(circle(64 + 30 * math.cos(a), 68 + 30 * math.sin(a), 2.2)
                        for a in [i * 0.9 for i in range(7)]))
        return body, [(body, tint), (pores, dark), (circle(64, 24, 5), STEM),
                      (ellipse(80, 20, 15, 7, 0.3), LEAF), (ellipse(46, 50, 12, 8, -0.6), light)]
    if level == 6:  # яблоко: две доли и ямка сверху
        body = minus(union(circle(46, 72, 38), circle(82, 72, 38)), circle(64, 26, 10))
        return body, [(body, tint), (line(64, 40, 70, 12, 6), STEM), (ellipse(86, 22, 16, 8, -0.5), LEAF),
                      (ellipse(40, 58, 10, 14, 0.3), light)]
    if level == 7:  # груша: малый круг сверху, большой снизу
        body = union(circle(64, 44, 24), circle(64, 84, 36), polygon([(42, 48), (86, 48), (98, 80), (30, 80)]))
        return body, [(body, tint), (line(64, 22, 70, 6, 5), STEM), (ellipse(80, 14, 12, 6, -0.4), LEAF),
                      (ellipse(50, 78, 9, 14, 0.2), light)]
    if level == 8:  # манго: наклонная «фасолина» с румянцем
        body = minus(ellipse(64, 66, 50, 38, -0.5), circle(100, 34, 16))
        return body, [(body, tint), (ellipse(78, 82, 24, 16, -0.5), (0.95, 0.42, 0.25)),
                      (ellipse(46, 50, 14, 8, -0.5), light)]
    if level == 9:  # ананас: овал в сеточку и высокая корона
        body = ellipse(64, 80, 36, 42)
        grid = union(*([line(28 + i * 18, 40, 60 + i * 18, 124, 3) for i in range(-1, 4)] +
                       [line(100 - i * 18, 40, 68 - i * 18, 124, 3) for i in range(-1, 4)]))
        crown = polygon([(40, 44), (46, 14), (56, 34), (64, 2), (72, 34), (82, 14), (88, 44)])
        return union(body, crown), [(crown, LEAF), (body, tint), (lambda x, y, g=0: grid(x, y) and body(x, y), dark)]
    # 10 — арбуз: большой круг с полосами
    body = circle(64, 64, 58)
    stripes = union(*(ellipse(64 + dx, 64, 7, 58) for dx in (-38, -19, 0, 19, 38)))
    return body, [(body, tint), (lambda x, y, g=0: stripes(x, y) and body(x, y), shade(tint, 0.6)),
                  (ellipse(40, 38, 14, 9, -0.6), light)]


def draw_fruit(level, tint, path, silhouette_path):
    mask, layers = fruit_parts(level, tint)
    outline_mask = union(mask, *(s for s, _ in layers))
    c = Canvas(128, 128)
    c.fill(outline_mask, OUTLINE, grow=3.5)
    for shape, color in layers:
        c.fill(shape, color)
    # Бейдж ступени.
    c.fill(circle(108, 108, 17), OUTLINE)
    c.fill(circle(108, 108, 14.5), (1, 1, 1))
    c.fill(text_shape(str(level), 108, 108, 2.4 if level < 10 else 1.7), OUTLINE)
    c.save(path)

    s = Canvas(128, 128)
    s.fill(outline_mask, (0.22, 0.17, 0.14), grow=3.5)
    s.save(silhouette_path)


# ---------- общие преобразования ----------

def tr(shape, s, ox, oy):
    """Фигура, нарисованная в своих координатах, масштабом s и сдвигом (ox, oy)."""
    return lambda x, y, g=0: shape((x - ox) / s, (y - oy) / s, g / s)


def clip(a, b):
    return lambda x, y, g=0: a(x, y, g) and b(x, y, 0)


def fill_grad(canvas, shape, top, bottom, y0, y1, grow=0.0):
    """Вертикальный градиент: полосами по 4 пикселя (дёшево и без ступенек на глаз)."""
    step = 4
    for y in range(int(y0), int(y1) + 1, step):
        t = (y - y0) / max(1, (y1 - y0))
        band = (lambda yy: lambda x, yq, g=0: yy <= yq < yy + step and shape(x, yq, g))(y)
        canvas.fill(band, mixc(top, bottom, max(0, min(1, t))), grow=grow, bbox=(0, y - 1, canvas.w, y + step + 1))


# ---------- цеха v2 (холст 256): плашка, рисунок, звёзды в углу ----------

STATION_COLORS = {
    'garden': ((0.62, 0.86, 0.5), (0.36, 0.66, 0.3)),
    'store': ((0.98, 0.8, 0.55), (0.86, 0.56, 0.3)),
    'juice': ((1.0, 0.82, 0.45), (0.98, 0.55, 0.2)),
    'shop': ((1.0, 0.72, 0.72), (0.9, 0.42, 0.45)),
    'greenhouse': ((0.7, 0.92, 0.9), (0.36, 0.72, 0.7)),
}


def station_art(kind, level):
    """Рисунок цеха в квадрате 0…256 (рисуется в 0,78 масштаба внутри плашки). [(фигура, цвет)]."""
    L = max(1, level)
    out = []
    if kind == 'garden':
        out.append((ellipse(128, 222, 112, 26), (0.36, 0.6, 0.24)))
        trees = [(84, 132, 50), (176, 138, 46), (130, 108, 54)][:L]
        for tx, ty, r in trees:
            out.append((rect(tx - 9, ty + 20, tx + 9, 220, 4), (0.52, 0.32, 0.16)))
            out.append((circle(tx, ty, r), (0.26, 0.6, 0.24)))
            out.append((circle(tx - r * 0.3, ty - r * 0.3, r * 0.45), (0.36, 0.72, 0.3)))
            for k in range(4):
                a = 0.6 + k * 1.5
                out.append((circle(tx + r * 0.55 * math.cos(a), ty + r * 0.5 * math.sin(a), 8), (0.92, 0.2, 0.22)))
        fence = union(*([rect(x, 190, x + 10, 226, 3) for x in range(20, 240, 26)] + [rect(16, 200, 240, 208, 3)]))
        out.append((fence, (0.96, 0.86, 0.66)))
        return out
    if kind == 'store':
        out.append((ellipse(128, 226, 108, 18), (0.0, 0.0, 0.0)))
        body = rect(40, 100, 216, 222, 6)
        roof = polygon([(24, 108), (128, 34), (232, 108)])
        out += [(body, (0.82, 0.3, 0.24)), (roof, (0.55, 0.24, 0.18)),
                (rect(36, 100, 220, 110, 3), (0.98, 0.95, 0.88)),
                (rect(98, 140, 158, 222, 4), (0.98, 0.95, 0.88)),
                (rect(104, 146, 152, 222, 3), (0.62, 0.2, 0.16)),
                (line(106, 148, 150, 220, 5), (0.98, 0.95, 0.88)), (line(150, 148, 106, 220, 5), (0.98, 0.95, 0.88)),
                (circle(128, 74, 13), (0.98, 0.95, 0.88))]
        for x, y in [(42, 186), (178, 186), (178, 150)][:level]:
            out.append((rect(x, y, x + 38, y + 36, 4), (0.95, 0.72, 0.36)))
            out.append((rect(x + 4, y + 15, x + 34, y + 21, 2), (0.74, 0.5, 0.24)))
        return out
    if kind == 'juice':
        out.append((ellipse(128, 226, 104, 18), (0.0, 0.0, 0.0)))
        body = rect(44, 92, 212, 222, 12)
        out += [(rect(160, 40, 186, 96, 4), (0.55, 0.58, 0.66)), (body, (0.96, 0.92, 0.84)),
                (rect(36, 82, 220, 104, 8), (0.98, 0.55, 0.2))]
        for i in range(L):
            out.append((circle(176 + i * 14, 30 - i * 10, 12 + i * 3), (0.92, 0.94, 0.98)))
        glass = polygon([(96, 120), (160, 120), (152, 208), (104, 208)])
        top = 208 - 22 * (L + 0.6)
        out += [(glass, (0.86, 0.95, 1.0)), (clip(lambda x, y, g=0: y >= top, glass), (1.0, 0.6, 0.12)),
                (rect(92, 116, 164, 124, 3), (0.86, 0.95, 1.0)),
                (line(140, 100, 150, 150, 6), (0.95, 0.3, 0.3)),
                (circle(80, 140, 13), (1.0, 0.85, 0.2)), (circle(186, 166, 13), (0.45, 0.78, 0.3))]
        return out
    if kind == 'shop':
        out.append((ellipse(128, 226, 108, 18), (0.0, 0.0, 0.0)))
        body = rect(36, 96, 220, 222, 8)
        awning = polygon([(26, 70), (230, 70), (222, 116), (34, 116)])
        stripes = union(*(polygon([(26 + i * 41, 70), (47 + i * 41, 70), (51 + i * 41, 116), (34 + i * 41, 116)])
                          for i in range(5)))
        out += [(body, (0.98, 0.94, 0.86)), (awning, (0.98, 0.98, 0.98)), (clip(stripes, awning), (0.9, 0.3, 0.36)),
                (rect(54, 134, 202, 202, 6), (0.62, 0.84, 0.96)), (rect(54, 196, 202, 206, 3), (0.72, 0.48, 0.3)),
                (rect(96, 40, 160, 66, 6), (0.98, 0.86, 0.3))]
        colors = [(1.0, 0.85, 0.2), (0.92, 0.25, 0.25), (0.45, 0.78, 0.28), (1.0, 0.55, 0.1), (0.55, 0.3, 0.65)]
        spots = [(84, 180), (128, 180), (172, 180), (106, 156), (150, 156)][:2 + level]
        for (x, y), c in zip(spots, colors):
            out.append((circle(x, y, 16), c))
        return out
    # greenhouse — стеклянный купол с ростками
    out.append((ellipse(128, 226, 108, 18), (0.0, 0.0, 0.0)))
    dome = union(ellipse(128, 150, 96, 92), rect(32, 150, 224, 222, 6))
    dome = clip(dome, lambda x, y, g=0: y <= 222 + g)
    out += [(dome, (0.82, 0.95, 0.96)),
            (union(*([line(128 + dx, 58, 128 + dx * 1.15, 222, 5) for dx in (-60, -20, 20, 60)] +
                     [line(36, 150, 220, 150, 5), line(46, 104, 210, 104, 4)])), (0.6, 0.78, 0.82)),
            (rect(40, 196, 216, 222, 4), (0.55, 0.36, 0.2))]
    plants = [(84, 196), (128, 196), (172, 196)][:L]
    for x, y in plants:
        out.append((line(x, y, x, y - 44, 6), (0.3, 0.62, 0.24)))
        out.append((ellipse(x - 14, y - 30, 14, 7, 0.5), (0.36, 0.72, 0.3)))
        out.append((ellipse(x + 14, y - 40, 14, 7, -0.5), (0.36, 0.72, 0.3)))
        out.append((circle(x, y - 50, 9), (0.95, 0.45, 0.6)))
    return out


def draw_station_v2(kind, level, path):
    c = Canvas(256, 256)
    plate = rect(10, 10, 246, 246, 40)
    top, bottom = STATION_COLORS[kind]
    if level == 0:
        top, bottom = gray(top), gray(bottom)
    c.fill(plate, OUTLINE, grow=0)
    fill_grad(c, rect(16, 16, 240, 240, 34), top, bottom, 16, 240)
    c.fill(ellipse(128, 60, 96, 40), (1, 1, 1), alpha=0.18)
    art = station_art(kind, level)
    scale, ox, oy = 0.76, 128 - 128 * 0.76, 136 - 128 * 0.76
    shapes = [tr(s, scale, ox, oy) for s, _ in art]
    outline = union(*shapes[1:])
    c.fill(shapes[0], art[0][1], alpha=0.25)
    c.fill(outline, OUTLINE, grow=3.5, bbox=(14, 14, 242, 242))
    for s, (_, color) in zip(shapes[1:], art[1:]):
        c.fill(s, gray(color) if level == 0 else color, bbox=(14, 14, 242, 242))
    if level == 0:
        c.fill(rect(16, 16, 240, 240, 34), (0.12, 0.1, 0.08), alpha=0.3)
        lock = rect(98, 118, 158, 172, 10)
        shackle = minus(circle(128, 118, 24), circle(128, 118, 14))
        c.fill(union(lock, clip(shackle, lambda x, y, g=0: y <= 120)), OUTLINE, grow=3.5)
        c.fill(clip(shackle, lambda x, y, g=0: y <= 120), (0.95, 0.78, 0.25))
        c.fill(lock, (0.98, 0.8, 0.26))
        c.fill(union(circle(128, 140, 7), rect(125, 140, 131, 158, 2)), OUTLINE)
    # Звёзды уровня — в правом верхнем углу плашки, не на рисунке.
    for i in range(3):
        s = star(172 + i * 26, 38, 13, 6)
        c.fill(s, OUTLINE, grow=2.5)
        c.fill(s, (1.0, 0.82, 0.2) if i < level else (0.86, 0.82, 0.74))
    c.save(path)


# ---------- рука, червяк, ведро ----------

SKIN = (1.0, 0.84, 0.68)


def draw_hand(path):
    """Рука с указательным пальцем вверх; кончик пальца — в точке (60, 8) холста 128 (pivot в Unity)."""
    c = Canvas(128, 160)
    finger = rect(48, 6, 72, 80, 12)
    palm = rect(36, 62, 104, 128, 22)
    knuckles = union(rect(70, 58, 92, 92, 10), rect(86, 66, 108, 98, 10))
    thumb = ellipse(34, 96, 13, 26, -0.6)
    cuff = rect(40, 122, 104, 154, 8)
    hand = union(finger, palm, knuckles, thumb)
    c.fill(union(hand, cuff), OUTLINE, grow=4)
    c.fill(cuff, (0.3, 0.55, 0.85))
    c.fill(hand, SKIN)
    c.fill(union(line(74, 74, 88, 74, 3), line(88, 84, 104, 84, 3)), shade(SKIN, 0.78))
    c.fill(ellipse(60, 14, 7, 5), (1, 0.95, 0.92))
    c.save(path)


def draw_worm(path):
    c = Canvas(128, 128)
    pink, ring = (0.96, 0.56, 0.62), (0.82, 0.38, 0.46)
    segs = [(28, 84, 15), (46, 76, 17), (64, 74, 18), (82, 72, 19)]
    head = circle(100, 60, 23)
    body = union(head, *(circle(x, y, r) for x, y, r in segs))
    c.fill(body, OUTLINE, grow=3.5)
    for x, y, r in segs:
        c.fill(circle(x, y, r), pink)
        c.fill(clip(ellipse(x, y, 3, r), circle(x, y, r)), ring)
    c.fill(head, pink)
    c.fill(ellipse(94, 52, 6, 8), (1, 1, 1))
    c.fill(ellipse(110, 52, 6, 8), (1, 1, 1))
    c.fill(circle(95, 54, 3.2), OUTLINE)
    c.fill(circle(111, 54, 3.2), OUTLINE)
    c.fill(clip(minus(circle(102, 66, 9), circle(102, 62, 9)), lambda x, y, g=0: y > 64), OUTLINE)
    c.fill(ellipse(90, 66, 4, 3), (1.0, 0.45, 0.55))
    c.fill(ellipse(114, 66, 4, 3), (1.0, 0.45, 0.55))
    c.save(path)


def draw_bucket(path):
    c = Canvas(128, 128)
    body = polygon([(24, 40), (104, 40), (92, 120), (36, 120)])
    rim = ellipse(64, 40, 42, 12)
    handle = minus(ellipse(64, 40, 44, 34), ellipse(64, 40, 38, 28))
    handle = clip(handle, lambda x, y, g=0: y <= 40)
    c.fill(union(body, rim, handle), OUTLINE, grow=3.5)
    c.fill(handle, (0.55, 0.58, 0.64))
    fill_grad(c, body, (0.62, 0.76, 0.88), (0.38, 0.5, 0.64), 40, 120)
    c.fill(rim, (0.72, 0.84, 0.94))
    c.fill(ellipse(64, 41, 35, 8), (0.18, 0.22, 0.28))
    c.fill(rect(30, 74, 98, 84, 3), (0.32, 0.42, 0.55))
    c.fill(ellipse(40, 80, 4, 22), (1, 1, 1), alpha=0.35)
    c.save(path)


# ---------- фоны: бесшовные плитки 256 ----------

def wrap(shape, size=256):
    return lambda x, y, g=0: any(shape(x + dx, y + dy, g) for dx in (-size, 0, size) for dy in (-size, 0, size))



def draw_wood(c):
    """Тёплые доски: оттенок на каждом отрезке, объём поперёк доски, волнистые волокна, сучки, стыки с гвоздями.
    Всё периодично по 256 — плитка бесшовная."""
    tones = [(0.40, 0.25, 0.15), (0.36, 0.22, 0.13), (0.43, 0.27, 0.16), (0.38, 0.24, 0.14),
             (0.41, 0.26, 0.15), (0.35, 0.22, 0.13), (0.39, 0.25, 0.15), (0.42, 0.27, 0.17)]
    joints = [70, 190, 130, 20]
    gap = (0.16, 0.09, 0.05)
    c.fill(rect(-1, -1, 257, 257), gap)
    for i in range(4):
        x0 = i * 64
        j = joints[i]
        # Два отрезка доски между стыками (второй уходит через край плитки).
        for k, (y0, y1) in enumerate([(j, j + 128), (j + 128, j + 256)]):
            tone = tones[(i * 2 + k) % len(tones)]
            seg = wrap(rect(x0 + 2, y0 + 1, x0 + 62, y1 - 1, 3))
            c.fill(seg, tone)
            # Объём: светлее у левого края, темнее у правого.
            for strip, kk in ((0, 1.12), (8, 1.06), (46, 0.94), (54, 0.88)):
                c.fill(clip(seg, rect(x0 + 2 + strip, -300, x0 + 10 + strip, 600)), shade(tone, kk), alpha=0.7)
            # Волокна вдоль доски: волнистые линии с периодом 256.
            for g in range(5):
                gx = x0 + 9 + g * 11
                amp = 2.5 + (g * 7 + i * 3) % 4
                phase = (g * 1.7 + i * 2.3 + k)
                grain = (lambda gx, amp, phase: lambda x, y, gg=0:
                         abs(x - (gx + amp * math.sin(2 * math.pi * y / 128 + phase))) < 0.9)(gx, amp, phase)
                c.fill(clip(grain, seg), shade(tone, 0.8 if g % 2 else 1.18), alpha=0.55)
            # Сучок: тёмный овал с кольцами.
            if (i + k) % 3 == 0:
                ky = y0 + 40 + (i * 23) % 50
                kx = x0 + 22 + (i * 13) % 20
                for r, kk in ((11, 0.85), (8, 1.1), (5, 0.7), (2.5, 0.55)):
                    c.fill(wrap(ellipse(kx, ky, r * 0.8, r * 1.4)), shade(tone, kk), alpha=0.85)
            # Стык и два гвоздика.
            c.fill(wrap(rect(x0 + 2, y0 - 1, x0 + 62, y0 + 1)), gap)
            c.fill(wrap(rect(x0 + 2, y0 + 1, x0 + 62, y0 + 2)), shade(tone, 1.25), alpha=0.6)
            for nx in (x0 + 10, x0 + 54):
                c.fill(wrap(circle(nx, y0 + 7, 2.4)), (0.22, 0.2, 0.2))
                c.fill(wrap(circle(nx - 0.6, y0 + 6.4, 1.0)), (0.75, 0.72, 0.68))
        # Светлая фаска у левого края доски.
        c.fill(rect(x0 + 2, -1, x0 + 3, 257), shade(tones[i], 1.35), alpha=0.5)

def draw_background(kind, path):
    c = Canvas(256, 256)
    full = rect(-1, -1, 257, 257)
    if kind == 'wood':
        draw_wood(c)
    elif kind == 'cloth':
        c.fill(full, (0.95, 0.9, 0.82))
        for i in range(4):
            c.fill(rect(i * 64 + 16, -1, i * 64 + 48, 257), (0.84, 0.36, 0.36), alpha=0.55)
            c.fill(rect(-1, i * 64 + 16, 257, i * 64 + 48), (0.84, 0.36, 0.36), alpha=0.55)
    elif kind == 'meadow':
        c.fill(full, (0.38, 0.62, 0.3))
        import random
        rng = random.Random(5)
        for _ in range(26):
            x, y = rng.uniform(0, 256), rng.uniform(0, 256)
            c.fill(wrap(line(x, y, x + rng.uniform(-4, 4), y - 12, 3)), (0.3, 0.52, 0.24))
        # Цветы — иллюстрация владельца Art/Final/flower.png (без неё — простые ромашки).
        flower = os.path.join(ART, '..', '..', 'Final', 'flower.png')
        if os.path.exists(flower):
            sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
            from cut_background import load
            from fix_art import resize
            fw, fh, fpx = load(flower)
            for x, y, size in [(30, 40, 40), (150, 20, 34), (210, 120, 40), (90, 150, 34), (20, 210, 30), (170, 215, 36)]:
                sw, sh, spx = resize(fw, fh, fpx, size)
                c.paste(spx, sw, sh, x, y)
        else:
            for _ in range(9):
                x, y = rng.uniform(0, 256), rng.uniform(0, 256)
                for k in range(5):
                    ang = k * 2 * math.pi / 5
                    c.fill(wrap(circle(x + 5 * math.cos(ang), y + 5 * math.sin(ang), 4)), (1, 1, 1))
                c.fill(wrap(circle(x, y, 3)), (1.0, 0.8, 0.2))
    elif kind == 'mint':
        c.fill(full, (0.62, 0.84, 0.76))
        for x, y in [(32, 32), (160, 32), (96, 96), (224, 96), (32, 160), (160, 160), (96, 224), (224, 224)]:
            c.fill(wrap(circle(x, y, 14)), (0.94, 0.98, 0.96))
    elif kind == 'night':
        c.fill(full, (0.1, 0.12, 0.26))
        import random
        rng = random.Random(9)
        for _ in range(30):
            x, y = rng.uniform(0, 256), rng.uniform(0, 256)
            c.fill(wrap(circle(x, y, rng.uniform(1.2, 2.6))), (1.0, 0.96, 0.8), alpha=rng.uniform(0.5, 1))
        for x, y in [(60, 70), (190, 180)]:
            c.fill(wrap(star(x, y, 10, 4, 4)), (1.0, 0.92, 0.6))
        c.fill(wrap(minus(circle(200, 50, 20), circle(210, 42, 18))), (1.0, 0.95, 0.75))
    else:  # candy
        c.fill(full, (0.98, 0.84, 0.88))
        stripe = lambda x, y, g=0: ((x + y) % 64) < 22
        c.fill(stripe, (0.96, 0.6, 0.7))
    c.save(path)



# ---------- UI-кит (9-slice 128 px, бордюр 44) и иконки-заглушки ----------

def bevel_button(path, top, bottom, lip, outline, size=128, radius=34, lip_h=10):
    c = Canvas(size, size)
    body = rect(4, 4, size - 4, size - 4, radius)
    c.fill(body, outline, grow=0)
    c.fill(rect(8, 8, size - 8, size - 8, radius - 4), lip)
    face = rect(8, 8, size - 8, size - 8 - lip_h, radius - 4)
    fill_grad(c, face, top, bottom, 8, size - 8 - lip_h)
    c.fill(clip(rect(14, 12, size - 14, 30, 12), face), (1, 1, 1), alpha=0.28)
    c.save(path)


def panel_wood(path):
    c = Canvas(128, 128)
    c.fill(rect(2, 2, 126, 126, 34), (0.24, 0.13, 0.07))
    inner = rect(8, 8, 120, 120, 28)
    fill_grad(c, inner, (0.66, 0.43, 0.24), (0.52, 0.32, 0.17), 8, 120)
    c.fill(minus(rect(8, 8, 120, 120, 28), rect(12, 12, 116, 116, 24)), (0.8, 0.58, 0.35), alpha=0.6)
    c.save(path)


def board_frame(path):
    """Рамка поля: деревянный бортик и тёмное дно — промежутки между клетками читаются как швы."""
    c = Canvas(128, 128)
    c.fill(rect(2, 2, 126, 126, 30), (0.2, 0.11, 0.06))
    fill_grad(c, rect(7, 7, 121, 121, 26), (0.7, 0.46, 0.26), (0.52, 0.32, 0.17), 7, 121)
    c.fill(minus(rect(7, 7, 121, 121, 26), rect(11, 11, 117, 117, 22)), (0.85, 0.62, 0.38), alpha=0.6)
    c.fill(rect(30, 30, 98, 98, 10), (0.2, 0.11, 0.06))
    c.fill(rect(33, 33, 95, 95, 8), (0.27, 0.16, 0.09))
    c.save(path)


def card_cream(path):
    c = Canvas(128, 128)
    c.fill(rect(4, 6, 124, 126, 30), (0.66, 0.5, 0.33), alpha=0.6)
    c.fill(rect(4, 4, 124, 120, 30), (0.84, 0.72, 0.55))
    fill_grad(c, rect(8, 8, 120, 116, 26), (1.0, 0.97, 0.9), (0.97, 0.91, 0.8), 8, 116)
    c.save(path)


def pill_dark(path):
    c = Canvas(128, 128)
    c.fill(rect(4, 4, 124, 124, 40), (0.18, 0.1, 0.05))
    fill_grad(c, rect(9, 9, 119, 119, 35), (0.46, 0.29, 0.16), (0.34, 0.2, 0.1), 9, 119)
    c.fill(clip(rect(14, 12, 114, 26, 10), rect(9, 9, 119, 119, 35)), (1, 1, 1), alpha=0.15)
    c.save(path)


def ribbon(path):
    c = Canvas(128, 128)
    c.fill(rect(2, 14, 126, 114, 22), (0.24, 0.13, 0.07))
    fill_grad(c, rect(7, 19, 121, 109, 18), (0.74, 0.48, 0.25), (0.56, 0.34, 0.17), 19, 109)
    c.fill(rect(7, 60, 121, 63), (0.48, 0.29, 0.14), alpha=0.5)
    c.fill(clip(rect(12, 22, 116, 34, 8), rect(7, 19, 121, 109, 18)), (1, 0.9, 0.7), alpha=0.35)
    c.save(path)


def toggle(path, on):
    c = Canvas(200, 104)
    track = rect(4, 6, 196, 98, 46)
    c.fill(track, OUTLINE if on else (0.4, 0.36, 0.32))
    fill_grad(c, rect(9, 11, 191, 93, 41), (0.5, 0.82, 0.3) if on else (0.78, 0.74, 0.7),
              (0.32, 0.64, 0.18) if on else (0.66, 0.62, 0.58), 11, 93)
    kx = 146 if on else 54
    c.fill(circle(kx, 52, 38), (0.2, 0.2, 0.2), alpha=0.25)
    c.fill(circle(kx, 50, 36), (1, 1, 1))
    c.fill(circle(kx, 50, 30), (0.95, 0.95, 0.95))
    c.save(path)


def icon(path, draw):
    c = Canvas(256, 256)
    draw(c)
    c.save(path)


WHITE = (1, 1, 1)
GOLD = (1.0, 0.8, 0.2)
GOLD_D = (0.85, 0.55, 0.1)
DARK = (0.36, 0.22, 0.12)


def i_coin(c):
    c.fill(circle(128, 132, 104), (0.6, 0.38, 0.05))
    c.fill(circle(128, 124, 104), GOLD_D)
    c.fill(circle(128, 120, 96), GOLD)
    c.fill(circle(128, 120, 74), (0.96, 0.7, 0.15))
    leaf = ellipse(146, 104, 30, 16, -0.7)
    c.fill(leaf, (0.98, 0.9, 0.5), grow=0)
    c.fill(circle(116, 132, 30), (0.98, 0.9, 0.5))
    c.fill(ellipse(96, 84, 26, 14, -0.6), (1, 1, 1), alpha=0.45)


def i_star(c):
    s = star(128, 134, 112, 50)
    c.fill(s, GOLD_D, grow=8)
    c.fill(s, GOLD)
    c.fill(clip(star(128, 134, 112, 50), lambda x, y, g=0: y < 120), (1, 0.9, 0.45))


def i_gear(c):
    parts = [circle(128, 128, 76)]
    for k in range(8):
        a = k * math.pi / 4
        cx, cy = 128 + 92 * math.cos(a), 128 + 92 * math.sin(a)
        parts.append(circle(cx, cy, 22))
    gear = minus(union(*parts), circle(128, 128, 32))
    c.fill(gear, OUTLINE, grow=6)
    c.fill(gear, (0.86, 0.86, 0.84))
    c.fill(minus(circle(128, 128, 52), circle(128, 128, 32)), (0.7, 0.7, 0.68))


def i_note(c):
    shape = union(ellipse(84, 186, 40, 30, -0.4), ellipse(186, 160, 40, 30, -0.4),
                  rect(112, 50, 128, 184, 4), rect(214, 26, 230, 158, 4),
                  polygon([(112, 50), (230, 26), (230, 66), (112, 90)]))
    c.fill(shape, OUTLINE, grow=6)
    c.fill(shape, DARK)


def i_speaker(c):
    body = union(rect(30, 92, 92, 164, 8), polygon([(86, 96), (150, 40), (150, 216), (86, 160)]))
    waves = union(minus(circle(150, 128, 64), circle(150, 128, 50)), minus(circle(150, 128, 98), circle(150, 128, 84)))
    waves = clip(waves, lambda x, y, g=0: x > 168 and abs(y - 128) < (x - 150) * 1.0)
    c.fill(union(body, waves), OUTLINE, grow=6)
    c.fill(body, DARK)
    c.fill(waves, DARK)


def i_phone(c):
    phone = rect(84, 28, 172, 228, 18)
    c.fill(phone, OUTLINE, grow=6)
    c.fill(phone, DARK)
    c.fill(rect(96, 48, 160, 196, 6), (0.75, 0.88, 0.96))
    for sx in (-1, 1):
        for k in range(2):
            x = 128 + sx * (66 + k * 22)
            c.fill(line(x, 96, x, 160, 8), DARK)


def i_globe(c):
    g = circle(128, 128, 100)
    c.fill(g, OUTLINE, grow=6)
    c.fill(g, (0.4, 0.7, 0.95))
    lines = union(line(28, 128, 228, 128, 8), line(128, 28, 128, 228, 8),
                  minus(ellipse(128, 128, 48, 100), ellipse(128, 128, 40, 92)),
                  line(46, 80, 210, 80, 7), line(46, 176, 210, 176, 7))
    c.fill(clip(lines, g), (0.2, 0.42, 0.7))


def i_gift(c):
    box = rect(44, 116, 212, 228, 10)
    lid = rect(32, 80, 224, 124, 10)
    c.fill(union(box, lid, ellipse(98, 64, 40, 24, 0.5), ellipse(158, 64, 40, 24, -0.5)), OUTLINE, grow=6)
    c.fill(box, (0.92, 0.3, 0.3))
    c.fill(lid, (0.98, 0.4, 0.38))
    c.fill(union(rect(112, 80, 144, 228), ellipse(98, 64, 34, 18, 0.5), ellipse(158, 64, 34, 18, -0.5)), GOLD)


def i_cards(c):
    for k, (dx, ang, col) in enumerate(((-30, -0.25, (0.95, 0.85, 0.6)), (24, 0.2, (1.0, 0.97, 0.9)))):
        card = tr(rect(-62, -88, 62, 88, 14), 1, 128 + dx, 128)
        c.fill(card, OUTLINE, grow=6)
        c.fill(card, col)
    berry = union(ellipse(152, 120, 34, 26), polygon([(118, 124), (186, 124), (152, 176)]))
    c.fill(berry, (0.9, 0.2, 0.25))
    c.fill(star(152, 96, 18, 8, 6), (0.3, 0.62, 0.24))


def i_picture(c):
    frame = rect(28, 52, 228, 204, 14)
    c.fill(frame, OUTLINE, grow=6)
    c.fill(frame, (0.98, 0.94, 0.84))
    sky = rect(44, 68, 212, 188, 6)
    c.fill(sky, (0.62, 0.84, 0.98))
    c.fill(clip(polygon([(44, 188), (110, 110), (160, 188)]), sky), (0.36, 0.66, 0.3))
    c.fill(clip(polygon([(110, 188), (172, 124), (230, 188)]), sky), (0.28, 0.56, 0.24))
    c.fill(circle(176, 98, 16), GOLD)


def i_ad(c):
    screen = rect(30, 56, 226, 196, 18)
    c.fill(screen, OUTLINE, grow=6)
    c.fill(screen, (0.98, 0.96, 0.9))
    c.fill(polygon([(108, 92), (108, 160), (166, 126)]), (0.95, 0.55, 0.15))


def i_play(c):
    tri = polygon([(70, 40), (70, 216), (212, 128)])
    c.fill(tri, (0.18, 0.4, 0.1), grow=8)
    c.fill(tri, WHITE)


def i_pause(c):
    bars = union(rect(64, 44, 112, 212, 14), rect(144, 44, 192, 212, 14))
    c.fill(bars, WHITE)


def i_close(c):
    x = union(line(64, 64, 192, 192, 40), line(192, 64, 64, 192, 40))
    c.fill(x, WHITE)


def i_back(c):
    arrow = union(polygon([(36, 128), (110, 60), (110, 196)]), rect(100, 106, 220, 150, 10))
    c.fill(arrow, WHITE)


def i_info(c):
    g = circle(128, 128, 100)
    c.fill(g, OUTLINE, grow=6)
    c.fill(g, (0.98, 0.94, 0.84))
    c.fill(union(circle(128, 76, 16), rect(114, 104, 142, 192, 8)), DARK)


def i_lock(c):
    body = rect(64, 116, 192, 224, 18)
    shackle = clip(minus(circle(128, 116, 52), circle(128, 116, 32)), lambda x, y, g=0: y <= 118)
    c.fill(union(body, shackle), OUTLINE, grow=8)
    c.fill(shackle, (0.95, 0.78, 0.25))
    c.fill(body, (0.98, 0.8, 0.26))
    c.fill(union(circle(128, 158, 14), rect(122, 158, 134, 196, 4)), OUTLINE)


def i_up(c):
    g = circle(128, 128, 104)
    c.fill(g, (0.18, 0.4, 0.1), grow=4)
    c.fill(g, (0.4, 0.75, 0.25))
    c.fill(union(polygon([(128, 52), (196, 128), (60, 128)]), rect(104, 120, 152, 196, 8)), WHITE)


ICONS = {
    'icon_coin': i_coin, 'icon_star': i_star, 'icon_settings': i_gear, 'icon_music': i_note,
    'icon_sound': i_speaker, 'icon_vibration': i_phone, 'icon_language': i_globe, 'icon_gift': i_gift,
    'icon_collection': i_cards, 'icon_backgrounds': i_picture, 'icon_ad': i_ad, 'icon_play': i_play,
    'icon_pause': i_pause, 'icon_close': i_close, 'icon_back': i_back, 'icon_info': i_info,
    'icon_lock': i_lock, 'icon_up': i_up,
}


def draw_kit():
    d = os.path.join(ART, 'UI')
    panel_wood(os.path.join(d, 'kit_panel_wood.png'))
    card_cream(os.path.join(d, 'kit_card_cream.png'))
    board_frame(os.path.join(d, 'kit_board_frame.png'))
    pill_dark(os.path.join(d, 'kit_pill_dark.png'))
    ribbon(os.path.join(d, 'kit_ribbon.png'))
    bevel_button(os.path.join(d, 'kit_btn_green.png'), (0.58, 0.86, 0.32), (0.36, 0.68, 0.2), (0.22, 0.5, 0.12), (0.14, 0.3, 0.07))
    bevel_button(os.path.join(d, 'kit_btn_brown.png'), (0.66, 0.45, 0.27), (0.52, 0.33, 0.19), (0.36, 0.22, 0.12), (0.22, 0.13, 0.07))
    bevel_button(os.path.join(d, 'kit_btn_orange.png'), (1.0, 0.76, 0.32), (0.96, 0.56, 0.16), (0.76, 0.38, 0.08), (0.42, 0.2, 0.05))
    bevel_button(os.path.join(d, 'kit_btn_gray.png'), (0.78, 0.76, 0.72), (0.64, 0.62, 0.58), (0.48, 0.46, 0.42), (0.3, 0.28, 0.26))
    toggle(os.path.join(d, 'kit_toggle_on.png'), True)
    toggle(os.path.join(d, 'kit_toggle_off.png'), False)
    for name, fn in ICONS.items():
        icon(os.path.join(d, name + '.png'), fn)
        print(name, flush=True)

FRUITS = [
    ('Fruit_01_Cherry', (0.62, 0.05, 0.15)), ('Fruit_02_Strawberry', (0.93, 0.2, 0.25)),
    ('Fruit_03_Plum', (0.5, 0.25, 0.6)), ('Fruit_04_Lemon', (1.0, 0.9, 0.25)),
    ('Fruit_05_Orange', (1.0, 0.55, 0.1)), ('Fruit_06_Apple', (0.45, 0.8, 0.25)),
    ('Fruit_07_Pear', (0.75, 0.88, 0.4)), ('Fruit_08_Mango', (1.0, 0.72, 0.2)),
    ('Fruit_09_Pineapple', (0.85, 0.65, 0.25)), ('Fruit_10_Watermelon', (0.15, 0.55, 0.25)),
]
STATIONS = ['garden', 'store', 'juice', 'shop', 'greenhouse']
BACKGROUNDS = ['wood', 'cloth', 'meadow', 'mint', 'night', 'candy']

if __name__ == '__main__':
    parts = set(sys.argv[1:]) or {'fruits', 'stations', 'ui', 'backgrounds', 'kit'}
    if 'fruits' in parts:
        for i, (name, tint) in enumerate(FRUITS):
            draw_fruit(i + 1, tint, os.path.join(ART, 'Fruits', name + '.png'),
                       os.path.join(ART, 'Fruits', name + '_Silhouette.png'))
    if 'stations' in parts:
        for kind in STATIONS:
            for level in range(4):
                draw_station_v2(kind, level, os.path.join(ART, 'Factory', f'Station_{kind}_{level}.png'))
            print(kind, flush=True)
    if 'ui' in parts:
        draw_hand(os.path.join(ART, 'UI', 'Hand.png'))
        draw_worm(os.path.join(ART, 'Pests', 'Worm.png'))
        draw_bucket(os.path.join(ART, 'Pests', 'Bucket.png'))
    if 'kit' in parts:
        draw_kit()
    # backgrounds — все фоны; можно и по одному: python -I Tools/gen_sprites.py meadow
    for kind in BACKGROUNDS:
        if 'backgrounds' in parts or kind in parts:
            draw_background(kind, os.path.join(ART, 'Backgrounds', f'Bg_{kind}.png'))
    print('ok')
