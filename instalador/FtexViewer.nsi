; FtexViewer — instalador para Windows (NSIS 3)
; Gera: FtexViewer-1.6.0-Setup.exe
; Rodar a partir desta pasta (instalador/):
;   makensis FtexViewer.nsi
;
; O instalador:
;   - instala em C:\Program Files\FtexViewer (pede permissão de admin)
;   - cria atalhos no Menu Iniciar e na Área de Trabalho
;   - associa .ftex, .ftc, .ftu e .dds ao FtexViewer (dois cliques abrem nele)
;   - registra o desinstalador no Painel de Controle
; O desinstalador remove o programa, os atalhos e as associações
; (só devolve a extensão se ela ainda apontar para o FtexViewer).

!define APPNAME "FtexViewer"
!define VERSION "1.6.0"
!define PUBLISHER "FtexViewer"

Name "${APPNAME} ${VERSION}"
OutFile "FtexViewer-${VERSION}-Setup.exe"
InstallDir "$PROGRAMFILES\${APPNAME}"
RequestExecutionLevel admin
SetCompressor /SOLID lzma

; Lê a pasta da instalação anterior (visão 64 bits do registro, a mesma
; que a seção de instalação usa) para reinstalar no mesmo lugar.

; Informações de versão do próprio setup.exe
VIProductVersion "${VERSION}.0"
VIAddVersionKey "ProductName" "${APPNAME}"
VIAddVersionKey "ProductVersion" "${VERSION}"
VIAddVersionKey "FileVersion" "${VERSION}.0"
VIAddVersionKey "FileDescription" "Instalador do ${APPNAME} ${VERSION}"
VIAddVersionKey "CompanyName" "${PUBLISHER}"
VIAddVersionKey "LegalCopyright" "Licença MIT"

; Páginas (interface moderna, em português)
!include "MUI2.nsh"
!define MUI_ABORTWARNING
!define MUI_WELCOMEPAGE_TITLE "$(WelcomeTitle)"
!define MUI_WELCOMEPAGE_TEXT "$(WelcomeText)"
!define MUI_FINISHPAGE_RUN "$INSTDIR\${APPNAME}.exe"
!define MUI_FINISHPAGE_RUN_TEXT "$(RunApp)"
!define MUI_FINISHPAGE_LINK "$(ReadMeLink)"
!define MUI_FINISHPAGE_LINK_LOCATION "$INSTDIR\LEIA-ME.txt"
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!define MUI_LANGDLL_REGISTRY_ROOT "HKLM"
!define MUI_LANGDLL_REGISTRY_KEY "Software\${APPNAME}"
!define MUI_LANGDLL_REGISTRY_VALUENAME "Installer Language"
!insertmacro MUI_LANGUAGE "PortugueseBR"
!insertmacro MUI_LANGUAGE "English"
!insertmacro MUI_LANGUAGE "Spanish"
!insertmacro MUI_LANGUAGE "Russian"

