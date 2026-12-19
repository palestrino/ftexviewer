# FtexViewer 1.6.0 — Visualizador de .ftex para Windows

Programa para Windows que abre e mostra imagens em **.ftex** — o formato de
textura da **Fox Engine** (Metal Gear Solid V, PES 2016–2021 / eFootball) e
do **Mario Kart 8 / BFRES** (Wii U) — além de **.ftc / .ftu**
(Independence War 2) e **.dds**.

## Instalar (recomendado)

Rode o `FtexViewer-1.6.0-Setup.exe` (o instalador pergunta o idioma:
português, inglês, espanhol ou russo):

- Instala em `C:\Program Files\FtexViewer` (ou na pasta que você escolher).
- Cria atalhos no Menu Iniciar e na Área de Trabalho.
- Associa os arquivos **.ftex**, **.ftc** e **.ftu** ao programa: depois de
  instalar, dar dois cliques num .ftex ou .dds abre ele direto no FtexViewer.
- Adiciona **Converter para DDS** no menu de contexto do Windows: clique
  com o botão direito num .ftex (ou .ftc/.ftu) e o programa cria o `.dds`;
  num .dds, o menu traz **Converter para PNG**, que cria o `.png` do mesmo
  jeito
  na mesma pasta, com o mesmo nome, sem abrir a janela.
- O desinstalador fica no Painel de Controle e no Menu Iniciar; ele remove
  o programa e a associação (se nenhum outro programa assumiu a extensão).

Não precisa instalar nada: usa o .NET Framework 4.7.2 ou mais novo, que já
vem no Windows 10 e no Windows 11. O programa é um único arquivo — não
precisa de nenhuma DLL ao lado dele.

## Versão portátil (sem instalar)

Só descompactar e dar dois cliques no `FtexViewer.exe`. Para abrir .ftex
com dois cliques sem instalar, clique com o botão direito num .ftex >
**Abrir com** > **Escolher outro aplicativo** > marque **Sempre usar este
aplicativo** e escolha o `FtexViewer.exe`.

> **Extraia tudo antes de abrir:** clique com o botão direito no zip >
> **Extrair tudo...** e rode o `FtexViewer.exe` de dentro da pasta extraída.
> Abrir o exe de dentro do zip (sem extrair) pode falhar, porque o Windows
> só extrai aquele arquivo para uma pasta temporária.

## Como usar

- **Abrir:** `Arquivo > Abrir...` (Ctrl+O), arrastar o arquivo para a janela,
  ou abrir o programa já com o arquivo (dois cliques no .ftex, ou
  `FtexViewer.exe textura.ftex`).
- **Navegar:** a lista da esquerda mostra todas as texturas da mesma pasta.
  Use as setas ◀ ▶ do teclado ou os botões Anterior / Próximo.
- **Zoom:** roda do mouse, botões `+` / `−`, `100%`, `Ajustar` ou duplo clique
  (alterna ajustar / 100%). Arraste com o mouse para mover a imagem.
- **Transparência:** o fundo xadrez mostra onde a imagem é transparente.
  Dá para trocar por preto ou branco no menu `Exibir` ou no seletor `Fundo`.
- **Canais R / G / B / A:** desmarque um canal para ver só os outros
  (útil em normal maps e texturas de material). Desmarcar o `A` mostra a
  imagem opaca.
- **Mipmap:** o seletor `Mipmap` mostra os níveis menores da textura,
  quando o arquivo tem mais de um.
- **Exportar PNG:** `Arquivo > Exportar PNG...` (Ctrl+S) — salva o mip atual
  em PNG, com alfa.
- **Exportar DDS:** `Arquivo > Exportar DDS...` — salva o DDS reconstruído
  (o mesmo que o FtexTool geraria), pronto para abrir no Photoshop, Paint.NET
  ou GIMP. O diálogo já abre na pasta do arquivo .ftex, com o mesmo nome.
- **Converter para DDS pelo menu de contexto:** depois de instalar, clique
  com o botão direito num .ftex, .ftc ou .ftu e escolha **Converter para
  DDS**. O `.dds` é criado na mesma pasta, com o mesmo nome do arquivo
  (se já existir um .dds com esse nome, ele é sobrescrito), sem abrir a
  janela — aparece só uma mensagem dizendo onde o arquivo foi salvo. Dá
  para selecionar vários arquivos de uma vez. Pela linha de comando é
  `FtexViewer.exe /convertdds textura.ftex`. O item no menu de contexto só
  existe na versão instalada; na portátil, use o `Arquivo > Exportar DDS...`
