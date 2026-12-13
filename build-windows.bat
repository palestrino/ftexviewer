@echo off
REM Compila o FtexViewer (Release) e copia o executável para dist\
REM Requer o .NET SDK 8: https://dotnet.microsoft.com/download
setlocal
cd /d "%~dp0"
where dotnet >nul 2>&1
if errorlevel 1 (
    echo ERRO: 'dotnet' nao encontrado. Instale o .NET SDK 8 em:
    echo https://dotnet.microsoft.com/download
    pause
    exit /b 1
)
dotnet build FtexViewer.sln -c Release
if errorlevel 1 (
    echo ERRO na compilacao.
    pause
    exit /b 1
)
if not exist dist mkdir dist
copy /y "src\FtexViewer\bin\Release\net472\FtexViewer.exe" dist\
copy /y "src\FtexViewer\bin\Release\net472\FtexViewer.exe.config" dist\
copy /y README-PTBR.md dist\
echo.
echo Pronto: dist\FtexViewer.exe
where makensis >nul 2>&1
if errorlevel 1 (
    echo AVISO: 'makensis' nao encontrado - o instalador nao foi gerado.
    echo Instale o NSIS em https://nsis.sourceforge.io/Download
) else (
    cd instalador
    makensis FtexViewer.nsi
    if errorlevel 1 (
        echo ERRO ao gerar o instalador.
        pause
        exit /b 1
    )
    copy /y FtexViewer-*-Setup.exe ..\dist\
    cd ..
    echo Pronto: dist\FtexViewer-*-Setup.exe
)
pause