; Textos próprios do instalador nos 4 idiomas
LangString WelcomeTitle ${LANG_PORTUGUESEBR} "Bem-vindo ao instalador do ${APPNAME}"
LangString WelcomeTitle ${LANG_ENGLISH} "Welcome to the ${APPNAME} installer"
LangString WelcomeTitle ${LANG_SPANISH} "Bienvenido al instalador de ${APPNAME}"
LangString WelcomeTitle ${LANG_RUSSIAN} "Добро пожаловать в установщик ${APPNAME}"
LangString WelcomeText ${LANG_PORTUGUESEBR} "Este assistente instala o ${APPNAME} ${VERSION} no seu computador.$\r$\n$\r$\nO ${APPNAME} abre imagens .ftex (Fox Engine e Mario Kart 8 / BFRES), .ftc / .ftu e .dds. Depois de instalar, dar dois cliques num arquivo .ftex ou .dds abre ele direto no programa."
LangString WelcomeText ${LANG_ENGLISH} "This wizard installs ${APPNAME} ${VERSION} on your computer.$\r$\n$\r$\n${APPNAME} opens .ftex images (Fox Engine and Mario Kart 8 / BFRES), .ftc / .ftu and .dds. After installing, double-clicking a .ftex or .dds file opens it right in the program."
LangString WelcomeText ${LANG_SPANISH} "Este asistente instala ${APPNAME} ${VERSION} en tu computadora.$\r$\n$\r$\n${APPNAME} abre imágenes .ftex (Fox Engine y Mario Kart 8 / BFRES), .ftc / .ftu y .dds. Después de instalar, hacer doble clic en un archivo .ftex o .dds lo abre directamente en el programa."
LangString WelcomeText ${LANG_RUSSIAN} "Этот мастер установит ${APPNAME} ${VERSION} на ваш компьютер.$\r$\n$\r$\n${APPNAME} открывает изображения .ftex (Fox Engine и Mario Kart 8 / BFRES), .ftc / .ftu и .dds. После установки двойной щелчок по файлу .ftex или .dds откроет его прямо в программе."
LangString RunApp ${LANG_PORTUGUESEBR} "Abrir o ${APPNAME}"
LangString RunApp ${LANG_ENGLISH} "Open ${APPNAME}"
LangString RunApp ${LANG_SPANISH} "Abrir ${APPNAME}"
LangString RunApp ${LANG_RUSSIAN} "Открыть ${APPNAME}"
LangString ReadMeLink ${LANG_PORTUGUESEBR} "Leia o arquivo LEIA-ME.txt"
LangString ReadMeLink ${LANG_ENGLISH} "Read the LEIA-ME.txt file"
LangString ReadMeLink ${LANG_SPANISH} "Lee el archivo LEIA-ME.txt"
LangString ReadMeLink ${LANG_RUSSIAN} "Прочитать файл LEIA-ME.txt"
LangString SecInstallName ${LANG_PORTUGUESEBR} "Instalar"
LangString SecInstallName ${LANG_ENGLISH} "Install"
LangString SecInstallName ${LANG_SPANISH} "Instalar"
LangString SecInstallName ${LANG_RUSSIAN} "Установить"
LangString UninstallShortcut ${LANG_PORTUGUESEBR} "Desinstalar ${APPNAME}"
LangString UninstallShortcut ${LANG_ENGLISH} "Uninstall ${APPNAME}"
LangString UninstallShortcut ${LANG_SPANISH} "Desinstalar ${APPNAME}"
LangString UninstallShortcut ${LANG_RUSSIAN} "Удалить ${APPNAME}"
LangString FtexDescription ${LANG_PORTUGUESEBR} "Textura FTEX"
LangString FtexDescription ${LANG_ENGLISH} "FTEX texture"
LangString FtexDescription ${LANG_SPANISH} "Textura FTEX"
LangString FtexDescription ${LANG_RUSSIAN} "Текстура FTEX"
LangString FtexIwDescription ${LANG_PORTUGUESEBR} "Textura FTEX (Independence War 2)"
LangString FtexIwDescription ${LANG_ENGLISH} "FTEX texture (Independence War 2)"
LangString FtexIwDescription ${LANG_SPANISH} "Textura FTEX (Independence War 2)"
LangString FtexIwDescription ${LANG_RUSSIAN} "Текстура FTEX (Independence War 2)"
LangString ConvertToDds ${LANG_PORTUGUESEBR} "Converter para DDS"
LangString ConvertToDds ${LANG_ENGLISH} "Convert to DDS"
LangString ConvertToDds ${LANG_SPANISH} "Convertir a DDS"
LangString ConvertToDds ${LANG_RUSSIAN} "Преобразовать в DDS"
LangString DdsDescription ${LANG_PORTUGUESEBR} "Textura DDS"
LangString DdsDescription ${LANG_ENGLISH} "DDS texture"
LangString DdsDescription ${LANG_SPANISH} "Textura DDS"
LangString DdsDescription ${LANG_RUSSIAN} "Текстура DDS"
LangString ConvertToPng ${LANG_PORTUGUESEBR} "Converter para PNG"
LangString ConvertToPng ${LANG_ENGLISH} "Convert to PNG"
LangString ConvertToPng ${LANG_SPANISH} "Convertir a PNG"
LangString ConvertToPng ${LANG_RUSSIAN} "Преобразовать в PNG"
LangString LockedInstall ${LANG_PORTUGUESEBR} "O ${APPNAME} está aberto e o Windows não deixa atualizar o programa em uso.$\r$\n$\r$\nFeche o ${APPNAME} e clique em Repetir para continuar a instalação."
LangString LockedInstall ${LANG_ENGLISH} "${APPNAME} is open and Windows will not update a program that is in use.$\r$\n$\r$\nClose ${APPNAME} and click Retry to continue the installation."
LangString LockedInstall ${LANG_SPANISH} "${APPNAME} está abierto y Windows no permite actualizar un programa en uso.$\r$\n$\r$\nCierra ${APPNAME} y haz clic en Reintentar para continuar la instalación."
LangString LockedInstall ${LANG_RUSSIAN} "${APPNAME} открыт, и Windows не позволяет обновить используемую программу.$\r$\n$\r$\nЗакройте ${APPNAME} и нажмите «Повтор», чтобы продолжить установку."
LangString LockedInstallAbort ${LANG_PORTUGUESEBR} "Instalação cancelada: feche o ${APPNAME} e tente de novo."
LangString LockedInstallAbort ${LANG_ENGLISH} "Installation cancelled: close ${APPNAME} and try again."
LangString LockedInstallAbort ${LANG_SPANISH} "Instalación cancelada: cierra ${APPNAME} e inténtalo de nuevo."
LangString LockedInstallAbort ${LANG_RUSSIAN} "Установка отменена: закройте ${APPNAME} и попробуйте снова."
LangString LockedUninstall ${LANG_PORTUGUESEBR} "O ${APPNAME} está aberto e o Windows não deixa remover o programa em uso.$\r$\n$\r$\nFeche o ${APPNAME} e clique em Repetir para continuar a desinstalação."
LangString LockedUninstall ${LANG_ENGLISH} "${APPNAME} is open and Windows will not remove a program that is in use.$\r$\n$\r$\nClose ${APPNAME} and click Retry to continue uninstalling."
LangString LockedUninstall ${LANG_SPANISH} "${APPNAME} está abierto y Windows no permite eliminar un programa en uso.$\r$\n$\r$\nCierra ${APPNAME} y haz clic en Reintentar para continuar la desinstalación."
LangString LockedUninstall ${LANG_RUSSIAN} "${APPNAME} открыт, и Windows не позволяет удалить используемую программу.$\r$\n$\r$\nЗакройте ${APPNAME} и нажмите «Повтор», чтобы продолжить удаление."
LangString LockedUninstallAbort ${LANG_PORTUGUESEBR} "Desinstalação cancelada: feche o ${APPNAME} e tente de novo."
LangString LockedUninstallAbort ${LANG_ENGLISH} "Uninstall cancelled: close ${APPNAME} and try again."
LangString LockedUninstallAbort ${LANG_SPANISH} "Desinstalación cancelada: cierra ${APPNAME} e inténtalo de nuevo."
LangString LockedUninstallAbort ${LANG_RUSSIAN} "Удаление отменено: закройте ${APPNAME} и попробуйте снова."

