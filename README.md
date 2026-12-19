# FtexViewer

Visualizador de texturas **.ftex** para Windows — Fox Engine (Metal Gear
Solid V, PES 2016–2021 / eFootball) e Mario Kart 8 / BFRES (Wii U), além de
**.ftc / .ftu** (Independence War 2) e **.dds**.

Texture viewer for Windows: **.ftex** from the Fox Engine (Metal Gear Solid V,
PES 2016–2021 / eFootball) and Mario Kart 8 / BFRES (Wii U), plus
**.ftc / .ftu** (Independence War 2) and **.dds**.

![FtexViewer](src/FtexViewer/app.png)

## Download

Baixe a versão mais recente em
[Releases](https://github.com/palestrino/ftexviewer/releases) — o zip traz o
instalador (`FtexViewer-*-Setup.exe`, associa .ftex/.ftc/.ftu/.dds e
adiciona "Converter para DDS"/"Converter para PNG" ao menu de contexto) e a versão portátil.

Get the latest version from
[Releases](https://github.com/palestrino/ftexviewer/releases) — the zip
contains the installer (file associations for .ftex/.ftc/.ftu/.dds +
"Convert to DDS"/"Convert to PNG" context menu)
and a portable build. Requires .NET Framework 4.7.2+ (built into Windows
10/11). Single executable, no extra DLLs.

## Recursos / Features

- Fox Engine FTEX: DXT1, DXT3, DXT5, BC7, BGRA e luminância, com os arquivos
  .ftexs irmãos (inclusive a assinatura variante dos packs de bola/badge do
  PES 2021)
- Mario Kart 8 / BFRES (GX2): BC1–5, BC7, RGBA8, R8, RG8, RGB565 (2D, sem
  MSAA, 1 fatia; BC6 e float sem suporte)
- Independence War 2 (.ftc/.ftu): DXT1 e RGB
- DDS: DXT1/3/5, BC4/BC5/BC7, DX10 e formatos sem compressão
- Exportar PNG e DDS, copiar imagem, canais R/G/B/A, mipmaps, zoom
- Tema claro/escuro/automático e 4 idiomas: pt-BR, en-US, es-ES, ru-RU

Documentação completa em português: [README-PTBR.md](README-PTBR.md).

## Compilar / Build

`build-windows.bat` ou `compilar-windows.ps1` (precisa do SDK do .NET;
o instalador usa NSIS). O decodificador fica em `src/FtexViewer.Core` e é
compilado dentro do exe. `src/FtexDump` é uma ferramenta de linha de comando
bônus para converter .ftex em BMP/DDS.

## Créditos / Credits

Baseado na documentação do formato Fox Engine do projeto
[FtexTool](https://github.com/Atvaark/FtexTool) (Atvaark, licença MIT) e na
especificação FTEX do Pillow (CC0). Não afiliado à Konami, à Nintendo, à
Microsoft ou aos autores desses projetos.

Licença MIT — veja [LICENSE](LICENSE).
