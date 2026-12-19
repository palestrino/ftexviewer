using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using FtexViewer.Core;

namespace FtexViewer
{
    public sealed class MainForm : Form
    {
        private MenuStrip _menu;
        private ToolStrip _toolbar;
        private ToolStripComboBox _cmbZoom;
        private readonly SplitContainer _split;
        private readonly ListBox _lstFiles;
        private readonly ImageViewer _viewer;
        private readonly ComboBox _cmbMip;
        private readonly CheckBox _chkR, _chkG, _chkB, _chkA;
        private readonly ComboBox _cmbBackground;
        private readonly TextBox _txtInfo;
        private readonly StatusStrip _status;
        private readonly ToolStripStatusLabel _lblStatus;
        private readonly ToolStripStatusLabel _lblSize;
        private readonly Label _lblFiles;
        private readonly Label _lblMip;
        private readonly Label _lblChannels;
        private readonly Label _lblBackground;

        private TextureImage _image;
        private Bitmap _displayBitmap;
        private int _currentMip;
        private bool _loadingList;
        private bool _updatingZoomCombo;
        private bool _updatingBackgroundCombo;

        public MainForm(string initialFile)
        {
            Text = L.T("app.title");
            Width = 1120;
            Height = 720;
            StartPosition = FormStartPosition.CenterScreen;
            AllowDrop = true;
            KeyPreview = true;

            _menu = BuildMenu();
            Controls.Add(_menu);
            MainMenuStrip = _menu;

            _toolbar = BuildToolbar();
            Controls.Add(_toolbar);

            // ----- Divisão: lista de arquivos | imagem + informações -----
            _split = new SplitContainer
            {
                Dock = DockStyle.Fill,
                SplitterDistance = 230,
                FixedPanel = FixedPanel.Panel1
            };
            var leftPanel = new Panel { Dock = DockStyle.Fill };
            _lblFiles = new Label
            {
                Text = L.T("label.filesInFolder"),
                Dock = DockStyle.Top, Height = 22,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold)
            };
            leftPanel.Controls.Add(_lblFiles);
            _lstFiles = new ListBox { Dock = DockStyle.Fill, IntegralHeight = false };
            _lstFiles.SelectedIndexChanged += (s, e) => OnFileSelected();
            leftPanel.Controls.Add(_lstFiles);
            _split.Panel1.Controls.Add(leftPanel);

            var rightPanel = new Panel { Dock = DockStyle.Fill };
            _viewer = new ImageViewer { Dock = DockStyle.Fill };
            _viewer.ZoomChanged += (s, e) => SyncZoomCombo();
            rightPanel.Controls.Add(_viewer);

