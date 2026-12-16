using Basemap = Esri.ArcGISRuntime.Mapping.Basemap;
using Telerik.Maui.Controls;
using Telerik.Maui.Controls.CollectionView;
#if ANDROID
using NativeView = Android.Views.View;
using Importance = Android.Views.ImportantForAccessibility;
#else
using NativeView = UIKit.UIView;
#endif
using MapView = Esri.ArcGISRuntime.Maui.MapView;

namespace TelerikVoiceToTextIssue;

internal sealed class ComparisonPage : ContentPage
{
    private static readonly string[] Places = ["Amber Square", "Birch Station", "Cedar Park", "Dune Pier", "Elm Gardens"];
    private readonly Picker collection = new() { Title = "Collection", ItemsSource = new[] { "Telerik", "MAUI" }, SelectedIndex = 0 };
    private readonly Picker background = new() { Title = "Background", ItemsSource = new[] { "ArcGIS map", "Plain view" }, SelectedIndex = 0 };
    private readonly Switch labelled = new() { IsToggled = true };
    private readonly Switch descriptions = new() { IsToggled = true };
    private readonly Switch tapped = new();
    private readonly Switch exclude = new();
    private readonly Entry search = new() { Placeholder = "Filter places" };
    private readonly ContentView mapWrapper = new();
    private readonly MapView map = new() { Map = new Esri.ArcGISRuntime.Mapping.Map(new Basemap()) };
    private readonly Grid placeholder = new();
    private readonly Grid panel = new() { RowDefinitions = { new(GridLength.Auto), new(GridLength.Star) } };
    private readonly Label status = new();
    private readonly Button toggleResults = new() { Text = "Close results" };
    private readonly ContentView listHost = new();
    private NativeView? hidden;
#if ANDROID
    private Importance previous;
#else
    private bool previous;
    private bool wasAccessibilityElement;
    private Foundation.NSObject? focusObserver;
#endif
    private bool pageActive;
    private int activations;
    private string? selected;

    public ComparisonPage()
    {
        var settings = new VerticalStackLayout
        {
            Children =
            {
                collection, background, Option("Label background wrapper", labelled),
                Option("Combined result description", descriptions), Option("Telerik ItemTapped mode", tapped),
                Option("Exclude background while results are open", exclude)
            }
        };
        var settingsArea = new ScrollView { Content = settings, HeightRequest = 200, IsVisible = false };
        var configure = new Button { Text = "Show/hide options" };
        configure.Clicked += (_, _) => settingsArea.IsVisible = !settingsArea.IsVisible;
        var toolbar = new HorizontalStackLayout { Children = { configure, toggleResults } };
        toggleResults.Clicked += (_, _) =>
        {
            panel.IsVisible = !panel.IsVisible;
            toggleResults.Text = panel.IsVisible ? "Close results" : "Open results";
            UpdateExclusion();
        };
        var surface = new Grid();
        mapWrapper.Content = map;
        SemanticProperties.SetDescription(mapWrapper, "Map view");
        surface.Add(mapWrapper);
        panel.SetAppThemeColor(BackgroundColorProperty, Colors.White, Colors.Black);
        panel.Add(search);
        panel.Add(listHost, 0, 1);
        surface.Add(panel);
        surface.SizeChanged += (_, _) =>
        {
            panel.VerticalOptions = LayoutOptions.End;
            panel.HeightRequest = surface.Height * 0.6;
        };
        var page = new Grid
        {
            Padding = 8,
            RowDefinitions = { new(GridLength.Auto), new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto) }
        };
        page.Add(toolbar);
        page.Add(settingsArea, 0, 1);
        page.Add(surface, 0, 2);
        page.Add(status, 0, 3);
        Content = new EventProbe { Content = page };