; O desinstalador usa o mesmo idioma escolhido na instalação.
Function un.onInit
    SetRegView 64
    !insertmacro MUI_UNGETLANGUAGE
FunctionEnd

Function .onInit
    SetRegView 64
    !insertmacro MUI_LANGDLL_DISPLAY
    ReadRegStr $0 HKLM "SOFTWARE\${APPNAME}" "InstallDir"
    StrCmp $0 "" done
    StrCpy $INSTDIR $0
  done:
FunctionEnd

; ---------------------------------------------------------------------------
; Função auxiliar: associa uma extensão ao ProgID do FtexViewer.
; Chamar com (nesta ordem): Push ".ftex" / Push "FtexViewer.ftex" /
; Push "Textura FTEX" / Push "convertdds" / Push "$(ConvertToDds)" /
; Call RegisterExtension  (o verbo é a opção do menu de contexto)
; ---------------------------------------------------------------------------
Function RegisterExtension
    Pop $4 ; rótulo do item do menu de contexto
    Pop $3 ; verbo do menu de contexto (convertdds / convertpng)
    Pop $2 ; descrição
    Pop $1 ; ProgID
    Pop $0 ; extensão
    WriteRegStr HKCR "$0" "" "$1"
    WriteRegStr HKCR "$1" "" "$2"
    WriteRegStr HKCR "$1\DefaultIcon" "" "$INSTDIR\${APPNAME}.exe,0"
    WriteRegStr HKCR "$1\shell\open\command" "" '"$INSTDIR\${APPNAME}.exe" "%1"'
    ; Item de conversão no menu de contexto do Explorer ("Converter para
    ; DDS" no .ftex, "Converter para PNG" no .dds): converte o arquivo na
    ; mesma pasta, sem abrir a janela.
    WriteRegStr HKCR "$1\shell\$3" "" "$4"
    WriteRegStr HKCR "$1\shell\$3" "Icon" "$INSTDIR\${APPNAME}.exe,0"
    WriteRegStr HKCR "$1\shell\$3" "MultiSelectModel" "Player"
    WriteRegStr HKCR "$1\shell\$3\command" "" '"$INSTDIR\${APPNAME}.exe" /$3 "%1"'
FunctionEnd

; Remove a extensão só se ela ainda apontar para o nosso ProgID
; (não rouba a extensão de outro programa instalado depois).
; Chamar com: Push ".ftex" / Push "FtexViewer.ftex" / Call un.RemoveExtensionIfOurs
Function un.RemoveExtensionIfOurs
    Pop $1 ; ProgID esperado
    Pop $0 ; extensão
    ReadRegStr $2 HKCR "$0" ""
    StrCmp $2 "$1" 0 +2
    DeleteRegKey HKCR "$0"
FunctionEnd

; ---------------------------------------------------------------------------
; Se o FtexViewer estiver aberto, o Windows trava o .exe e a cópia falha
; com "Erro ao abrir o arquivo para gravação". Testa abrindo o arquivo em
; modo append (não altera nada) e pede para fechar o programa.
; ---------------------------------------------------------------------------
Function EnsureExeNotLocked
  retry:
    IfFileExists "$INSTDIR\${APPNAME}.exe" 0 done
    ClearErrors
    FileOpen $0 "$INSTDIR\${APPNAME}.exe" a
    IfErrors locked
    FileClose $0
    Goto done
  locked:
    MessageBox MB_RETRYCANCEL|MB_ICONEXCLAMATION "$(LockedInstall)" IDRETRY retry
    Abort "$(LockedInstallAbort)"
  done:
FunctionEnd

Function un.EnsureExeNotLocked
  retry:
    IfFileExists "$INSTDIR\${APPNAME}.exe" 0 done
    ClearErrors
    FileOpen $0 "$INSTDIR\${APPNAME}.exe" a
    IfErrors locked
    FileClose $0
    Goto done
  locked:
    MessageBox MB_RETRYCANCEL|MB_ICONEXCLAMATION "$(LockedUninstall)" IDRETRY retry
    Abort "$(LockedUninstallAbort)"
  done:
FunctionEnd

Section "$(SecInstallName)" SecInstall
    SetRegView 64
    Call EnsureExeNotLocked
    SetOutPath "$INSTDIR"

    File "..\src\FtexViewer\bin\Release\net472\FtexViewer.exe"
    File "..\src\FtexViewer\bin\Release\net472\FtexViewer.exe.config"
    File "/oname=LEIA-ME.txt" "..\README-PTBR.md"
    File "/oname=LICENSE.txt" "..\LICENSE"

    WriteUninstaller "$INSTDIR\Uninstall.exe"

    ; Pasta de instalação (para futuras versões encontrarem a atual)
    WriteRegStr HKLM "SOFTWARE\${APPNAME}" "InstallDir" "$INSTDIR"
    WriteRegStr HKLM "SOFTWARE\${APPNAME}" "Version" "${VERSION}"

    ; Associações de arquivo
    Push ".ftex"
    Push "FtexViewer.ftex"
    Push "$(FtexDescription)"
    Push "convertdds"
    Push "$(ConvertToDds)"
    Call RegisterExtension
    Push ".ftc"
    Push "FtexViewer.ftc"
    Push "$(FtexIwDescription)"
    Push "convertdds"
    Push "$(ConvertToDds)"
    Call RegisterExtension
    Push ".ftu"
    Push "FtexViewer.ftu"
    Push "$(FtexIwDescription)"
    Push "convertdds"
    Push "$(ConvertToDds)"
    Call RegisterExtension
    Push ".dds"
    Push "FtexViewer.dds"
    Push "$(DdsDescription)"
    Push "convertpng"
    Push "$(ConvertToPng)"
    Call RegisterExtension

    ; Atalhos
    CreateDirectory "$SMPROGRAMS\${APPNAME}"
    CreateShortcut "$SMPROGRAMS\${APPNAME}\${APPNAME}.lnk" "$INSTDIR\${APPNAME}.exe"
    CreateShortcut "$SMPROGRAMS\${APPNAME}\$(UninstallShortcut).lnk" "$INSTDIR\Uninstall.exe"
    CreateShortcut "$DESKTOP\${APPNAME}.lnk" "$INSTDIR\${APPNAME}.exe"

    ; Entrada no Painel de Controle (Adicionar ou remover programas)
    WriteRegStr HKLM "SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\${APPNAME}" "DisplayName" "${APPNAME} ${VERSION}"
    WriteRegStr HKLM "SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\${APPNAME}" "DisplayVersion" "${VERSION}"
    WriteRegStr HKLM "SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\${APPNAME}" "Publisher" "${PUBLISHER}"
    WriteRegStr HKLM "SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\${APPNAME}" "InstallLocation" "$INSTDIR"
    WriteRegStr HKLM "SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\${APPNAME}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
    WriteRegDWORD HKLM "SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\${APPNAME}" "NoModify" 1
    WriteRegDWORD HKLM "SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\${APPNAME}" "NoRepair" 1

    ; Avisa o Explorer para atualizar os ícones das extensões
    System::Call 'shell32.dll::SHChangeNotify(i, i, i, i) v (0x08000000, 0, 0, 0)'
SectionEnd

Section "Uninstall"
    SetRegView 64
    Call un.EnsureExeNotLocked

    Delete "$INSTDIR\${APPNAME}.exe"
    Delete "$INSTDIR\${APPNAME}.exe.config"
    Delete "$INSTDIR\LEIA-ME.txt"
    Delete "$INSTDIR\LICENSE.txt"
    Delete "$INSTDIR\Uninstall.exe"

    Delete "$SMPROGRAMS\${APPNAME}\${APPNAME}.lnk"
    Delete "$SMPROGRAMS\${APPNAME}\$(UninstallShortcut).lnk"
    Delete "$SMPROGRAMS\${APPNAME}\Desinstalar ${APPNAME}.lnk"
    Delete "$SMPROGRAMS\${APPNAME}\Uninstall ${APPNAME}.lnk"
    Delete "$SMPROGRAMS\${APPNAME}\Удалить ${APPNAME}.lnk"
    RMDir "$SMPROGRAMS\${APPNAME}"
    Delete "$DESKTOP\${APPNAME}.lnk"

    ; Associações: remove a extensão só se ainda for nossa
    Push ".ftex"
    Push "FtexViewer.ftex"
    Call un.RemoveExtensionIfOurs
    Push ".ftc"
    Push "FtexViewer.ftc"
    Call un.RemoveExtensionIfOurs
    Push ".ftu"
    Push "FtexViewer.ftu"
    Call un.RemoveExtensionIfOurs
    Push ".dds"
    Push "FtexViewer.dds"
    Call un.RemoveExtensionIfOurs
    DeleteRegKey HKCR "FtexViewer.ftex"
    DeleteRegKey HKCR "FtexViewer.ftc"
    DeleteRegKey HKCR "FtexViewer.ftu"
    DeleteRegKey HKCR "FtexViewer.dds"

    DeleteRegKey HKLM "SOFTWARE\${APPNAME}"
    DeleteRegKey HKLM "SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\${APPNAME}"

    RMDir "$INSTDIR"

    System::Call 'shell32.dll::SHChangeNotify(i, i, i, i) v (0x08000000, 0, 0, 0)'
SectionEnd
