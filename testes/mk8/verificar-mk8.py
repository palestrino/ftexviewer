#!/usr/bin/env python3
"""Verifica o leitor MK8 do FtexViewer: roda o FtexDump em cada .ftex
sintético e confere pixel a pixel contra o padrão esperado.

Uso: python3 verificar-mk8.py [pasta-dos-ftex] [pasta-do-FtexDump]
"""
import math
import os
import subprocess
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from gerar_mk8 import (  # noqa: E402
    block_color, expand5, expand6, expected_bc, expected_bc5, rgb565)

from PIL import Image  # noqa: E402


def expected_pixel(kind, x, y):
    if kind in ("bc1", "bc3"):
        r, g, b = expected_bc(x // 4, y // 4)
        a = 255 if kind == "bc1" else 200
        return (r, g, b, a)
    if kind == "bc5-compsel":
        r, g, _b = expected_bc5(x // 4, y // 4)
        return (r, g, 255, 255)
    if kind == "bc7":
        # Bloco modo 6 sólido: cor do bloco com o bit baixo zerado, alfa 200.
        r, g, b = block_color(x // 4, y // 4)
        return (r & 0xFE, g & 0xFE, b & 0xFE, 200)
    if kind == "rgba8":
        return (x % 256, y % 256, (x + y) % 256, 255)
    if kind == "r8":
        v = (x * 3 + y * 7) % 256
        return (v, v, v, 255)
    if kind == "rgb565":
        r, g, b = (x * 5) % 256, (y * 7) % 256, ((x + y) * 3) % 256
        c = rgb565(r, g, b)
        return (expand5((c >> 11) & 31), expand6((c >> 5) & 63),
                expand5(c & 31), 255)
    raise ValueError(kind)


def check_bmp(bmp_path, kind, width, height):
    # O BMP do FtexDump é 32bpp BGRA sem compressão, top-down, dados no
    # offset 54 — lê direto (o PIL descarta o alfa do BMP 32bpp).
    with open(bmp_path, "rb") as f:
        data = f.read()
    if len(data) < 54 + width * height * 4:
        return "BMP curto: %d bytes" % len(data)
    bad = 0
    first = None
    for y in range(height):
        for x in range(width):
            o = 54 + (y * width + x) * 4
            b, g, r, a = data[o], data[o + 1], data[o + 2], data[o + 3]
            exp = expected_pixel(kind, x, y)
            got = (r, g, b, a)
            if got != exp:
                bad += 1
                if first is None:
                    first = (x, y, got, exp)
    if bad:
        return "%d px errados de %d; primeiro em %s: obtido %s, esperado %s" % (
            bad, width * height, first[:2], first[2], first[3])
    return None


def run_dump(dump_dll, ftex, out_bmp, mip):
    dotnet = "dotnet"
    import shutil
    if shutil.which("dotnet") is None:
        dotnet = os.path.expanduser("~/dotnet/dotnet")
    cmd = [dotnet, dump_dll, ftex, out_bmp, "--mip", str(mip)]
    p = subprocess.run(cmd, capture_output=True, text=True, timeout=120)
    return p


def main():
    ftex_dir = sys.argv[1] if len(sys.argv) > 1 else "."
    dump_dir = (sys.argv[2] if len(sys.argv) > 2 else
                os.path.expanduser("~/workspace/ftex-viewer/src/FtexDump/"
                                   "bin/Release/net8.0"))
    dump_dll = os.path.join(dump_dir, "FtexDump.dll")
    if not os.path.exists(dump_dll):
        print("FtexDump não encontrado em %s — compile a solução primeiro." % dump_dll)
        return 1

    # (arquivo, kind, largura, altura, mips a conferir)
    cases = [
        ("mk8-bc3-64.ftex", "bc3", 64, 64, [0]),
        ("mk8-bc3-256-mips.ftex", "bc3", 256, 256, [0, 1, 2, 3, 4, 8]),
        ("mk8-bc1-32-micro.ftex", "bc1", 32, 32, [0]),
        ("mk8-rgba8-16-linear.ftex", "rgba8", 16, 16, [0]),
        ("mk8-rgba8-128-macro.ftex", "rgba8", 128, 128, [0, 1, 2]),
        ("mk8-bc3-70.ftex", "bc3", 70, 70, [0]),
        ("mk8-rgba8-64-special.ftex", "rgba8", 64, 64, [0]),
        ("mk8-r8-32.ftex", "r8", 32, 32, [0]),
        ("mk8-bc5-64-compsel.ftex", "bc5-compsel", 64, 64, [0]),
        ("mk8-bc3-64-swz.ftex", "bc3", 64, 64, [0]),
        ("mk8-bc3-256-zerooff.ftex", "bc3", 256, 256, [0, 1, 2]),
        ("mk8-bc3-32-thin2.ftex", "bc3", 32, 32, [0]),
        ("mk8-rgb565-48.ftex", "rgb565", 48, 48, [0]),
        ("mk8-bc7-64.ftex", "bc7", 64, 64, [0]),
    ]

    passed = failed = 0
    for name, kind, w, h, mips in cases:
        path = os.path.join(ftex_dir, name)
        for mip in mips:
            mw, mh = max(1, w >> mip), max(1, h >> mip)
            out = os.path.join(ftex_dir, name.replace(".ftex", "-m%d.bmp" % mip))
            p = run_dump(dump_dll, path, out, mip)
            label = "%s mip %d" % (name, mip)
            if p.returncode != 0:
                print("FALHOU %-32s FtexDump retornou %d:\n%s" % (
                    label, p.returncode, p.stdout + p.stderr))
                failed += 1
                continue
            err = check_bmp(out, kind, mw, mh)
            if err:
                print("FALHOU %-32s %s" % (label, err))
                failed += 1
            else:
                print("OK     %-32s %dx%d conferido" % (label, mw, mh))
                passed += 1

    # Negativo: BC6 deve dar erro claro, não crash.
    p = run_dump(dump_dll, os.path.join(ftex_dir, "mk8-bc6-64.ftex"),
                 os.path.join(ftex_dir, "mk8-bc6-64.bmp"), 0)
    if p.returncode != 0 and "BC6" in (p.stdout + p.stderr):
        print("OK     mk8-bc6-64.ftex rejeitado com mensagem clara")
        passed += 1
    else:
        print("FALHOU mk8-bc6-64.ftex: retorno %d, saída:\n%s" % (
            p.returncode, p.stdout + p.stderr))
        failed += 1

    print("\n%d passaram, %d falharam" % (passed, failed))
    return 1 if failed else 0


if __name__ == "__main__":
    sys.exit(main())