            var bottomPanel = new Panel
            {
                Dock = DockStyle.Bottom, Height = 168,
                BorderStyle = BorderStyle.FixedSingle, Tag = "bordered"
            };
            var controlsRow = new FlowLayoutPanel
            {
                Dock = DockStyle.Top, Height = 30, FlowDirection = FlowDirection.LeftToRight,
                Padding = new Padding(6, 4, 6, 0)
            };
            _lblMip = new Label { Text = L.T("label.mipmap"), AutoSize = true, TextAlign = ContentAlignment.MiddleLeft };
            controlsRow.Controls.Add(_lblMip);
            _cmbMip = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 170 };
            _cmbMip.SelectedIndexChanged += (s, e) => OnMipSelected();
            controlsRow.Controls.Add(_cmbMip);
            _chkR = ChannelCheck("R", true);
            _chkG = ChannelCheck("G", true);
            _chkB = ChannelCheck("B", true);
            _chkA = ChannelCheck("A", true);
            _lblChannels = new Label { Text = L.T("label.channels"), AutoSize = true };
            controlsRow.Controls.Add(_lblChannels);
            controlsRow.Controls.Add(_chkR);
            controlsRow.Controls.Add(_chkG);
            controlsRow.Controls.Add(_chkB);
            controlsRow.Controls.Add(_chkA);
            _lblBackground = new Label { Text = L.T("label.background"), AutoSize = true };
            controlsRow.Controls.Add(_lblBackground);
            _cmbBackground = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 110 };
            FillBackgroundCombo();
            _cmbBackground.SelectedIndexChanged += (s, e) =>
            {
                if (!_updatingBackgroundCombo)
                    SetBackground((ViewerBackground)_cmbBackground.SelectedIndex);
            };
            controlsRow.Controls.Add(_cmbBackground);
            bottomPanel.Controls.Add(controlsRow);
            _txtInfo = new TextBox
            {
                Dock = DockStyle.Fill, Multiline = true, ReadOnly = true,
                ScrollBars = ScrollBars.Vertical, Font = new Font("Consolas", 9f),
                BackColor = SystemColors.Window
            };
            bottomPanel.Controls.Add(_txtInfo);
            rightPanel.Controls.Add(bottomPanel);
            _split.Panel2.Controls.Add(rightPanel);
            Controls.Add(_split);

            // ----- Barra de status -----
            _status = new StatusStrip();
            _lblStatus = new ToolStripStatusLabel(L.T("status.ready")) { Spring = true, TextAlign = ContentAlignment.MiddleLeft };
            _lblSize = new ToolStripStatusLabel("") { TextAlign = ContentAlignment.MiddleRight };
            _status.Items.Add(_lblStatus);
            _status.Items.Add(_lblSize);
            Controls.Add(_status);

            DragEnter += (s, e) =>
            {
                if (e.Data.GetDataPresent(DataFormats.FileDrop))
                {
                    var files = (string[])e.Data.GetData(DataFormats.FileDrop);
                    if (files.Any(IsSupported)) e.Effect = DragDropEffects.Copy;
                }
            };
            DragDrop += (s, e) =>
            {
                var files = (string[])e.Data.GetData(DataFormats.FileDrop);
                string first = files.FirstOrDefault(IsSupported);
                if (first != null) OpenFile(first);
            };
            KeyDown += (s, e) =>
            {
                bool typing = ActiveControl is TextBox || ActiveControl is ComboBox;
                if (e.Control && e.KeyCode == Keys.O) { OpenDialog(); e.Handled = true; }
                else if (e.Control && e.KeyCode == Keys.S) { ExportPng(); e.Handled = true; }
                else if (e.Control && e.KeyCode == Keys.C) { CopyImage(); e.Handled = true; }
                else if (!typing && e.KeyCode == Keys.Left) { Navigate(-1); e.Handled = true; }
                else if (!typing && e.KeyCode == Keys.Right) { Navigate(1); e.Handled = true; }
                else if (!typing && (e.KeyCode == Keys.Add || e.KeyCode == Keys.Oemplus)) { _viewer.ZoomStep(true); e.Handled = true; }
                else if (!typing && (e.KeyCode == Keys.Subtract || e.KeyCode == Keys.OemMinus)) { _viewer.ZoomStep(false); e.Handled = true; }
                else if (!typing && e.KeyCode == Keys.D0) { _viewer.SetFit(true); e.Handled = true; }
                else if (!typing && e.KeyCode == Keys.D1) { _viewer.SetZoom(1f); e.Handled = true; }
            };

            _txtInfo.Text = L.T("info.welcome", AppInfo.Version);
            ApplyTheme();

            if (!string.IsNullOrEmpty(initialFile) && File.Exists(initialFile))
                OpenFile(initialFile);
        }

        // ----- Menus e barra de ferramentas (reconstruídos ao trocar o idioma) -----

        private MenuStrip BuildMenu()
        {
            var menu = new MenuStrip();
            var mArquivo = new ToolStripMenuItem(L.T("menu.file"));
            mArquivo.DropDownItems.Add(MenuItem(L.T("menu.open"), Keys.Control | Keys.O, (s, e) => OpenDialog()));
            mArquivo.DropDownItems.Add(MenuItem(L.T("menu.openFolder"), null, (s, e) => OpenFolderDialog()));
            mArquivo.DropDownItems.Add(new ToolStripSeparator());
            mArquivo.DropDownItems.Add(MenuItem(L.T("menu.exportPng"), Keys.Control | Keys.S, (s, e) => ExportPng()));
            mArquivo.DropDownItems.Add(MenuItem(L.T("menu.exportDds"), null, (s, e) => ExportDds()));
            mArquivo.DropDownItems.Add(MenuItem(L.T("menu.copy"), Keys.Control | Keys.C, (s, e) => CopyImage()));
            mArquivo.DropDownItems.Add(new ToolStripSeparator());
            mArquivo.DropDownItems.Add(MenuItem(L.T("menu.exit"), Keys.Alt | Keys.F4, (s, e) => Close()));

            var mExibir = new ToolStripMenuItem(L.T("menu.view"));
            mExibir.DropDownItems.Add(MenuItem(L.T("menu.fit"), Keys.D0, (s, e) => _viewer.SetFit(true)));
            mExibir.DropDownItems.Add(MenuItem(L.T("menu.zoom100"), Keys.D1, (s, e) => _viewer.SetZoom(1f)));
            mExibir.DropDownItems.Add(MenuItem(L.T("menu.zoomIn"), Keys.Oemplus, (s, e) => _viewer.ZoomStep(true)));
            mExibir.DropDownItems.Add(MenuItem(L.T("menu.zoomOut"), Keys.OemMinus, (s, e) => _viewer.ZoomStep(false)));
            mExibir.DropDownItems.Add(new ToolStripSeparator());
            var bgXadrez = MenuItem(L.T("menu.bgChecker"), null, (s, e) => SetBackground(ViewerBackground.Checker));
            var bgPreto = MenuItem(L.T("menu.bgBlack"), null, (s, e) => SetBackground(ViewerBackground.Black));
            var bgBranco = MenuItem(L.T("menu.bgWhite"), null, (s, e) => SetBackground(ViewerBackground.White));
            bgXadrez.CheckOnClick = true; bgPreto.CheckOnClick = true; bgBranco.CheckOnClick = true;
            mExibir.DropDownItems.Add(bgXadrez);
            mExibir.DropDownItems.Add(bgPreto);
            mExibir.DropDownItems.Add(bgBranco);
            mExibir.DropDownOpening += (s, e) =>
            {
                bgXadrez.Checked = _viewer.Background == ViewerBackground.Checker;
                bgPreto.Checked = _viewer.Background == ViewerBackground.Black;
                bgBranco.Checked = _viewer.Background == ViewerBackground.White;
            };

            var mOpcoes = new ToolStripMenuItem(L.T("menu.options"));
            var mTema = new ToolStripMenuItem(L.T("menu.theme"));
            mTema.DropDownItems.Add(ThemeMenuItem(L.T("menu.themeLight"), ThemeChoice.Light));
            mTema.DropDownItems.Add(ThemeMenuItem(L.T("menu.themeDark"), ThemeChoice.Dark));
            mTema.DropDownItems.Add(ThemeMenuItem(L.T("menu.themeAuto"), ThemeChoice.Auto));
            mOpcoes.DropDownItems.Add(mTema);
            var mIdioma = new ToolStripMenuItem(L.T("menu.language"));
            // Nome de cada idioma na própria língua, como é o costume.
            mIdioma.DropDownItems.Add(LanguageMenuItem("Português (Brasil)", AppLanguage.PtBr));
            mIdioma.DropDownItems.Add(LanguageMenuItem("English (US)", AppLanguage.EnUs));
            mIdioma.DropDownItems.Add(LanguageMenuItem("Español (España)", AppLanguage.EsEs));
            mIdioma.DropDownItems.Add(LanguageMenuItem("Русский", AppLanguage.RuRu));
            mOpcoes.DropDownItems.Add(mIdioma);

            var mAjuda = new ToolStripMenuItem(L.T("menu.help"));
            mAjuda.DropDownItems.Add(MenuItem(L.T("menu.checkUpdates"), null,
                (s, e) =>
                {
                    _lblStatus.Text = L.T("update.checking");
                    UpdateChecker.Check(this, _image == null ? null : _image.FilePath);
                }));
            mAjuda.DropDownItems.Add(new ToolStripSeparator());
            mAjuda.DropDownItems.Add(MenuItem(L.T("menu.about"), null, (s, e) => ShowAbout()));

            menu.Items.Add(mArquivo);
            menu.Items.Add(mExibir);
            menu.Items.Add(mOpcoes);
            menu.Items.Add(mAjuda);
            return menu;
        }

        private ToolStripMenuItem ThemeMenuItem(string text, ThemeChoice choice)
        {
            var item = new ToolStripMenuItem(text)
            {
                Checked = Settings.Theme == choice,
                CheckOnClick = true
            };
            item.Click += (s, e) => SetTheme(choice);
            return item;
        }

        private ToolStripMenuItem LanguageMenuItem(string text, AppLanguage language)
        {
            var item = new ToolStripMenuItem(text)
            {
                Checked = Settings.Language == language,
                CheckOnClick = true
            };
            item.Click += (s, e) => SetLanguage(language);
            return item;
        }

        private ToolStrip BuildToolbar()
        {
            var toolbar = new ToolStrip { Dock = DockStyle.Top };
            toolbar.Items.Add(ToolButton(L.T("tool.open"), (s, e) => OpenDialog()));
            toolbar.Items.Add(ToolButton(L.T("tool.folder"), (s, e) => OpenFolderDialog()));
            toolbar.Items.Add(new ToolStripSeparator());
            toolbar.Items.Add(ToolButton(L.T("tool.prev"), (s, e) => Navigate(-1)));
            toolbar.Items.Add(ToolButton(L.T("tool.next"), (s, e) => Navigate(1)));
            toolbar.Items.Add(new ToolStripSeparator());
            toolbar.Items.Add(ToolButton("−", (s, e) => _viewer.ZoomStep(false)));
            _cmbZoom = new ToolStripComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 100 };
            _cmbZoom.Items.AddRange(new object[]
                { L.T("zoom.fit"), "10%", "25%", "50%", "75%", "100%", "150%", "200%", "300%", "400%" });
            _cmbZoom.SelectedIndex = 0;
            _cmbZoom.SelectedIndexChanged += (s, e) => ApplyZoomCombo();
            toolbar.Items.Add(_cmbZoom);
            toolbar.Items.Add(ToolButton("+", (s, e) => _viewer.ZoomStep(true)));
            toolbar.Items.Add(ToolButton(L.T("tool.fit"), (s, e) => _viewer.SetFit(true)));
            toolbar.Items.Add(ToolButton("100%", (s, e) => _viewer.SetZoom(1f)));
            toolbar.Items.Add(new ToolStripSeparator());
            toolbar.Items.Add(ToolButton(L.T("tool.exportPng"), (s, e) => ExportPng()));
            toolbar.Items.Add(ToolButton(L.T("tool.exportDds"), (s, e) => ExportDds()));
            toolbar.Items.Add(ToolButton(L.T("tool.copy"), (s, e) => CopyImage()));
            return toolbar;
        }

        private void FillBackgroundCombo()
        {
            int selected = _cmbBackground.SelectedIndex;
            _updatingBackgroundCombo = true;
            try
            {
                _cmbBackground.Items.Clear();
                _cmbBackground.Items.AddRange(new object[]
                    { L.T("bg.checker"), L.T("bg.black"), L.T("bg.white") });
                _cmbBackground.SelectedIndex = selected >= 0 ? selected : 0;
            }
            finally
            {
                _updatingBackgroundCombo = false;
            }
        }

        // ----- Tema e idioma -----

        private void ApplyTheme()
        {
            Theme.Apply(this, Theme.IsDark(Settings.Theme));
        }

        private void SetTheme(ThemeChoice choice)
        {
            Settings.Theme = choice;
            Settings.Save();
            RebuildMenuAndToolbar();
            ApplyTheme();
        }

        private void SetLanguage(AppLanguage language)
        {
            if (Settings.Language == language) return;
            Settings.Language = language;
            L.Current = language;
            Settings.Save();
            ApplyLanguage();
        }

        private void RebuildMenuAndToolbar()
        {
            MenuStrip oldMenu = _menu;
            ToolStrip oldToolbar = _toolbar;
            int zoomIndex = _cmbZoom == null ? 0 : _cmbZoom.SelectedIndex;

            _menu = BuildMenu();
            _toolbar = BuildToolbar();
            Controls.Add(_menu);
            Controls.Add(_toolbar);
            // Mantém a ordem de encaixe: menu no topo, barra logo abaixo.
            Controls.SetChildIndex(_menu, 0);
            Controls.SetChildIndex(_toolbar, 1);
            MainMenuStrip = _menu;
            if (zoomIndex >= 0) _cmbZoom.SelectedIndex = zoomIndex;
            SyncZoomCombo();

            Controls.Remove(oldMenu);
            Controls.Remove(oldToolbar);
            oldMenu.Dispose();
            oldToolbar.Dispose();
        }

        private void ApplyLanguage()
        {
            RebuildMenuAndToolbar();
            _lblFiles.Text = L.T("label.filesInFolder");
            _lblMip.Text = L.T("label.mipmap");
            _lblChannels.Text = L.T("label.channels");
            _lblBackground.Text = L.T("label.background");
            FillBackgroundCombo();
            ApplyTheme();

            if (_image != null)
            {
                // Recarrega o arquivo para os detalhes/avisos virem no
                // idioma novo, mantendo mip, zoom e fundo.
                string path = _image.FilePath;
                int mip = _currentMip;
                bool fit = _viewer.Fit;
                float zoom = _viewer.Zoom;
                OpenFile(path);
                if (mip > 0 && mip < _cmbMip.Items.Count)
                    _cmbMip.SelectedIndex = mip;
                if (fit) _viewer.SetFit(true);
                else _viewer.SetZoom(zoom);
            }
            else
            {
                Text = L.T("app.title");
                _lblStatus.Text = L.T("status.ready");
                _txtInfo.Text = L.T("info.welcome", AppInfo.Version);
            }
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            // WM_SETTINGCHANGE: o Windows trocou de tema; se o nosso tema
            // é automático, acompanha na hora.
            if (m.Msg == 0x001A && Settings.Theme == ThemeChoice.Auto)
                ApplyTheme();
        }

        private static ToolStripMenuItem MenuItem(string text, Keys? shortcut, EventHandler onClick)
        {
            var item = new ToolStripMenuItem(text);
            if (shortcut.HasValue)
            {
                // O ShortcutKeys só aceita tecla COM modificador (Ctrl/Alt/Shift)
                // ou tecla de função: uma tecla solta (0, 1, +, -) derruba o
                // programa na abertura com InvalidEnumArgumentException.
                // Nesses casos só mostra o atalho no menu; a tecla em si já
                // é tratada no KeyDown do formulário.
                Keys k = shortcut.Value;
                bool hasModifier = (k & Keys.Modifiers) != Keys.None;
                Keys code = k & Keys.KeyCode;
                bool isFunctionKey = code >= Keys.F1 && code <= Keys.F24;
                if (hasModifier || isFunctionKey)
                    item.ShortcutKeys = k;
                else
                    item.ShortcutKeyDisplayString = KeyDisplayName(code);
            }
            if (onClick != null) item.Click += onClick;
            return item;
        }

        private static string KeyDisplayName(Keys code)
        {
            if (code == Keys.Oemplus) return "+";
            if (code == Keys.OemMinus) return "-";
            if (code >= Keys.D0 && code <= Keys.D9)
                return ((char)('0' + (int)(code - Keys.D0))).ToString();
            return code.ToString();
        }

        private static ToolStripButton ToolButton(string text, EventHandler onClick)
        {
            var b = new ToolStripButton(text);
            b.Click += onClick;
            return b;
        }

        private CheckBox ChannelCheck(string text, bool value)
        {
            var c = new CheckBox { Text = text, Checked = value, AutoSize = true };
            c.CheckedChanged += (s, e) => RebuildDisplay();
            return c;
        }

        private static bool IsSupported(string path)
        {
            string ext = Path.GetExtension(path).ToLowerInvariant();
            return ext == ".ftex" || ext == ".ftc" || ext == ".ftu" || ext == ".dds";
        }

        private void SetBackground(ViewerBackground bg)
        {
            _viewer.Background = bg;
            _updatingBackgroundCombo = true;
            try { _cmbBackground.SelectedIndex = (int)bg; }
            finally { _updatingBackgroundCombo = false; }
        }

        private void OpenDialog()
        {
            using (var dlg = new OpenFileDialog())
            {
                dlg.Title = L.T("dlg.openTitle");
                dlg.Filter = L.T("dlg.filterTextures") + "|*.ftex;*.ftc;*.ftu;*.dds|" +
                             "Fox Engine (*.ftex)|*.ftex|" +
                             "Independence War 2 (*.ftc;*.ftu)|*.ftc;*.ftu|" +
                             "DirectDraw Surface (*.dds)|*.dds|" +
                             L.T("dlg.filterAll") + "|*.*";
                dlg.CheckFileExists = true;
                if (dlg.ShowDialog(this) == DialogResult.OK)
                    OpenFile(dlg.FileName);
            }
        }

        private void OpenFolderDialog()
        {
            using (var dlg = new FolderBrowserDialog())
            {
                dlg.Description = L.T("dlg.folderDesc");
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    RefreshFileList(dlg.SelectedPath);
                    if (_lstFiles.Items.Count > 0)
                        _lstFiles.SelectedIndex = 0;
                    else
                        MessageBox.Show(this, L.T("msg.noTexturesInFolder"),
                            "FtexViewer", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
        }

        private void RefreshFileList(string folder)
        {
            _loadingList = true;
            try
            {
                _lstFiles.Items.Clear();
                if (!Directory.Exists(folder)) return;
                var files = Directory.GetFiles(folder)
                    .Where(IsSupported)
                    .OrderBy(f => f, StringComparer.CurrentCultureIgnoreCase)
                    .ToArray();
                foreach (string f in files)
                    _lstFiles.Items.Add(new FileListItem(f));
            }
            finally
            {
                _loadingList = false;
            }
        }

        private void SelectInList(string path)
        {
            for (int i = 0; i < _lstFiles.Items.Count; i++)
                if (string.Equals(((FileListItem)_lstFiles.Items[i]).Path, path,
                        StringComparison.OrdinalIgnoreCase))
                {
                    _lstFiles.SelectedIndex = i;
                    return;
                }
        }

        private void OnFileSelected()
        {
            if (_loadingList) return;
            var item = _lstFiles.SelectedItem as FileListItem;
            if (item != null && (_image == null ||
                    !string.Equals(item.Path, _image.FilePath, StringComparison.OrdinalIgnoreCase)))
                OpenFile(item.Path);
        }

        public void OpenFile(string path)
        {
            try
            {
                Program.Log("Abrindo: " + path);
                TextureImage image = TextureLoader.Load(path);
                Program.Log("Aberto: " + image.FileName + " — " + image.PixelFormatName +
                    " " + image.Width + "x" + image.Height + ", " + image.Mips.Count + " mip(s)");
                _image = image;
                _currentMip = 0;

                string folder = Path.GetDirectoryName(path);
                if (_lstFiles.Items.Count == 0 ||
                    !string.Equals(Path.GetDirectoryName(
                        ((FileListItem)_lstFiles.Items[0]).Path), folder,
                        StringComparison.OrdinalIgnoreCase))
                    RefreshFileList(folder);
                SelectInList(path);

                _cmbMip.Items.Clear();
                foreach (var mip in image.Mips)
                    _cmbMip.Items.Add(mip.Label);
                if (_cmbMip.Items.Count > 0)
                    _cmbMip.SelectedIndex = 0;

                RebuildDisplay();
                _viewer.SetFit(true);
                UpdateInfo();
                _lblStatus.Text = L.T("status.loaded", image.FileName,
                    image.PixelFormatName, image.Width, image.Height);
                Text = "FtexViewer — " + image.FileName;
            }
            catch (FtexException ex)
            {
                Program.Log("Falha ao abrir " + path + ": " + ex.Message);
                _lblStatus.Text = L.T("status.errorOpen");
                _txtInfo.Text = L.T("info.cannotOpen", path, ex.Message);
                MessageBox.Show(this, ex.Message, L.T("msg.errorOpenTitle"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                Program.Log("Erro inesperado ao abrir " + path + ": " + ex);
                _lblStatus.Text = L.T("status.unexpected");
                _txtInfo.Text = L.T("info.unexpectedOpen", path,
                    ex.GetType().Name, ex.Message);
                MessageBox.Show(this, L.T("msg.unexpected", ex.Message),
                    "FtexViewer", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OnMipSelected()
        {
            if (_cmbMip.SelectedIndex < 0 || _image == null) return;
            _currentMip = _cmbMip.SelectedIndex;
            RebuildDisplay();
            UpdateInfo();
        }

        private void RebuildDisplay()
        {
            if (_image == null || _image.Mips.Count == 0) return;
            MipLevel mip = _image.Mips[Math.Min(_currentMip, _image.Mips.Count - 1)];
            Bitmap bmp = BitmapFromBgra(mip.Bgra, mip.Width, mip.Height,
                _chkR.Checked, _chkG.Checked, _chkB.Checked, _chkA.Checked);
            Bitmap old = _displayBitmap;
            _displayBitmap = bmp;
            _viewer.SetImage(bmp);
            if (old != null) old.Dispose();
        }

        private static Bitmap BitmapFromBgra(byte[] bgra, int width, int height,
            bool showR, bool showG, bool showB, bool showA)
        {
            var bmp = new Bitmap(width, height, PixelFormat.Format32bppArgb);
            var data = bmp.LockBits(new Rectangle(0, 0, width, height),
                ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            try
            {
                if (showR && showG && showB && showA)
                {
                    Marshal.Copy(bgra, 0, data.Scan0, bgra.Length);
                }
                else
                {
                    byte[] masked = new byte[bgra.Length];
                    for (int i = 0; i < bgra.Length; i += 4)
                    {
                        masked[i + 0] = showB ? bgra[i + 0] : (byte)0;
                        masked[i + 1] = showG ? bgra[i + 1] : (byte)0;
                        masked[i + 2] = showR ? bgra[i + 2] : (byte)0;
                        masked[i + 3] = showA ? bgra[i + 3] : (byte)255;
                    }
                    Marshal.Copy(masked, 0, data.Scan0, masked.Length);
                }
            }
            finally
            {
                bmp.UnlockBits(data);
            }
            return bmp;
        }

        private void UpdateInfo()
        {
            if (_image == null) return;
            var sb = new StringBuilder();
            sb.AppendLine(_image.Details);
            var info = new FileInfo(_image.FilePath);
            sb.AppendLine(L.T("info.fileSize", FormatBytes(info.Length)));
            MipLevel mip = _image.Mips[Math.Min(_currentMip, _image.Mips.Count - 1)];
            sb.AppendLine(L.T("info.showing", mip.Label));
            foreach (string w in _image.Warnings)
                sb.AppendLine(L.T("info.warning", w));
            _txtInfo.Text = sb.ToString();
            UpdateSizeLabel();
        }

        private static string FormatBytes(long bytes)
        {
            if (bytes < 1024) return bytes + " bytes";
            if (bytes < 1024 * 1024) return (bytes / 1024.0).ToString("0.0") + " KB";
            return (bytes / 1048576.0).ToString("0.00") + " MB";
        }

        private void Navigate(int delta)
        {
            if (_lstFiles.Items.Count == 0) return;
            int idx = _lstFiles.SelectedIndex + delta;
            if (idx < 0) idx = _lstFiles.Items.Count - 1;
            if (idx >= _lstFiles.Items.Count) idx = 0;
            _lstFiles.SelectedIndex = idx;
        }

        private void ApplyZoomCombo()
        {
            if (_updatingZoomCombo || _image == null) return;
            string sel = _cmbZoom.SelectedItem as string;
            if (sel == L.T("zoom.fit")) { _viewer.SetFit(true); return; }
            if (sel != null && sel.EndsWith("%") &&
                float.TryParse(sel.TrimEnd('%'), out float pct))
                _viewer.SetZoom(pct / 100f);
        }

        private void SyncZoomCombo()
        {
            if (_cmbZoom == null) return;
            _updatingZoomCombo = true;
            try
            {
                if (_viewer.Fit)
                {
                    _cmbZoom.SelectedIndex = 0;
                }
                else
                {
                    string want = ((int)Math.Round(_viewer.Zoom * 100)) + "%";
                    int idx = _cmbZoom.Items.IndexOf(want);
                    _cmbZoom.SelectedIndex = idx; // -1 se o zoom não está na lista
                }
                UpdateSizeLabel();
            }
            finally
            {
                _updatingZoomCombo = false;
            }
        }

        private void UpdateSizeLabel()
        {
            _lblSize.Text = _image == null ? "" :
                _image.Width + " x " + _image.Height + "  •  " +
                _image.PixelFormatName + "  •  " +
                ((int)Math.Round(_viewer.Zoom * 100)) + "%";
        }

        private void ExportPng()
        {
            if (_image == null)
            {
                MessageBox.Show(this, L.T("msg.openFirst"), "FtexViewer",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            MipLevel mip = _image.Mips[Math.Min(_currentMip, _image.Mips.Count - 1)];
            using (var dlg = new SaveFileDialog())
            {
                dlg.Title = L.T("dlg.exportPngTitle");
                dlg.Filter = "PNG (*.png)|*.png";
                dlg.FileName = Path.GetFileNameWithoutExtension(_image.FileName) +
                    (_image.Mips.Count > 1 ? "-mip" + mip.Index : "") + ".png";
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    using (Bitmap bmp = BitmapFromBgra(mip.Bgra, mip.Width, mip.Height, true, true, true, true))
                        bmp.Save(dlg.FileName, ImageFormat.Png);
                    _lblStatus.Text = L.T("status.pngExported", dlg.FileName);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, L.T("msg.pngFail", ex.Message),
                        "FtexViewer", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void ExportDds()
        {
            if (_image == null)
            {
                MessageBox.Show(this, L.T("msg.openFirst"), "FtexViewer",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            using (var dlg = new SaveFileDialog())
            {
                dlg.Title = L.T("dlg.exportDdsTitle");
                dlg.Filter = "DDS (*.dds)|*.dds";
                dlg.FileName = Path.GetFileNameWithoutExtension(_image.FileName) + ".dds";
                // Abre o diálogo já na pasta do arquivo .ftex, para o DDS
                // sair ao lado dele sem precisar navegar.
                string dir = Path.GetDirectoryName(_image.FilePath);
                if (!string.IsNullOrEmpty(dir)) dlg.InitialDirectory = dir;
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    File.WriteAllBytes(dlg.FileName, _image.DdsBytes);
                    _lblStatus.Text = L.T("status.ddsExported", dlg.FileName,
                        FormatBytes(_image.DdsBytes.Length));
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, L.T("msg.ddsFail", ex.Message),
                        "FtexViewer", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void CopyImage()
        {
            if (_displayBitmap == null)
            {
                MessageBox.Show(this, L.T("msg.openFirst"), "FtexViewer",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            try
            {
                Clipboard.SetImage(_displayBitmap);
                _lblStatus.Text = L.T("status.copied");
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, L.T("msg.copyFail", ex.Message),
                    "FtexViewer", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ShowAbout()
        {
            using (var about = new AboutForm())
                about.ShowDialog(this);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _displayBitmap != null)
                _displayBitmap.Dispose();
            base.Dispose(disposing);
        }

        private sealed class FileListItem
        {
            public readonly string Path;
            public FileListItem(string path) { Path = path; }
            public override string ToString() { return System.IO.Path.GetFileName(Path); }
        }
    }
}
