using Esri.ArcGISRuntime.Maui;
using Telerik.Maui.Controls;

namespace TelerikVoiceToTextIssue;

internal static class MauiProgram
{
    internal static MauiApp Create()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<ReproApp>().UseArcGISRuntime().UseTelerikControls();
#if ANDROID
        builder.ConfigureMauiHandlers(handlers => handlers.AddHandler<EventProbe, EventProbeHandler>());
#endif
        return builder.Build();
    }
}

public sealed class ReproApp : Application
{
    protected override Window CreateWindow(IActivationState? activationState) => new(new ComparisonPage());
}

internal sealed class EventProbe : ContentView
{
    internal static void Record(string message)
    {
#if ANDROID
        Android.Util.Log.Info("ResultFocus", message);
#else
        Console.WriteLine($"ResultFocus: {message}");
#endif
    }
}
