"""Процедурные звуки greybox для Фруктовой фабрики (Ф9): SFX и музыкальный луп, моно 22 050 Гц, 16 бит.

Запуск: python -I Tools/gen_audio.py — пишет WAV в Assets/_Project/Audio. Только стандартная библиотека.
Финальный звук можно заменить файлами с теми же именами: AudioConfig ссылается на ассеты, а не на код.
"""
import math
import os
import random
import struct
import wave

RATE = 22050
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Assets', '_Project', 'Audio')


def write(path, samples):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    peak = max(1e-9, max(abs(s) for s in samples))
    gain = 0.89 / peak
    with wave.open(path, 'wb') as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(RATE)
        w.writeframes(b''.join(struct.pack('<h', int(max(-1, min(1, s * gain)) * 32767)) for s in samples))


def env(t, attack, decay):
    """Быстрая атака и экспоненциальный спад."""
    if t < attack:
        return t / attack
    return math.exp(-(t - attack) / decay)


def tone(freq, dur, attack=0.004, decay=0.08, harmonics=(1.0, 0.3, 0.1), glide=0.0):
    out = []
    phase = [0.0] * len(harmonics)
    for i in range(int(dur * RATE)):
        t = i / RATE
        f = freq * (1 + glide * t / dur)
        s = 0.0
        for k, a in enumerate(harmonics):
            phase[k] += 2 * math.pi * f * (k + 1) / RATE
            s += a * math.sin(phase[k])
        out.append(s * env(t, attack, decay))
    return out


def mix(*parts, offsets=None):
    offsets = offsets or [0.0] * len(parts)
    length = max(int(o * RATE) + len(p) for p, o in zip(parts, offsets))
    out = [0.0] * length
    for p, o in zip(parts, offsets):
        start = int(o * RATE)
        for i, s in enumerate(p):
            out[start + i] += s
    return out


def noise(dur, decay, seed, lowpass=0.2):
    rng = random.Random(seed)
    out, prev = [], 0.0
    for i in range(int(dur * RATE)):
        prev += lowpass * (rng.uniform(-1, 1) - prev)
        out.append(prev * env(i / RATE, 0.002, decay))
    return out


def sfx():
    d = os.path.join(ROOT, 'Sfx')
    # Тап по ящику: деревянный стук.
    write(os.path.join(d, 'sfx_crate.wav'), mix(noise(0.09, 0.025, 1, 0.35), tone(180, 0.09, decay=0.03, harmonics=(1, 0.5))))
    # Фрукт выпал: короткий «поп» вверх.
    write(os.path.join(d, 'sfx_spawn.wav'), tone(520, 0.12, decay=0.04, harmonics=(1, 0.2), glide=0.6))
    # Слияние: мягкий колокольчик (высоту по уровню меняет AudioManager).
    write(os.path.join(d, 'sfx_merge.wav'), mix(tone(660, 0.35, decay=0.12, harmonics=(1, 0.4, 0.15, 0.05)),
                                                tone(990, 0.3, decay=0.08, harmonics=(0.5, 0.1)), offsets=[0, 0.02]))
    # Финальный фрукт: аккорд.
    write(os.path.join(d, 'sfx_top_merge.wav'), mix(*(tone(f, 0.7, decay=0.25) for f in (523, 659, 784, 1047)),
                                                    offsets=[0, 0.05, 0.1, 0.15]))
    # Фрукт улетел в заказ: свист вверх.
    write(os.path.join(d, 'sfx_deliver.wav'), mix(noise(0.18, 0.08, 2, 0.5), tone(700, 0.18, decay=0.07, glide=0.8)))
    # Заказ закрыт: монетка.
    write(os.path.join(d, 'sfx_coin.wav'), mix(tone(1319, 0.12, decay=0.05), tone(1760, 0.25, decay=0.1), offsets=[0, 0.07]))
    # Победа: восходящее арпеджио.
    write(os.path.join(d, 'sfx_win.wav'), mix(*(tone(f, 0.5, decay=0.18) for f in (523, 659, 784, 1047, 1319)),
                                              offsets=[0, 0.1, 0.2, 0.3, 0.42]))
    # Ходы кончились: два нисходящих тона.
    write(os.path.join(d, 'sfx_lose.wav'), mix(tone(392, 0.35, decay=0.15, glide=-0.1), tone(311, 0.5, decay=0.2, glide=-0.15),
                                               offsets=[0, 0.22]))
    # Кнопка: щелчок.
    write(os.path.join(d, 'sfx_click.wav'), mix(noise(0.03, 0.008, 3, 0.6), tone(900, 0.04, decay=0.012)))
    # Улучшение цеха: искры.
    write(os.path.join(d, 'sfx_upgrade.wav'), mix(*(tone(f, 0.35, decay=0.12) for f in (784, 988, 1175, 1568)),
                                                  offsets=[0, 0.06, 0.12, 0.18]))
    # Новый фрукт в коллекции: яркий колокольчик.
    write(os.path.join(d, 'sfx_new_fruit.wav'), mix(tone(1047, 0.6, decay=0.22, harmonics=(1, 0.5, 0.25)),
                                                    tone(1568, 0.5, decay=0.18), offsets=[0, 0.08]))
    # Нельзя: глухой «бум».
    write(os.path.join(d, 'sfx_deny.wav'), tone(150, 0.15, decay=0.06, harmonics=(1, 0.6, 0.3)))


def music():
    """16 тактов 4/4, 100 BPM, I–vi–IV–V в до мажоре: мягкий пэд + щипковая мелодия; бесшовный луп."""
    bpm, bars = 100, 8
    beat = 60.0 / bpm
    length = int(bars * 4 * beat * RATE)
    out = [0.0] * length
    chords = [(261.6, 329.6, 392.0), (220.0, 261.6, 329.6), (174.6, 220.0, 261.6), (196.0, 246.9, 293.7)]
    melody = [659, 784, 880, 784, 659, 587, 523, 587, 523, 659, 698, 659, 587, 523, 494, 523]
    rng = random.Random(7)
    for bar in range(bars):
        chord = chords[bar % 4]
        start = int(bar * 4 * beat * RATE)
        dur = int(4 * beat * RATE)
        for f in chord:
            ph = rng.uniform(0, 6.28)
            for i in range(dur):
                t = i / RATE
                fade = min(1.0, t / 0.3, (4 * beat - t) / 0.3)
                out[start + i] += 0.11 * fade * (math.sin(2 * math.pi * f / 2 * t + ph) + 0.3 * math.sin(2 * math.pi * f * t))
        for step in range(2):
            note = melody[(bar * 2 + step) % len(melody)]
            n0 = start + int(step * 2 * beat * RATE)
            pluck = tone(note, 1.4 * beat, decay=0.35, harmonics=(1, 0.25, 0.08))
            for i, s in enumerate(pluck):
                if n0 + i < length:
                    out[n0 + i] += 0.35 * s
    write(os.path.join(ROOT, 'Music', 'music_loop.wav'), out)


if __name__ == '__main__':
    sfx()
    music()
    print('ok')
