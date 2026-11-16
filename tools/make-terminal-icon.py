#!/usr/bin/env python3
"""Generate assets/terminal.png - the console bar's strip icon, drawn as a
license-free terminal silhouette (rounded frame with a prompt chevron and
underscore), white on transparent 256x256 RGBA. Written for the mod's
built-in PNG decoder: 8-bit RGBA, filter type 0 rows, no interlace.
Standard library only."""
import struct
import sys
import zlib

SIZE = 256
STROKE = 20
WHITE = (255, 255, 255, 255)
CLEAR = (0, 0, 0, 0)

pixels = [[CLEAR for _ in range(SIZE)] for _ in range(SIZE)]


def rect(x0, y0, x1, y1, color):
  for y in range(max(0, y0), min(SIZE, y1)):
    for x in range(max(0, x0), min(SIZE, x1)):
      pixels[y][x] = color


def rrect(x0, y0, x1, y1, r, color):
  """Axis-aligned rounded rect with corner radius r."""
  for y in range(max(0, y0), min(SIZE, y1)):
    for x in range(max(0, x0), min(SIZE, x1)):
      dx = dy = 0
      if x < x0 + r:
        dx = x0 + r - x
      elif x >= x1 - r:
        dx = x - (x1 - r - 1)
      if y < y0 + r:
        dy = y0 + r - y
      elif y >= y1 - r:
        dy = y - (y1 - r - 1)
      if dx * dx + dy * dy <= r * r:
        pixels[y][x] = color


def dot(cx, cy, r, color):
  for y in range(cy - r, cy + r + 1):
    for x in range(cx - r, cx + r + 1):
      if 0 <= x < SIZE and 0 <= y < SIZE:
        dx, dy = x - cx, y - cy
        if dx * dx + dy * dy <= r * r:
          pixels[y][x] = color


def line(x0, y0, x1, y1, w, color):
  """Thick line via overlapping filled dots along the segment."""
  steps = max(abs(x1 - x0), abs(y1 - y0)) + 1
  for i in range(steps):
    t = i / max(1, steps - 1)
    dot(int(x0 + (x1 - x0) * t), int(y0 + (y1 - y0) * t), w // 2, color)


# rounded frame: filled outer rect with the inside punched back out
rrect(24, 24, 232, 232, 30, WHITE)
rrect(24 + STROKE, 24 + STROKE, 232 - STROKE, 232 - STROKE, 30 - STROKE // 2, CLEAR)
# prompt chevron
line(62, 84, 102, 124, 18, WHITE)
line(62, 164, 102, 124, 18, WHITE)
# underscore
rect(122, 155, 194, 173, WHITE)

# encode
raw = b"".join(b"\x00" + bytes(v for px in row for v in px) for row in pixels)
ihdr = struct.pack(">IIBBBBB", SIZE, SIZE, 8, 6, 0, 0, 0)
path = sys.argv[1] if len(sys.argv) > 1 else "assets/terminal.png"
with open(path, "wb") as out:
  out.write(b"\x89PNG\r\n\x1a\n")
  for tag, data in ((b"IHDR", ihdr), (b"IDAT", zlib.compress(raw, 9)), (b"IEND", b"")):
    out.write(struct.pack(">I", len(data)))
    out.write(tag + data)
    out.write(struct.pack(">I", zlib.crc32(tag + data) & 0xFFFFFFFF))
print(f"icon written: {path}")
