"""Shapes that several recipes share. Whole numbers only, so every machine builds the same bytes."""


def stencil(volume, rows, legend, z_low, z_high, left=0, bottom=0):
    """Extrudes a drawing from z_low up to z_high. The first row is the top. "." is left alone."""
    for up, row in enumerate(reversed(rows)):
        for across, mark in enumerate(row):
            if mark != ".":
                volume.box((left + across, bottom + up, z_low), (left + across + 1, bottom + up + 1, z_high), legend[mark])


def inside_ellipse(x, y, width, height):
    """True when the middle of cell (x, y) lies inside the ellipse filling a width by height box."""
    dx, dy = 2 * x + 1 - width, 2 * y + 1 - height
    return dx * dx * height * height + dy * dy * width * width <= width * width * height * height


def disc(volume, left, bottom, diameter, z_low, z_high, material):
    """A round plate facing the viewer."""
    for y in range(diameter):
        for x in range(diameter):
            if inside_ellipse(x, y, diameter, diameter):
                volume.box((left + x, bottom + y, z_low), (left + x + 1, bottom + y + 1, z_high), material)


def cylinder(volume, left, back, diameter, y_low, y_high, material):
    """An upright round column."""
    for z in range(diameter):
        for x in range(diameter):
            if inside_ellipse(x, z, diameter, diameter):
                volume.box((left + x, y_low, back + z), (left + x + 1, y_high, back + z + 1), material)


def rounded(volume, low, high, material, corner):
    """A box with stepped edges on the side that faces the viewer."""
    for step in range(corner + 1):
        cut = corner - step
        volume.box((low[0] + cut, low[1] + step, low[2]), (high[0] - cut, high[1] - step, high[2]), material)