- **Arquivos .dds:** depois de instalar, dar dois cliques num .dds também
  abre ele direto no FtexViewer, e o botão direito num .dds traz
  **Converter para PNG** (cria o `.png` na mesma pasta, mesmo nome,
  sobrescrevendo o que já existir). Pela linha de comando é
  `FtexViewer.exe /convertpng textura.dds`.
- **Copiar imagem:** Ctrl+C — cola a imagem em qualquer editor.
- **Tema claro/escuro:** menu `Opções > Tema` — Claro, Escuro ou
  Automático (acompanha o tema do Windows, inclusive quando ele muda com
  o programa aberto).
- **Idioma:** menu `Opções > Idioma` — Português (Brasil), English (US),
  Español (España) ou Русский. Sem escolha salva, o programa usa o idioma
  do Windows. A escolha de tema e idioma fica guardada em
  `%APPDATA%\FtexViewer\settings.txt`.
- **Atualizações:** `Ajuda > Verificar atualizações...` (ou o botão na
  janela `Ajuda > Sobre o FtexViewer`) consulta a versão mais recente
  publicada e, havendo novidade, baixa e instala **dentro do próprio
  programa**: ele fecha, atualiza e reabre sozinho no arquivo que estava
  aberto (na versão instalada o Windows pede a confirmação de
  administrador, como numa instalação normal).

## Importante: os arquivos .ftexs

No formato Fox Engine, o arquivo `.ftex` guarda **só o cabeçalho**
(tamanho, formato, lista de mips). Os pixels ficam nos arquivos irmãos
`.ftexs`, na **mesma pasta**, com o mesmo nome:

```
uniforme.ftex
uniforme.1.ftexs
uniforme.2.ftexs
```

Se abrir um .ftex e faltar um .ftexs, o programa avisa qual arquivo está
faltando. Copie o .ftexs para a mesma pasta do .ftex e abra de novo.
Arquivos .ftex com os dados embutidos (sem .ftexs) abrem sozinhos.

## Formatos suportados

| Formato | O que abre |
|---|---|
| .ftex Fox Engine | DXT1 (BC1), DXT3 (BC2), DXT5 (BC3), BC7, BGRA 8 bits, luminância; mipmaps; chunks zlib; dados embutidos ou em .ftexs |
| .ftex Mario Kart 8 / BFRES (GX2) | BC1–BC5, BC7, RGBA8, R8, RG8, RGB565 (com deswizzle GX2, mipmaps e seletor de componentes); só texturas 2D, sem MSAA, 1 fatia |
| .ftc / .ftu (IW2) | DXT1 e RGB 24 bits |
| .dds | DXT1/2/3/4/5, BC4/BC5, DX10 (BC1–BC5, BC7, RGBA, BGRA, R8, R8G8), A8R8G8B8, R8G8B8, R5G6B5, A1R5G5B5, A4R4G4B4, luminância; mipmaps |

Arquivos .ftex de pacotes de bola/badge do PES 2021 (badge-server,
ball-server) usam uma assinatura inicial um pouco diferente da Fox Engine
clássica — o programa reconhece os dois tipos pelo cabeçalho.

Limites conhecidos:

- **BC6H** (DDS DX10 e GX2, HDR): o programa avisa que o formato não é
  suportado.
- **Mario Kart 8 / BFRES:** só texturas 2D, sem MSAA e de 1 fatia; formatos
  float, profundidade, NV12 e as variantes UINT/SNORM/SINT do GX2 são
  rejeitados com mensagem. Um `.ftex` extraído de um .bfres **sem** os dados
  de imagem junto não dá para mostrar — o programa avisa.
- **.ftexs sozinho:** não abre — ele não tem cabeçalho. Abra o .ftex.

## Arquivos de teste (pasta `amostras/`)

Arquivos sintéticos gerados por `testes/gerar-amostras.py`, para testar o
programa sem precisar de um .ftex de jogo:

- `amostra-bc1.ftex` (+ `amostra-bc1.1.ftexs`) — DXT1 8x8, quadrantes
  vermelho / verde / azul / branco.
- `amostra-bc3.ftex` (+ `.1.ftexs`, `.2.ftexs`) — DXT5 16x16 com 3 mips:
  esquerda vermelha opaca, direita verde com alfa 128; mip 1 azul, mip 2 branco.
