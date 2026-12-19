using System;
using System.Drawing;
using System.Windows.Forms;
using FtexViewer.Core;

namespace FtexViewer
{
    /// <summary>Janela "Sobre o FtexViewer": versão, formatos, atalhos e
    /// o botão de verificar atualizações.</summary>
    public sealed class AboutForm : Form
    {
        public AboutForm()
        {
            Text = L.T("about.title");
            Width = 580;
            Height = 540;
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;

            var txt = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                Font = new Font("Segoe UI", 9.5f),
                Text = L.T("about.body", AppInfo.Version)
            };
            Controls.Add(txt);

            var buttons = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 44,
                FlowDirection = FlowDirection.RightToLeft,
                Padding = new Padding(8)
            };
            var btnClose = new Button
            {
                Text = L.T("about.close"),
                AutoSize = true,
                DialogResult = DialogResult.OK
            };
            var btnUpdates = new Button
            {
                Text = L.T("about.checkUpdates"),
                AutoSize = true
            };
            btnUpdates.Click += (s, e) => UpdateChecker.Check(this, null);
            buttons.Controls.Add(btnClose);
            buttons.Controls.Add(btnUpdates);
            Controls.Add(buttons);
            AcceptButton = btnClose;
            CancelButton = btnClose;

            Theme.Apply(this, Theme.IsDark(Settings.Theme));
        }
    }
}
