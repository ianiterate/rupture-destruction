"""Makes the few sounds the showcase has no recording of. Usage: make.py FOLDER"""
import math, random, struct, sys, wave

RATE = 44100
random.seed(11)

def save(name, data, top=0.9):
    peak = max(1e-9, max(abs(v) for v in data))
    with wave.open(f"{sys.argv[1]}/{name}.wav", "wb") as f:
        f.setnchannels(1); f.setsampwidth(2); f.setframerate(RATE)
        f.writeframes(b"".join(struct.pack("<h", int(v / peak * top * 32767)) for v in data))

def noise(n): return [random.uniform(-1, 1) for _ in range(n)]

def low(data, cut):
    """One pole low pass; cut is a number or a function of the time in s."""
    y, out = 0.0, []
    for i, v in enumerate(data):
        c = cut(i / RATE) if callable(cut) else cut
        a = 1 - math.exp(-2 * math.pi * c / RATE)
        y += a * (v - y); out.append(y)
    return out

def high(data, cut): return [v - l for v, l in zip(data, low(data, cut))]

def looped(data, fade):
    """The end runs into the start."""
    n = int(fade * RATE); body = data[:-n]; tail = data[-n:]
    for i in range(n):
        s = i / n
        body[i] = body[i] * math.sqrt(s) + tail[i] * math.sqrt(1 - s)
    return body

def drift(n, slow, depth):
    """A slow random swing round 1."""
    r = low(low(noise(n), slow), slow); p = max(abs(v) for v in r)
    return [1 + depth * v / p for v in r]

def rifle():
    n = int(0.9 * RATE)
    crack = low(noise(n), lambda t: 9000 * math.exp(-t * 26) + 260)
    tail = low(noise(n), 900)
    out = []
    for i in range(n):
        t = i / RATE
        thump = math.sin(2 * math.pi * (46 * t + 95 / 30 * (1 - math.exp(-30 * t)))) * math.exp(-t * 17)
        out.append(math.tanh(3.2 * (crack[i] * math.exp(-t * 30) * 1.5 + 0.75 * thump + tail[i] * math.exp(-t * 6.5) * 0.35)))
    return out

def fire():
    n = int(4.4 * RATE)
    roar = low(low(noise(n), 420), 700); swing = drift(n, 5, 0.5)
    out = [r * s * 5 for r, s in zip(roar, swing)]
    for _ in range(150):                    # it crackles
        at, loud, pitch = random.randrange(n - 900), random.uniform(0.1, 0.55) ** 1.5, random.uniform(900, 4200)
        for k in range(800): out[at + k] += loud * math.exp(-k / 70) * math.sin(k * pitch * 2 * math.pi / RATE + k * k * 1e-5) * random.uniform(0.3, 1)
    return looped(out, 0.4)

def wind():
    n = int(6.6 * RATE)
    swing = drift(n, 1.1, 0.6)
    body = low(low(noise(n), lambda t: 330 + 160 * math.sin(t * 1.9)), 900)
    hiss = high(low(noise(n), 3600), 1500)
    return looped([b * s * 6 + h * s * s * 0.12 for b, h, s in zip(body, hiss, swing)], 0.6)

def hall():
    """What a large empty hall sounds like: air in ducts and a far hum of the mains."""
    n = int(8.8 * RATE)
    air = low(low(noise(n), 210), 260); swing = drift(n, 0.5, 0.25)
    hum = lambda t: 0.05 * math.sin(2 * math.pi * 50 * t) + 0.035 * math.sin(2 * math.pi * 100 * t) + 0.012 * math.sin(2 * math.pi * 150 * t)
    return looped([a * s * 5 + hum(i / RATE) for i, (a, s) in enumerate(zip(air, swing))], 0.8)

def rewind():
    n = int(2.4 * RATE)
    tape = high(low(noise(n), 5200), 700)
    return looped([v * (0.55 + 0.45 * math.sin(2 * math.pi * 21 * i / RATE)) + 0.12 * math.sin(2 * math.pi * 21 * 40 * i / RATE + 3 * math.sin(2 * math.pi * 7 * i / RATE)) for i, v in enumerate(tape)], 0.3)

def tick(length, pitch, sharp, body):
    n = int(length * RATE); hiss = low(noise(n), 6000)
    return [math.exp(-i / RATE * sharp) * math.sin(2 * math.pi * pitch * i / RATE) * body + hiss[i] * math.exp(-i / RATE * sharp * 3) * 0.5 for i in range(n)]

def shot(seconds, crack, dies, body, low_pitch, tail_loud):
    """A larger gun than the rifle: less crack, more air."""
    n = int(seconds * RATE)
    air = low(noise(n), lambda t: crack * math.exp(-t * 18) + 170); far = low(low(noise(n), 620), 900)
    out = []
    for i in range(n):
        t = i / RATE
        thump = math.sin(2 * math.pi * (low_pitch * t + body / 22 * (1 - math.exp(-22 * t)))) * math.exp(-t * dies * 0.5)
        out.append(math.tanh(3.4 * (air[i] * math.exp(-t * dies) * 1.4 + 0.95 * thump + far[i] * math.exp(-t * 3.6) * tail_loud)) * min(1, (n - i) / 2000))
    return out

def dent():
    """A bullet on sheet steel: a slap, and a few tones that do not fit each other."""
    n = int(0.8 * RATE); slap = low(noise(n), 7000)
    tones = [(612, 0.4, 14), (1387, 0.3, 17), (2351, 0.22, 21), (3713, 0.14, 26), (5480, 0.07, 33)]
    return [slap[i] * math.exp(-i / RATE * 90) * 0.9 + sum(l * math.sin(2 * math.pi * p * i / RATE) * math.exp(-i / RATE * d) for p, l, d in tones) for i in range(n)]

def step():
    """A boot on concrete: the heel, then the sole."""
    n = int(0.22 * RATE); grit = high(low(noise(n), 3200), 260); thud = low(noise(n), 190)
    part = lambda t, at, dies: math.exp(-(t - at) * dies) if t >= at else 0.0
    return [grit[i] * (0.5 * part(i / RATE, 0, 95) + 0.3 * part(i / RATE, 0.055, 60)) + thud[i] * 2.6 * part(i / RATE, 0, 45) for i in range(n)]

save("rifle", rifle()); save("fire_loop", fire(), 0.7); save("wind_loop", wind(), 0.7); save("hall_loop", hall(), 0.5); save("rewind_loop", rewind(), 0.5)
save("over", tick(0.05, 1900, 130, 0.5), 0.35); save("press", tick(0.14, 420, 46, 1.0), 0.7)
save("cannon", shot(1.4, 5200, 15, 130, 34, 0.75)); save("grenade", shot(0.5, 1500, 24, 150, 62, 0.12), 0.7); save("dent", dent(), 0.6); save("step", step(), 0.4)
