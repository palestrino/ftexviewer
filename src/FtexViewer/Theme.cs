using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace FtexViewer
{
    /// <summary>
    /// Tema claro/escuro do programa. O WinForms não tem modo escuro
    /// nativo: as cores são aplicadas controle a controle, os menus usam
    /// uma tabela de cores própria e a barra de título escurece via DWM.
    /// Limitação conhecida: as barras de rolagem continuam claras.
    /// </summary>
    public static class Theme
    {
        // Paleta escura (tons neutros, próximos aos do Windows 11).
        private static readonly Color DarkBack = Color.FromArgb(32, 32, 32);
        private static readonly Color DarkSurface = Color.FromArgb(43, 43, 43);
        private static readonly Color DarkFore = Color.FromArgb(232, 232, 232);
        private static readonly Color DarkBorder = Color.FromArgb(63, 63, 63);

        public static bool IsDark(ThemeChoice choice)
        {
            if (choice == ThemeChoice.Dark) return true;
            if (choice == ThemeChoice.Light) return false;
            return SystemIsDark();
        }

        /// <summary>O Windows está com o tema escuro para aplicativos?</summary>
        public static bool SystemIsDark()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    object value = key == null ? null : key.GetValue("AppsUseLightTheme");
                    return value is int && (int)value == 0;
                }
            }
            catch
            {
                return false;
            }
        }

        public static void Apply(Form form, bool dark)
        {
            form.BackColor = dark ? DarkBack : SystemColors.Control;
            form.ForeColor = dark ? DarkFore : SystemColors.ControlText;
            ApplyToControls(form.Controls, dark);
            ApplyTitleBar(form, dark);
        }

        private static void ApplyToControls(Control.ControlCollection controls, bool dark)
        {
            foreach (Control c in controls)
            {
                if (c is MenuStrip || c is ToolStrip || c is StatusStrip)
                {
                    var strip = (ToolStrip)c;
                    strip.Renderer = dark
                        ? (ToolStripRenderer)new ToolStripProfessionalRenderer(new DarkColorTable())
                        : new ToolStripProfessionalRenderer();
                    strip.BackColor = dark ? DarkSurface : SystemColors.Control;
                    strip.ForeColor = dark ? DarkFore : SystemColors.ControlText;
                    foreach (ToolStripItem item in strip.Items)
                        ApplyToItem(item, dark);
                }
                else if (c is ListBox || c is TextBox || c is ComboBox)
                {
                    c.BackColor = dark ? DarkSurface : SystemColors.Window;
                    c.ForeColor = dark ? DarkFore : SystemColors.WindowText;
                    if (c is ListBox)
                        ((ListBox)c).BorderStyle = dark ? BorderStyle.None : BorderStyle.FixedSingle;
                    if (c is TextBox)
                        ((TextBox)c).BorderStyle = dark ? BorderStyle.None : BorderStyle.FixedSingle;
                    if (c is ComboBox)
                        ((ComboBox)c).FlatStyle = dark ? FlatStyle.Flat : FlatStyle.Standard;
                }
                else if (c is Button)
                {
                    c.BackColor = dark ? DarkSurface : SystemColors.Control;
                    c.ForeColor = dark ? DarkFore : SystemColors.ControlText;
                    ((Button)c).FlatStyle = dark ? FlatStyle.Flat : FlatStyle.Standard;
                    if (dark) ((Button)c).FlatAppearance.BorderColor = DarkBorder;
                }
                else if (c is Label || c is CheckBox)
                {
                    c.BackColor = Color.Transparent;
                    c.ForeColor = dark ? DarkFore : SystemColors.ControlText;
                }
                else if (c is Panel || c is SplitContainer || c is FlowLayoutPanel)
                {
                    c.BackColor = dark ? DarkBack : SystemColors.Control;
                    c.ForeColor = dark ? DarkFore : SystemColors.ControlText;
                    // Painel marcado com Tag "bordered" perde a borda clara
                    // no escuro e recupera no claro.
                    if (c is Panel && (c.Tag as string) == "bordered")
                        ((Panel)c).BorderStyle = dark
                            ? BorderStyle.None : BorderStyle.FixedSingle;
                }
                // ImageViewer mantém o fundo próprio (xadrez/preto/branco).
                if (c.HasChildren)
                    ApplyToControls(c.Controls, dark);
            }
        }

        private static void ApplyToItem(ToolStripItem item, bool dark)
        {
            item.ForeColor = dark ? DarkFore : SystemColors.ControlText;
            item.BackColor = dark ? DarkSurface : SystemColors.Control;
            var menu = item as ToolStripMenuItem;
            if (menu != null)
                foreach (ToolStripItem sub in menu.DropDownItems)
                    ApplyToItem(sub, dark);
            var combo = item as ToolStripComboBox;
            if (combo != null)
            {
                combo.BackColor = dark ? DarkSurface : SystemColors.Window;
                combo.ForeColor = dark ? DarkFore : SystemColors.WindowText;
                combo.FlatStyle = dark ? FlatStyle.Flat : FlatStyle.Standard;
            }
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(
            IntPtr hwnd, int attribute, ref int value, int size);

        private static void ApplyTitleBar(Form form, bool dark)
        {
            try
            {
                if (!form.IsHandleCreated) return;
                int value = dark ? 1 : 0;
                // 20 = DWMWA_USE_IMMERSIVE_DARK_MODE (Win10 1809+/Win11);
                // 19 é o número usado nas primeiras versões do Win10.
                if (DwmSetWindowAttribute(form.Handle, 20, ref value, sizeof(int)) != 0)
                    DwmSetWindowAttribute(form.Handle, 19, ref value, sizeof(int));
            }
            catch
            {
                // Sem DWM (Windows antigo): a barra de título fica como está.
            }
        }

        /// <summary>Cores dos menus/barras no tema escuro.</summary>
        private sealed class DarkColorTable : ProfessionalColorTable
        {
            private static readonly Color Back = Color.FromArgb(43, 43, 43);
            private static readonly Color Hover = Color.FromArgb(62, 62, 66);
            private static readonly Color Pressed = Color.FromArgb(51, 51, 55);
            private static readonly Color Border = Color.FromArgb(63, 63, 63);
            private static readonly Color Accent = Color.FromArgb(0, 120, 212);

            public override Color ToolStripGradientBegin { get { return Back; } }
            public override Color ToolStripGradientMiddle { get { return Back; } }
            public override Color ToolStripGradientEnd { get { return Back; } }
            public override Color MenuStripGradientBegin { get { return Back; } }
            public override Color MenuStripGradientEnd { get { return Back; } }
            public override Color StatusStripGradientBegin { get { return Back; } }
            public override Color StatusStripGradientEnd { get { return Back; } }
            public override Color ToolStripDropDownBackground { get { return Back; } }
            public override Color ImageMarginGradientBegin { get { return Back; } }
            public override Color ImageMarginGradientMiddle { get { return Back; } }
            public override Color ImageMarginGradientEnd { get { return Back; } }
            public override Color MenuItemSelected { get { return Hover; } }
            public override Color MenuItemSelectedGradientBegin { get { return Hover; } }
            public override Color MenuItemSelectedGradientEnd { get { return Hover; } }
            public override Color MenuItemPressedGradientBegin { get { return Pressed; } }
            public override Color MenuItemPressedGradientEnd { get { return Pressed; } }
            public override Color MenuItemBorder { get { return Border; } }
            public override Color MenuBorder { get { return Border; } }
            public override Color ToolStripBorder { get { return Border; } }
            public override Color SeparatorDark { get { return Border; } }
            public override Color SeparatorLight { get { return Border; } }
            public override Color ButtonSelectedGradientBegin { get { return Hover; } }
            public override Color ButtonSelectedGradientEnd { get { return Hover; } }
            public override Color ButtonSelectedBorder { get { return Border; } }
            public override Color ButtonPressedGradientBegin { get { return Pressed; } }
            public override Color ButtonPressedGradientEnd { get { return Pressed; } }
            public override Color ButtonPressedBorder { get { return Border; } }
            public override Color ButtonCheckedGradientBegin { get { return Hover; } }
            public override Color ButtonCheckedGradientEnd { get { return Hover; } }
            public override Color CheckBackground { get { return Hover; } }
            public override Color CheckSelectedBackground { get { return Accent; } }
            public override Color CheckPressedBackground { get { return Accent; } }
            public override Color GripDark { get { return Border; } }
            public override Color GripLight { get { return Border; } }
            public override Color OverflowButtonGradientBegin { get { return Back; } }
            public override Color OverflowButtonGradientMiddle { get { return Back; } }
            public override Color OverflowButtonGradientEnd { get { return Back; } }
        }
    }
}
