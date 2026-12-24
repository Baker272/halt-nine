"""The six kinds of papers and the two fields on each that the scene fills from the facts.

A box is (left, bottom, width, height) in voxels of the paper's own model, counted from its lower
left corner as the clerk reads it. Nothing is drawn inside a box. The writing is bars, not letters.
The scene lays the photograph and the seal on the front, which is the side with low Z.
"""

from .shapes import inside_ellipse
from .volume import Volume

# name: (size, photograph box, seal box)
PAPERS = {
    "passport": ((68, 46), (6, 12, 18, 22), (48, 6, 14, 14)),
    "transit_card": ((58, 36), (4, 8, 15, 19), (40, 5, 13, 13)),
    "work_order": ((48, 64), (30, 38, 13, 17), (28, 6, 14, 14)),
    "invitation_letter": ((48, 62), (6, 36, 13, 17), (29, 7, 14, 14)),
    "freight_waybill": ((74, 46), (58, 22, 11, 14), (56, 4, 14, 14)),
    "medical_slip": ((42, 54), (4, 30, 13, 17), (23, 5, 14, 14)),
}


def sheet(name, material):
    """A blank sheet of this kind, two voxels thick: the drawing goes on the front."""
    (width, height), _, _ = PAPERS[name]
    paper = Volume(width, height, 2)
    paper.box((0, 0, 0), (width, height, 2), material)
    return paper


def frames(paper, name, material):
    """A thin line just outside each field, so that an unfilled field still looks meant."""
    _, photo, seal = PAPERS[name]
    for left, bottom, width, height in (photo,):
        paper.box((left - 1, bottom - 1, 0), (left + width + 1, bottom, 1), material)
        paper.box((left - 1, bottom + height, 0), (left + width + 1, bottom + height + 1, 1), material)
        paper.box((left - 1, bottom, 0), (left, bottom + height, 1), material)
        paper.box((left + width, bottom, 0), (left + width + 1, bottom + height, 1), material)
    # The seal's place is marked only at its corners.
    left, bottom, width, height = seal
    for x, step_x in ((left - 1, 1), (left + width, -1)):
        for y, step_y in ((bottom - 1, 1), (bottom + height, -1)):
            for i in range(3):
                paper.set(x + i * step_x, y, 0, material)
                paper.set(x, y + i * step_y, 0, material)


def writing(paper, left, bottom, lengths, gap, material):
    """Lines of writing from the top down, each broken into word-like pieces."""
    for row, length in enumerate(lengths):
        y = bottom + (len(lengths) - 1 - row) * gap
        x, turn = left, row
        while x < left + length:
            word = 3 + (turn * 5) % 7
            paper.box((x, y, 0), (min(x + word, left + length), y + 1, 1), material)
            x += word + 1
            turn += 1


def disc(paper, left, bottom, diameter, material):
    for y in range(diameter):
        for x in range(diameter):
            if inside_ellipse(x, y, diameter, diameter):
                paper.set(left + x, bottom + y, 0, material)
