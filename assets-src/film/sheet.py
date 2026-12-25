"""Packs the frames of a film into one PNG, reads it back, and writes Unity's notes for it."""

import hashlib
import math
import struct
import zlib

import numpy as np

WIDEST = 2048


def layout(count, width, height):
    """How many frames lie side by side, so that the sheet is close to a square."""
    columns = min(range(1, count + 1), key=lambda n: (max(n * width, math.ceil(count / n) * height), n))
    if max(columns * width, math.ceil(count / columns) * height) > WIDEST:
        raise ValueError(f"{count} frames of {width} x {height} do not fit into one sheet")
    return columns


def to_sheet(frames):
    """Frames from the upper left, row by row, as height x width x 4 bytes."""
    count, height, width, _ = frames.shape
    columns = layout(count, width, height)
    whole = np.zeros((math.ceil(count / columns) * height, columns * width, 4), np.uint8)
    small = np.round(np.clip(frames, 0, 1) * 255).astype(np.uint8)
    # What cannot be seen is empty, so the file stays small.
    small[small[..., 3] == 0] = 0
    for i, frame in enumerate(small):
        row, column = divmod(i, columns)
        whole[row * height : (row + 1) * height, column * width : (column + 1) * width] = frame
    return whole


def _chunk(kind, data):
    return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data))


def to_png(pixels):
    height, width, _ = pixels.shape
    rows = np.concatenate((np.zeros((height, 1), np.uint8), pixels.reshape(height, -1)), 1)
    header = struct.pack(">IIBBBBB", width, height, 8, 6, 0, 0, 0)
    return b"\x89PNG\r\n\x1a\n" + _chunk(b"IHDR", header) + _chunk(b"IDAT", zlib.compress(rows.tobytes(), 9)) + _chunk(b"IEND", b"")


def from_png(data):
    """Reads only what to_png writes."""
    if data[:8] != b"\x89PNG\r\n\x1a\n":
        raise ValueError("not a PNG")
    at, size, packed = 8, None, b""
    while at < len(data):
        length, kind = struct.unpack(">I4s", data[at : at + 8])
        body = data[at + 8 : at + 8 + length]
        if kind == b"IHDR":
            size = struct.unpack(">II", body[:8])
        elif kind == b"IDAT":
            packed += body
        at += length + 12
    width, height = size
    rows = np.frombuffer(zlib.decompress(packed), np.uint8).reshape(height, 1 + width * 4)
    if rows[:, 0].any():
        raise ValueError("not written by to_png")
    return rows[:, 1:].reshape(height, width, 4)


def _guid(name):
    return hashlib.md5(f"com.haltnine.film/{name}".encode()).hexdigest()


def meta(name, repeats):
    """Unity's import settings: exact numbers, hard texels, no smaller copies.."""
    wrap = 0 if repeats else 1
    return f"""fileFormatVersion: 2
guid: {_guid(name)}
TextureImporter:
  serializedVersion: 13
  mipmaps:
    enableMipMap: 0
    sRGBTexture: 0
  isReadable: 0
  maxTextureSize: {WIDEST}
  textureSettings:
    serializedVersion: 2
    filterMode: 0
    aniso: 1
    mipBias: 0
    wrapU: {wrap}
    wrapV: {wrap}
    wrapW: {wrap}
  nPOTScale: 0
  alphaUsage: 1
  alphaIsTransparency: 0
  textureType: 0
  textureShape: 1
  platformSettings:
  - serializedVersion: 4
    buildTarget: DefaultTexturePlatform
    maxTextureSize: {WIDEST}
    textureFormat: -1
    textureCompression: 0
    overridden: 0
  userData: 
  assetBundleName: 
  assetBundleVariant: 
"""
