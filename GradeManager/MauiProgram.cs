using Microsoft.Extensions.Logging;
using GradeManager.Data;
using GradeManager.Services;

namespace GradeManager;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts => { fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular"); });

        builder.Services.AddMauiBlazorWebView();

#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Logging.AddDebug();
#endif
        
        builder.Services.AddSingleton<AppDatabase>();
        builder.Services.AddSingleton<AuthService>();
        builder.Services.AddSingleton<StudentService>();
        builder.Services.AddSingleton<PreferencesService>();
        return builder.Build();
    }
}