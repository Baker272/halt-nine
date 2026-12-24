"""The room around the booth props: boards, a blotter, papers, Board faces and frost on the glass. 5 mm."""

from haltvox.shapes import stencil
from haltvox.volume import Volume

from ..palette import PictureVolume

VOXEL_MM = 5
PLANK = 22

# One drawing per suit, so that shape alone tells them apart.
SUITS = {
    "paper": (
        "..xxxxxxxxx.....", "..xxxxxxxxxx....", "..xxxxxxxxxxx...", "..xxxxxxxxxxxx..", "..xx.......xxx..", "..xxxxxxxxxxxx..",
        "..xxxxxxxxxxxx..", "..xx.......xxx..", "..xxxxxxxxxxxx..", "..xxxxxxxxxxxx..", "..xx....xxxxxx..", "..xxxxxxxxxxxx..",
        "..xxxxxxxxxxxx..", "..xxxxxxxxxxxx..",
    ),
    "goods": (
        "................", "xxxxxxxxxxxxxxxx", "xxxxxxxxxxxxxxxx", "xx.....xx.....xx", "xx....xxxx....xx", "xx...xx..xx...xx",
        "xx..xx....xx..xx", "xx..xx....xx..xx", "xx...xx..xx...xx", "xx....xxxx....xx", "xx.....xx.....xx", "xxxxxxxxxxxxxxxx",
        "xxxxxxxxxxxxxxxx", "................",
    ),
    "body": (
        ".....xxxxxx.....", "....xxxxxxxx....", "....xxxxxxxx....", "....xxxxxxxx....", "....xxxxxxxx....", ".....xxxxxx.....",
        "................", "...xxxxxxxxxx...", "..xxxxxxxxxxxx..", ".xxxxxxxxxxxxxx.", ".xxxxxxxxxxxxxx.", ".xxxxxxxxxxxxxx.",
        ".xxxxxxxxxxxxxx.", ".xxxxxxxxxxxxxx.",
    ),
    "word": (
        ".xxxxxxxxxxxxxx.", "xxxxxxxxxxxxxxxx", "xxxxxxxxxxxxxxxx", "xxxxxxxxxxxxxxxx", "xxx..xx..xx..xxx", "xxx..xx..xx..xxx",
        "xxxxxxxxxxxxxxxx", "xxxxxxxxxxxxxxxx", ".xxxxxxxxxxxxxx.", "....xxxxx.......", "....xxxx........", "....xxx.........",
        "....xx..........", "....x...........",
    ),
    "coin": (
        ".....xxxxxx.....", "...xxxxxxxxxx...", "..xxxx....xxxx..", ".xxx........xxx.", ".xxx........xxx.", "xxx...xxxx...xxx",
        "xxx...xxxx...xxx", "xxx...xxxx...xxx", "xxx...xxxx...xxx", ".xxx........xxx.", ".xxx........xxx.", "..xxxx....xxxx..",
        "...xxxxxxxxxx...", ".....xxxxxx.....",
    ),
}


def wall(width, height):
    """Upright painted boards with a thin shadow line between them."""
    boards = PictureVolume(width, height, 6)
    boards.box((0, 0, 1), (width, height, 6), "painted_boards")
    for x in range(0, width, PLANK):
        boards.box((x, 0, 0), (min(x + PLANK - 1, width), height, 2), "painted_boards")
    return boards


def rail(width):
    """A picture rail along the wall."""
    strip = Volume(width, 8, 6)
    strip.box((0, 0, 2), (width, 8, 6), "wood")
    strip.box((0, 2, 0), (width, 6, 6), "wood")
    return strip


def flap_face(suit, value):
    """The print on one dark flap: the suit's shape, its value as dots, and one narrow band of its colour."""
    face = PictureVolume(30, 42, 1)
    face.box((0, 0, 0), (30, 42, 1), "flap_black")
    if suit in SUITS:
        stencil(face, SUITS[suit], {"x": "flap_print"}, 0, 1, left=7, bottom=22)
        left = 15 - value * 2
        for dot in range(value):
            face.box((left + dot * 4, 10, 0), (left + dot * 4 + 3, 13, 1), "flap_print")
        face.box((3, 3, 0), (27, 6, 1), f"suit_{suit}")
    face.box((0, 20, 0), (30, 21, 1), None)
    return face


def blotter():
    """A felt mat with leather corners, where bags are opened."""
    mat = Volume(150, 2, 96)
    mat.box((0, 0, 0), (150, 1, 96), "leather_strap")
    mat.box((2, 1, 2), (148, 2, 94), "leather_pine")
    for right in (False, True):
        for back in (False, True):
            for a in range(16):
                for b in range(16 - a):
                    x, z = (149 - a if right else a), (95 - b if back else b)
                    mat.set(x, 1, z, "leather_strap")
    return mat


