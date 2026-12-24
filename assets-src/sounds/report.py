"""Shows what the sounds look like, because agents cannot hear.

    python3 assets-src/sounds/report.py                    print a table of every file
    python3 assets-src/sounds/report.py --pictures DIR     also draw spectrogram sheets (needs matplotlib)
"""

import argparse
import textwrap
from pathlib import Path

import numpy as np

import build
from haltsound import files, measure, synth
from haltsound.registry import SOUNDS


def table(made):
    yield "| File | Length s | Peak dB | Loudness LUFS | Volume % | In the mix LUFS | Sharpest 10 ms in the mix | Starts ms | Lost on phone dB | Middle pitch Hz |"
    yield "|---|---|---|---|---|---|---|---|---|---|"
    for id, (takes, volume, _) in made.items():
        for name, take in zip(files.names(SOUNDS[id]), takes):
            loud = measure.loudness(take)
            start = "loop" if SOUNDS[id].loop else f"{measure.start(take):.1f}"
            yield (f"| {name} | {len(take) / synth.RATE:.2f} | {measure.peak(take):.1f} | {loud:.1f} | {volume} "
                   f"| {loud + measure.decibels(volume / 100):.1f} | {measure.burst(take) + measure.decibels(volume / 100):.1f} | {start} | {measure.on_phone(take):.1f} | {measure.brightness(take):.0f} |")


def seams(made):
    for id, (takes, _, _) in made.items():
        if SOUNDS[id].loop:
            step, usual = measure.seam_step(takes[0])
            yield f"{id}: joint {measure.seam(takes[0]):.2f} of the roughest inside, level step {step:.1f} dB (usual {usual:.1f})"


def draw(made, folder):
    import matplotlib
    matplotlib.use("Agg")
    import matplotlib.pyplot as plt

    folder.mkdir(parents=True, exist_ok=True)
    groups = {}
    for id in made:
        groups.setdefault(SOUNDS[id].group, []).append(id)
    for group, ids in groups.items():
        rows = -(-len(ids) // 3)
        figure, axes = plt.subplots(rows, 3, figsize=(18, 4.4 * rows), squeeze=False)
        for ax in axes.flat[len(ids):]:
            ax.axis("off")
        for ax, id in zip(axes.flat, ids):
            takes = made[id][0]
            gap = np.zeros(synth.samples(0.03))
            joined = np.concatenate([part for take in takes for part in (take, gap)][:-1]) if len(takes) > 1 else takes[0]
            size = 512 if len(joined) < synth.RATE else 2048
            ax.specgram(joined + 1e-9, NFFT=size, Fs=synth.RATE, noverlap=size * 3 // 4, cmap="magma", vmin=-150, vmax=-40)
            ax.set_yscale("symlog", linthresh=500)
            ax.set_ylim(30, 20000)
            ax.set_yticks([100, 300, 500, 1000, 2000, 5000, 10000], ["100", "300", "500", "1k", "2k", "5k", "10k"])
            files_text = f" ({len(takes)} files)" if len(takes) > 1 else ""
            ax.set_title(id + files_text + "\n" + textwrap.fill(SOUNDS[id].looks, 80), fontsize=8)
        figure.tight_layout()
        figure.savefig(folder / f"{group}.png", dpi=70)
        plt.close(figure)


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--pictures", type=Path)
    pictures = parser.parse_args().pictures
    made = files.make_all()
    print("\n".join(table(made)))
    print("\n".join(seams(made)))
    if pictures:
        draw(made, pictures)


if __name__ == "__main__":
    main()
