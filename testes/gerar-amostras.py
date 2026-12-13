#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Gera arquivos .ftex / .ftc / .ftu / .dds sintéticos para testar o FtexViewer.
Espelha o layout do FtexTool (Atvaark): cabeçalho Fox de 64 bytes + tabela de
mips de 16 bytes; pixels nos .ftexs irmãos (chunks com índice de 8 bytes,
dados zlib) ou embutidos no .ftex.
Uso: python3 gerar-amostras.py [pasta-de-saída]
"""
import os
import struct
import sys
import zlib

OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(
    os.path.dirname(os.path.abspath(__file__)), "..", "amostras")
os.makedirs(OUT, exist_ok=True)


# ---------- blocos BC ----------
def c565(r, g, b):
    return ((r * 31 // 255) << 11) | ((g * 63 // 255) << 5) | (b * 31 // 255)


def bc1_solid(r, g, b):
    """Bloco 4x4 BC1 de cor sólida (c0=cor, c1=preto, índices 0)."""
    return struct.pack("<HH", c565(r, g, b), 0) + b"\x00\x00\x00\x00"


def bc1_block(c0, c1, indices):
    """indices: lista de 16 valores 0..3, ordem linha por linha."""
    out = struct.pack("<HH", c0, c1)
    for y in range(4):
        byte = 0
        for x in range(4):
            byte |= indices[y * 4 + x] << (x * 2)
        out += bytes([byte])
    return out


def bc3_solid(r, g, b, a):
    """Bloco 4x4 BC3 de cor sólida e alfa uniforme."""
    alpha = bytes([a, a]) + b"\x00" * 6
    return alpha + bc1_solid(r, g, b)


def bc1_image(w, h, color_fn):
    """color_fn(bx, by) -> (r, g, b) por bloco 4x4."""
    out = bytearray()
    for by in range(0, h, 4):
        for bx in range(0, w, 4):
            out += bc1_solid(*color_fn(bx // 4, by // 4))
    return bytes(out)


def bc3_image(w, h, color_fn):
    """color_fn(bx, by) -> (r, g, b, a) por bloco 4x4."""
    out = bytearray()
    for by in range(0, h, 4):
        for bx in range(0, w, 4):
            out += bc3_solid(*color_fn(bx // 4, by // 4))
    return bytes(out)


def quadrants(block_fn):
    def fn(bx, by):
        if bx == 0 and by == 0:
            return block_fn(255, 0, 0)
        if bx == 1 and by == 0:
            return block_fn(0, 255, 0)
        if bx == 0 and by == 1:
            return block_fn(0, 0, 255)
        return block_fn(255, 255, 255)
    return fn


# ---------- escrita Fox (.ftex + .ftexs) ----------
FOX_MAGIC = 4612226451348214854  # "FTEX" + 85 EB 01 40


def build_mip_block(data, chunked, compressed, max_chunk=16384):
    """Devolve (bloco_bytes, chunk_count). Bloco = índices + dados + align16 + 8 zeros."""
    if not chunked:
        return data, 0
    chunks = [data[i:i + max_chunk] for i in range(0, len(data), max_chunk)] or [b""]
    index_size = 8 * len(chunks)
    block = bytearray()
    block += b"\x00" * index_size
    entries = []
    for ch in chunks:
        data_off = len(block)
        if compressed:
            stored = zlib.compress(ch)
        else:
            stored = ch
        entries.append((len(stored), len(ch), data_off))
        block += stored
    while len(block) % 16:
        block += b"\x00"
    block += b"\x00" * 8
    for i, (comp, size, data_off) in enumerate(entries):
        struct.pack_into("<hhI", block, i * 8, comp, size, data_off)
    return bytes(block), len(chunks)


def write_fox(name, pixel_type, width, height, mips, texture_type=0x01000003):
    """mips: lista de dicts {data, file (0=embutido, N=.N.ftexs), chunked, compressed}.
    file 0 vai para dentro do .ftex; os demais para nome.N.ftexs."""
    mip_count = len(mips)
    header_size = 64 + 16 * mip_count
    ftex = bytearray()
    ftexs = {}  # número -> bytearray
    infos = []
    # Monta primeiro os blocos para saber os offsets.
    embedded = bytearray()
    for i, mip in enumerate(mips):
        block, chunk_count = build_mip_block(
            mip["data"], mip.get("chunked", False), mip.get("compressed", True))
        n = mip.get("file", 0)
        if n == 0:
            offset = header_size + len(embedded)
            embedded += block
        else:
            buf = ftexs.setdefault(n, bytearray())
            offset = len(buf)
            buf += block
        infos.append((offset, len(mip["data"]), len(block), i, n, chunk_count))
    ftexs_count = len(ftexs)
    ftex += struct.pack("<q", FOX_MAGIC)
    ftex += struct.pack("<hhhh", pixel_type, width, height, 1)
    ftex += struct.pack("<BBh", mip_count, 2, 273)
    ftex += struct.pack("<ii", 1, 0)
    ftex += struct.pack("<i", texture_type)
    ftex += struct.pack("<BBBB", ftexs_count,
                        max(0, ftexs_count - 1), 0, 0)
    ftex += struct.pack("<iii", 0, 0, 0)
    ftex += bytes(16)  # hash
    for (offset, decomp, size, idx, n, chunks) in infos:
        ftex += struct.pack("<iiiBBh", offset, decomp, size, idx, n, chunks)
    assert len(ftex) == header_size, (len(ftex), header_size)
    ftex += embedded
    with open(os.path.join(OUT, name + ".ftex"), "wb") as f:
        f.write(bytes(ftex))
    for n, buf in ftexs.items():
        with open(os.path.join(OUT, "%s.%d.ftexs" % (name, n)), "wb") as f:
            f.write(bytes(buf))
    print("gerado %s.ftex (%d mips, %d .ftexs)" % (name, mip_count, ftexs_count))


def write_iw2(name, fmt, width, height, mip_datas):
    """fmt 0=DXT1, 1=RGB. mip_datas: lista de bytes por mip."""
    out = bytearray()
    out += b"FTEX"
    out += struct.pack("<IIIII", 0, width, height, len(mip_datas), 1)
    where = 24 + 8
    out += struct.pack("<ii", fmt, where)
    for data in mip_datas:
        out += struct.pack("<I", len(data))
        out += data
    with open(os.path.join(OUT, name), "wb") as f:
        f.write(bytes(out))
    print("gerado %s" % name)


def write_dds(name, fourcc, width, height, data, mip_count=1):
    out = bytearray()
    out += b"DDS "
    out += struct.pack("<I", 124)
    flags = 0x1 | 0x2 | 0x4 | 0x1000
    if mip_count > 1:
        flags |= 0x20000
    out += struct.pack("<IIIIII", flags, height, width, len(data),
                       0, mip_count)
    out += b"\x00" * 44
    out += struct.pack("<I", 32)          # pf size
    out += struct.pack("<I", 0x4)         # FOURCC
    out += fourcc
    out += struct.pack("<I", 0)
    out += struct.pack("<IIII", 0, 0, 0, 0)
    out += struct.pack("<IIIII", 0x1000, 0, 0, 0, 0)
    out += data
    with open(os.path.join(OUT, name), "wb") as f:
        f.write(bytes(out))
    print("gerado %s" % name)


# ---------- amostras ----------
# 1) BC1 8x8 em .1.ftexs, chunked + zlib, quadrantes vermelho/verde/azul/branco.
write_fox("amostra-bc1", 2, 8, 8, [
    {"data": bc1_image(8, 8, quadrants(lambda r, g, b: (r, g, b))),
     "file": 1, "chunked": True, "compressed": True},
])

# 2) BC3 16x16, 3 mips: mip0 no .2.ftexs (2 chunks zlib), mip1 no .1.ftexs
#    (chunk único cru), mip2 embutido no .ftex.
def bc3_halves(bx, by):
    if bx < 2:
        return (255, 0, 0, 255)   # esquerda: vermelho opaco
    return (0, 255, 0, 128)       # direita: verde semitransparente


write_fox("amostra-bc3", 4, 16, 16, [
    {"data": bc3_image(16, 16, bc3_halves),
     "file": 2, "chunked": True, "compressed": True},
    {"data": bc3_image(8, 8, lambda bx, by: (0, 0, 255, 255)),
     "file": 1, "chunked": True, "compressed": False},
    {"data": bc3_image(4, 4, lambda bx, by: (255, 255, 255, 255)),
     "file": 0, "chunked": False},
], texture_type=0x01000003)

# 3) BGRA 4x4 embutido, sem chunk.
bgra = bytearray()
pixels = [(255, 0, 0, 255), (0, 255, 0, 255), (0, 0, 255, 255), (255, 255, 255, 255),
          (0, 0, 0, 255), (255, 255, 0, 255), (0, 255, 255, 255), (255, 0, 255, 255),
          (128, 128, 128, 255), (64, 64, 64, 128), (255, 128, 0, 255), (0, 128, 255, 64),
          (10, 20, 30, 40), (200, 100, 50, 255), (1, 2, 3, 4), (250, 251, 252, 253)]
for (r, g, b, a) in pixels:
    bgra += bytes([b, g, r, a])
write_fox("amostra-bgra", 0, 4, 4, [
    {"data": bytes(bgra), "file": 0, "chunked": False},
])

# 4) BC1 8x8 embutido (sem .ftexs nenhum).
write_fox("amostra-bc1-embutido", 2, 8, 8, [
    {"data": bc1_image(8, 8, quadrants(lambda r, g, b: (r, g, b))),
     "file": 0, "chunked": False},
])

# 5) IW2 DXT1 (.ftc) 8x8, quadrantes.
write_iw2("amostra-iw2-dxt1.ftc", 0, 8, 8,
          [bc1_image(8, 8, quadrants(lambda r, g, b: (r, g, b)))])

# 6) IW2 RGB (.ftu) 4x4.
rgb = bytearray()
for (r, g, b, a) in pixels:
    rgb += bytes([r, g, b])
write_iw2("amostra-iw2-rgb.ftu", 1, 4, 4, [bytes(rgb)])

# 7) DDS DXT5 8x8, quadrantes com alfa (esq. opaco / dir. alfa 128).
def bc3_quadrants_alpha(bx, by):
    if bx == 0 and by == 0:
        return (255, 0, 0, 255)
    if bx == 1 and by == 0:
        return (0, 255, 0, 128)
    if bx == 0 and by == 1:
        return (0, 0, 255, 255)
    return (255, 255, 255, 128)


write_dds("amostra-dds.dds", b"DXT5", 8, 8,
          bc3_image(8, 8, bc3_quadrants_alpha))

# 8) Caso de erro: .ftex que aponta para um .ftexs que não existe.
write_fox("amostra-sem-ftexs", 2, 8, 8, [
    {"data": bc1_image(8, 8, quadrants(lambda r, g, b: (r, g, b))),
     "file": 1, "chunked": True, "compressed": True},
])
os.remove(os.path.join(OUT, "amostra-sem-ftexs.1.ftexs"))
print("removido amostra-sem-ftexs.1.ftexs (caso de erro proposital)")
print("OK — amostras em", OUT)
