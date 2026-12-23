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
    air = .49 * peak(filtered(read(SOURCE / "wind-front.wav"), 52, 12400))
    # The distant reports have no tactical position. Mix once, outside the game.
    for i, t in enumerate([3.52, 10.1, 11.6, 21.3, 26.4]):
        sound = read(OUT / ("Blast2.wav" if i in (0, 3) else f"Distance{i}.wav"))
        echo = peak(filtered(sound, 48, 480 if i in (0, 3) else 1750))
        air[samples(t):samples(t)+len(echo)] += echo * [.23, .13, .08, .27, .11][i]
    # Wrap the first second onto the tail for a continuous seam.
    n = samples(1)
    angle = np.linspace(0, np.pi/2, n)[:, None]
    air[-n:] = air[-n:]*np.cos(angle) + air[:n]*np.sin(angle)
    sf.write(OUT / "Front.ogg", .72*peak(air[n:]), RATE, subtype="VORBIS")


if __name__ == "__main__":
    front()