def transit_card():
    """Lines, a photograph and a seal. The lines are not letters."""
    card = Volume(44, 30, 1)
    card.box((0, 0, 0), (44, 30, 1), "paper")
    card.box((0, 25, 0), (44, 28, 1), "book_cloth_verdigris")
    card.box((3, 8, 0), (15, 22, 1), "wool_steel_blue")
    card.box((6, 15, 0), (12, 20, 1), "skin_umber")
    card.box((5, 8, 0), (13, 14, 1), "leather_pine")
    card.box((5, 19, 0), (13, 20, 1), "leather_strap")
    for y, right in ((20, 40), (16, 34), (12, 38)):
        card.box((19, y, 0), (right, y + 1, 1), "steel")
    for x in range(30, 40):
        for y in range(2, 11):
            if 9 < (x - 34) ** 2 + (y - 6) ** 2 <= 20:
                card.set(x, y, 0, "enamel_signal_red")
    return card


def work_order():
    sheet = Volume(36, 48, 1)
    sheet.box((0, 0, 0), (36, 48, 1), "lining_linen")
    sheet.box((4, 41, 0), (20, 44, 1), "steel")
    for i, right in enumerate((32, 28, 32, 24, 30, 32, 18)):
        sheet.box((4, 35 - i * 4, 0), (right, 36 - i * 4, 1), "wool_steel_blue")
    sheet.box((24, 4, 0), (32, 10, 1), "enamel_signal_red")
    sheet.box((26, 6, 0), (30, 8, 1), "lining_linen")
    return sheet


def postcard():
    """A house, a hill and a low sun, tucked into the lid."""
    card = Volume(30, 21, 1)
    card.box((0, 0, 0), (30, 21, 1), "paper")
    card.box((2, 2, 0), (28, 19, 1), "painted_wood_blue")
    card.box((19, 12, 0), (24, 17, 1), "preserved_fruit")
    for x in range(2, 28):
        card.box((x, 2, 0), (x + 1, 6 + (x if x < 13 else 25 - x) // 3, 1), "book_cloth_verdigris")
    card.box((8, 8, 0), (15, 13, 1), "lining_linen")
    for step in range(4):
        card.box((7 + step, 13 + step, 0), (16 - step, 14 + step, 1), "enamel_signal_red")
    card.box((10, 8, 0), (12, 11, 1), "leather_strap")
    return card


def lid_strap():
    """A band with a buckle, to hold papers flat inside the lid."""
    strap = Volume(80, 9, 1)
    strap.box((0, 2, 0), (80, 7, 1), "leather_strap")
    for x in (0, 36, 72):
        strap.box((x, 0, 0), (x + 8, 9, 1), "brass")
        strap.box((x + 2, 2, 0), (x + 6, 7, 1), "leather_strap")
    return strap


def frost(width, height, reach):
    """Ice that has grown in from two sides of a pane. The corner is low X, low Y."""
    ice = PictureVolume(width, height, 1)
    for x in range(width):
        for y in range(height):
            finger = (5 if x % 7 == 0 else 0) + (6 if y % 9 == 4 else 0) + (3 if (x + y) % 5 == 0 else 0)
            if min(x, y) * 3 + x + y < reach + finger:
                ice.set(x, y, 0, "frost")
    return ice


def coach():
    """One side of a waiting carriage, in 5 cm voxels: dark panels, lit windows, snow on the roof."""
    side = PictureVolume(180, 62, 6)
    side.box((0, 8, 2), (180, 52, 6), "leather_ink")
    side.box((0, 20, 1), (180, 22, 6), "brass")
    side.box((0, 44, 1), (180, 46, 6), "brass")
    side.box((0, 52, 0), (180, 57, 6), "stone_dark")
    side.box((0, 57, 0), (180, 60, 6), "snow")
    side.box((0, 0, 4), (180, 8, 6), "vulcanite")
    for x in range(8, 172, 21):
        side.box((x, 25, 2), (x + 13, 42, 4), "coach_window")
        side.box((x + 6, 25, 1), (x + 7, 42, 4), "leather_ink")
        side.box((x, 36, 1), (x + 13, 37, 4), "leather_ink")
    return side


def platform_lamp():
    """A lamp on an iron post, in 2.5 cm voxels."""
    post = Volume(20, 130, 20)
    post.box((8, 0, 8), (12, 106, 12), "stone_dark")
    post.box((5, 0, 5), (15, 6, 15), "stone_dark")
    post.box((4, 104, 4), (16, 107, 16), "stone_dark")
    post.box((5, 107, 5), (15, 120, 15), "lamp_glass")
    for x in (4, 15):
        for z in (4, 15):
            post.box((x, 104, z), (x + 1, 121, z + 1), "stone_dark")
    for step in range(4):
        post.box((2 + step * 2, 120 + step, 2 + step * 2), (18 - step * 2, 121 + step, 18 - step * 2), "stone_dark")
    post.box((4, 122, 4), (16, 123, 16), "snow")
    return post
