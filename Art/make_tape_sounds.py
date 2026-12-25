"""Makes the television and tape deck sounds for the menus: python Art/make_tape_sounds.py
Everything is computed here, so no outside sounds are used. Needs numpy."""
import os, wave
import numpy as np
R = 48000
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "Resources", "Sfx")
rng = np.random.default_rng(80)
# How the race display comes on: seconds, brightness. The same table is in Tube.cs (Flick), so the buzz fits the flicker.
FLICK = [(0, 0), (.05, .9), (.09, .15), (.16, .55), (.20, .1), (.30, 1), (.34, .4), (.42, .85), (.50, .6), (.62, .95), (.70, .8), (.90, 1)]

T = lambda s: np.arange(int(s * R)) / R
def band(n, lo, hi):
    f = np.fft.rfftfreq(n, 1 / R); s = np.fft.rfft(rng.normal(0, 1, n))
    s *= 1 / (1 + (lo / np.maximum(f, 1)) ** 6) / (1 + (f / hi) ** 6)
    x = np.fft.irfft(s, n); return x / np.abs(x).max()
def low(x, hi):
    f = np.fft.rfftfreq(len(x), 1 / R); return np.fft.irfft(np.fft.rfft(x) / (1 + (f / hi) ** 4), len(x))
def sweep(f): return np.sin(2 * np.pi * np.cumsum(f) / R)
def at(x, y, s):
    i = int(s * R); n = min(len(y), len(x) - i); x[i:i + n] += y[:n]
def click(s, lo, hi, d): t = T(s); return band(len(t), lo, hi) * np.exp(-t / d) * np.minimum(1, t / .0004)
def knock(s, f, d): t = T(s); return sweep(f * (1 + .8 * np.exp(-t / .006))) * np.exp(-t / d) * np.minimum(1, t / .0008)
def hum(t, f=60): return sum(np.sin(2 * np.pi * f * k * t + k) / k ** .8 * (1.5 if k % 2 == 0 else 1) for k in range(1, 40)) / 6
def save(name, x, peak):
    x = x - x.mean(); n = int(.004 * R); x[-n:] *= np.linspace(1, 0, n); x = np.tanh(1.2 * x / np.abs(x).max()); x *= peak / np.abs(x).max()
    with wave.open(os.path.join(OUT, name + ".wav"), "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(R); w.writeframes((x * 32767).astype("<i2").tobytes())
    print("%-10s %.2f s  loudness %.3f" % (name, len(x) / R, np.sqrt((x ** 2).mean())))

# The picture collapses: switch, falling whine, thump, then the glass discharging
t = T(1.15); x = np.zeros(len(t))
at(x, click(.03, 1200, 7000, .004), 0); at(x, .9 * knock(.4, 52, .11), .012)
at(x, .30 * sweep(70 + 5200 * np.exp(-t / .085)) * np.exp(-t / .20), .01)
at(x, .35 * band(len(t), 900, 7000) * np.exp(-t / .11), .01)
at(x, .22 * hum(t) * np.exp(-t / .16), 0)
for s in np.sort(rng.uniform(.3, 1.05, 16)): at(x, rng.uniform(.03, .12) * (1.2 - s) * click(.012, 2500, 9000, .0015), s)
save("TvOff", x, .85)

# The race comes up out of the black: a low swell
t = T(1.3); e = np.sin(np.pi * np.clip(t / 1.3, 0, 1) ** 1.6) ** 1.5
save("TvFade", e * (.6 * low(hum(t, 50), 260) + .5 * band(len(t), 120, 700) + .25 * sweep(60 + 60 * t)), .42)

# The race display: a hazy buzz in the rhythm of the flicker
t = T(1.25); f = np.interp(t, *zip(*FLICK)); quiet = np.exp(-np.maximum(0, t - .55) / .16)
buzz = low(np.sign(np.sin(2 * np.pi * 120 * t)) * .5 + hum(t, 60), 3800)
jump = np.abs(np.gradient(f, 1 / R)); jump = low(jump / jump.max(), 90)
x = f * quiet * (.75 * buzz + .5 * band(len(t), 1500, 8000) * (1 + .5 * np.sin(2 * np.pi * 120 * t)) + .25 * band(len(t), 250, 1200)) + .35 * jump * band(len(t), 2000, 9000) * quiet
for s, _ in FLICK[1:9]: at(x, .5 * click(.014, 1800, 8000, .002), s)
at(x, .10 * sweep(np.full(len(t), 940.)) * np.exp(-t / .12), .66)
save("TvOn", x, .62)

# A menu picture warms up
t = T(.75); x = np.zeros(len(t))
at(x, click(.03, 800, 5000, .005), 0); at(x, .8 * knock(.3, 74, .07), .004)
x += .16 * sweep(260 + 3400 * (1 - np.exp(-t / .12))) * np.exp(-t / .16) + .22 * hum(t) * np.exp(-t / .22) + .25 * band(len(t), 1200, 7000) * np.exp(-t / .10)
save("TvWarm", x, .6)

# Tape deck buttons
def tone(s, a, b, d):
    t = T(s); f = np.where(t < s * .38, a, b) * (1 + .004 * np.sin(2 * np.pi * 7 * t)); p = 2 * np.pi * np.cumsum(f) / R
    return low(np.sin(p) + .33 * np.sin(3 * p) + .12 * np.sin(5 * p), 3600) * np.exp(-t / d) * np.minimum(1, t / .003)
x = np.zeros(int(.09 * R)); at(x, click(.02, 1800, 6500, .0025), 0); at(x, .55 * knock(.07, 210, .012), .001); at(x, .35 * click(.015, 2600, 8000, .0018), .021)
save("TapeMove", x, .6)
x = np.zeros(int(.07 * R)); at(x, .8 * click(.012, 3000, 9000, .0016), 0); at(x, .35 * knock(.05, 420, .008), 0)
save("TapeTurn", x, .5)
x = np.zeros(int(.42 * R)); at(x, .8 * click(.02, 1500, 6000, .003), 0); at(x, .9 * knock(.12, 120, .024), .034); at(x, .6 * click(.03, 900, 4200, .005), .034); at(x, .30 * tone(.32, 659.3, 987.8, .10), .05)
save("TapeAccept", x, .75)
x = np.zeros(int(.36 * R)); at(x, .7 * click(.02, 1300, 5200, .003), 0); at(x, .8 * knock(.12, 95, .026), .012); at(x, .26 * tone(.28, 659.3, 440., .08), .03)
t = T(.09); at(x, .10 * sweep(1500 + 1400 * np.sin(2 * np.pi * 19 * t)) * np.sin(np.pi * t / .09), .05)
save("TapeBack", x, .7)
