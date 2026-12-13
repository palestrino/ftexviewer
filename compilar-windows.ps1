# Compila o FtexViewer (Release) e copia o executável para dist\
# Requer o .NET SDK 8: https://dotnet.microsoft.com/download
Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    Write-Host "ERRO: 'dotnet' não encontrado. Instale o .NET SDK 8 em:"
    Write-Host "https://dotnet.microsoft.com/download"
    exit 1
}
dotnet build FtexViewer.sln -c Release
New-Item -ItemType Directory -Force -Path dist | Out-Null
Copy-Item "src\FtexViewer\bin\Release\net472\FtexViewer.exe" dist\ -Force
Copy-Item "src\FtexViewer\bin\Release\net472\FtexViewer.exe.config" dist\ -Force
Copy-Item "README-PTBR.md" dist\ -Force
Write-Host ""
Write-Host "Pronto: dist\FtexViewer.exe"
if (-not (Get-Command makensis -ErrorAction SilentlyContinue)) {
    Write-Host "AVISO: 'makensis' não encontrado — o instalador não foi gerado."
    Write-Host "Instale o NSIS em https://nsis.sourceforge.io/Download"
} else {
    Push-Location instalador
    makensis FtexViewer.nsi
    Copy-Item "FtexViewer-*-Setup.exe" ..\dist\ -Force
    Pop-Location
    Write-Host "Pronto: dist\FtexViewer-*-Setup.exe"
}
