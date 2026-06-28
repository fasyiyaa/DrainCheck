using CommunityToolkit.Maui;
using Microsoft.Extensions.Logging;

namespace DrainCheck;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();

        builder
            .UseMauiApp<App>()
            .UseMauiCommunityToolkit()
            .UseMauiCommunityToolkitCamera()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSauceSans-Regular.ttf", "OpenSauceRegular");
                fonts.AddFont("OpenSauceSans-SemiBold.ttf", "OpenSauceSemiBold");
                fonts.AddFont("OpenSauceOne-Bold.ttf", "OpenSauceBold");
                fonts.AddFont("OpenSauceSans-Italic.ttf", "OpenSauceItalic");
            });

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}