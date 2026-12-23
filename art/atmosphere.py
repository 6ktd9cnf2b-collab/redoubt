"""Offline edit of original Sound takes in build/klang and the CC0 sounds in Workshop.
Run after ton.py. The app only needs the finished audio in Workshop/Ton.
"""
import numpy as np
from scipy import signal
import soundfile as sf
from ton import SOURCE, OUT, RATE, samples, mix, save


def read(path):
    data, rate = sf.read(path, always_2d=True)
    return signal.resample_poly(data, RATE, rate, axis=0) if rate != RATE else data


def filtered(x, low, high):
    return signal.sosfilt(signal.butter(2, (low, high), fs=RATE, btype="bandpass",
                                       output="sos"), x, axis=0)


def peak(x):
    return x / np.abs(x).max()


def front():
    # Keep the original cue times and levels. Leave silence across the loop seam.
    track = np.zeros((samples(31), 2))
    for t, name, cutoff, level in [
        (2.52, "Blast2", 480, .321),
        (9.1, "Distance1", 1750, .181),
        (10.6, "Distance2", 1750, .112),
        (20.3, "Blast2", 480, .377),
        (25.4, "Distance4", 1750, .153),
    ]:
        echo = peak(filtered(read(OUT / f"{name}.wav"), 48, cutoff))
        track[samples(t):samples(t)+len(echo)] += level * echo
    sf.write(OUT / "Front.ogg", track, RATE, subtype="VORBIS")


def take(reel, start, duration):
    clip = reel[samples(start):samples(start + duration)].mean(axis=1)
    clip = filtered(clip, 80, 14500)
    clip[:441] *= np.linspace(0, 1, 441)
    clip[-2205:] *= np.linspace(1, 0, 2205)
    return peak(clip)


def materials():
    debris = read(SOURCE / "debris.wav")
    boots = read(SOURCE / "foley.wav")
    # Keep one voice per explosion. Mix the initial crack, fragments and
    # low-frequency tail in advance. Use alternate takes for successive impacts.
    for name, effect, cutoff in [
        ("Boards", [take(debris, .16, 1.18), take(debris, 1.94, 1.38)], 10700),
        ("Brick", [take(debris, 4.12, 1.93), take(debris, 4.65, 2.44)], 9400),
        ("Water", [take(debris, 12.02, 1.85), take(boots, 19.68, 1.54)], 4200),
        ("Snow", [take(boots, 2.4, 1.53), take(boots, 4.3, 1.44)], 2150),
        ("Mud", [read(OUT / f"Mud{i}.wav")[:, 0] for i in (2, 4)], 2850),
        ("Chalk", [take(debris, 5.2, 1.14), take(debris, 6.08, 1.51)], 11300),
    ]:
        for i, texture in enumerate(effect):
            blast = read(OUT / f"Blast{2+i*2}.wav")[:, 0]
            tail = filtered(blast, 32, cutoff)
            shards = signal.resample_poly(peak(texture), 110+i*8, 100)
            layer = mix((0, tail), (.106+.043*i, .53*shards))
            save("Hit"+name, i, np.tanh(layer*1.72), .91, .126)

    for name, times in [
        ("Snow", [.5, 1.84, 2.4, 2.94, 3.49, 5.22]),
        ("Boards", [6.05, 6.67, 7.19, 7.77, 8.31, 8.98]),
        ("Brick", [12.52, 13.02, 14.11, 15.18, 15.74, 16.34]),
    ]:
        for i, t in enumerate(times):
            step = take(boots, t, .45)
            if name == "Brick":
                chips = take(debris, [6.31, 6.8, 7.38][i%3], .44)
                step = mix((0, step), (.038, .56*chips))
            save(name, i, step, .60, .094)


def flybys():
    debris = read(SOURCE / "debris.wav")
    # Layer two pitches of the same whistle.
    whistle = take(debris, 16.025, 1.055)
    falling = .37*signal.resample_poly(whistle, 3, 4)
    falling += .19*signal.resample_poly(whistle, 6, 5)[:len(falling)]
    falling *= np.minimum(np.linspace(0, 3.2, len(falling)), 1)
    falling[-samples(.11):] *= np.linspace(1, 0, samples(.11))
    save("ShellPass", 0, falling, .54, .093)
    snap = take(debris, 20.275, .27)
    save("BulletPass", 0, snap, .46, .078)


if __name__ == "__main__":
    front()
    materials()
    flybys()