- `amostra-bgra.ftex` — BGRA 4x4 sem compressão, dados embutidos.
- `amostra-bc1-embutido.ftex` — DXT1 8x8 sem nenhum .ftexs.
- `amostra-iw2-dxt1.ftc` e `amostra-iw2-rgb.ftu` — FTEX do Independence War 2.
- `amostra-dds.dds` — DDS DXT5 8x8 com alfa.
- `amostra-sem-ftexs.ftex` — de propósito sem o .ftexs, para ver a mensagem
  de erro.

## Compilar a partir do código-fonte

Requisitos: .NET SDK 8 (ou Visual Studio 2022) no Windows.

```bat
build-windows.bat
```

Ou, no PowerShell:

```powershell
.\compilar-windows.ps1
```

Ou direto com o SDK:

```bat
dotnet build FtexViewer.sln -c Release
```

O executável sai em `src\FtexViewer\bin\Release\net472\`
(`FtexViewer.exe` + `FtexViewer.exe.config` — é um único exe, sem DLL).
Para abrir a solução no Visual Studio, use `FtexViewer.sln`.
Com o NSIS instalado, o `build-windows.bat` também gera o instalador
`instalador\FtexViewer-*-Setup.exe` e copia tudo para `dist\`.

## Se não abrir

1. **Extraia o zip inteiro** (botão direito > Extrair tudo) e rode o exe
   da pasta extraída — não rode de dentro do zip.
2. **SmartScreen:** se aparecer a tela azul "O Windows protegeu o PC",
   clique em **Mais informações** > **Executar mesmo assim**.
3. **Arquivo bloqueado:** se nada acontecer, clique com o botão direito no
   `FtexViewer.exe` > Propriedades e, se houver um botão **Desbloquear**
   no final, marque-o e clique em OK.
4. **.NET Framework:** se aparecer uma mensagem pedindo o .NET Framework,
   instale o [Microsoft .NET Framework 4.8]
   (https://dotnet.microsoft.com/download/dotnet-framework/net48)
   — é gratuito e não precisa reiniciar na maioria dos casos.
5. Se aparecer qualquer outra mensagem de erro, tire um print ou copie o
   texto e me mande — ela diz exatamente o que faltou.

## Ver o log pelo terminal

O programa é gráfico e não escreve nada no terminal — o log vai para o
arquivo **`FtexViewer-log.txt`**, criado ao lado do exe toda vez que ele
roda (ou tenta rodar). Na versão instalada (pasta `Program Files`, onde o
usuário comum não pode escrever), o log vai para a pasta temporária do
usuário: `%TEMP%\FtexViewer-log.txt`. Para ver:

1. No Explorador, abra a pasta do programa, clique na barra de endereço,
   digite `powershell` e aperte Enter — o terminal já abre dentro da pasta.
2. Rode o programa e leia o log:

   ```powershell
   .\FtexViewer.exe
   Get-Content .\FtexViewer-log.txt
   ```

   Se o programa fechar sozinho, o motivo está nas últimas linhas do log.
   Se o arquivo `FtexViewer-log.txt` nem for criado, o exe nem chegou a
   começar (arquivo bloqueado, antivírus ou .NET faltando) — aí vale
   também rodar este comando para ver o código de saída:

   ```powershell
   Start-Process .\FtexViewer.exe -Wait; $LASTEXITCODE
   ```

   (no cmd é `FtexViewer.exe` e depois `type FtexViewer-log.txt`).

3. Copie o conteúdo do log e me mande — ele mostra a versão do .NET,
   a pasta do exe e o erro exato.

### Bônus: FtexDump (linha de comando)

`src\FtexDump` é um conversor em linha de comando (.NET 8) que usa o mesmo
decodificador do visualizador:

```
FtexDump entrada.ftex [saida.bmp] [--dds saida.dds] [--mip N]
```

## Créditos

- Formato Fox Engine documentado pelo projeto **FtexTool** (Atvaark,
  licença MIT) — https://github.com/Atvaark/FtexTool
- Formato FTEX do Independence War 2 documentado no **FtexImagePlugin**
  do Pillow (CC0).
- Este programa é código próprio, licença MIT (veja `LICENSE`).
- Não afiliado à Konami, à Microsoft ou aos autores desses projetos.
