#!/usr/bin/env python3
"""Post-processes assets/icons-atlas.png for the mod's built-in PNG decoder
(8-bit RGBA, no interlace, filter type 0 rows) and fills the two cells
after the montage's icons with the sidebar's Run and Stop icons - those two
buttons use sprites drawn here, because the game's own run/stop sprites are
not part of the icon PNG set. The cells go into the last montage row's free
slots when there is room, and a row is appended otherwise. The number of
icons the montage placed is passed as CELL_COUNT (the montage frame can
hold blank padding cells that must not be counted). Standard library only."""
import struct
import sys
import zlib

PATH = sys.argv[1] if len(sys.argv) > 1 else "assets/icons-atlas.png"
if len(sys.argv) < 3:
  raise SystemExit("usage: normalize-atlas.py ATLAS.png CELL_COUNT")
CELLS = int(sys.argv[2])
CELL = 256
COLUMNS = 3
EXTRA_CELLS = 2  # run, stop


def read_png(data):
  assert data[:8] == b"\x89PNG\r\n\x1a\n", "not a PNG"
  pos = 8
  ihdr = None
  idat = b""
  while pos < len(data):
    ln = struct.unpack(">I", data[pos:pos + 4])[0]
    typ = data[pos + 4:pos + 8]
    if typ == b"IHDR":
      ihdr = data[pos + 8:pos + 8 + ln]
    elif typ == b"IDAT":
      idat += data[pos + 8:pos + 8 + ln]
    elif typ == b"IEND":
      break
    pos += 12 + ln
  w, h, bd, ct, comp, filt, inter = struct.unpack(">IIBBBBB", ihdr)
  assert bd == 8 and ct == 6 and inter == 0, f"unsupported PNG: {bd=} {ct=} {inter=}"
  return w, h, zlib.decompress(idat)


def unfilter(w, h, raw):
  bpp = 4
  stride = w * bpp
  prior = bytearray(w * bpp)
  out = bytearray()
  for y in range(h):
    row_start = y * (stride + 1)
    filter_type = raw[row_start]
    line = bytearray(raw[row_start + 1:row_start + 1 + stride])
    for i in range(stride):
      a = line[i - bpp] if i >= bpp else 0        # left
      b = prior[i]                                # up
      c = prior[i - bpp] if i >= bpp else 0       # up-left
      x = line[i]
      if filter_type == 0:
        pass
      elif filter_type == 1:
        x = (x + a) & 0xFF
      elif filter_type == 2:
        x = (x + b) & 0xFF
      elif filter_type == 3:
        x = (x + (a + b) // 2) & 0xFF
      elif filter_type == 4:
        p = a + b - c
        pa, pb, pc = abs(p - a), abs(p - b), abs(p - c)
        pred = a if pa <= pb and pa <= pc else (b if pb <= pc else c)
        x = (x + pred) & 0xFF
      else:
        raise ValueError(f"unsupported filter {filter_type}")
      line[i] = x
    out += line
    prior = line
  return bytes(out)


def write_png(path, w, h, rgba):
  raw = b"".join(b"\x00" + rgba[y * w * 4:(y + 1) * w * 4] for y in range(h))
  chunk = lambda typ, payload: struct.pack(">I", len(payload)) + typ + payload + struct.pack(
    ">I", zlib.crc32(typ + payload) & 0xFFFFFFFF)
  png = b"\x89PNG\r\n\x1a\n"
  png += chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 6, 0, 0, 0))
  png += chunk(b"IDAT", zlib.compress(raw, 9))
  png += chunk(b"IEND", b"")
  with open(path, "wb") as f:
    f.write(png)


def cell(buf, w, index):
  """The RGBA bytes of atlas cell `index`, top-down rows."""
  row = index // COLUMNS
  col = index % COLUMNS
  top = row * CELL
  left = col * CELL
  return buf, top, left


def fill_rect(buf, w, top, left, x0, y0, x1, y1):
  for y in range(top + y0, top + y1 + 1):
    base = y * w * 4
    for x in range(left + x0, left + x1 + 1):
      i = base + x * 4
      buf[i:i + 4] = b"\xff\xff\xff\xff"


def draw_run_and_stop(buf, w, cells):
  """Cell `cells` (right after the montage's last cell): white play
    triangle. Cell `cells + 1`: white stop square."""
  top = (cells // COLUMNS) * CELL
  left = (cells % COLUMNS) * CELL
  # play triangle: vertical back edge at x=88 (y 64..192), apex at (200, 128)
  for y in range(64, 193):
    t = abs(y - 128) / 64.0
    x_end = 88 + int((200 - 88) * (1 - t))
    base = (top + y) * w * 4
    for x in range(left + 88, left + x_end + 1):
      i = base + x * 4
      buf[i:i + 4] = b"\xff\xff\xff\xff"
  left += CELL
  if left >= w:
    left = 0
    top += CELL
  # stop square: 100x100 centered in its cell
  fill_rect(buf, w, top, left, 78, 78, 178, 178)


def main():
  data = open(PATH, "rb").read()
  w, h, raw = read_png(data)
  rgba = bytearray(unfilter(w, h, raw))
  slots = (w // CELL) * (h // CELL)
  if not 0 < CELLS <= slots:
    raise SystemExit(f"{CELLS} montage cells do not fit {slots} atlas slots")
  rows_needed = (CELLS + EXTRA_CELLS + COLUMNS - 1) // COLUMNS
  rows_have = h // CELL
  if rows_needed > rows_have:
    rgba += b"\x00" * (w * (rows_needed - rows_have) * CELL * 4)
  draw_run_and_stop(rgba, w, CELLS)
  write_png(PATH, w, rows_needed * CELL, bytes(rgba))
  print(f"normalized+extended {PATH}: {w}x{rows_needed * CELL} RGBA, filter-0 "
      f"rows, {CELLS} + {EXTRA_CELLS} cells")


if __name__ == "__main__":
  main()
