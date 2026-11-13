#!/usr/bin/env python3
"""Generate the 256x256 Thunderstore package icon (assets/icon.png).

Draws the sidebar motif: dark slate background, a file-tree sidebar on the
left with rounded rows (one highlighted blue with a play triangle), and a
code window on the right with syntax-colored lines. Pure stdlib: builds the
RGBA raster directly and encodes the PNG with zlib.
"""

import struct
import sys
import zlib

SIZE = 256
BG = (30, 34, 41, 255)          # dark slate
PANEL = (24, 27, 33, 255)       # sidebar panel
WINDOW = (40, 45, 54, 255)      # code window
ROW = (58, 65, 78, 255)         # idle row
HILITE = (47, 129, 237, 255)    # blue highlight
RED = (239, 85, 85, 255)
GREEN = (76, 175, 126, 255)
BLUE = (100, 181, 246, 255)
YELLO = (235, 192, 100, 255)
GREY = (150, 158, 170, 255)
WHITE = (235, 240, 245, 255)

pixels = [[BG for _ in range(SIZE)] for _ in range(SIZE)]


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


def triangle(cx, cy, half, color):
  for y in range(cy - half, cy + half):
    for x in range(cx - half, cx + half):
      if 0 <= x < SIZE and 0 <= y < SIZE:
        depth = (x - (cx - half)) / (2.0 * half)
        offset = (1.0 - depth) * half
        if abs(y - cy) <= offset:
          pixels[y][x] = color


def dot(cx, cy, r, color):
  for y in range(cy - r, cy + r + 1):
    for x in range(cx - r, cx + r + 1):
      dx, dy = x - cx, y - cy
      if 0 <= x < SIZE and 0 <= y < SIZE and dx * dx + dy * dy <= r * r:
        pixels[y][x] = color


# canvas: rounded square background
rrect(0, 0, SIZE, SIZE, 40, BG)

# sidebar panel on the left
rrect(20, 28, 118, 228, 10, PANEL)

# sidebar rows, first one highlighted and running
for i, y in enumerate((48, 86, 124, 162, 200)):
  x0, x1 = 30, 108
  if i == 0:
    rrect(x0, y, x1, y + 28, 6, HILITE)
    triangle(x0 + 14, y + 14, 6, WHITE)
    rect(x0 + 28, y + 12, x1 - 8, y + 16, WHITE)
  else:
    rrect(x0, y, x1, y + 28, 6, ROW)
    color = (BLUE, GREEN, YELLO, GREY)[(i - 1) % 4]
    rect(x0 + 10, y + 12, x0 + 18, y + 16, color)
    rect(x0 + 26, y + 12, x1 - 8, y + 16, GREY)

# code window on the right
rrect(128, 28, 236, 228, 10, WINDOW)
for i, color in enumerate((RED, YELLO, GREEN)):
  dot(140 + i * 14, 41, 3, color)
code = [
  (58, 20, BLUE, 3),
  (70, 34, GREY, 6),
  (82, 34, GREEN, 5),
  (94, 48, YELLO, 4),
  (106, 34, GREY, 6),
  (118, 48, BLUE, 3),
  (130, 34, GREY, 6),
  (142, 20, RED, 2),
]
for y, indent, color, length in code:
  x = 140 + indent
  rect(x, y, min(x + length * 8, 228), y + 5, color)
rect(140 + 48, 142, 140 + 52, 152, WHITE)  # caret

# encode
raw = b"".join(b"\x00" + bytes(v for px in row for v in px) for row in pixels)
ihdr = struct.pack(">IIBBBBB", SIZE, SIZE, 8, 6, 0, 0, 0)
path = sys.argv[1] if len(sys.argv) > 1 else "assets/icon.png"
with open(path, "wb") as out:
  out.write(b"\x89PNG\r\n\x1a\n")
  for tag, data in ((b"IHDR", ihdr), (b"IDAT", zlib.compress(raw, 9)), (b"IEND", b"")):
    out.write(struct.pack(">I", len(data)))
    out.write(tag + data)
    out.write(struct.pack(">I", zlib.crc32(tag + data) & 0xFFFFFFFF))
print(f"icon written: {path}")
