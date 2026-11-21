"""Minimal dependency-free PNG reader/writer for the pixel-art pipeline.

Runs on any Python 3 (including Blender's bundled interpreter). Images are
represented as lists of rows, each row a list of (r, g, b, a) tuples, or as a
`Canvas` object which is the recommended API.
"""
import struct
import zlib


def _chunk(tag, data):
    return struct.pack(">I", len(data)) + tag + data + struct.pack(">I", zlib.crc32(tag + data) & 0xFFFFFFFF)


def write_png(path, width, height, rgba_bytes):
    """Write RGBA8 bytes (len = width*height*4, top row first)."""
    raw = bytearray()
    stride = width * 4
    for y in range(height):
        raw.append(0)
        raw += rgba_bytes[y * stride:(y + 1) * stride]
    data = b"\x89PNG\r\n\x1a\n"
    data += _chunk(b"IHDR", struct.pack(">IIBBBBB", width, height, 8, 6, 0, 0, 0))
    data += _chunk(b"IDAT", zlib.compress(bytes(raw), 9))
    data += _chunk(b"IEND", b"")
    with open(path, "wb") as f:
        f.write(data)


def read_png(path):
    """Read 8-bit RGB/RGBA/palette-less PNGs. Returns (w, h, bytearray RGBA)."""
    with open(path, "rb") as f:
        data = f.read()
    assert data[:8] == b"\x89PNG\r\n\x1a\n", "not a png"
    pos, idat, w = 8, b"", 0
    while pos < len(data):
        length = struct.unpack(">I", data[pos:pos + 4])[0]
        tag = data[pos + 4:pos + 8]
        body = data[pos + 8:pos + 8 + length]
        if tag == b"IHDR":
            w, h, depth, ctype = struct.unpack(">IIBB", body[:10])
            assert depth == 8 and ctype in (2, 6), "only 8-bit RGB/RGBA supported"
            bpp = 4 if ctype == 6 else 3
        elif tag == b"IDAT":
            idat += body
        pos += 12 + length
    raw = zlib.decompress(idat)
    stride = w * bpp
    out = bytearray(w * h * 4)
    prev = bytearray(stride)
    i = 0
    for y in range(h):
        ft = raw[i]
        line = bytearray(raw[i + 1:i + 1 + stride])
        i += 1 + stride
        for x in range(stride):
            a = line[x - bpp] if x >= bpp else 0
            b = prev[x]
            c = prev[x - bpp] if x >= bpp else 0
            if ft == 1:
                line[x] = (line[x] + a) & 255
            elif ft == 2:
                line[x] = (line[x] + b) & 255
            elif ft == 3:
                line[x] = (line[x] + ((a + b) >> 1)) & 255
            elif ft == 4:
                p = a + b - c
                pa, pb, pc = abs(p - a), abs(p - b), abs(p - c)
                pr = a if pa <= pb and pa <= pc else (b if pb <= pc else c)
                line[x] = (line[x] + pr) & 255
        for x in range(w):
            o = (y * w + x) * 4
            out[o:o + 3] = line[x * bpp:x * bpp + 3]
            out[o + 3] = line[x * bpp + 3] if bpp == 4 else 255
        prev = line
    return w, h, out


class Canvas:
    """RGBA pixel canvas with pixel-art friendly helpers."""

    def __init__(self, width, height, fill=(0, 0, 0, 0)):
        self.w, self.h = width, height
        self.px = bytearray(bytes(fill) * (width * height))

    def get(self, x, y):
        if 0 <= x < self.w and 0 <= y < self.h:
            o = (y * self.w + x) * 4
            return tuple(self.px[o:o + 4])
        return (0, 0, 0, 0)

    def set(self, x, y, c):
        if 0 <= x < self.w and 0 <= y < self.h and c is not None:
            if len(c) == 3:
                c = (c[0], c[1], c[2], 255)
            if c[3] == 0:
                return
            o = (y * self.w + x) * 4
            if c[3] == 255:
                self.px[o:o + 4] = bytes(c)
            else:  # straight alpha over
                a = c[3] / 255.0
                da = self.px[o + 3] / 255.0
                oa = a + da * (1 - a)
                for k in range(3):
                    self.px[o + k] = int((c[k] * a + self.px[o + k] * da * (1 - a)) / oa) if oa > 0 else 0
                self.px[o + 3] = int(oa * 255)

    def rect(self, x, y, w, h, c):
        for yy in range(y, y + h):
            for xx in range(x, x + w):
                self.set(xx, yy, c)

    def blit(self, other, ox, oy, flip_x=False):
        for y in range(other.h):
            for x in range(other.w):
                c = other.get(other.w - 1 - x if flip_x else x, y)
                if c[3]:
                    self.set(ox + x, oy + y, c)

    def stamp(self, rows, ox, oy, palette, flip_x=False):
        """Draw an ASCII sprite: rows of chars, '.'/' ' transparent, others looked up in palette dict."""
        width = max(len(r) for r in rows) if rows else 0
        for y, row in enumerate(rows):
            for x, ch in enumerate(row):
                if ch in ". ":
                    continue
                xx = ox + (width - 1 - x if flip_x else x)
                self.set(xx, oy + y, palette[ch])

    def outline(self, color, include_diagonals=False):
        """Add a 1px outline around opaque pixels (into transparent neighbours)."""
        src = bytes(self.px)
        def opaque(x, y):
            return 0 <= x < self.w and 0 <= y < self.h and src[(y * self.w + x) * 4 + 3] > 0
        n = [(1, 0), (-1, 0), (0, 1), (0, -1)]
        if include_diagonals:
            n += [(1, 1), (1, -1), (-1, 1), (-1, -1)]
        for y in range(self.h):
            for x in range(self.w):
                if not opaque(x, y) and any(opaque(x + dx, y + dy) for dx, dy in n):
                    self.set(x, y, color)

    def scaled(self, k):
        out = Canvas(self.w * k, self.h * k)
        for y in range(self.h):
            for x in range(self.w):
                c = self.get(x, y)
                if c[3]:
                    out.rect(x * k, y * k, k, k, c)
        return out

    def save(self, path):
        write_png(path, self.w, self.h, self.px)

    @staticmethod
    def load(path):
        w, h, px = read_png(path)
        c = Canvas(w, h)
        c.px = px
        return c
