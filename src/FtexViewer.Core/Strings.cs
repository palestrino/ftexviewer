using System;
using System.Collections.Generic;

namespace FtexViewer.Core
{
    /// <summary>Idiomas da interface: português (Brasil), inglês (EUA),
    /// espanhol (Espanha) e russo.</summary>
    public enum AppLanguage
    {
        PtBr = 0,
        EnUs = 1,
        EsEs = 2,
        RuRu = 3
    }

    /// <summary>
    /// Textos da interface e das mensagens de erro nos 4 idiomas.
    /// Cada chave tem um vetor { pt-BR, en-US, es-ES, ru-RU }.
    /// O padrão é pt-BR (o FtexDump continua em português); o programa
    /// gráfico troca L.Current conforme a configuração do usuário.
    /// </summary>
    public static class L
    {
        public static AppLanguage Current = AppLanguage.PtBr;

        public static string T(string key)
        {
            string[] variants;
            if (!Table.TryGetValue(key, out variants)) return key;
            int i = (int)Current;
            if (i < 0 || i >= variants.Length || variants[i] == null) i = 0;
            return variants[i];
        }

        public static string T(string key, params object[] args)
        {
            return string.Format(T(key), args);
        }

        private static readonly Dictionary<string, string[]> Table =
            new Dictionary<string, string[]>
        {
            // ----- janela, menus e barra de ferramentas -----
            { "app.title", new[] {
                "FtexViewer — Visualizador de .ftex",
                "FtexViewer — .ftex viewer",
                "FtexViewer — Visor de .ftex",
                "FtexViewer — Просмотр .ftex" } },
            { "menu.file", new[] { "Arquivo", "File", "Archivo", "Файл" } },
            { "menu.open", new[] { "Abrir...", "Open...", "Abrir...", "Открыть..." } },
            { "menu.openFolder", new[] {
                "Abrir pasta...", "Open folder...", "Abrir carpeta...", "Открыть папку..." } },
            { "menu.exportPng", new[] {
                "Exportar PNG...", "Export PNG...", "Exportar PNG...", "Экспорт PNG..." } },
            { "menu.exportDds", new[] {
                "Exportar DDS...", "Export DDS...", "Exportar DDS...", "Экспорт DDS..." } },
            { "menu.copy", new[] {
                "Copiar imagem", "Copy image", "Copiar imagen", "Копировать изображение" } },
            { "menu.exit", new[] { "Sair", "Exit", "Salir", "Выход" } },
            { "menu.view", new[] { "Exibir", "View", "Ver", "Вид" } },
            { "menu.fit", new[] {
                "Ajustar à janela", "Fit to window", "Ajustar a la ventana", "Вписать в окно" } },
            { "menu.zoom100", new[] {
                "Zoom 100%", "Zoom 100%", "Zoom 100%", "Масштаб 100%" } },
            { "menu.zoomIn", new[] { "Ampliar", "Zoom in", "Ampliar", "Увеличить" } },
            { "menu.zoomOut", new[] { "Reduzir", "Zoom out", "Reducir", "Уменьшить" } },
            { "menu.bgChecker", new[] {
                "Fundo xadrez (transparência)",
                "Checkerboard background (transparency)",
                "Fondo de damero (transparencia)",
                "Фон «шахматка» (прозрачность)" } },
            { "menu.bgBlack", new[] {
                "Fundo preto", "Black background", "Fondo negro", "Чёрный фон" } },
            { "menu.bgWhite", new[] {
                "Fundo branco", "White background", "Fondo blanco", "Белый фон" } },
            { "menu.options", new[] { "Opções", "Options", "Opciones", "Параметры" } },
            { "menu.theme", new[] { "Tema", "Theme", "Tema", "Тема" } },
            { "menu.themeLight", new[] { "Claro", "Light", "Claro", "Светлая" } },
            { "menu.themeDark", new[] { "Escuro", "Dark", "Oscuro", "Тёмная" } },
            { "menu.themeAuto", new[] {
                "Automático (Windows)", "Automatic (Windows)",
                "Automático (Windows)", "Автоматически (Windows)" } },
            { "menu.language", new[] { "Idioma", "Language", "Idioma", "Язык" } },
            { "menu.help", new[] { "Ajuda", "Help", "Ayuda", "Справка" } },
            { "menu.about", new[] {
                "Sobre o FtexViewer", "About FtexViewer",
                "Acerca de FtexViewer", "О программе FtexViewer" } },
            { "menu.checkUpdates", new[] {
                "Verificar atualizações...", "Check for updates...",
                "Buscar actualizaciones...", "Проверить обновления..." } },
            { "tool.open", new[] { "Abrir", "Open", "Abrir", "Открыть" } },
            { "tool.folder", new[] { "Pasta", "Folder", "Carpeta", "Папка" } },
            { "tool.prev", new[] {
                "◀ Anterior", "◀ Previous", "◀ Anterior", "◀ Назад" } },
            { "tool.next", new[] {
                "Próximo ▶", "Next ▶", "Siguiente ▶", "Вперёд ▶" } },
            { "tool.fit", new[] { "Ajustar", "Fit", "Ajustar", "Вписать" } },
            { "tool.exportPng", new[] {
                "Exportar PNG", "Export PNG", "Exportar PNG", "Экспорт PNG" } },
            { "tool.exportDds", new[] {
                "Exportar DDS", "Export DDS", "Exportar DDS", "Экспорт DDS" } },
            { "tool.copy", new[] { "Copiar", "Copy", "Copiar", "Копировать" } },
            { "zoom.fit", new[] { "Ajustar", "Fit", "Ajustar", "Вписать" } },
            { "label.filesInFolder", new[] {
                "Arquivos na pasta", "Files in folder",
                "Archivos en la carpeta", "Файлы в папке" } },
            { "label.mipmap", new[] { "Mipmap:", "Mipmap:", "Mipmap:", "Mipmap:" } },
            { "label.channels", new[] {
                "  Canais:", "  Channels:", "  Canales:", "  Каналы:" } },
            { "label.background", new[] {
                "  Fundo:", "  Background:", "  Fondo:", "  Фон:" } },
            { "bg.checker", new[] { "Xadrez", "Checker", "Damero", "Шахматка" } },
            { "bg.black", new[] { "Preto", "Black", "Negro", "Чёрный" } },
            { "bg.white", new[] { "Branco", "White", "Blanco", "Белый" } },

            // ----- barra de status e painel de informações -----
            { "status.ready", new[] { "Pronto.", "Ready.", "Listo.", "Готово." } },
            { "status.loaded", new[] {
                "Carregado: {0} — {1} ({2}x{3})",
                "Loaded: {0} — {1} ({2}x{3})",
                "Cargado: {0} — {1} ({2}x{3})",
                "Загружено: {0} — {1} ({2}x{3})" } },
            { "status.errorOpen", new[] {
                "Erro ao abrir o arquivo.", "Error opening the file.",
                "Error al abrir el archivo.", "Ошибка открытия файла." } },
            { "status.unexpected", new[] {
                "Erro inesperado.", "Unexpected error.",
                "Error inesperado.", "Неожиданная ошибка." } },
            { "status.pngExported", new[] {
                "PNG exportado: {0}", "PNG exported: {0}",
                "PNG exportado: {0}", "PNG экспортирован: {0}" } },
            { "status.ddsExported", new[] {
                "DDS exportado: {0} ({1})", "DDS exported: {0} ({1})",
                "DDS exportado: {0} ({1})", "DDS экспортирован: {0} ({1})" } },
            { "status.copied", new[] {
                "Imagem copiada para a área de transferência.",
                "Image copied to the clipboard.",
                "Imagen copiada al portapapeles.",
                "Изображение скопировано в буфер обмена." } },
            { "info.welcome", new[] {
                "FtexViewer {0} — abre .ftex (Fox Engine: MGSV, PES 2016–2021 / eFootball;\r\n" +
                "Mario Kart 8 / BFRES: GX2 BC1–5 e BC7, RGBA8, R8, RG8, RGB565), .ftc / .ftu\r\n" +
                "(Independence War 2) e .dds.\r\n\r\n" +
                "Dica: no formato Fox Engine os pixels ficam nos arquivos .ftexs irmãos\r\n" +
                "(ex.: textura.1.ftexs, textura.2.ftexs). Deixe-os na mesma pasta do .ftex.",
                "FtexViewer {0} — opens .ftex (Fox Engine: MGSV, PES 2016–2021 / eFootball;\r\n" +
                "Mario Kart 8 / BFRES: GX2 BC1–5 and BC7, RGBA8, R8, RG8, RGB565), .ftc / .ftu\r\n" +
                "(Independence War 2) and .dds.\r\n\r\n" +
                "Tip: in the Fox Engine format the pixels live in the sibling .ftexs files\r\n" +
                "(e.g. texture.1.ftexs, texture.2.ftexs). Keep them in the same folder as the .ftex.",
                "FtexViewer {0} — abre .ftex (Fox Engine: MGSV, PES 2016–2021 / eFootball;\r\n" +
                "Mario Kart 8 / BFRES: GX2 BC1–5 y BC7, RGBA8, R8, RG8, RGB565), .ftc / .ftu\r\n" +
                "(Independence War 2) y .dds.\r\n\r\n" +
                "Consejo: en el formato Fox Engine los píxeles están en los archivos .ftexs hermanos\r\n" +
                "(ej.: textura.1.ftexs, textura.2.ftexs). Déjalos en la misma carpeta que el .ftex.",
                "FtexViewer {0} — открывает .ftex (Fox Engine: MGSV, PES 2016–2021 / eFootball;\r\n" +
                "Mario Kart 8 / BFRES: GX2 BC1–5 и BC7, RGBA8, R8, RG8, RGB565), .ftc / .ftu\r\n" +
                "(Independence War 2) и .dds.\r\n\r\n" +
                "Совет: в формате Fox Engine пиксели хранятся в соседних файлах .ftexs\r\n" +
                "(например, texture.1.ftexs, texture.2.ftexs). Держите их в той же папке, что и .ftex." } },
            { "info.cannotOpen", new[] {
                "Não foi possível abrir:\r\n{0}\r\n\r\n{1}",
                "Could not open:\r\n{0}\r\n\r\n{1}",
                "No se pudo abrir:\r\n{0}\r\n\r\n{1}",
                "Не удалось открыть:\r\n{0}\r\n\r\n{1}" } },
            { "info.unexpectedOpen", new[] {
                "Erro inesperado ao abrir:\r\n{0}\r\n\r\n{1}: {2}",
                "Unexpected error opening:\r\n{0}\r\n\r\n{1}: {2}",
                "Error inesperado al abrir:\r\n{0}\r\n\r\n{1}: {2}",
                "Неожиданная ошибка при открытии:\r\n{0}\r\n\r\n{1}: {2}" } },
            { "info.fileSize", new[] {
                "Tamanho do arquivo: {0}", "File size: {0}",
                "Tamaño del archivo: {0}", "Размер файла: {0}" } },
            { "info.showing", new[] {
                "Exibindo: {0}", "Showing: {0}", "Mostrando: {0}", "Показан: {0}" } },
            { "info.warning", new[] {
                "Aviso: {0}", "Warning: {0}", "Aviso: {0}", "Предупреждение: {0}" } },

            // ----- diálogos -----
            { "dlg.openTitle", new[] {
                "Abrir textura", "Open texture", "Abrir textura", "Открыть текстуру" } },
            { "dlg.filterTextures", new[] {
                "Texturas Fox Engine / IW2 / DDS (*.ftex;*.ftc;*.ftu;*.dds)",
                "Fox Engine / IW2 / DDS textures (*.ftex;*.ftc;*.ftu;*.dds)",
                "Texturas Fox Engine / IW2 / DDS (*.ftex;*.ftc;*.ftu;*.dds)",
                "Текстуры Fox Engine / IW2 / DDS (*.ftex;*.ftc;*.ftu;*.dds)" } },
            { "dlg.filterAll", new[] {
                "Todos os arquivos (*.*)", "All files (*.*)",
                "Todos los archivos (*.*)", "Все файлы (*.*)" } },
            { "dlg.folderDesc", new[] {
                "Escolha a pasta com as texturas (.ftex, .ftc, .ftu, .dds)",
                "Choose the folder with the textures (.ftex, .ftc, .ftu, .dds)",
                "Elige la carpeta con las texturas (.ftex, .ftc, .ftu, .dds)",
                "Выберите папку с текстурами (.ftex, .ftc, .ftu, .dds)" } },
            { "msg.noTexturesInFolder", new[] {
                "Nenhuma textura encontrada nessa pasta.",
                "No textures found in that folder.",
                "No se encontraron texturas en esa carpeta.",
                "В этой папке текстуры не найдены." } },
            { "msg.openFirst", new[] {
                "Abra uma textura primeiro.", "Open a texture first.",
                "Abre primero una textura.", "Сначала откройте текстуру." } },
            { "msg.pngFail", new[] {
                "Falha ao exportar PNG: {0}", "Failed to export PNG: {0}",
                "Error al exportar PNG: {0}", "Не удалось экспортировать PNG: {0}" } },
            { "msg.ddsFail", new[] {
                "Falha ao exportar DDS: {0}", "Failed to export DDS: {0}",
                "Error al exportar DDS: {0}", "Не удалось экспортировать DDS: {0}" } },
            { "msg.copyFail", new[] {
                "Falha ao copiar: {0}", "Failed to copy: {0}",
                "Error al copiar: {0}", "Не удалось скопировать: {0}" } },
            { "msg.errorOpenTitle", new[] {
                "FtexViewer — erro ao abrir", "FtexViewer — error opening file",
                "FtexViewer — error al abrir", "FtexViewer — ошибка открытия" } },
            { "msg.unexpected", new[] {
                "Erro inesperado: {0}", "Unexpected error: {0}",
                "Error inesperado: {0}", "Неожиданная ошибка: {0}" } },
            { "dlg.exportPngTitle", new[] {
                "Exportar PNG", "Export PNG", "Exportar PNG", "Экспорт PNG" } },
            { "dlg.exportDdsTitle", new[] {
                "Exportar DDS", "Export DDS", "Exportar DDS", "Экспорт DDS" } },

            // ----- sobre o programa e atualizações -----
            { "about.title", new[] {
                "Sobre o FtexViewer", "About FtexViewer",
                "Acerca de FtexViewer", "О программе FtexViewer" } },
            { "about.body", new[] {
                "FtexViewer {0}\r\n\r\n" +
                "Visualizador de texturas para Windows.\r\n\r\n" +
                "Formatos suportados:\r\n" +
                "• .ftex — Fox Engine (Metal Gear Solid V, PES 2016–2021 / eFootball):\r\n" +
                "  DXT1, DXT3, DXT5, BC7, BGRA e luminância, com os arquivos .ftexs irmãos\r\n" +
                "• .ftex — Mario Kart 8 / BFRES (GX2): BC1–5, BC7, RGBA8, R8, RG8 e RGB565\r\n" +
                "  (só texturas 2D, sem MSAA, 1 fatia; BC6 e float sem suporte)\r\n" +
                "• .ftc / .ftu — Independence War 2: DXT1 e RGB\r\n" +
                "• .dds — DXT1/3/5, BC4/BC5/BC7, DX10 e formatos sem compressão\r\n\r\n" +
                "Atalhos: Ctrl+O abrir • Ctrl+S exportar PNG • Ctrl+C copiar •\r\n" +
                "setas ◀ ▶ trocar de arquivo • roda do mouse zoom • arrastar move a imagem.\r\n\r\n" +
                "Tema claro/escuro e idioma ficam no menu Opções.\r\n\r\n" +
                "Baseado na documentação do formato Fox Engine do projeto FtexTool\r\n" +
                "(Atvaark, licença MIT) e na especificação FTEX do Pillow (CC0).\r\n" +
                "Não afiliado à Konami, à Microsoft ou aos autores desses projetos.",
                "FtexViewer {0}\r\n\r\n" +
                "Texture viewer for Windows.\r\n\r\n" +
                "Supported formats:\r\n" +
                "• .ftex — Fox Engine (Metal Gear Solid V, PES 2016–2021 / eFootball):\r\n" +
                "  DXT1, DXT3, DXT5, BC7, BGRA and luminance, with the sibling .ftexs files\r\n" +
                "• .ftex — Mario Kart 8 / BFRES (GX2): BC1–5, BC7, RGBA8, R8, RG8 and RGB565\r\n" +
                "  (2D textures only, no MSAA, 1 slice; BC6 and float not supported)\r\n" +
                "• .ftc / .ftu — Independence War 2: DXT1 and RGB\r\n" +
                "• .dds — DXT1/3/5, BC4/BC5/BC7, DX10 and uncompressed formats\r\n\r\n" +
                "Shortcuts: Ctrl+O open • Ctrl+S export PNG • Ctrl+C copy •\r\n" +
                "arrow keys ◀ ▶ switch file • mouse wheel zooms • drag pans the image.\r\n\r\n" +
                "Light/dark theme and language are in the Options menu.\r\n\r\n" +
                "Based on the Fox Engine format documentation from the FtexTool project\r\n" +
                "(Atvaark, MIT license) and the Pillow FTEX specification (CC0).\r\n" +
                "Not affiliated with Konami, Microsoft or the authors of those projects.",
                "FtexViewer {0}\r\n\r\n" +
                "Visor de texturas para Windows.\r\n\r\n" +
                "Formatos compatibles:\r\n" +
                "• .ftex — Fox Engine (Metal Gear Solid V, PES 2016–2021 / eFootball):\r\n" +
                "  DXT1, DXT3, DXT5, BC7, BGRA y luminancia, con los archivos .ftexs hermanos\r\n" +
                "• .ftex — Mario Kart 8 / BFRES (GX2): BC1–5, BC7, RGBA8, R8, RG8 y RGB565\r\n" +
                "  (solo texturas 2D, sin MSAA, 1 capa; BC6 y float sin soporte)\r\n" +
                "• .ftc / .ftu — Independence War 2: DXT1 y RGB\r\n" +
                "• .dds — DXT1/3/5, BC4/BC5/BC7, DX10 y formatos sin compresión\r\n\r\n" +
                "Atajos: Ctrl+O abrir • Ctrl+S exportar PNG • Ctrl+C copiar •\r\n" +
                "flechas ◀ ▶ cambiar de archivo • rueda del ratón zoom • arrastrar mueve la imagen.\r\n\r\n" +
                "El tema claro/oscuro y el idioma están en el menú Opciones.\r\n\r\n" +
                "Basado en la documentación del formato Fox Engine del proyecto FtexTool\r\n" +
                "(Atvaark, licencia MIT) y en la especificación FTEX de Pillow (CC0).\r\n" +
                "Sin afiliación con Konami, Microsoft ni los autores de esos proyectos.",
                "FtexViewer {0}\r\n\r\n" +
                "Просмотр текстур для Windows.\r\n\r\n" +
                "Поддерживаемые форматы:\r\n" +
                "• .ftex — Fox Engine (Metal Gear Solid V, PES 2016–2021 / eFootball):\r\n" +
                "  DXT1, DXT3, DXT5, BC7, BGRA и яркость, с соседними файлами .ftexs\r\n" +
                "• .ftex — Mario Kart 8 / BFRES (GX2): BC1–5, BC7, RGBA8, R8, RG8 и RGB565\r\n" +
                "  (только 2D-текстуры, без MSAA, 1 слой; BC6 и float не поддерживаются)\r\n" +
                "• .ftc / .ftu — Independence War 2: DXT1 и RGB\r\n" +
                "• .dds — DXT1/3/5, BC4/BC5/BC7, DX10 и форматы без сжатия\r\n\r\n" +
                "Горячие клавиши: Ctrl+O открыть • Ctrl+S экспорт PNG • Ctrl+C копировать •\r\n" +
                "стрелки ◀ ▶ смена файла • колесо мыши — масштаб • перетаскивание двигает изображение.\r\n\r\n" +
                "Светлая/тёмная тема и язык — в меню «Параметры».\r\n\r\n" +
                "Основано на документации формата Fox Engine из проекта FtexTool\r\n" +
                "(Atvaark, лицензия MIT) и спецификации FTEX из Pillow (CC0).\r\n" +
                "Не аффилировано с Konami, Microsoft или авторами этих проектов." } },
            { "about.checkUpdates", new[] {
                "Verificar atualizações", "Check for updates",
                "Buscar actualizaciones", "Проверить обновления" } },
            { "about.close", new[] { "Fechar", "Close", "Cerrar", "Закрыть" } },
            { "update.title", new[] {
                "Atualizações", "Updates", "Actualizaciones", "Обновления" } },
            { "update.checking", new[] {
                "Verificando atualizações...", "Checking for updates...",
                "Buscando actualizaciones...", "Проверка обновлений..." } },
            { "update.latest", new[] {
                "Você já está na versão mais recente ({0}).",
                "You already have the latest version ({0}).",
                "Ya tienes la versión más reciente ({0}).",
                "У вас уже последняя версия ({0})." } },
            { "update.available", new[] {
                "Há uma versão nova: {0} (você tem a {1}).\n\nQuer baixar e instalar agora? O programa fecha e reabre sozinho na versão nova.",
                "A new version is available: {0} (you have {1}).\n\nDownload and install it now? The program will close and reopen in the new version.",
                "Hay una versión nueva: {0} (tienes la {1}).\n\n¿Descargarla e instalarla ahora? El programa se cierra y se reabre en la versión nueva.",
                "Доступна новая версия: {0} (у вас {1}).\n\nСкачать и установить сейчас? Программа закроется и откроется в новой версии." } },
            { "update.downloading", new[] {
                "Baixando a versão {0}... {1}%",
                "Downloading version {0}... {1}%",
                "Descargando la versión {0}... {1}%",
                "Загрузка версии {0}... {1}%" } },
            { "update.preparing", new[] {
                "Preparando a instalação...",
                "Preparing the installation...",
                "Preparando la instalación...",
                "Подготовка установки..." } },
            { "update.cancel", new[] {
                "Cancelar", "Cancel", "Cancelar", "Отмена" } },
            { "update.downloadFailed", new[] {
                "Não foi possível atualizar pelo programa.\n\n{0}\n\nQuer abrir a página de download?",
                "Could not update from within the program.\n\n{0}\n\nOpen the download page instead?",
                "No se pudo actualizar desde el programa.\n\n{0}\n\n¿Abrir la página de descarga?",
                "Не удалось обновить из программы.\n\n{0}\n\nОткрыть страницу загрузки?" } },
            { "update.noPackage", new[] {
                "A release não traz o pacote .zip do programa.",
                "The release does not include the program .zip package.",
                "La release no incluye el paquete .zip del programa.",
                "В релизе нет zip-пакета программы." } },
            { "update.failed", new[] {
                "Não foi possível verificar atualizações agora.\n\n{0}",
                "Could not check for updates right now.\n\n{0}",
                "No se pudieron buscar actualizaciones ahora.\n\n{0}",
                "Не удалось проверить обновления.\n\n{0}" } },

            // ----- modo de conversão (menu de contexto) e inicialização -----
            { "convert.noInput", new[] {
                "Informe o arquivo a converter.\n\nExemplo:\nFtexViewer.exe /convertdds textura.ftex",
                "Specify the file to convert.\n\nExample:\nFtexViewer.exe /convertdds texture.ftex",
                "Indica el archivo a convertir.\n\nEjemplo:\nFtexViewer.exe /convertdds textura.ftex",
                "Укажите файл для преобразования.\n\nПример:\nFtexViewer.exe /convertdds texture.ftex" } },
            { "convert.failed", new[] {
                "Falha ao converter:\n\n{0}\n\nDetalhes em:\n{1}",
                "Conversion failed:\n\n{0}\n\nDetails in:\n{1}",
                "Error al convertir:\n\n{0}\n\nDetalles en:\n{1}",
                "Не удалось преобразовать:\n\n{0}\n\nПодробности:\n{1}" } },
            { "convert.savedOne", new[] {
                "DDS salvo em:\n{0}", "DDS saved to:\n{0}",
                "DDS guardado en:\n{0}", "DDS сохранён:\n{0}" } },
            { "convert.savedMany", new[] {
                "{0} arquivos convertidos para DDS:\n{1}",
                "{0} files converted to DDS:\n{1}",
                "{0} archivos convertidos a DDS:\n{1}",
                "Файлов преобразовано в DDS: {0}\n{1}" } },
            { "convert.noInputPng", new[] {
                "Informe o arquivo a converter.\n\nExemplo:\nFtexViewer.exe /convertpng textura.dds",
                "Specify the file to convert.\n\nExample:\nFtexViewer.exe /convertpng texture.dds",
                "Indica el archivo a convertir.\n\nEjemplo:\nFtexViewer.exe /convertpng textura.dds",
                "Укажите файл для преобразования.\n\nПример:\nFtexViewer.exe /convertpng texture.dds" } },
            { "convert.savedOnePng", new[] {
                "PNG salvo em:\n{0}", "PNG saved to:\n{0}",
                "PNG guardado en:\n{0}", "PNG сохранён:\n{0}" } },
            { "convert.savedManyPng", new[] {
                "{0} arquivos convertidos para PNG:\n{1}",
                "{0} files converted to PNG:\n{1}",
                "{0} archivos convertidos a PNG:\n{1}",
                "Файлов преобразовано в PNG: {0}\n{1}" } },
            { "program.error", new[] {
                "Erro: {0}", "Error: {0}", "Error: {0}", "Ошибка: {0}" } },
            { "program.errorDetails", new[] {
                "Erro: {0}\n\nDetalhes em:\n{1}",
                "Error: {0}\n\nDetails in:\n{1}",
                "Error: {0}\n\nDetalles en:\n{1}",
                "Ошибка: {0}\n\nПодробности:\n{1}" } },
            { "program.cannotOpen", new[] {
                "O FtexViewer não conseguiu abrir:\n\n{0}\n\nDetalhes gravados em:\n{1}",
                "FtexViewer could not start:\n\n{0}\n\nDetails written to:\n{1}",
                "FtexViewer no pudo abrirse:\n\n{0}\n\nDetalles guardados en:\n{1}",
                "FtexViewer не удалось запустить:\n\n{0}\n\nПодробности записаны в:\n{1}" } },

            // ----- detalhes da textura -----
            { "info.file", new[] {
                "Arquivo: {0}", "File: {0}", "Archivo: {0}", "Файл: {0}" } },
            { "info.formatFox", new[] {
                "Formato: Fox Engine FTEX — {0}", "Format: Fox Engine FTEX — {0}",
                "Formato: FTEX de Fox Engine — {0}", "Формат: Fox Engine FTEX — {0}" } },
            { "info.formatDds", new[] {
                "Formato: DDS — {0}", "Format: DDS — {0}",
                "Formato: DDS — {0}", "Формат: DDS — {0}" } },
            { "info.formatIw", new[] {
                "Formato: FTEX IW2 — {0} (versão {1})",
                "Format: FTEX IW2 — {0} (version {1})",
                "Formato: FTEX IW2 — {0} (versión {1})",
                "Формат: FTEX IW2 — {0} (версия {1})" } },
            { "info.formatMk8", new[] {
                "Formato: FTEX Mario Kart 8 / BFRES — {0}",
                "Format: FTEX Mario Kart 8 / BFRES — {0}",
                "Formato: FTEX Mario Kart 8 / BFRES — {0}",
                "Формат: FTEX Mario Kart 8 / BFRES — {0}" } },
            { "info.dimensions", new[] {
                "Dimensões: {0} x {1}", "Dimensions: {0} x {1}",
                "Dimensiones: {0} x {1}", "Размеры: {0} x {1}" } },
            { "info.textureType", new[] {
                "Tipo de textura: {0} (0x{1})", "Texture type: {0} (0x{1})",
                "Tipo de textura: {0} (0x{1})", "Тип текстуры: {0} (0x{1})" } },
            { "info.foxMips", new[] {
                "Mipmaps: {0} | Arquivos .ftexs: {1} | Flags: {2} | NRT: {3}",
                "Mipmaps: {0} | .ftexs files: {1} | Flags: {2} | NRT: {3}",
                "Mipmaps: {0} | Archivos .ftexs: {1} | Flags: {2} | NRT: {3}",
                "Mipmap: {0} | Файлов .ftexs: {1} | Flags: {2} | NRT: {3}" } },
            { "info.hash", new[] {
                "Hash: {0}", "Hash: {0}", "Hash: {0}", "Хеш: {0}" } },
            { "info.mipLine", new[] {
                "  #{0} — {1} @ {2}, {3} bytes, {4} chunk(s)",
                "  #{0} — {1} @ {2}, {3} bytes, {4} chunk(s)",
                "  #{0} — {1} @ {2}, {3} bytes, {4} chunk(s)",
                "  #{0} — {1} @ {2}, {3} байт, чанков: {4}" } },
            { "info.cubemapYes", new[] {
                "Cubemap: sim", "Cubemap: yes", "Cubemap: sí", "Cubemap: да" } },
            { "info.iwMips", new[] {
                "Mipmaps: {0} | Formatos no arquivo: {1}",
                "Mipmaps: {0} | Formats in file: {1}",
                "Mipmaps: {0} | Formatos en el archivo: {1}",
                "Mipmap: {0} | Форматов в файле: {1}" } },
            { "info.mk8Mips", new[] {
                "Mipmaps: {0} | Tile mode: {1} | Swizzle: 0x{2} | Pitch: {3}{4} | Primeiro mip: {5}",
                "Mipmaps: {0} | Tile mode: {1} | Swizzle: 0x{2} | Pitch: {3}{4} | First mip: {5}",
                "Mipmaps: {0} | Tile mode: {1} | Swizzle: 0x{2} | Pitch: {3}{4} | Primer mip: {5}",
                "Mipmap: {0} | Tile mode: {1} | Swizzle: 0x{2} | Pitch: {3}{4} | Первый mip: {5}" } },
            { "info.mk8PitchCalc", new[] {
                " (calculado: {0})", " (calculated: {0})",
                " (calculado: {0})", " (расчётный: {0})" } },
            { "info.mk8CompSel", new[] {
                "Seletor de canais (compSel): R={0} G={1} B={2} A={3}",
                "Channel selector (compSel): R={0} G={1} B={2} A={3}",
                "Selector de canales (compSel): R={0} G={1} B={2} A={3}",
                "Селектор каналов (compSel): R={0} G={1} B={2} A={3}" } },
            { "info.mk8ImageData", new[] {
                "Dados da imagem em {0} ({1} bytes)",
                "Image data at {0} ({1} bytes)",
                "Datos de la imagen en {0} ({1} bytes)",
                "Данные изображения по смещению {0} ({1} байт)" } },
            { "info.mk8MipData", new[] {
                " | mips em {0} ({1} bytes)",
                " | mips at {0} ({1} bytes)",
                " | mips en {0} ({1} bytes)",
                " | mip по смещению {0} ({1} байт)" } },
            { "mip.label", new[] {
                "Mip {0} — {1} x {2}", "Mip {0} — {1} x {2}",
                "Mip {0} — {1} x {2}", "Mip {0} — {1} x {2}" } },

            // ----- nomes de formato com palavras -----
            { "fmt.bgra8", new[] {
                "BGRA 8 bits (sem compressão)", "BGRA 8 bits (uncompressed)",
                "BGRA 8 bits (sin compresión)", "BGRA 8 бит (без сжатия)" } },
            { "fmt.luminance8", new[] {
                "Luminância (8 bits)", "Luminance (8 bits)",
                "Luminancia (8 bits)", "Яркость (8 бит)" } },
            { "fmt.rgb24", new[] {
                "RGB 24 bits (sem compressão)", "RGB 24 bits (uncompressed)",
                "RGB 24 bits (sin compresión)", "RGB 24 бит (без сжатия)" } },
            { "fmt.dxt2", new[] {
                "DXT2 (BC2, pré-multiplicado)", "DXT2 (BC2, premultiplied)",
                "DXT2 (BC2, premultiplicado)", "DXT2 (BC2, с предумножением)" } },
            { "fmt.dxt4", new[] {
                "DXT4 (BC3, pré-multiplicado)", "DXT4 (BC3, premultiplied)",
                "DXT4 (BC3, premultiplicado)", "DXT4 (BC3, с предумножением)" } },
            { "fmt.a8r8g8b8", new[] {
                "A8R8G8B8 (32 bits)", "A8R8G8B8 (32 bits)",
                "A8R8G8B8 (32 bits)", "A8R8G8B8 (32 бит)" } },
            { "fmt.x8r8g8b8", new[] {
                "X8R8G8B8 (32 bits, sem alfa)", "X8R8G8B8 (32 bits, no alpha)",
                "X8R8G8B8 (32 bits, sin alfa)", "X8R8G8B8 (32 бит, без альфы)" } },
            { "fmt.r8g8b8", new[] {
                "R8G8B8 (24 bits)", "R8G8B8 (24 bits)",
                "R8G8B8 (24 bits)", "R8G8B8 (24 бит)" } },
            { "fmt.r5g6b5", new[] {
                "R5G6B5 (16 bits)", "R5G6B5 (16 bits)",
                "R5G6B5 (16 bits)", "R5G6B5 (16 бит)" } },
            { "fmt.a1r5g5b5", new[] {
                "A1R5G5B5 (16 bits)", "A1R5G5B5 (16 bits)",
                "A1R5G5B5 (16 bits)", "A1R5G5B5 (16 бит)" } },
            { "fmt.a4r4g4b4", new[] {
                "A4R4G4B4 (16 bits)", "A4R4G4B4 (16 bits)",
                "A4R4G4B4 (16 bits)", "A4R4G4B4 (16 бит)" } },
            { "texType.diffuse", new[] {
                "Difusa (bsm)", "Diffuse (bsm)", "Difusa (bsm)", "Диффузная (bsm)" } },
            { "texType.unknown", new[] {
                "Desconhecido", "Unknown", "Desconocido", "Неизвестный" } },

            // ----- avisos -----
            { "warn.cubemapFace", new[] {
                "Cubemap: mostrando só a primeira face.",
                "Cubemap: showing only the first face.",
                "Cubemap: mostrando solo la primera cara.",
                "Cubemap: показана только первая грань." } },
            { "warn.volumeSlice", new[] {
                "Textura de volume ({0} fatias): mostrando só a primeira fatia.",
                "Volume texture ({0} slices): showing only the first slice.",
                "Textura de volumen ({0} capas): mostrando solo la primera capa.",
                "Объёмная текстура ({0} слоёв): показан только первый слой." } },
            { "warn.mipSizeRead", new[] {
                "Mip {0}: {1} bytes lidos, esperado {2}. A imagem pode sair errada.",
                "Mip {0}: {1} bytes read, expected {2}. The image may look wrong.",
                "Mip {0}: {1} bytes leídos, esperado {2}. La imagen puede salir mal.",
                "Mip {0}: прочитано {1} байт, ожидалось {2}. Изображение может быть искажено." } },
            { "warn.mipSizeExpected", new[] {
                "Mip {0}: {1} bytes, esperado {2}.",
                "Mip {0}: {1} bytes, expected {2}.",
                "Mip {0}: {1} bytes, esperado {2}.",
                "Mip {0}: {1} байт, ожидалось {2}." } },
            { "warn.mipSizeExpectedWrong", new[] {
                "Mip {0}: {1} bytes, esperado {2}. A imagem pode sair errada.",
                "Mip {0}: {1} bytes, expected {2}. The image may look wrong.",
                "Mip {0}: {1} bytes, esperado {2}. La imagen puede salir mal.",
                "Mip {0}: {1} байт, ожидалось {2}. Изображение может быть искажено." } },
            { "warn.iwFormats", new[] {
                "Arquivo com {0} formatos; mostrando o formato {1} ({2}).",
                "File has {0} formats; showing format {1} ({2}).",
                "Archivo con {0} formatos; mostrando el formato {1} ({2}).",
                "В файле форматов: {0}; показан формат {1} ({2})." } },
            { "warn.mk8Pitch", new[] {
                "O pitch do cabeçalho ({0}) difere do calculado ({1}); usando o calculado. Se a imagem sair embaralhada, me avise.",
                "The header pitch ({0}) differs from the calculated one ({1}); using the calculated one. If the image looks scrambled, let me know.",
                "El pitch del encabezado ({0}) difiere del calculado ({1}); usando el calculado. Si la imagen sale mezclada, avísame.",
                "Pitch из заголовка ({0}) отличается от расчётного ({1}); используется расчётный. Если изображение искажено, дайте знать." } },
            { "warn.mk8FirstMip", new[] {
                "Primeiro mip do arquivo é {0}; mostrando todos os mips mesmo assim.",
                "The file's first mip is {0}; showing all mips anyway.",
                "El primer mip del archivo es {0}; mostrando todos los mips de todos modos.",
                "Первый mip файла — {0}; всё равно показаны все mip." } },

            // ----- erros -----
            { "err.noFile", new[] {
                "Nenhum arquivo informado.", "No file specified.",
                "No se indicó ningún archivo.", "Файл не указан." } },
            { "err.fileNotFound", new[] {
                "Arquivo não encontrado:\r\n{0}", "File not found:\r\n{0}",
                "Archivo no encontrado:\r\n{0}", "Файл не найден:\r\n{0}" } },
            { "err.ftexsAlone", new[] {
                "Um arquivo .ftexs sozinho não tem cabeçalho — ele só guarda os pixels.\n" +
                "Abra o arquivo .ftex com o mesmo nome (na mesma pasta) que os dados vêm junto.",
                "A .ftexs file on its own has no header — it only stores the pixels.\n" +
                "Open the .ftex file with the same name (in the same folder) and the data comes with it.",
                "Un archivo .ftexs solo no tiene encabezado: solo guarda los píxeles.\n" +
                "Abre el archivo .ftex con el mismo nombre (en la misma carpeta) y los datos vendrán con él.",
                "Файл .ftexs сам по себе не имеет заголовка — в нём только пиксели.\n" +
                "Откройте файл .ftex с тем же именем (в той же папке), и данные подгрузятся вместе с ним." } },
            { "err.tooSmallTexture", new[] {
                "Arquivo pequeno demais para ser uma textura ({0} bytes).",
                "File too small to be a texture ({0} bytes).",
                "Archivo demasiado pequeño para ser una textura ({0} bytes).",
                "Файл слишком мал для текстуры ({0} байт)." } },
            { "err.mk8HeaderInvalid", new[] {
                "Este .ftex parece ser do Mario Kart 8 (BFRES / Wii U), mas o cabeçalho não passou na validação (formato, dimensão ou tile mode fora do esperado).\nDetalhe do erro IW2: {0}",
                "This .ftex looks like Mario Kart 8 (BFRES / Wii U), but the header failed validation (unexpected format, dimension or tile mode).\nIW2 error detail: {0}",
                "Este .ftex parece ser de Mario Kart 8 (BFRES / Wii U), pero el encabezado no pasó la validación (formato, dimensión o tile mode fuera de lo esperado).\nDetalle del error IW2: {0}",
                "Этот .ftex похож на Mario Kart 8 (BFRES / Wii U), но заголовок не прошёл проверку (неожиданный формат, размерность или tile mode).\nПодробность ошибки IW2: {0}" } },
            { "err.unknownFormat", new[] {
                "Formato não reconhecido. Este visualizador abre:\n" +
                "• .ftex da Fox Engine (MGSV, PES 2016–2021 / eFootball)\n" +
                "• .ftex do Mario Kart 8 / BFRES (Wii U)\n" +
                "• .ftc / .ftu do Independence War 2\n" +
                "• .dds (DirectDraw Surface)\n" +
                "Os 4 primeiros bytes do arquivo são: {0}.",
                "Unrecognized format. This viewer opens:\n" +
                "• Fox Engine .ftex (MGSV, PES 2016–2021 / eFootball)\n" +
                "• Mario Kart 8 / BFRES .ftex (Wii U)\n" +
                "• Independence War 2 .ftc / .ftu\n" +
                "• .dds (DirectDraw Surface)\n" +
                "The first 4 bytes of the file are: {0}.",
                "Formato no reconocido. Este visor abre:\n" +
                "• .ftex de Fox Engine (MGSV, PES 2016–2021 / eFootball)\n" +
                "• .ftex de Mario Kart 8 / BFRES (Wii U)\n" +
                "• .ftc / .ftu de Independence War 2\n" +
                "• .dds (DirectDraw Surface)\n" +
                "Los 4 primeros bytes del archivo son: {0}.",
                "Неизвестный формат. Этот просмотрщик открывает:\n" +
                "• .ftex Fox Engine (MGSV, PES 2016–2021 / eFootball)\n" +
                "• .ftex Mario Kart 8 / BFRES (Wii U)\n" +
                "• .ftc / .ftu Independence War 2\n" +
                "• .dds (DirectDraw Surface)\n" +
                "Первые 4 байта файла: {0}." } },
            { "err.ddsTooShort", new[] {
                "Arquivo DDS curto demais ({0} bytes).",
                "DDS file too short ({0} bytes).",
                "Archivo DDS demasiado corto ({0} bytes).",
                "Файл DDS слишком короткий ({0} байт)." } },
            { "err.ddsMagic", new[] {
                "Não é um arquivo DDS (falta o magic \"DDS \").",
                "Not a DDS file (missing the \"DDS \" magic).",
                "No es un archivo DDS (falta el magic \"DDS \").",
                "Это не файл DDS (нет сигнатуры \"DDS \")." } },
            { "err.ddsHeaderSize", new[] {
                "Cabeçalho DDS com tamanho inesperado: {0} (esperado 124).",
                "Unexpected DDS header size: {0} (expected 124).",
                "Tamaño de encabezado DDS inesperado: {0} (esperado 124).",
                "Неожиданный размер заголовка DDS: {0} (ожидалось 124)." } },
            { "err.ddsDimensions", new[] {
                "Dimensões DDS inválidas: {0}x{1}.",
                "Invalid DDS dimensions: {0}x{1}.",
                "Dimensiones DDS no válidas: {0}x{1}.",
                "Недопустимые размеры DDS: {0}x{1}." } },
            { "err.ddsDx10Header", new[] {
                "DDS DX10 sem o cabeçalho estendido.",
                "DX10 DDS without the extended header.",
                "DDS DX10 sin el encabezado extendido.",
                "DDS DX10 без расширенного заголовка." } },
            { "err.dxgiUnsupported", new[] {
                "Formato DXGI {0} não suportado por este visualizador.",
                "DXGI format {0} is not supported by this viewer.",
                "El formato DXGI {0} no es compatible con este visor.",
                "Формат DXGI {0} не поддерживается." } },
            { "err.fourCcUnsupported", new[] {
                "FourCC DDS \"{0}\" não suportado.",
                "DDS FourCC \"{0}\" is not supported.",
                "FourCC DDS \"{0}\" no compatible.",
                "FourCC DDS «{0}» не поддерживается." } },
            { "err.ddsRgbUnsupported", new[] {
                "Formato RGB DDS sem suporte: {0} bits, máscaras R={1} G={2} B={3} A={4}.",
                "Unsupported DDS RGB format: {0} bits, masks R={1} G={2} B={3} A={4}.",
                "Formato RGB DDS sin soporte: {0} bits, máscaras R={1} G={2} B={3} A={4}.",
                "Неподдерживаемый формат RGB DDS: {0} бит, маски R={1} G={2} B={3} A={4}." } },
            { "err.ddsPixelFormatUnknown", new[] {
                "Formato de pixel DDS não reconhecido (flags={0}, FourCC=\"{1}\").",
                "Unrecognized DDS pixel format (flags={0}, FourCC=\"{1}\").",
                "Formato de píxel DDS no reconocido (flags={0}, FourCC=\"{1}\").",
                "Неизвестный формат пикселей DDS (flags={0}, FourCC=\"{1}\")." } },
            { "err.ddsDataEndsMip", new[] {
                "Dados DDS acabam no meio do mip {0}.",
                "DDS data ends in the middle of mip {0}.",
                "Los datos DDS terminan en medio del mip {0}.",
                "Данные DDS заканчиваются посреди mip {0}." } },
            { "err.ddsDataEndsMipMissing", new[] {
                "Dados DDS acabam no meio do mip {0} (faltam {1} bytes).",
                "DDS data ends in the middle of mip {0} ({1} bytes missing).",
                "Los datos DDS terminan en medio del mip {0} (faltan {1} bytes).",
                "Данные DDS заканчиваются посреди mip {0} (не хватает {1} байт)." } },
            { "err.ddsExportUnsupported", new[] {
                "Não dá para exportar DDS no formato {0}.",
                "Cannot export DDS in format {0}.",
                "No se puede exportar DDS en formato {0}.",
                "Нельзя экспортировать DDS в формате {0}." } },
            { "err.foxTooShort", new[] {
                "Arquivo .ftex curto demais ({0} bytes).",
                ".ftex file too short ({0} bytes).",
                "Archivo .ftex demasiado corto ({0} bytes).",
                "Файл .ftex слишком короткий ({0} байт)." } },
            { "err.foxMagic", new[] {
                "Magic do .ftex Fox Engine não confere.",
                "Fox Engine .ftex magic does not match.",
                "El magic del .ftex de Fox Engine no coincide.",
                "Сигнатура .ftex Fox Engine не совпадает." } },
            { "err.foxDimensions", new[] {
                "Dimensões inválidas no .ftex: {0}x{1}.",
                "Invalid dimensions in .ftex: {0}x{1}.",
                "Dimensiones no válidas en el .ftex: {0}x{1}.",
                "Недопустимые размеры в .ftex: {0}x{1}." } },
            { "err.mipCountInvalid", new[] {
                "Quantidade de mipmaps inválida: {0}.",
                "Invalid mipmap count: {0}.",
                "Cantidad de mipmaps no válida: {0}.",
                "Недопустимое количество mipmap: {0}." } },
            { "err.mipTableCut", new[] {
                "Tabela de mipmaps cortada (arquivo com {0} bytes).",
                "Mipmap table is cut off (file has {0} bytes).",
                "Tabla de mipmaps cortada (archivo de {0} bytes).",
                "Таблица mipmap обрезана (файл: {0} байт)." } },
            { "err.foxPixelType", new[] {
                "Tipo de pixel Fox Engine {0} sem suporte. (0=BGRA, 1=luminância, 2=DXT1, 3=DXT3, 4=DXT5, 11=BC7.)",
                "Unsupported Fox Engine pixel type {0}. (0=BGRA, 1=luminance, 2=DXT1, 3=DXT3, 4=DXT5, 11=BC7.)",
                "Tipo de píxel Fox Engine {0} sin soporte. (0=BGRA, 1=luminancia, 2=DXT1, 3=DXT3, 4=DXT5, 11=BC7.)",
                "Неподдерживаемый тип пикселей Fox Engine {0}. (0=BGRA, 1=яркость, 2=DXT1, 3=DXT3, 4=DXT5, 11=BC7.)" } },
            { "err.missingFtexs", new[] {
                "Falta o arquivo \"{0}\" na mesma pasta do .ftex.\n" +
                "No formato Fox Engine os pixels ficam nos .ftexs irmãos — o .ftex sozinho só tem o cabeçalho.\n" +
                "Copie o arquivo \"{0}\" para a mesma pasta de \"{1}\" e abra de novo.",
                "The file \"{0}\" is missing from the .ftex folder.\n" +
                "In the Fox Engine format the pixels live in the sibling .ftexs files — the .ftex alone only has the header.\n" +
                "Copy \"{0}\" into the same folder as \"{1}\" and open it again.",
                "Falta el archivo \"{0}\" en la misma carpeta que el .ftex.\n" +
                "En el formato Fox Engine los píxeles están en los .ftexs hermanos: el .ftex solo tiene el encabezado.\n" +
                "Copia el archivo \"{0}\" a la misma carpeta que \"{1}\" y ábrelo de nuevo.",
                "В папке с .ftex не хватает файла «{0}».\n" +
                "В формате Fox Engine пиксели хранятся в соседних файлах .ftexs — в самом .ftex только заголовок.\n" +
                "Скопируйте файл «{0}» в ту же папку, что и «{1}», и откройте снова." } },
            { "err.mipOffsetOutside", new[] {
                "Offset do mip {0} fora do arquivo \"{1}\" ({2}).",
                "Mip {0} offset outside file \"{1}\" ({2}).",
                "Offset del mip {0} fuera del archivo \"{1}\" ({2}).",
                "Смещение mip {0} вне файла «{1}» ({2})." } },
            { "err.mipSizeInvalid", new[] {
                "Tamanho do mip {0} inválido.",
                "Invalid size for mip {0}.",
                "Tamaño del mip {0} no válido.",
                "Недопустимый размер mip {0}." } },
            { "err.mipCut", new[] {
                "Mip {0} cortado em \"{1}\" (faltam {2} bytes).",
                "Mip {0} is cut off in \"{1}\" ({2} bytes missing).",
                "Mip {0} cortado en \"{1}\" (faltan {2} bytes).",
                "Mip {0} обрезан в «{1}» (не хватает {2} байт)." } },
            { "err.chunkCountNegative", new[] {
                "ChunkCount negativo no mip {0}.",
                "Negative ChunkCount in mip {0}.",
                "ChunkCount negativo en el mip {0}.",
                "Отрицательный ChunkCount в mip {0}." } },
            { "err.chunkTableCut", new[] {
                "Tabela de chunks do mip {0} cortada em \"{1}\".",
                "Chunk table of mip {0} is cut off in \"{1}\".",
                "Tabla de chunks del mip {0} cortada en \"{1}\".",
                "Таблица чанков mip {0} обрезана в «{1}»." } },
            { "err.chunkSizeInvalid", new[] {
                "Tamanho de chunk inválido no mip {0}.",
                "Invalid chunk size in mip {0}.",
                "Tamaño de chunk no válido en el mip {0}.",
                "Недопустимый размер чанка в mip {0}." } },
            { "err.chunkOutside", new[] {
                "Chunk {0} do mip {1} fora do arquivo \"{2}\".",
                "Chunk {0} of mip {1} outside file \"{2}\".",
                "Chunk {0} del mip {1} fuera del archivo \"{2}\".",
                "Чанк {0} mip {1} вне файла «{2}»." } },
            { "err.mipSizeMismatch", new[] {
                "Mip {0}: esperado {1} bytes, obtido {2} após juntar os chunks.",
                "Mip {0}: expected {1} bytes, got {2} after joining the chunks.",
                "Mip {0}: esperado {1} bytes, obtenido {2} tras unir los chunks.",
                "Mip {0}: ожидалось {1} байт, получено {2} после объединения чанков." } },
            { "err.iwTooShort", new[] {
                "Arquivo FTEX (IW2) curto demais ({0} bytes).",
                "FTEX (IW2) file too short ({0} bytes).",
                "Archivo FTEX (IW2) demasiado corto ({0} bytes).",
                "Файл FTEX (IW2) слишком короткий ({0} байт)." } },
            { "err.iwDimensions", new[] {
                "Dimensões inválidas no FTEX (IW2): {0}x{1}.",
                "Invalid dimensions in FTEX (IW2): {0}x{1}.",
                "Dimensiones no válidas en el FTEX (IW2): {0}x{1}.",
                "Недопустимые размеры в FTEX (IW2): {0}x{1}." } },
            { "err.iwFormatCount", new[] {
                "Quantidade de formatos inválida: {0}.",
                "Invalid format count: {0}.",
                "Cantidad de formatos no válida: {0}.",
                "Недопустимое количество форматов: {0}." } },
            { "err.iwNoFormat", new[] {
                "Nenhum formato conhecido no FTEX (IW2): só DXT1 (0) e RGB (1) são suportados.",
                "No known format in FTEX (IW2): only DXT1 (0) and RGB (1) are supported.",
                "Ningún formato conocido en el FTEX (IW2): solo DXT1 (0) y RGB (1) son compatibles.",
                "Нет известного формата в FTEX (IW2): поддерживаются только DXT1 (0) и RGB (1)." } },
            { "err.iwOffsetOutside", new[] {
                "Offset dos dados ({0}) fora do arquivo.",
                "Data offset ({0}) outside the file.",
                "Offset de los datos ({0}) fuera del archivo.",
                "Смещение данных ({0}) вне файла." } },
            { "err.iwDataEnds", new[] {
                "Dados acabam antes do mip {0}.",
                "Data ends before mip {0}.",
                "Los datos terminan antes del mip {0}.",
                "Данные заканчиваются перед mip {0}." } },
            { "err.iwMipCut", new[] {
                "Mip {0} cortado (tamanho {1}).",
                "Mip {0} is cut off (size {1}).",
                "Mip {0} cortado (tamaño {1}).",
                "Mip {0} обрезан (размер {1})." } },
            { "err.mk8Header", new[] {
                "Cabeçalho FTEX (MK8/BFRES) inválido.",
                "Invalid FTEX header (MK8/BFRES).",
                "Encabezado FTEX (MK8/BFRES) no válido.",
                "Недопустимый заголовок FTEX (MK8/BFRES)." } },
            { "err.mk8Dimension", new[] {
                "Dimensão GX2 {0} sem suporte: só textura 2D (dim 1; cubemap e 3D não são mostrados).",
                "Unsupported GX2 dimension {0}: 2D textures only (dim 1; cubemap and 3D are not shown).",
                "Dimensión GX2 {0} sin soporte: solo textura 2D (dim 1; cubemap y 3D no se muestran).",
                "Неподдерживаемая размерность GX2 {0}: только 2D-текстуры (dim 1; cubemap и 3D не показываются)." } },
            { "err.mk8Depth", new[] {
                "Profundidade {0} sem suporte: só textura 2D.",
                "Unsupported depth {0}: 2D textures only.",
                "Profundidad {0} sin soporte: solo textura 2D.",
                "Неподдерживаемая глубина {0}: только 2D-текстуры." } },
            { "err.mk8Aa", new[] {
                "AA mode {0} sem suporte: só textura sem MSAA.",
                "Unsupported AA mode {0}: textures without MSAA only.",
                "AA mode {0} sin soporte: solo textura sin MSAA.",
                "Неподдерживаемый AA mode {0}: только текстуры без MSAA." } },
            { "err.mk8Slices", new[] {
                "Textura com {0} fatias sem suporte: só 1 fatia.",
                "Texture with {0} slices not supported: 1 slice only.",
                "Textura con {0} capas sin soporte: solo 1 capa.",
                "Текстура с {0} слоями не поддерживается: только 1 слой." } },
            { "err.gx2Bc6", new[] {
                "Formato GX2 0x{0} (BC6, HDR): o visualizador ainda não decodifica BC6.",
                "GX2 format 0x{0} (BC6, HDR): the viewer does not decode BC6 yet.",
                "Formato GX2 0x{0} (BC6, HDR): el visor aún no decodifica BC6.",
                "Формат GX2 0x{0} (BC6, HDR): просмотрщик пока не декодирует BC6." } },
            { "err.gx2Nv12", new[] {
                "Formato GX2 0x81 (NV12, vídeo YUV): sem suporte.",
                "GX2 format 0x81 (NV12, YUV video): not supported.",
                "Formato GX2 0x81 (NV12, vídeo YUV): sin soporte.",
                "Формат GX2 0x81 (NV12, видео YUV): не поддерживается." } },
            { "err.gx2Float", new[] {
                "Formato GX2 0x{0} (float): o visualizador ainda não decodifica formatos de ponto flutuante.",
                "GX2 format 0x{0} (float): the viewer does not decode floating-point formats yet.",
                "Formato GX2 0x{0} (float): el visor aún no decodifica formatos de punto flotante.",
                "Формат GX2 0x{0} (float): просмотрщик пока не декодирует форматы с плавающей точкой." } },
            { "err.gx2Uint", new[] {
                "Formato GX2 0x{0} (UINT/SNORM/SINT): só a variante UNORM (sem sinal) é suportada.",
                "GX2 format 0x{0} (UINT/SNORM/SINT): only the UNORM (unsigned) variant is supported.",
                "Formato GX2 0x{0} (UINT/SNORM/SINT): solo la variante UNORM (sin signo) es compatible.",
                "Формат GX2 0x{0} (UINT/SNORM/SINT): поддерживается только вариант UNORM (без знака)." } },
            { "err.gx2Depth", new[] {
                "Formato GX2 0x{0} (profundidade): sem suporte — só texturas de cor.",
                "GX2 format 0x{0} (depth): not supported — color textures only.",
                "Formato GX2 0x{0} (profundidad): sin soporte, solo texturas de color.",
                "Формат GX2 0x{0} (глубина): не поддерживается — только цветные текстуры." } },
            { "err.gx2Unsupported", new[] {
                "Formato GX2 0x{0} sem suporte neste visualizador.",
                "GX2 format 0x{0} is not supported by this viewer.",
                "Formato GX2 0x{0} sin soporte en este visor.",
                "Формат GX2 0x{0} не поддерживается." } },
            { "err.mk8ImageDataNotFound", new[] {
                "Não consegui localizar os dados da imagem no arquivo (tamanho {0} bytes, dados com {1} bytes, offset do cabeçalho {2}). O arquivo pode estar cortado ou ser um FTEX dentro de um .bfres (os dados ficam no .bfres, não no .ftex).",
                "Could not locate the image data in the file (size {0} bytes, data {1} bytes, header offset {2}). The file may be cut off or be an FTEX inside a .bfres (the data lives in the .bfres, not in the .ftex).",
                "No pude localizar los datos de la imagen en el archivo (tamaño {0} bytes, datos de {1} bytes, offset del encabezado {2}). El archivo puede estar cortado o ser un FTEX dentro de un .bfres (los datos están en el .bfres, no en el .ftex).",
                "Не удалось найти данные изображения в файле (размер {0} байт, данные {1} байт, смещение из заголовка {2}). Файл может быть обрезан или это FTEX внутри .bfres (данные хранятся в .bfres, а не в .ftex)." } },
            { "err.mk8MipDataNotFound", new[] {
                "Não consegui localizar os dados dos mipmaps no arquivo (tamanho {0} bytes, mips com {1} bytes, offset do cabeçalho {2}).",
                "Could not locate the mipmap data in the file (size {0} bytes, mips {1} bytes, header offset {2}).",
                "No pude localizar los datos de los mipmaps en el archivo (tamaño {0} bytes, mips de {1} bytes, offset del encabezado {2}).",
                "Не удалось найти данные mipmap в файле (размер {0} байт, mip {1} байт, смещение из заголовка {2})." } },
            { "err.mk8DataOutside", new[] {
                "Dados do {0} fora do arquivo ({1} + {2} em {3} bytes).",
                "Data for {0} outside the file ({1} + {2} in {3} bytes).",
                "Datos del {0} fuera del archivo ({1} + {2} en {3} bytes).",
                "Данные {0} вне файла ({1} + {2} при {3} байт)." } },
            { "err.mk8MipNotFound", new[] {
                "Não consegui localizar os dados do mip {0} (tamanho {1} bytes, início dos mips em {2}).",
                "Could not locate the data for mip {0} (size {1} bytes, mips start at {2}).",
                "No pude localizar los datos del mip {0} (tamaño {1} bytes, inicio de los mips en {2}).",
                "Не удалось найти данные mip {0} (размер {1} байт, начало mip по смещению {2})." } },
            { "err.gx2TileMode", new[] {
                "Tile mode GX2 inválido: {0}.",
                "Invalid GX2 tile mode: {0}.",
                "Tile mode GX2 no válido: {0}.",
                "Недопустимый tile mode GX2: {0}." } },
            { "err.gx2FormatBpe", new[] {
                "Formato GX2 0x{0} sem tamanho conhecido (bits por elemento).",
                "GX2 format 0x{0} with unknown size (bits per element).",
                "Formato GX2 0x{0} sin tamaño conocido (bits por elemento).",
                "Формат GX2 0x{0} с неизвестным размером (бит на элемент)." } },
            { "err.gx2BpeInvalid", new[] {
                "Bits por elemento inválido: {0}.",
                "Invalid bits per element: {0}.",
                "Bits por elemento no válidos: {0}.",
                "Недопустимое число бит на элемент: {0}." } },
            { "err.gx2NoData", new[] {
                "Sem dados para deswizzlear.",
                "No data to deswizzle.",
                "Sin datos para deswizzlear.",
                "Нет данных для deswizzle." } },
            { "err.zlibEmpty", new[] {
                "Chunk vazio, impossível descomprimir.",
                "Empty chunk, cannot decompress.",
                "Chunk vacío, imposible descomprimir.",
                "Пустой чанк, распаковать невозможно." } },
            { "err.zlibShort", new[] {
                "Chunk zlib curto demais.",
                "Zlib chunk too short.",
                "Chunk zlib demasiado corto.",
                "Чанк zlib слишком короткий." } },
            { "err.zlibSize", new[] {
                "Chunk descomprimido com {0} bytes, esperado {1}.",
                "Decompressed chunk has {0} bytes, expected {1}.",
                "Chunk descomprimido con {0} bytes, esperado {1}.",
                "Распакованный чанк: {0} байт, ожидалось {1}." } },
            { "err.zlibFail", new[] {
                "Falha ao descomprimir chunk zlib: {0}",
                "Failed to decompress zlib chunk: {0}",
                "Error al descomprimir el chunk zlib: {0}",
                "Не удалось распаковать чанк zlib: {0}" } },
            { "err.dimensionsInvalid", new[] {
                "Dimensões inválidas: {0}x{1}.",
                "Invalid dimensions: {0}x{1}.",
                "Dimensiones no válidas: {0}x{1}.",
                "Недопустимые размеры: {0}x{1}." } },
            { "err.dataTooShort", new[] {
                "Dados curtos para {0}x{1} ({2} bytes, esperado {3}).",
                "Data too short for {0}x{1} ({2} bytes, expected {3}).",
                "Datos cortos para {0}x{1} ({2} bytes, esperado {3}).",
                "Данных не хватает для {0}x{1} ({2} байт, ожидалось {3})." } },
            { "err.noDecoder", new[] {
                "Formato de pixel sem decodificador: {0}.",
                "Pixel format with no decoder: {0}.",
                "Formato de píxel sin decodificador: {0}.",
                "Формат пикселей без декодера: {0}." } },
        };
    }
}
