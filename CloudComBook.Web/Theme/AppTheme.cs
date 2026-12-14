using MudBlazor;

namespace CloudComBook.Web.Theme;

public static class AppTheme
{
    public static MudTheme Default = new()
    {
        PaletteLight = new PaletteLight
        {
            Primary = Colors.Blue.Default,
            Secondary = Colors.Green.Default,
            Background = "#f5f5f5",
            Surface = Colors.Shades.White,
            AppbarBackground = Colors.Blue.Darken2,
            DrawerBackground = Colors.Shades.White,
            DrawerText = Colors.Gray.Darken3
        },

        PaletteDark = new PaletteDark
        {
            Primary = "#5c86d2",
            Secondary = "#70b498",
            Background = "#101923",
            Surface = "#1a2633",
            AppbarBackground = Colors.Blue.Darken2,
            AppbarText = "#e7edf4",
            DrawerBackground = "#1a2633",
            DrawerText = "#e7edf4",
            TextPrimary = "#e7edf4",
            TextSecondary = "#aab6c4",
            ActionDefault = "#aab6c4",
            Divider = "#344353",
            DividerLight = "#344353",
            LinesDefault = "#344353",
            LinesInputs = "#62758c",
            TableLines = "#344353",
            TableStriped = "#202f40"
        },

        LayoutProperties = new LayoutProperties
        {
            DefaultBorderRadius = "10px"
        }
    };
}
