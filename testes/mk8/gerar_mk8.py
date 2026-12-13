#!/usr/bin/env python3
"""Gera arquivos .ftex sintéticos no formato Mario Kart 8 / BFRES (Wii U).

Implementação de referência (em Python, independente do C#) do layout GX2:
cálculo de pitch/tile mode por mip (AddrLib) + swizzle direto (linear ->
guardado). Cada arquivo usa um padrão de pixels conhecido, para o
verificador conferir pixel a pixel o que o FtexViewer decodifica.

Uso: python3 gerar-mk8.py [pasta-de-saída]
"""
import math
import os
import struct
import sys

# ---------------------------------------------------------------- GX2 (AddrLib)

def next_pow2(v):
    r = 1
    while r < v:
        r *= 2
    return r


def align_up(v, a):
    return (v + a - 1) // a * a if a else v


def surface_thickness(tm):
    if tm in (3, 7, 11, 13, 15):
        return 4
    if tm in (16, 17):
        return 8
    return 1


def is_thick(tm):
    return tm in (7, 11, 13, 15)


def is_bank_swapped(tm):
    return tm in (8, 9, 10, 11, 14, 15)


def macro_aspect(tm):
    if tm in (5, 9):
        return 2
    if tm in (6, 10):
        return 4
    return 1


def non_bank_swapped(tm):
    return {8: 4, 9: 5, 10: 6, 11: 7, 14: 12, 15: 13}.get(tm, tm)