        background.SelectedIndexChanged += (_, _) =>
        {
            mapWrapper.Content = background.SelectedIndex == 0 ? map : placeholder;
            RebuildList();
        };
        labelled.Toggled += (_, args) =>
        {
            RestoreBackground();
            SemanticProperties.SetDescription(mapWrapper, args.Value ? "Map view" : null);
            UpdateExclusion();
            RebuildList();
        };
        collection.SelectedIndexChanged += (_, _) => RebuildList();
        descriptions.Toggled += (_, _) => RebuildList();
        tapped.Toggled += (_, _) => RebuildList();
        search.TextChanged += (_, _) => RebuildList();
        exclude.Toggled += (_, _) => UpdateExclusion();
        mapWrapper.HandlerChanging += (_, _) => RestoreBackground();
        mapWrapper.HandlerChanged += (_, _) => UpdateExclusion();
        RebuildList();
    }

    private static View Option(string title, Switch control)
    {
        SemanticProperties.SetDescription(control, title);
        return new HorizontalStackLayout { Children = { control, new Label { Text = title, VerticalOptions = LayoutOptions.Center } } };
    }

    private void RebuildList()
    {
        var items = Places.Where(p => p.Contains(search.Text ?? "", StringComparison.OrdinalIgnoreCase)).ToArray();
        var template = new DataTemplate(() =>
        {
            var label = new Label { Margin = 12 };
            label.SetBinding(Label.TextProperty, BindingBase.Create(static (string place) => place));
            var row = new Grid { Children = { label } };
            if (descriptions.IsToggled)
            {
                row.SetBinding(SemanticProperties.DescriptionProperty, BindingBase.Create(static (string place) => place));
            }
            return row;
        });
        tapped.IsEnabled = collection.SelectedIndex == 0;
        if (collection.SelectedIndex == 0)
        {
            var tapMode = tapped.IsToggled;
            var list = new RadCollectionView
            {
                ItemsSource = items, ItemTemplate = template,
                SelectionMode = tapMode ? CollectionViewSelectionMode.None : CollectionViewSelectionMode.Single
            };
            list.ItemTapped += (_, args) =>
            {
                EventProbe.Record("Telerik ItemTapped");
                if (tapMode && args.Data is string place)
                {
                    Activate(place);
                }
            };
            list.PropertyChanged += (_, args) =>
            {
                if (!tapMode && args.PropertyName == nameof(list.SelectedItem) && list.SelectedItem is string place)
                {
                    Activate(place);
                }
            };
            listHost.Content = list;
        }
        else
        {
            var list = new CollectionView { ItemsSource = items, ItemTemplate = template, SelectionMode = SelectionMode.Single };
            list.SelectionChanged += (_, args) =>
            {
                if (args.CurrentSelection.FirstOrDefault() is string place)
                {
                    Activate(place);
                }
            };
            listHost.Content = list;
        }
        selected = null;
        activations = 0;
        RefreshStatus();
    }

    private void Activate(string place)
    {
        selected = place;
        activations++;
        EventProbe.Record($"Activated {place}; count={activations}");
        RefreshStatus();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        pageActive = true;
#if IOS
        focusObserver ??= UIKit.UIApplication.Notifications.ObserveElementFocused((_, e) =>
        {
            var source = e.Notification.UserInfo?[UIKit.UIApplication.FocusedElementKey];
            EventProbe.Record($"Accessibility focus: class={source?.GetType().Name ?? "(unavailable)"}");
        });
#endif
        UpdateExclusion();
    }

    protected override void OnDisappearing()
    {
        pageActive = false;
#if IOS
        focusObserver?.Dispose();
        focusObserver = null;
#endif
        RestoreBackground();
        base.OnDisappearing();
    }

    private void UpdateExclusion()
    {
        if (pageActive && panel.IsVisible && exclude.IsToggled && mapWrapper.Handler?.PlatformView is NativeView view)
        {
            if (hidden != view)
            {
                RestoreBackground();
                hidden = view;
#if ANDROID
                previous = view.ImportantForAccessibility;
                view.ImportantForAccessibility = Importance.NoHideDescendants;
#else
                previous = view.AccessibilityElementsHidden;
                wasAccessibilityElement = view.IsAccessibilityElement;
                view.IsAccessibilityElement = false;
                view.AccessibilityElementsHidden = true;
#endif
            }
        }
        else
        {
            RestoreBackground();
        }
        RefreshStatus();
    }

    private void RestoreBackground()
    {
        if (hidden is not null)
        {
#if ANDROID
            hidden.ImportantForAccessibility = previous;
#else
            hidden.AccessibilityElementsHidden = previous;
            hidden.IsAccessibilityElement = wasAccessibilityElement;
#endif
            hidden = null;
        }
    }

    private void RefreshStatus() => status.Text =
        $"{collection.SelectedItem} | {background.SelectedItem} | Label={labelled.IsToggled} | Excluded={hidden is not null}\n" +
        $"Selected={selected ?? "(none)"} | Activations={activations}";
}
