"""Rebuild DM-VR's original synthesized ambience, music and magical effects.

Requires numpy and soundfile. No downloaded samples or generative models are used.
Run from the repository root. Existing Kenney recordings are not changed.
"""
from pathlib import Path
import numpy as np
import soundfile as sf

RATE = 44100
OUT = Path("Assets/DMVRGame/Audio/Clips/Original")
OUT.mkdir(parents=True, exist_ok=True)
rng = np.random.default_rng(590)

def write(name, data, peak=0.65):
    data = data / max(float(np.max(np.abs(data))), 0.001) * peak
    sf.write(OUT / (name + '.wav'), data, RATE, subtype='PCM_16')

def tone(freq, t):
    return np.sin(2 * np.pi * freq * t)

def noise(seconds, cutoff):
    size = int(seconds * RATE)
    spectrum = np.fft.rfft(rng.normal(size=size))
    hz = np.fft.rfftfreq(size, 1 / RATE)
    spectrum *= 1 / (1 + (hz / cutoff) ** 4)
    return np.fft.irfft(spectrum, n=size)

def envelope(t, duration):
    return np.minimum(t / 0.025, 1) * np.minimum((duration - t) / 0.08, 1)

# Periodic filtered noise and integer-period modulation give seamless loop endpoints.
t = np.arange(RATE * 8) / RATE
low = noise(8, 260)
high = noise(8, 2300)
write('DungeonBed', low * (0.7 + 0.2 * tone(0.125, t)))
write('Fire', high * (0.45 + 0.2 * tone(2, t)) + noise(8, 600))
write('Water', noise(8, 1200) + 0.15 * tone(380, t) * (0.5 + 0.5 * tone(0.5, t)) ** 12)
write('Forge', low + 0.09 * tone(88, t) * (0.5 + 0.5 * tone(1, t)))
write('Magic', tone(220, t) * 0.2 + tone(330, t) * 0.1 + high * 0.2)
write('PoisonLoop', noise(8, 3200) * (0.6 + 0.3 * tone(0.5, t)))
write('BoulderRoll', low * (0.65 + 0.3 * tone(7, t)) + noise(8, 800) * 0.2)
write('BeholderHover', tone(55, t) * 0.4 + tone(110, t) * 0.15 + low * 0.3)
beat = np.mod(t, 1.0)
write('Heartbeat', tone(65, t) * (np.exp(-beat * 28) + 0.65 * np.exp(-np.maximum(beat - 0.22, 0) * 35) * (beat >= 0.22)))

# Original 16-second modal pieces. Notes wrap their tails into the next loop.
def music(name, tension):
    seconds = 16
    size = RATE * seconds
    result = np.zeros((size, 2))
    notes = [146.832, 174.614, 220, 195.998, 130.813, 174.614, 195.998, 146.832]
    for i, note in enumerate(notes):
        nt = np.arange(RATE * 5) / RATE
        env = (1 - np.exp(-nt * 4)) * np.exp(-nt * 0.9)
        signal = (tone(note, nt) + 0.3 * tone(note * 2, nt) + 0.12 * tone(note * 3, nt)) * env
        indexes = (np.arange(len(nt)) + int(i * 2 * RATE)) % size
        result[indexes, 0] += signal * (0.7 if i % 2 else 1)
        result[indexes, 1] += signal * (1 if i % 2 else 0.7)
    mt = np.arange(size) / RATE
    drone = 0.2 * tone(73.5, mt)
    if tension:
        pulse = np.exp(-np.mod(mt, 0.5) * 18)
        drone += 0.5 * tone(49, mt) * pulse + 0.1 * tone(155.5, mt)
    result += drone[:, None]
    write(name, result, 0.5)

music('Exploration', False)
music('Encounter', True)

for name, frequencies in {
    'Heal': [440, 554.365, 659.255], 'DamageBoost': [220, 329.628, 440],
    'Protection': [261.626, 391.995, 523.251], 'BuffExpired': [440, 329.628, 220],
    'RunStart': [293.665, 369.994, 440], 'RoomClear': [329.628, 440, 587.33],
    'AdventurerWins': [293.665, 369.994, 440, 587.33],
    'DungeonMasterWins': [293.665, 277.183, 220, 146.832],
}.items():
    duration = 3 if 'Wins' in name else 1.3
    nt = np.arange(int(duration * RATE)) / RATE
    result = np.zeros(len(nt))
    for i, freq in enumerate(frequencies):
        local = np.maximum(0, nt - i * 0.16)
        result += (tone(freq, local) + 0.2 * tone(freq * 2, local)) * np.exp(-local * 3) * np.minimum(local * 80, 1)
    write(name, result * envelope(nt, duration))

for name, start, end, duration in [
    ('BeholderWake', 85, 170, 0.8), ('BeholderWindup', 150, 600, 0.6),
    ('BeholderAttack', 700, 120, 0.35), ('BeholderHurt', 140, 70, 0.3),
    ('BeholderDeath', 190, 35, 1.1), ('PoisonWarning', 300, 620, 0.7),
    ('BoulderWarning', 80, 45, 0.9), ('Teleport', 220, 660, 0.5),
    ('ProjectileImpact', 750, 90, 0.25), ('Swing3', 250, 120, 0.25),
]:
    nt = np.arange(int(duration * RATE)) / RATE
    phase = 2 * np.pi * (start * nt + (end - start) * nt ** 2 / (2 * duration))
    wave = np.sin(phase) * 0.5 + noise(duration, 1700) * 0.6
    if name == 'Swing3':
        wave = noise(duration, 2400)
    write(name, wave * np.sin(np.pi * nt / duration) ** 2)

print(f'Generated {len(list(OUT.glob("*.wav")))} original audio clips.')
