# Battray Dell

[Português](README.md) · **English**

Shows the Dell KM5221W keyboard and mouse battery percentages as two Windows system tray icons. It reads the 2.4 GHz USB receiver directly and runs without Dell software.

## Tested compatibility

- Windows 11 x64.
- Dell KB3121W keyboard and MS3121W mouse.
- Dell receiver `413C:2514`, USB revision `0228`.

Other models, receivers, and architectures still need validation.

## Getting started

1. If the portable executable is in a ZIP file, extract it and put `BattrayDell.exe` in a folder you plan to keep. The executable includes the .NET runtime.
2. Open `BattrayDell.exe`. If Windows puts the icons behind the `^` button, drag them to the tray beside the clock.
3. Hover over each number to identify the device. Click either icon to refresh immediately. The app refreshes automatically every two minutes.

If an icon shows `--`, check that the receiver is plugged in and the device is on. Move the mouse or press a key to wake the device, then click the icon to refresh.

## Turn the battery monitor off and on

- **Close the monitor now.** Right-click either icon and choose **Sair** (Quit).
- **Show the percentages again.** Open `BattrayDell.exe` again.
- **Control startup at sign-in.** In the right-click menu, clear **Iniciar com o Windows** (Start with Windows) to turn off automatic startup, or select it to turn it back on.

If you move the executable after enabling startup, open it from the new folder and turn the option on again.

## Build

Use the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) on Windows. Run this command from the repository root:

```powershell
dotnet publish .\Battray.Tray\Battray.Tray.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=None -p:DebugSymbols=false -o .\dist
```

The executable is written to `dist\BattrayDell.exe`. To read the battery levels once from the terminal:

```powershell
dotnet run --project .\Battray.Cli\Battray.Cli.csproj
```

## Credits and license

An independent port of [Battray by Dellabeneta Labs](https://github.com/dellabeneta/Battray). The [dell-rf project](https://github.com/michaelknap/dell-rf/blob/main/docs/PROTOCOL-4503.md) documents the protocol used to read the battery levels.

This code is [MIT licensed](LICENSE) and uses [HidSharp](https://www.nuget.org/packages/HidSharp), which is licensed under Apache 2.0. This port is unaffiliated with Dell Technologies.
