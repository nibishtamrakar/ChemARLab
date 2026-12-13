# ChemARLab

ChemARLab is a tabletop augmented reality chemistry lab for Android. Experiment 01 simulates titrating hydrochloric acid (HCl) with sodium hydroxide (NaOH). Place the virtual tray on a real table, dispense measured doses using touch or a pinch-and-tilt gesture, and follow the pH on a live titration graph.

<img src="Virtual_and_Augmented_Reality__Final_Report/images/workingprototype.png" width="280" alt="ChemARLab running on Android, showing the virtual lab tray, titration graph, and pH 7.00 at equivalence">

## Build and run

1. Install Unity `6000.6.3f1` with Android Build Support, including the Android SDK, NDK, and OpenJDK.
2. Open the repository root in Unity Hub. In Unity, open **File → Build Profiles** and select Android.
3. Verify that `Assets/Scenes/MainMenu.unity` is first in the scene list and `Assets/Scenes/ExperimentScene.unity` is enabled.
4. Use **Build and Run** with an ARCore-compatible ARM64 device running Android 14 (API 34) or newer. Grant camera access when prompted.

## Run the experiment

1. Choose **Acid–Base Titration** from the main menu. Aim the camera at a horizontal surface and place the tray when prompted.
2. Tap or pinch the NaOH bottle. Use **+1 mL** and **+0.1 mL** to select a dose.
3. Tap **Pour** or pinch and tilt the bottle near the beaker. The app records completed pours and updates the volume, pH, and graph.
4. Aim for pH 7.00. With 25.0 mL of 0.100 M HCl and 0.100 M NaOH, the simulated equivalence point is 25.0 mL of added base. Use **Reset experiment** to try again.

## Run the model checks

From the repository root, run the standalone checks with the .NET 8 SDK:

```sh
dotnet run --project Tests/ChemistryModelChecks/Checks.csproj
```

The checks cover pH, exact equivalence, volume limits, and dose cancellation and retry. They run independently of Unity.

## Project report

The [final report source](Virtual_and_Augmented_Reality__Final_Report/main.tex) describes the AR placement, interaction design, chemistry model, and results. The app uses AR Foundation and ARCore for tabletop placement and MediaPipe Hand Landmarker for camera-based hand interaction.
