using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace MonitorVentoinhas
{
    /// <summary>
    /// ComboBox que desenha tambem a lista suspensa nas cores do tema.
    /// O ComboBox comum deixa a lista branca mesmo com BackColor escuro.
    /// </summary>
    public class DarkComboBox : ComboBox
    {
        private const int WM_CTLCOLORLISTBOX = 0x0137;
        private static IntPtr brushDark = IntPtr.Zero;
        private static IntPtr brushLight = IntPtr.Zero;

        /// <summary>
        /// Quantas listas estao abertas no aplicativo. A atualizacao periodica e suspensa
        /// enquanto o usuario escolhe uma opcao: o trabalho de hardware derrubava o dropdown.
        /// </summary>
        public static int OpenDropdowns { get; private set; }

        [DllImport("gdi32.dll", ExactSpelling = true)]
        private static extern IntPtr CreateSolidBrush(uint crColor);

        public DarkComboBox()
        {
            DrawMode = DrawMode.OwnerDrawFixed;
            DropDownStyle = ComboBoxStyle.DropDownList;
            ItemHeight = 20;
            FlatStyle = FlatStyle.Flat;
            DropDown += delegate { OpenDropdowns++; };
            DropDownClosed += delegate { if (OpenDropdowns > 0) OpenDropdowns--; };
        }

        private static IntPtr MakeBrush(Color color)
        {
            return CreateSolidBrush((uint)(color.R | (color.G << 8) | (color.B << 16)));
        }

        private static IntPtr ListBrush
        {
            get
            {
                if (Theme.Dark)
                {
                    if (brushDark == IntPtr.Zero) brushDark = MakeBrush(Theme.BgInput);
                    return brushDark;
                }
                if (brushLight == IntPtr.Zero) brushLight = MakeBrush(Color.White);
                return brushLight;
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_CTLCOLORLISTBOX)
            {
                m.Result = ListBrush;
                return;
            }
            base.WndProc(ref m);
        }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= Items.Count)
            {
                e.DrawBackground();
                return;
            }

            bool selected = (e.State & DrawItemState.Selected) != 0;
            Color bg = selected
                ? (Theme.Dark ? Theme.Accent : SystemColors.Highlight)
                : (Theme.Dark ? Theme.BgInput : Color.White);
            Color fg = selected ? Color.White : (Theme.Dark ? Theme.TextPrimary : SystemColors.ControlText);

            using (SolidBrush b = new SolidBrush(bg)) e.Graphics.FillRectangle(b, e.Bounds);
            string text = Items[e.Index] == null ? "" : Items[e.Index].ToString();
            using (SolidBrush t = new SolidBrush(fg))
                e.Graphics.DrawString(text, Font, t, e.Bounds.Left + 3, e.Bounds.Top + 2);
            if ((e.State & DrawItemState.Focus) != 0 && !selected) e.DrawFocusRectangle();
        }

        public void RefreshTheme()
        {
            Invalidate();
        }
    }
}
