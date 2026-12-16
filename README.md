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

### Standalone app: Android TalkBack results

Tested on the same Samsung SM-X210 with TalkBack and touch exploration enabled. Every case below used **Plain view** (no visible ArcGIS map), the same MAUI search field, and **Telerik ItemTapped mode off**. "Map view" is the accessibility label on the plain background.

| Collection | Background label | Exclude background | What TalkBack said and what the app did |
| --- | --- | --- | --- |
| Telerik | On | Off | "Map view, out of list"; no new activation. Swiping right could focus a row, but double-tapping did not activate it. |
| MAUI | On | Off | Read the row; double-tap selected it and announced "selected." |
| MAUI | Off | Off | Read the row; double-tap selected it and announced "selected." |
| Telerik | Off | Off | Read the row; double-tap selected it, but there was no spoken selection confirmation. |
| Telerik | On | On | Read the row; double-tap selected it, again without spoken selection confirmation. |

These are two distinct observations: **failure to activate** with the labelled background exposed, and **successful but silent selection**. Turning off the combined row description did not resolve either Telerik behavior. The observations are specific to this Android device and configuration. Both platform targets compiled on Windows; no iOS app bundle or VoiceOver result was verified.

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

1. Enable TalkBack in Android accessibility settings and open **Accessible result selection**. Under **Show/hide options**, choose **Telerik** and **Plain view**. Turn **Label background wrapper** and **Combined result description** on. Leave **Telerik ItemTapped mode** and **Exclude background while results are open** off. Hide the options; leave results open.
2. Note the footer's `Selected` and `Activations`. Touch an unselected row (for example, *Dune Pier*), listen, then double-tap and listen again. Separately, swipe right to another row and double-tap. Record the spoken words, selected row, and count before and after each gesture. Reaching a row is focus, not selection; an unchanged count and unchanged selection mean no new activation was recorded.
3. Switch only the collection to **MAUI** and repeat. Then turn only the background label **off** and repeat. Keeping the label off, switch back to **Telerik** and repeat. This compares spoken confirmation for the same successful selection.
4. With Telerik still selected, turn **Combined result description off** and repeat. Turn only the background label **on** and repeat the failing baseline. Finally, enable only **Exclude background while results are open** and repeat. Check activation and spoken confirmation separately. Changing exclusion preserves the prior selection and count, so test a different row and compare the count rather than expecting it to start at zero.

For Android event evidence, start `adb logcat -v time -s ResultFocus:I` **before** the gesture. The page logs the event type and class for forwarded accessibility-focus gained/cleared, click and selection events. It does not read the source node, request focus, perform accessibility actions, or run an accessibility service. A forwarded event is not proof of what TalkBack spoke. On iOS, inspect the debugger/application console for `ResultFocus` (accessibility focus notifications and result activations). Include OS, device, screen reader/version, exact options, touch vs. swipe, announcement and counter before/after when reporting a result. Use synthetic data only in shared traces or recordings.
