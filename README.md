# Schedule I Cash Kit

A small, open-source cash menu for the Windows default (IL2CPP) branch of Schedule I. It runs in solo worlds and uses the game's own wallet.

## Install

Download and run [Install-CashKit.cmd](https://github.com/Manixpcshot/schedule-i-cash-kit/releases/latest/download/Install-CashKit.cmd) with the game closed. It finds Schedule I in your Steam libraries, verifies the downloads, and installs MelonLoader and Cash Kit. Then launch the game, load a solo world, and press **F5**.

### Manual installation

1. Install [MelonLoader 0.7.3 x64](https://github.com/LavaGang/MelonLoader/releases/tag/v0.7.3) into the folder containing `Schedule I.exe`. IL2CPP requires the [.NET 6 Desktop Runtime (x64)](https://dotnet.microsoft.com/en-us/download/dotnet/6.0).
2. Launch the game once so MelonLoader can generate its game assemblies, then quit.
3. Download [ScheduleCashKit.dll](https://github.com/Manixpcshot/schedule-i-cash-kit/releases/latest/download/ScheduleCashKit.dll) into the game's `Mods` folder.
4. Load a solo world and press **F5**. The panel shows your cash, offers **+$1,000**, **+$10,000**, and **+$99,999**, and accepts a custom whole-dollar amount. **Add Cash** adds the amount and **Set Cash** replaces the cash on hand. Changes persist when you save the game normally.

The resulting cash limit for a change is $1,000,000. Remove `Mods/ScheduleCashKit.dll` with the game closed to uninstall.

If F5 does nothing, check for `MelonLoader/Latest.log` next to `Schedule I.exe`. The log should include `Schedule I Cash Kit`. If it does not, close the game and run the installer. On keyboards with media keys, try **Fn+F5**.

## Build

Use the .NET 8 SDK. Point `GameDir` to an IL2CPP game installation where MelonLoader has generated its assemblies. The local game files provide the references and stay out of the repository.

```powershell
dotnet build src/ScheduleCashKit.csproj -c Release "-p:GameDir=D:/SteamLibrary/steamapps/common/Schedule I"
```

The DLL is written to `src/bin/Release/net6.0`.

## راهنمای فارسی

[نصب‌کنندهٔ خودکار ویندوز](https://github.com/Manixpcshot/schedule-i-cash-kit/releases/latest/download/Install-CashKit.cmd) را وقتی بازی بسته است اجرا کن. پوشهٔ استیم را پیدا می‌کند و MelonLoader و مود را نصب می‌کند. بعد بازی را از استیم اجرا کن، وارد دنیای تک‌نفره شو و **F5** را بزن. اگر کلیدهای بالای کیبورد روی حالت چندرسانه‌ای هستند، **Fn+F5** را امتحان کن.

### نصب دستی

1. [MelonLoader 0.7.3 x64](https://github.com/LavaGang/MelonLoader/releases/tag/v0.7.3) را کنار `Schedule I.exe` نصب کن. برای نسخهٔ پیش‌فرض بازی، [.NET 6 Desktop Runtime x64](https://dotnet.microsoft.com/en-us/download/dotnet/6.0) لازم است.
2. یک‌بار بازی را باز کن تا فایل‌های لازم ساخته شوند، بعد بازی را ببند.
3. [فایل مود](https://github.com/Manixpcshot/schedule-i-cash-kit/releases/latest/download/ScheduleCashKit.dll) را در پوشهٔ `Mods` بازی کپی کن.
4. وارد دنیای تک‌نفره شو و **F5** را بزن. برای مبلغ دلخواه، **Add Cash** آن را به پولت اضافه می‌کند و **Set Cash** موجودی نقد را روی همان عدد می‌گذارد. برای ماندگاری تغییرات، بازی را مثل همیشه ذخیره کن.