def mip_tile_mode(base, bpp, level, w, h):
    if level == 0:
        return base
    if bpp in (24, 48, 96):
        bpp //= 3
    wa, ha = next_pow2(w), next_pow2(h)
    mode = non_bank_swapped(base)
    th = surface_thickness(mode)
    mtb = (bpp * (th << 6) + 7) >> 3
    waf = 1
    if mtb < 256:
        waf = max(1, 256 // mtb)
    mtw, mth = 32, 16
    if mode in (4, 12):
        if wa < waf * mtw or ha < mth:
            mode = 2
    elif mode == 5:
        mtw, mth = 16, 32
        if wa < waf * mtw or ha < mth:
            mode = 2
    elif mode == 6:
        mtw, mth = 8, 64
        if wa < waf * mtw or ha < mth:
            mode = 2
    elif mode in (7, 13):
        if wa < waf * mtw or ha < mth:
            mode = 3
    if mode == 3:
        mode = 2
    elif mode == 7:
        mode = 4
    elif mode == 13:
        mode = 12
    return mode


def macro_alignments(tm, bpp):
    aspect = macro_aspect(tm)
    th = surface_thickness(tm)
    b = bpp
    if b in (24, 48, 96):
        b //= 3
    elif b == 3:
        b = 1
    mtw = 32 // aspect
    mth = aspect * 16
    pa = max(mtw, mtw * (256 // b // (8 * th)))
    return pa, mth


def bank_swapped_width(tm, bpp, ns, pitch):
    if not is_bank_swapped(tm):
        return 0
    bps = 8 * bpp
    if bps:
        spt = 2048 // bps
        slices = max(1, ns // spt)
    else:
        slices = 1
    if is_thick(tm):
        ns = 4
    bpts = ns * bps // slices
    factor = macro_aspect(tm)
    swapt = max(1, 128 // bpp)
    swapw = swapt * 32
    hb = ns * factor * bpp * 2 // slices
    smax = 0x4000 // hb
    smin = 256 // bpts
    bsw = min(smax, max(smin, swapw))
    while bsw >= 2 * pitch:
        bsw >>= 1
    return bsw


def mip_layout(bpp, width, height, tilemode, level, is_bc):
    """Devolve (elem_w, elem_h, pitch, tile_mode, surf_size)."""
    expand = 4 if is_bc else 1
    if tilemode == 16:
        wpx = align_up(max(1, width >> level), expand)
        hpx = align_up(max(1, height >> level), expand)
        we, he = max(1, wpx // expand), max(1, hpx // expand)
        return we, he, we, 16, we * he * bpp // 8
    wpx = max(1, width >> level)
    hpx = max(1, height >> level)
    if is_bc:
        if level == 0:
            wpx, hpx = align_up(wpx, 4), align_up(hpx, 4)
        else:
            wpx, hpx = next_pow2(wpx), next_pow2(hpx)
    we, he = max(1, wpx // expand), max(1, hpx // expand)
    tm = mip_tile_mode(tilemode, bpp, level, we, he)
    if tm in (0, 1):
        ew, eh = we, he
        if level > 0:
            ew, eh = next_pow2(ew), next_pow2(eh)
        pa = (1 if bpp != 1 else 8) if tm == 0 else max(0x40, 2048 // bpp)
        pitch = align_up(ew, pa)
        h = align_up(eh, 1)
        return we, he, pitch, tm, h * pitch * bpp // 8
    if tm in (2, 3):
        ew, eh = we, he
        if level > 0:
            ew, eh = next_pow2(ew), next_pow2(eh)
        th = 4 if tm == 3 else 1
        if tm == 3:
            tm = 2
            th = 1
        pa = max(8, 256 // bpp // th)
        pitch = align_up(ew, pa)
        h = align_up(eh, 8)
        return we, he, pitch, tm, h * pitch * bpp // 8
    ew, eh = we, he
    if level > 0:
        ew, eh = next_pow2(ew), next_pow2(eh)
    eff = 4 if tm == 7 else tm
    if eff == tilemode or level == 0 or not is_thick(tilemode) or is_thick(eff):
        use_macro = True
    else:
        pba, hba = macro_alignments(tilemode, bpp)
        factor = max(1, 32 // bpp)
        use_macro = not (ew < pba * factor or eh < hba)
    if not use_macro:
        pa = max(8, 256 // bpp)
        pitch = align_up(ew, pa)
        h = align_up(eh, 8)
        return we, he, pitch, 2, h * pitch * bpp // 8
    pa, ha = macro_alignments(eff, bpp)
    bw = bank_swapped_width(eff, bpp, 1, we)
    if bw > pa:
        pa = bw
    pitch = align_up(ew, pa)
    h = align_up(eh, ha)
    return we, he, pitch, eff, h * pitch * bpp // 8


def pixel_index(x, y, bpp, tm):
    ux, uy = x, y
    if bpp == 8:
        b0, b1, b2, b3, b4, b5 = ux & 1, (ux & 2) >> 1, (ux & 4) >> 2, (uy & 2) >> 1, uy & 1, (uy & 4) >> 2
    elif bpp == 16:
        b0, b1, b2, b3, b4, b5 = ux & 1, (ux & 2) >> 1, (ux & 4) >> 2, uy & 1, (uy & 2) >> 1, (uy & 4) >> 2
    elif bpp in (32, 96):
        b0, b1, b2, b3, b4, b5 = ux & 1, (ux & 2) >> 1, uy & 1, (ux & 4) >> 2, (uy & 2) >> 1, (uy & 4) >> 2
    elif bpp == 64:
        b0, b1, b2, b3, b4, b5 = ux & 1, uy & 1, (ux & 2) >> 1, (ux & 4) >> 2, (uy & 2) >> 1, (uy & 4) >> 2
    elif bpp == 128:
        b0, b1, b2, b3, b4, b5 = uy & 1, ux & 1, (ux & 2) >> 1, (ux & 4) >> 2, (uy & 2) >> 1, (uy & 4) >> 2
    else:
        b0, b1, b2, b3, b4, b5 = ux & 1, (ux & 2) >> 1, uy & 1, (ux & 4) >> 2, (uy & 2) >> 1, (uy & 4) >> 2
    return 32 * b5 | 16 * b4 | 8 * b3 | 4 * b2 | b0 | 2 * b1


def addr(x, y, bpp, pitch, tm, pipe_swz, bank_swz):
    bpe = bpp // 8
    if tm in (0, 1, 16):
        return (y * pitch + x) * bpe
    if tm in (2, 3):
        th = 4 if tm == 3 else 1
        mtb = (64 * th * bpp + 7) // 8
        mpr = pitch >> 3
        off = mtb * ((x >> 3) + (y >> 3) * mpr)
        return off + (bpp * pixel_index(x, y, bpp, tm)) // 8
    th = surface_thickness(tm)
    pi = pixel_index(x, y, bpp, tm)
    elem = (bpp * pi + 7) // 8
    pipe = ((y >> 3) ^ (x >> 3)) & 1
    bank = ((y >> 5) ^ (x >> 3)) & 1 | 2 * (((y >> 4) ^ (x >> 4)) & 1)
    swz = pipe_swz + 2 * bank_swz
    bp = pipe + 2 * bank
    rot = 2 if tm in (4, 5, 6, 7, 8, 9, 10, 11) else (1 if tm in (12, 13, 14, 15) else 0)
    bp ^= swz
    bp %= 8
    pipe, bank = bp % 2, bp // 2
    if tm in (5, 9):
        mtp, mth = 16, 32
    elif tm in (6, 10):
        mtp, mth = 8, 64
    else:
        mtp, mth = 32, 16
    mpr = pitch // mtp
    mtb = (th * bpp * mth * mtp + 7) // 8
    moff = ((x // mtp) + mpr * (y // mth)) * mtb
    if is_bank_swapped(tm):
        bsw = bank_swapped_width(tm, bpp, 1, pitch)
        si = mtp * (x // mtp) // bsw
        bank ^= (0, 1, 3, 2, 6, 7, 5, 4, 0, 0)[si & 3]
    total = elem + (moff >> 3)
    return (bank << 9) | (pipe << 8) | (total & 255) | ((total & ~255) << 3)


def swizzle(linear, ew, eh, bpp, pitch, tm, swizzle, size):
    """linear (apertado, ew*eh elementos) -> guardado (size bytes)."""
    bpe = bpp // 8
    pipe_swz = (swizzle >> 8) & 1
    bank_swz = (swizzle >> 9) & 3
    out = bytearray(size)
    maxpos = 0
    for y in range(eh):
        for x in range(ew):
            pos = addr(x, y, bpp, pitch, tm, pipe_swz, bank_swz)
            src = (y * ew + x) * bpe
            assert pos + bpe <= size, \
                "endereço swizzle fora da superfície: %d + %d > %d" % (pos, bpe, size)
            out[pos:pos + bpe] = linear[src:src + bpe]
            maxpos = max(maxpos, pos)
    return bytes(out)


# ---------------------------------------------------------------- padrões

def expand5(v):
    # Arredondamento exato de v*255/31, igual ao decodificador.
    return (510 * v + 31) // 62


def expand6(v):
    return (510 * v + 63) // 126


def rgb565(r, g, b):
    return ((r >> 3) << 11) | ((g >> 2) << 5) | (b >> 3)


def bc1_block(r, g, b):
    c = rgb565(r, g, b)
    return struct.pack("<HH", c, c) + bytes(4)


def bc3_block(r, g, b, a):
    return bytes([a, a]) + bytes(6) + bc1_block(r, g, b)


def bc5_block(r, g):
    return bytes([r, r]) + bytes(6) + bytes([g, g]) + bytes(6)


def block_color(bx, by):
    """Cor do bloco (bx,by): distinta por posição, para o verificador."""
    r = (bx * 37 + 11) % 256
    g = (by * 53 + 7) % 256
    b = ((bx + by) * 29 + 3) % 256
    return r, g, b


def expected_bc(bx, by):
    r, g, b = block_color(bx, by)
    c = rgb565(r, g, b)
    return expand5((c >> 11) & 31), expand6((c >> 5) & 63), expand5(c & 31)


def expected_bc5(bx, by):
    r = (bx * 37 + 11) % 256
    g = (by * 53 + 7) % 256
    nx = r / 255.0 * 2 - 1
    ny = g / 255.0 * 2 - 1
    nz2 = max(0.0, 1 - nx * nx - ny * ny)
    b = round((math.sqrt(nz2) * 0.5 + 0.5) * 255)
    return r, g, b


# ---------------------------------------------------------------- escrita

def be32(v):
    return struct.pack(">I", v & 0xFFFFFFFF)


def write_ftex(path, width, height, fmt, tilemode, swz, mips_linear,
               comp_sel=(0, 1, 2, 3), zero_offsets=False, bad_data_offset=False):
    """mips_linear: lista de bytes lineares (apertados) por mip, já codificados."""
    bpp = {0x31: 64, 0x32: 128, 0x33: 128, 0x34: 64, 0x35: 128, 0x37: 128,
           0x01: 8, 0x07: 16, 0x08: 16, 0x1A: 32}[fmt]
    is_bc = fmt in (0x31, 0x32, 0x33, 0x34, 0x35, 0x37)
    n = len(mips_linear)
    layouts = [mip_layout(bpp, width, height, tilemode, i, is_bc) for i in range(n)]
    # swizzle de cada mip
    image_data = None
    mip_datas = []
    for i, linear in enumerate(mips_linear):
        ew, eh, pitch, tm, size = layouts[i]
        buf = swizzle(linear, ew, eh, bpp, pitch, tm, swz, size)
        if i == 0:
            image_data = buf
        else:
            mip_datas.append(buf)
    mip_total = sum(len(d) for d in mip_datas)
    # offsets dos mips (convenção do SDK): [0] = tamanho da imagem,
    # [i] = soma dos tamanhos dos mips anteriores (1..i)
    offs = [0] * 13
    if n > 1 and not zero_offsets:
        offs[0] = len(image_data)
        acc = 0
        for i in range(1, n - 1):
            acc += len(mip_datas[i - 1])
            offs[i] = acc
    hdr = bytearray(0xC0)
    hdr[0:4] = b"FTEX"
    struct.pack_into(">I", hdr, 0x04, 1)          # dim 2D
    struct.pack_into(">I", hdr, 0x08, width)
    struct.pack_into(">I", hdr, 0x0C, height)
    struct.pack_into(">I", hdr, 0x10, 1)          # depth
    struct.pack_into(">I", hdr, 0x14, n)          # num mips
    struct.pack_into(">I", hdr, 0x18, fmt)
    struct.pack_into(">I", hdr, 0x1C, 0)          # aa
    struct.pack_into(">I", hdr, 0x20, 1)          # use = textura
    struct.pack_into(">I", hdr, 0x24, len(image_data))
    struct.pack_into(">I", hdr, 0x2C, mip_total)
    struct.pack_into(">I", hdr, 0x34, tilemode)
    struct.pack_into(">I", hdr, 0x38, swz)
    struct.pack_into(">I", hdr, 0x3C, 512 * (bpp // 8))
    struct.pack_into(">I", hdr, 0x40, layouts[0][2])  # pitch
    for i in range(13):
        struct.pack_into(">I", hdr, 0x44 + i * 4, offs[i])
    struct.pack_into(">I", hdr, 0x78, 0)          # first mip
    struct.pack_into(">I", hdr, 0x7C, n)          # view mip count
    struct.pack_into(">I", hdr, 0x80, 0)          # first slice
    struct.pack_into(">I", hdr, 0x84, 1)          # num slices
    hdr[0x88:0x8C] = bytes(comp_sel)
    struct.pack_into(">I", hdr, 0xA4, 1)          # array length
    data_off = 0x1000000 if bad_data_offset else 0x10  # 0xB0+0x10 = 0xC0
    struct.pack_into(">i", hdr, 0xB0, data_off)
    mip_start = 0xC0 + len(image_data)
    struct.pack_into(">i", hdr, 0xB4, mip_start - 0xB4)
    with open(path, "wb") as f:
        f.write(bytes(hdr))
        f.write(image_data)
        for d in mip_datas:
            f.write(d)
    return {"layouts": layouts, "image_size": len(image_data),
            "mip_total": mip_total}


def bc7_block(r, g, b, alpha=200):
    """Bloco BC7 modo 6 (1 subset, cor/alfa 7 bits + P-bit, índice 4 bits)
    com os dois endpoints iguais: cor sólida (r,g,b,alpha) com o bit baixo
    zerado (valor de 7 bits = v>>1, P-bit 0)."""
    val = 0
    pos = 0
    def write(v, bits):
        nonlocal val, pos
        val |= (v & ((1 << bits) - 1)) << pos
        pos += bits
    write(1 << 6, 7)  # modo 6
    for v in (r, g, b, alpha):
        write(v >> 1, 7)  # endpoint 0 do canal
        write(v >> 1, 7)  # endpoint 1 do canal
    write(0, 1)  # P-bit endpoint 0
    write(0, 1)  # P-bit endpoint 1
    write(0, 63)  # índices (16*4 - 1 âncora), todos zero
    assert pos == 128
    return val.to_bytes(16, "little")


def linear_bc(width, height, kind, alpha=200):
    """Dados lineares (apertados) de blocos sólidos por posição."""
    bw, bh = (width + 3) // 4, (height + 3) // 4
    out = bytearray()
    for by in range(bh):
        for bx in range(bw):
            r, g, b = block_color(bx, by)
            if kind == "bc1":
                out += bc1_block(r, g, b)
            elif kind == "bc3":
                out += bc3_block(r, g, b, alpha)
            elif kind == "bc5":
                out += bc5_block(r, g)
            elif kind == "bc7":
                out += bc7_block(r, g, b, alpha)
    return bytes(out)


def linear_rgba8(width, height):
    out = bytearray()
    for y in range(height):
        for x in range(width):
            out += bytes([x % 256, y % 256, (x + y) % 256, 255])
    return bytes(out)


def linear_r8(width, height):
    out = bytearray()
    for y in range(height):
        for x in range(width):
            out.append((x * 3 + y * 7) % 256)
    return bytes(out)


def linear_rgb565(width, height):
    out = bytearray()
    for y in range(height):
        for x in range(width):
            r, g, b = (x * 5) % 256, (y * 7) % 256, ((x + y) * 3) % 256
            out += struct.pack("<H", rgb565(r, g, b))
    return bytes(out)


def mips_of(fn, width, height, n):
    """Aplica fn(width,height) em cada mip."""
    return [fn(max(1, width >> i), max(1, height >> i)) for i in range(n)]


def main():
    outdir = sys.argv[1] if len(sys.argv) > 1 else "."
    os.makedirs(outdir, exist_ok=True)

    cases = []

    def case(name, **kw):
        cases.append((name, write_ftex(os.path.join(outdir, name), **kw)))

    case("mk8-bc3-64.ftex", width=64, height=64, fmt=0x33, tilemode=4,
         swz=0, mips_linear=[linear_bc(64, 64, "bc3")])
    case("mk8-bc3-256-mips.ftex", width=256, height=256, fmt=0x33, tilemode=4,
         swz=0, mips_linear=mips_of(lambda w, h: linear_bc(w, h, "bc3"), 256, 256, 9))
    case("mk8-bc1-32-micro.ftex", width=32, height=32, fmt=0x31, tilemode=2,
         swz=0, mips_linear=[linear_bc(32, 32, "bc1")])
    case("mk8-rgba8-16-linear.ftex", width=16, height=16, fmt=0x1A, tilemode=1,
         swz=0, mips_linear=[linear_rgba8(16, 16)])
    case("mk8-rgba8-128-macro.ftex", width=128, height=128, fmt=0x1A, tilemode=4,
         swz=0, mips_linear=mips_of(linear_rgba8, 128, 128, 3))
    case("mk8-bc3-70.ftex", width=70, height=70, fmt=0x33, tilemode=4,
         swz=0, mips_linear=[linear_bc(70, 70, "bc3")])
    case("mk8-rgba8-64-special.ftex", width=64, height=64, fmt=0x1A, tilemode=16,
         swz=0, mips_linear=[linear_rgba8(64, 64)])
    case("mk8-r8-32.ftex", width=32, height=32, fmt=0x01, tilemode=4,
         swz=0, mips_linear=[linear_r8(32, 32)])
    case("mk8-bc5-64-compsel.ftex", width=64, height=64, fmt=0x35, tilemode=4,
         swz=0, mips_linear=[linear_bc(64, 64, "bc5")], comp_sel=(0, 1, 5, 5))
    case("mk8-bc3-64-swz.ftex", width=64, height=64, fmt=0x33, tilemode=4,
         swz=0x300, mips_linear=[linear_bc(64, 64, "bc3")])
    case("mk8-bc3-256-zerooff.ftex", width=256, height=256, fmt=0x33, tilemode=4,
         swz=0, mips_linear=mips_of(lambda w, h: linear_bc(w, h, "bc3"), 256, 256, 3),
         zero_offsets=True, bad_data_offset=True)
    case("mk8-bc3-32-thin2.ftex", width=32, height=32, fmt=0x33, tilemode=5,
         swz=0, mips_linear=[linear_bc(32, 32, "bc3")])
    case("mk8-rgb565-48.ftex", width=48, height=48, fmt=0x08, tilemode=4,
         swz=0, mips_linear=[linear_rgb565(48, 48)])
    case("mk8-bc7-64.ftex", width=64, height=64, fmt=0x37, tilemode=4,
         swz=0, mips_linear=[linear_bc(64, 64, "bc7")])

    # Negativo: BC6 (formato conhecido, sem decodificador).
    hdr = bytearray(0xC0)
    hdr[0:4] = b"FTEX"
    struct.pack_into(">I", hdr, 0x04, 1)
    struct.pack_into(">I", hdr, 0x08, 64)
    struct.pack_into(">I", hdr, 0x0C, 64)
    struct.pack_into(">I", hdr, 0x10, 1)
    struct.pack_into(">I", hdr, 0x14, 1)
    struct.pack_into(">I", hdr, 0x18, 0x36)
    struct.pack_into(">I", hdr, 0x34, 4)
    struct.pack_into(">I", hdr, 0x40, 16)
    struct.pack_into(">I", hdr, 0x84, 1)
    with open(os.path.join(outdir, "mk8-bc6-64.ftex"), "wb") as f:
        f.write(bytes(hdr))
        f.write(bytes(4096))

    for name, info in cases:
        print(f"{name}: {info['layouts']}")
    print("OK: %d arquivos gerados em %s" % (len(cases) + 1, outdir))


if __name__ == "__main__":
    main()
