using Android.Views.Accessibility;
using Microsoft.Maui.Handlers;
using Microsoft.Maui.Platform;
using NativeView = Android.Views.View;

namespace TelerikVoiceToTextIssue;

internal sealed class EventProbeHandler : ContentViewHandler
{
    protected override ContentViewGroup CreatePlatformView() => new ProbeGroup(Context)
    {
        CrossPlatformLayout = VirtualView
    };

    private sealed class ProbeGroup(Android.Content.Context context) : ContentViewGroup(context)
    {
        public override bool OnRequestSendAccessibilityEvent(NativeView? child, AccessibilityEvent? e)
        {
            if (e?.EventType is EventTypes.ViewAccessibilityFocused or EventTypes.ViewAccessibilityFocusCleared
                or EventTypes.ViewClicked or EventTypes.ViewSelected)
            {
                // Android has not sealed this event yet; reading Source here throws.
                EventProbe.Record($"{e.EventType} class={e.ClassName}");
            }
            return base.OnRequestSendAccessibilityEvent(child, e);
        }
    }
}
