"""Turns the levelled Cupid blips into deeper, croaky ones. Pure Python (no numpy).
usage: python3 AgentScripts/cupid_croak.py "Assets/Incoming/SOUNDS/Cupid Talk/v2/ready" "Assets/Incoming/SOUNDS/Cupid Talk/v2/frog"
Then run AgentScripts/BuildCupidTalk.cs to bring the result into the game."""
import sys, os, wave, struct, math, random

IN, OUT = sys.argv[1], sys.argv[2]
RATIO_START, RATIO_END = 0.66, 0.80      # pitch glides up through the blip: a croak's "rr-ip"
CROAK_HZ, CROAK_DEPTH = 46.0, 0.72       # the pulsing that makes a croak a croak
DRIVE = 1.6                              # soft clipping: a raspier throat
MAX_SECONDS = 0.100
TARGET_RMS_DB = -14.3

def read(path):
    w = wave.open(path, 'rb')
    assert w.getnchannels() == 1 and w.getsampwidth() == 2, path
    raw = w.readframes(w.getnframes())
    return [x / 32768.0 for x in struct.unpack('<%dh' % (len(raw) // 2), raw)], w.getframerate()

def write(path, samples, sr):
    w = wave.open(path, 'wb'); w.setnchannels(1); w.setsampwidth(2); w.setframerate(sr)
    w.writeframes(b''.join(struct.pack('<h', max(-32767, min(32767, int(round(x * 32767))))) for x in samples)); w.close()

def at(s, p):
    i = int(p); f = p - i
    if i + 1 >= len(s): return s[-1] if i < len(s) else 0.0
    return s[i] * (1 - f) + s[i + 1] * f

def rms_db(s):
    return 20 * math.log10(math.sqrt(sum(x * x for x in s) / len(s)) + 1e-12)

def pitch(s, sr, lo=90, hi=400):
    best, lag = -1, 0
    n = len(s)
    for l in range(int(sr / hi), int(sr / lo)):
        num = sum(s[i] * s[i + l] for i in range(0, n - l))
        den = math.sqrt(sum(s[i] ** 2 for i in range(0, n - l)) * sum(s[i + l] ** 2 for i in range(0, n - l))) + 1e-12
        if num / den > best: best, lag = num / den, l
    return sr / lag, best

def frog(s, sr):
    # 1. Deeper, gliding up: read the input ever faster.
    total = len(s) / ((RATIO_START + RATIO_END) / 2)
    out, p, n = [], 0.0, 0
    while p < len(s) - 1:
        out.append(at(s, p))
        p += RATIO_START + (RATIO_END - RATIO_START) * min(1.0, n / total)
        n += 1
    out = out[:int(MAX_SECONDS * sr)]
    # 2. Croak: pulses, the first at the attack.
    for i in range(len(out)):
        pulse = (0.5 + 0.5 * math.cos(2 * math.pi * CROAK_HZ * i / sr)) ** 1.5
        out[i] *= (1 - CROAK_DEPTH) + CROAK_DEPTH * pulse
    # 3. Rasp.
    peak = max(abs(x) for x in out)
    out = [math.tanh(DRIVE * x / peak) / math.tanh(DRIVE) * peak for x in out]
    # 4. Edges and level.
    fade_in, fade_out = int(0.001 * sr), int(0.012 * sr)
    for i in range(fade_in): out[i] *= i / fade_in
    for i in range(fade_out): out[-1 - i] *= i / fade_out
    gain = 10 ** ((TARGET_RMS_DB - rms_db(out)) / 20)
    out = [x * gain for x in out]
    peak = max(abs(x) for x in out)
    if peak > 0.89: out = [x * 0.89 / peak for x in out]
    return out

os.makedirs(OUT, exist_ok=True)
clips, sr = [], 0
for i in (1, 2, 3):
    s, sr = read(os.path.join(IN, 'cupid_talk_%d.wav' % i))
    f = frog(s, sr)
    write(os.path.join(OUT, 'cupid_croak_%d.wav' % i), f, sr)
    clips.append(f)
    p0, c0 = pitch(s, sr); half = len(f) // 2
    pa, ca = pitch(f[:half], sr); pb, cb = pitch(f[half:], sr)
    print('%d: sr %d  %3.0f ms -> %3.0f ms   pitch %3.0f Hz -> %3.0f Hz then %3.0f Hz (%.1f st)   rms %.1f -> %.1f dBFS  peak %.1f dBFS'
          % (i, sr, 1000 * len(s) / sr, 1000 * len(f) / sr, p0, pa, pb, 12 * math.log2(((pa + pb) / 2) / p0),
             rms_db(s), rms_db(f), 20 * math.log10(max(abs(x) for x in f))))

# A preview at the game's rhythm: Cupid's intro, one blip per two letters, phrase pauses, +-5% pitch.
line = "Welcome! I'm Cupid, the boss around here.\nAnd in this dating app, there are only two things we care about..."
random.seed(7)
t, until, events = 0.0, 0, []
for k, ch in enumerate(line):
    if ch.isalnum():
        if until <= 0: events.append(t); until = 1
        else: until -= 1
    t += 1 / 22.0
    nxt = line[k + 1] if k + 1 < len(line) else ''
    if nxt in ' \n' and ch in '.!?': t += 0.3; until = 0
    elif nxt in ' \n' and ch in ',;:': t += 0.12; until = 0
mix = [0.0] * int((t + 0.3) * sr)
for e in events:
    c = random.choice(clips); r = 1 + random.uniform(-0.05, 0.05); start = int(e * sr); p = 0.0; j = 0
    while p < len(c) - 1 and start + j < len(mix):
        mix[start + j] += at(c, p); p += r; j += 1
write(os.path.join(OUT, 'preview_frog.wav'), mix, sr)
print('preview: %d blips, %.1f s' % (len(events), len(mix) / sr))
