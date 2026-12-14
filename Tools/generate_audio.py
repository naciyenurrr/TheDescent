"""Procedurally synthesises the placeholder sound effects for THE DESCENT.

Every sound is original (generated from noise and sine waves), so there are no licence issues.
Run:  python Tools/generate_audio.py   (writes WAV files into Assets/_Project/Audio)
"""
import os
import wave
import numpy as np

SR = 44100
ROOT = os.path.join(os.path.dirname(__file__), "..", "Assets", "_Project", "Audio")
rng = np.random.default_rng(7)


def t(seconds):
    return np.linspace(0, seconds, int(SR * seconds), endpoint=False)


def env(n, attack=0.01, release=0.2):
    e = np.ones(n)
    a, r = int(SR * attack), int(SR * release)
    if a: e[:a] = np.linspace(0, 1, a)
    if r: e[-r:] *= np.linspace(1, 0, r)
    return e


def lowpass(x, alpha):
    y = np.empty_like(x)
    acc = 0.0
    for i, v in enumerate(x):
        acc += alpha * (v - acc)
        y[i] = acc
    return y


def brown(n, alpha=0.02):
    return lowpass(rng.standard_normal(n), alpha)


def norm(x, peak=0.8):
    m = np.max(np.abs(x)) or 1.0
    return x / m * peak


def write(path, x, loop_fade=False):
    if loop_fade:  # crossfade the tail into the head so the loop is seamless
        n = int(SR * 0.5)
        x[:n] = x[:n] * np.linspace(0, 1, n) + x[-n:] * np.linspace(1, 0, n)
        x = x[:-n]
    full = os.path.join(ROOT, path)
    os.makedirs(os.path.dirname(full), exist_ok=True)
    data = (np.clip(x, -1, 1) * 32767).astype(np.int16)
    with wave.open(full, "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes(data.tobytes())
    print("wrote", path, f"{len(x)/SR:.2f}s")


def ambient_drone():
    s = t(24)
    x = 0.5 * np.sin(2*np.pi*41*s) + 0.3*np.sin(2*np.pi*61.5*s + np.sin(2*np.pi*0.07*s)*2)
    x += 0.15*np.sin(2*np.pi*123*s) * (0.5 + 0.5*np.sin(2*np.pi*0.03*s))
    x += 0.6 * norm(brown(len(s), 0.01))
    x *= 0.8 + 0.2*np.sin(2*np.pi*0.05*s)
    return norm(x, 0.5)


def elevator_hum():
    s = t(8)
    x = 0.6*np.sin(2*np.pi*55*s) + 0.25*np.sin(2*np.pi*110*s) + 0.1*np.sin(2*np.pi*165*s)
    x += 0.5 * norm(brown(len(s), 0.05))
    rattle = (rng.random(len(s)) < 0.0015).astype(float)
    x += lowpass(rattle * rng.standard_normal(len(s)), 0.3) * 3
    return norm(x, 0.6)


def clunk(freq=70, length=1.2):
    s = t(length)
    hit = np.exp(-s*9) * (np.sin(2*np.pi*freq*s) + 0.5*np.sin(2*np.pi*freq*2.7*s))
    noise = lowpass(rng.standard_normal(len(s)), 0.15) * np.exp(-s*25)
    return norm(hit + noise * 2, 0.9)


def bell():
    s = t(2.5)
    x = sum(a*np.sin(2*np.pi*f*s)*np.exp(-s*d) for f, a, d in [(392, 1, 2.2), (588, 0.5, 3), (784, 0.3, 4), (1180, 0.15, 6)])
    return norm(x * env(len(s), 0.003, 0.3), 0.7)


def buzz():
    s = t(0.7)
    x = np.sign(np.sin(2*np.pi*110*s)) * 0.5 + np.sign(np.sin(2*np.pi*113*s)) * 0.5
    return norm(lowpass(x, 0.3) * env(len(s), 0.01, 0.05), 0.6)


def door_slide():
    s = t(1.5)
    x = norm(lowpass(rng.standard_normal(len(s)), 0.08)) * (0.6 + 0.4*np.sin(2*np.pi*13*s))
    x += 0.3*np.sin(2*np.pi*(90 + 30*s)*s)
    x *= env(len(s), 0.1, 0.4)
    end = clunk(95, 0.4)
    x[-len(end):] += end * 0.8
    return norm(x, 0.7)


def alarm():
    s = t(3.0)
    f = 520 + 180*np.sign(np.sin(2*np.pi*2*s))
    x = np.sin(2*np.pi*np.cumsum(f)/SR) * 0.7
    x += 0.2*np.sin(2*np.pi*np.cumsum(f*2.01)/SR)
    return norm(x * env(len(s), 0.02, 0.3), 0.6)


def footstep(seed):
    r = np.random.default_rng(seed)
    s = t(0.25)
    x = lowpass(r.standard_normal(len(s)), 0.25 + 0.1*r.random()) * np.exp(-s*40)
    x += 0.4*np.sin(2*np.pi*(80 + 20*r.random())*s) * np.exp(-s*50)
    return norm(x, 0.6)


def ui_click():
    s = t(0.08)
    return norm(np.sin(2*np.pi*1400*s) * np.exp(-s*80), 0.4)


def whisper_blip(seed):
    """Short breathy 'voice' blips played while NPC text types out."""
    r = np.random.default_rng(seed)
    s = t(0.12)
    f = 180 + 80*r.random()
    x = lowpass(r.standard_normal(len(s)), 0.2) * 0.4 + 0.6*np.sin(2*np.pi*f*s)*np.sin(2*np.pi*(f*2.5)*s)
    return norm(x * env(len(s), 0.01, 0.06), 0.3)


if __name__ == "__main__":
    write("Music/AMB_FacilityDrone.wav", ambient_drone(), loop_fade=True)
    write("SFX/SFX_ElevatorHum.wav", elevator_hum(), loop_fade=True)
    write("SFX/SFX_ElevatorStart.wav", clunk(60, 1.4))
    write("SFX/SFX_ElevatorArrive.wav", bell())
    write("SFX/SFX_AccessDenied.wav", buzz())
    write("SFX/SFX_DoorSlide.wav", door_slide())
    write("SFX/SFX_Alarm.wav", alarm())
    for i in range(4):
        write(f"SFX/SFX_Footstep_{i+1}.wav", footstep(100 + i))
    write("SFX/SFX_UIClick.wav", ui_click())
    for i in range(3):
        write(f"SFX/SFX_Voice_{i+1}.wav", whisper_blip(200 + i))
