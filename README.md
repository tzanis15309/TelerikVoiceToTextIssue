# TelerikVoiceToTextIssue

An Android and iOS .NET MAUI app for investigating **screen-reader focus and result selection**, not speech recognition or dictation. With Android TalkBack enabled, touching a result over a labelled map can move accessibility focus to "Map view" instead of the row. Double-tap then does not select the intended result.

The app is independent of the original application: no application-specific SDK, bottom sheet, geocoder, telemetry, credentials, or proprietary application source. Both collections use the **same MAUI Entry, row template, synthetic data and overlay layout**. The map is a real ArcGIS `MapView` with an empty basemap; the blank map is intentional. The plain-view comparison replaces it with an empty MAUI `Grid` inside the same background wrapper.

## What has been tested

These are **observations from the original comparison harness**, on a Samsung SM-X210 running Android 16 with Samsung TalkBack. "Selected" means the harness recorded the row, not just that TalkBack announced it.

| Host | Controls | Background | Observed |
| --- | --- | --- | --- |
| Application sheet wrapper | Telerik | Labelled map | Focus returned to map; no row selected |
| Stock Telerik sheet | Telerik | Labelled map | Same failure |
| Plain MAUI layout (no sheet) | Telerik | Labelled map | Same failure |
| Application sheet wrapper | MAUI | Labelled map | Double-tap selected the row |
| Application sheet wrapper | Telerik | Unlabelled map | Focus stayed on the row; double-tap selected it |
| Plain MAUI layout | Telerik | Labelled map, excluded while open | Selection succeeded |
| Application sheet wrapper | Telerik | Labelled map, excluded while open | Tester reported selection worked and map access returned after close |

A sheet is not required for the Android failure. Those tests switched both the search and collection controls, so they do **not** by themselves attribute the defect to `RadCollectionView`, ArcGIS, or any particular vendor.

**Standalone app validation:** both target frameworks compiled on Windows with .NET 11. The Android debug APK was installed on the SM-X210 and launched; the default Telerik result list and selection diagnostics were present. The gesture comparisons below still need to be repeated in this standalone app. The Windows build did not produce an iOS app bundle; no iOS device or VoiceOver result has been verified.

## Build and run

Use the .NET SDK specified in `global.json` and the matching MAUI platform workloads. Configure the [Telerik NuGet feed](https://nuget.telerik.com/v3/index.json) and a valid Telerik UI for .NET MAUI license **locally**, outside the repository. Restore the remaining dependencies from NuGet.org. Versions: MAUI 11.0.10, Telerik UI 16.0.0, ArcGIS Maps SDK for .NET 300.2.0. No map API key or location permissions are needed for this test.

**Android** (API 33+; Android SDK and compatible JDK required):

```shell
dotnet workload restore
dotnet build -f net11.0-android -t:Run
```

**iOS** (iOS 18+): use a Mac with the .NET iOS workload and its supported Xcode (27.2 for workload 11.0.100), or pair Visual Studio on Windows to such a Mac. For an Apple Silicon Mac with a matching simulator runtime:

```shell
dotnet workload restore
dotnet build -f net11.0-ios -r iossimulator-arm64
```

Use an `ios-arm64` build with an Apple development team, a provisioned bundle identifier, and signing to run on an iPhone or iPad. A simulator build or Windows managed compile is **not** a substitute for on-device VoiceOver testing.

## Repeat the comparison

1. With the screen reader off, tap a row and check `Selected` and `Activations`. Reopen the app before the first screen-reader trial. Enable TalkBack or VoiceOver in device settings; this app does not enable services.
2. Leave the defaults: **Telerik**, **ArcGIS map**, **Label background wrapper on**, **Combined result description on**, **ItemTapped off**, **Exclude background off**. Touch a fresh row and double-tap. Separately, swipe to another row and double-tap. Record which element was announced, where the outline moved, the selected row and the activation count. Selecting an already-selected row need not raise a new selection event.
3. Use **Show/hide options**, change **only the collection to MAUI**, then hide the options and repeat. Restore Telerik and change **only the background to Plain view**. Failure with the plain view means a native map is not necessary to trigger it.
4. Return to the failing baseline for each independent trial: remove only the wrapper label; disable only the combined row description; then enable only **Telerik ItemTapped mode** (`SelectionMode=None`, recording the tapped item). This distinguishes focus movement from selection-event behavior. Changing the list configuration or filter resets selection and counts.
5. In a failing scenario, enable **Exclude background while results are open**. The background remains drawn. Verify selection, close results and navigate back to the map, then reopen. Repeat after backgrounding/resuming the app. This harness uses a plain overlay, not a swipe-dismissable sheet.

For Android event evidence, start `adb logcat -v time -s ResultFocus:I` **before** the gesture. The page logs the event type and class for forwarded accessibility-focus gained/cleared, click and selection events. It does not read the source node, request focus, perform accessibility actions, or run an accessibility service. A forwarded event is not proof of what TalkBack spoke. On iOS, inspect the debugger/application console for `ResultFocus` (accessibility focus notifications and result activations). Include OS, device, screen reader/version, exact options, touch vs. swipe, announcement and counter before/after when reporting a result. Use synthetic data only in shared traces or recordings.
