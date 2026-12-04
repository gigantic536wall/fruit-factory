"""Чистит прозрачность у картинки из ArtInbox, обрезает пустые поля, уменьшает и сохраняет под нужным именем.

Запуск: python -I Tools/fix_art.py <исходник.png> <имя.png> [ширина] — оригинал уходит в ArtInbox/_original.
Исходники часто оставляют в «прозрачном» фоне пиксели с альфой 1–15 (часто ядовито-зелёные от хромакея — в игре это
ореол), а непрозрачное рисуют с альфой 250. Здесь: альфа < 16 → 0, альфа ≥ 240 → 255, полупрозрачная кромка
цвета хромакея #00FF00 убирается, размеры добиваются до кратных 4. Ширина — уменьшение с усреднением по площади
(с учётом альфы), высота по пропорции.
"""
import os
import shutil
import sys

from cut_background import INBOX, load, save

MARGIN = 8


def is_chroma(p):
    r, g, b = p[0], p[1], p[2]
    return g > 150 and g - max(r, b) > 100


def clean(px):
    for p in px:
        a = p[3]
        if a < 16 or (a < 160 and is_chroma(p)):
            p[0] = p[1] = p[2] = p[3] = 0
        elif a >= 240:
            p[3] = 255


def trim(w, h, px):
    xs = [i % w for i, p in enumerate(px) if p[3]]
    ys = [i // w for i, p in enumerate(px) if p[3]]
    x0, y0 = max(0, min(xs) - MARGIN), max(0, min(ys) - MARGIN)
    x1, y1 = min(w, max(xs) + 1 + MARGIN), min(h, max(ys) + 1 + MARGIN)
    out = [px[y * w + x] for y in range(y0, y1) for x in range(x0, x1)]
    return x1 - x0, y1 - y0, out


def pad4(w, h, px):
    """Прозрачные поля справа и снизу до размеров, кратных 4: иначе Unity не сжимает текстуру (DXT/Crunch)."""
    nw, nh = (w + 3) // 4 * 4, (h + 3) // 4 * 4
    out = []
    for y in range(nh):
        out.extend(px[y * w:(y + 1) * w] if y < h else [])
        out.extend([0, 0, 0, 0] for _ in range(nw - (w if y < h else 0)))
    return nw, nh, out


def resize(w, h, px, nw):
    """Усреднение по площади: каждый новый пиксель — среднее покрытых им старых, цвет взвешен альфой."""
    nh = max(1, round(h * nw / w))
    sx, sy = w / nw, h / nh
    out = []
    for ny in range(nh):
        fy0, fy1 = ny * sy, (ny + 1) * sy
        for nx in range(nw):
            fx0, fx1 = nx * sx, (nx + 1) * sx
            r = g = b = a = area = 0.0
            for y in range(int(fy0), min(h, int(fy1 + 0.999))):
                wy = min(fy1, y + 1) - max(fy0, y)
                row = y * w
                for x in range(int(fx0), min(w, int(fx1 + 0.999))):
                    k = wy * (min(fx1, x + 1) - max(fx0, x))
                    p = px[row + x]
                    pa = p[3] * k
                    r += p[0] * pa
                    g += p[1] * pa
                    b += p[2] * pa
                    a += pa
                    area += k
            if a <= 0:
                out.append([0, 0, 0, 0])
            else:
                out.append([round(r / a), round(g / a), round(b / a), min(255, round(a / area))])
    return nw, nh, out


if __name__ == '__main__':
    source, target = sys.argv[1], sys.argv[2]
    width = int(sys.argv[3]) if len(sys.argv) > 3 else 0
    path = os.path.join(INBOX, source)
    w, h, px = load(path)
    clean(px)
    w, h, px = trim(w, h, px)
    if width and width < w:
        w, h, px = resize(w, h, px, width)
        clean(px)
    w, h, px = pad4(w, h, px)
    backup = os.path.join(INBOX, '_original')
    os.makedirs(backup, exist_ok=True)
    if not os.path.exists(os.path.join(backup, source)):
        shutil.copy(path, os.path.join(backup, source))
    save(os.path.join(INBOX, target), w, h, px)
    if source != target:
        os.remove(path)
    print(target, f'{w}x{h}', flush=True)
