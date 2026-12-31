# custom-mute-unmute-key
A lightweight Windows tray app to mute or unmute the microphone with a custom keyboard shortcut and color-coded status icon

Author: Rahul Sharma

## Download

[Download Custom Mute-Unmute Key for Windows](https://raw.githubusercontent.com/yugamshop/custom-mute-unmute-key/main/Custom%20Mute-Unmute%20Key.exe)

## Use

1. Run the application and click **Choose shortcut**.
2. Press the key or combination you want. The application remembers a successfully registered shortcut.
3. Press it to mute or unmute the Windows default microphone. The application's notification-area microphone icon is red when muted, green when live, and grey when unavailable. The icon may be inside the hidden-icons arrow.
4. Close the window with **X** to keep the application running in the tray. Double-click the tray icon to reopen it. To stop the application completely, choose **Exit** from the window or right-click the tray icon and choose **Exit**.

If a key cannot be registered, choose another. Some keys are reserved by Windows or used by another app. Some keyboards need Fn to produce an F-key. A single letter used as a shortcut will be captured instead of typed while the utility is running.

The utility controls the Windows default input device. An app using a different microphone may not be muted. A hardware microphone mute or an app-specific mute can behave independently. Test with a recording before relying on mute for privacy.

## Build

Use the .NET Framework C# compiler bundled with Windows. From a developer command prompt in this directory:

```
csc /target:winexe /out:"Custom Mute-Unmute Key.exe" /reference:System.Windows.Forms.dll /reference:System.Drawing.dll Program.cs
```

Windows 10 or 11 with .NET Framework 4 is required. No installation or administrator elevation is needed.

## Limitations

This is a small independently authored utility and has not undergone an independent security audit. Its source is provided for review. Startup and read-only microphone detection have been checked, but a full end-to-end test of all shortcuts, mute states, and window exit behavior has not been completed. It stores the chosen shortcut in your user settings and does not launch at startup. Exit it from the tray menu when it is not needed.

