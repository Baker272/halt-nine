"""The second outfit of the flared cloak: moss green with an ochre scarf."""

from people import cloaked


def parts():
    return cloaked.parts(
        cloak="book_cloth_verdigris", trim="cotton_ochre", hair="stone_dark", legs="leather_ink", fringe="bread_crumb",
    )
