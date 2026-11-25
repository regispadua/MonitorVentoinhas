using System;
using System.Drawing;
using System.Windows.Forms;

namespace MonitorVentoinhas
{
    /// <summary>Color table escura para menus ToolStrip/ContextMenuStrip.</summary>
    public class DarkColorTable : ProfessionalColorTable
    {
        public override Color MenuStripGradientBegin { get { return Theme.BgHeader; } }
        public override Color MenuStripGradientEnd { get { return Theme.BgHeader; } }
        public override Color ToolStripGradientBegin { get { return Theme.BgHeader; } }
        public override Color ToolStripGradientMiddle { get { return Theme.BgHeader; } }
        public override Color ToolStripGradientEnd { get { return Theme.BgHeader; } }
        public override Color ToolStripDropDownBackground { get { return Theme.BgCard; } }
        public override Color MenuBorder { get { return Theme.Border; } }
        public override Color MenuItemBorder { get { return Theme.Border; } }
        public override Color MenuItemSelected { get { return Theme.Accent; } }
        public override Color MenuItemSelectedGradientBegin { get { return Theme.Accent; } }
        public override Color MenuItemSelectedGradientEnd { get { return Theme.Accent; } }
        public override Color MenuItemPressedGradientBegin { get { return Theme.BgInput; } }
        public override Color MenuItemPressedGradientEnd { get { return Theme.BgInput; } }
        public override Color ImageMarginGradientBegin { get { return Theme.BgCard; } }
        public override Color ImageMarginGradientMiddle { get { return Theme.BgCard; } }
        public override Color ImageMarginGradientEnd { get { return Theme.BgCard; } }
        public override Color SeparatorDark { get { return Theme.Border; } }
        public override Color SeparatorLight { get { return Theme.BorderLight; } }
        public override Color ButtonSelectedHighlight { get { return Theme.BgInput; } }
        public override Color ButtonSelectedHighlightBorder { get { return Theme.Border; } }
        public override Color ButtonPressedHighlight { get { return Theme.BgInput; } }
        public override Color ButtonPressedHighlightBorder { get { return Theme.Border; } }
        public override Color CheckBackground { get { return Theme.BgInput; } }
        public override Color CheckSelectedBackground { get { return Theme.Accent; } }
        public override Color CheckPressedBackground { get { return Theme.Accent; } }
    }

    internal static class MenuTheme
    {
        public static void Apply()
        {
            ToolStripManager.Renderer = Theme.Dark
                ? (ToolStripRenderer)new ToolStripProfessionalRenderer(new DarkColorTable())
                : new ToolStripProfessionalRenderer();
        }
    }
}
