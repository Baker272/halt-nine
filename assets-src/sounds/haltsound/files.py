"""From recipes to finished files: trimming, levels, WAV and the list the game reads."""

import io
import json
import wave
from concurrent.futures import ProcessPoolExecutor

import numpy as np

from . import measure, synth
from .registry import SOUNDS

PIERCING = (2600, -6)      # Highs above this pitch are taken down this much: old wood and brass, not glass.
PEAK = 10 ** (-3 / 20)      # The loudest file of every sound peaks at 3 dB below full scale.
QUIET = 10 ** (-60 / 20)    # What is left of a tail below this is cut off.


def make(id):
    """All files of one sound as float arrays at 48 kHz, plus the volume to play them at."""
    sound = SOUNDS[id]
    takes = [_finish(sound, sound.make(i) if sound.files > 1 else sound.make()) for i in range(sound.files)]
    if sound.even:
        takes = [take * 10 ** (-measure.loudness(take) / 20) for take in takes]
    top = max(np.max(np.abs(take)) for take in takes)
    takes = [take * (PEAK / top) for take in takes]
    # Loudness is measured over 400 ms, and a short hit can be a painful spike before it counts as
    # loud there. So its sharpest moments have a ceiling of their own.
    gain = min(sound.loud - max(measure.loudness(take) for take in takes),
               measure.MOST_BURST - max(measure.burst(take) for take in takes),
               measure.MOST_PEAK - measure.decibels(PEAK))
    volume = int(100 * 10 ** (gain / 20) + 0.5)
    return takes, volume


def _finish(sound, take):
    if sound.loop:
        take = synth.highpass(take - np.mean(take), 25, ring=True)
        take = synth.shelf(take, *PIERCING, ring=True)
        if sound.together:
            return take
        # Start where the wave crosses zero on its way up, near the quietest moment, so that
        # starting the loop does not click either.
        level = np.convolve(np.concatenate([take[-240:], take, take[:240]]) ** 2, np.ones(481) / 481, "valid")
        rising = np.nonzero((np.roll(take, 1) < 0) & (take >= 0))[0]
        return np.roll(take, -int(rising[np.argmin(level[rising])]))
    take = synth.cushion(synth.shelf(synth.highpass(take, 25), *PIERCING))
    kept = np.nonzero(np.abs(take) > QUIET * np.max(np.abs(take)))[0][-1] + 1
    block = synth.samples(0.01)
    take = take[: (kept // block + 1) * block]
    return synth.fade(take, start=0.0002, end=min(0.02, len(take) / synth.RATE / 5))


def to_rate(take, rate, loop):
    """Fewer samples a second, for sounds that have nothing up there to lose."""
    if rate == synth.RATE:
        return take
    step = synth.RATE // rate
    size = len(take) if loop else (len(take) // step + rate // 10) * step
    if size % step:
        raise ValueError("The loop does not fit the lower rate")
    spectrum = np.fft.rfft(take, size)[: size // step // 2 + 1]
    spectrum[-1] = 0
    out = np.fft.irfft(spectrum, size // step) / step
    return out[: len(take) // step]


def to_wav(take, rate, loop):
    whole = np.round(to_rate(take, rate, loop) * 32767).astype("<i2")
    if not loop:
        whole[0] = whole[-1] = 0
    out = io.BytesIO()
    with wave.open(out, "wb") as file:
        file.setnchannels(1)
        file.setsampwidth(2)
        file.setframerate(rate)
        file.writeframes(whole.tobytes())
    return out.getvalue()


def names(sound):
    """File names without the ending. 'board.flap' with 24 files gives board/flap_01 to flap_24."""
    group, short = sound.id.split(".", 1)
    short = short.replace(".", "_")
    if sound.files == 1:
        return [f"{group}/{short}"]
    return [f"{group}/{short}_{i + 1:02}" for i in range(sound.files)]


def _one(id):
    takes, volume = make(id)
    sound = SOUNDS[id]
    return id, takes, volume, [to_wav(take, sound.rate, sound.loop) for take in takes]


def make_all():
    """Every sound as id to (takes, volume, WAV files)."""
    with ProcessPoolExecutor() as pool:
        return {id: rest for id, *rest in pool.map(_one, SOUNDS)}


def to_list(volumes):
    """The list for the game, one line a sound. Whole numbers only, like all our data."""
    lines = []
    for id, sound in SOUNDS.items():
        lines.append("    " + json.dumps({
            "id": id,
            "files": names(sound),
            "order": sound.order,
            "loop": sound.loop,
            "volume": volumes[id],
            "vary_cents": sound.vary,
            "use": sound.use,
        }))
    return '{\n  "sounds": [\n' + ",\n".join(lines) + "\n  ]\n}\n"


def from_wav(data):
    with wave.open(io.BytesIO(data)) as file:
        return file.getframerate(), np.frombuffer(file.readframes(file.getnframes()), "<i2")
