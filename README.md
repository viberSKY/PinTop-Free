# PinTop — Windows Freeware

Pin any window to stay **Always on Top** using a simple tray app.

## Features
- Global hotkey: **Ctrl + Win + T**
- Right-click tray menu: Toggle, Start with Windows, Exit
- Lightweight, no admin rights required

## How to Build & Run
1. Install [.NET 8 SDK](https://dotnet.microsoft.com/en-us/download)
2. Open `PinTop.sln` in Visual Studio **or** run in terminal:
   ```bash
   dotnet publish -c Release -r win-x64 -p:PublishSingleFile=true --self-contained false
   ```
3. Find `PinTop.exe` in `bin/Release/net8.0-windows/win-x64/publish/`
4. Double-click to run. Tray icon will appear (near clock).

MIT License — free to use and modify.
