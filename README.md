# Schedule I Cash Kit

An open-source utility menu for the Windows default (IL2CPP) branch of Schedule I. Gameplay controls use the game's own systems in solo worlds.

| Tab | Controls |
| --- | --- |
| Cash | Cash and bank balances, quick cash presets, custom add/set amounts, bank deposits, and a session cash refill to $99,999 |
| Items | Live game catalog with native previews, name or ID search, category filters, starred items, and quantity controls. Grants require enough inventory space. |
| Player | Health, wanted status, stamina refill, XP boosts, and morning/noon/night presets |
| Settings | Live FPS, frame time, and resolution HUD with two positions, FPS-only mode, menu animations, and three accent colors |
| Profiles | Three named slots for the HUD, full interface design, and custom cash amount |
| Achievements | Browse and search the Steam catalog, filter locked achievements, and unlock one or all |
| Design | Custom hex colors, scale, opacity, draggable placement, motion style and speed, rounded or square buttons, optional tab art, and copy/paste for sharing themes |

Settings, profiles, and starred items live in `UserData/ScheduleCashKit.json`. Cash and stamina refill switches reset when leaving a solo world.

Open **Items** after loading a solo world. Search by name or by item ID, select a result, enter a quantity from 1 to 999, then select **Add to inventory**. **Star** saves the item for future sessions.

In **Design**, enter five six-digit hex colors and choose **Apply colors**. Drag the **CASH KIT** title to position the menu, or enter X and Y directly. **Copy theme** and **Paste theme** share a design using the clipboard. Save any design to one of the three named **Profiles** to switch between them later.

Launch the game from Steam and load a solo world to use the unlock buttons in **Achievements**. Select one achievement or choose **Unlock all…** to target every locked achievement, including those outside the current filter. Press the same button again within ten seconds to submit the change to your Steam profile.

The Copper theme uses warm action buttons and a dark slate surface. Use **Design → Reset design** to apply the new default palette if you have custom colors saved. Previously saved profiles retain their colors.

## Install

Download and run [Install-CashKit.cmd](https://github.com/Manixpcshot/schedule-i-cash-kit/releases/latest/download/Install-CashKit.cmd) with the game closed. The setup window detects your Steam installation and lets you choose a different folder with **Browse**. Confirm that it points to the installed game, then select **Install mod**. Setup verifies the mod and installs MelonLoader if it is missing. Launch the game, load a solo world, and press **F5** or **F8**.

The installer requires a local Windows IL2CPP copy of Schedule I. For a terminal-only install, pass the game folder as the first argument to `Install-CashKit.cmd`.

### Manual installation

1. Install [MelonLoader 0.7.3 x64](https://github.com/LavaGang/MelonLoader/releases/tag/v0.7.3) into the folder containing `Schedule I.exe`. IL2CPP requires the [.NET 6 Desktop Runtime (x64)](https://dotnet.microsoft.com/en-us/download/dotnet/6.0).
2. Launch the game once so MelonLoader can generate its game assemblies, then quit.
3. Download [ScheduleCashKit.dll](https://github.com/Manixpcshot/schedule-i-cash-kit/releases/latest/download/ScheduleCashKit.dll) into the game's `Mods` folder.
4. Load a solo world and press **F5**. The panel shows your cash, offers **+$1,000**, **+$10,000**, and **+$99,999**, and accepts a custom whole-dollar amount. **Add Cash** adds the amount and **Set Cash** replaces the cash on hand. Changes persist when you save the game normally.

The resulting cash limit for a change is $1,000,000. Remove `Mods/ScheduleCashKit.dll` with the game closed to uninstall.

If F5 does nothing, try **F8** or **Fn+F5** on a keyboard with media keys. Check `MelonLoader/Latest.log` next to `Schedule I.exe` for `Schedule I Cash Kit`. Close the game and run the installer if that line is missing.

## Build

Use the .NET 8 SDK. Point `GameDir` to an IL2CPP game installation where MelonLoader has generated its assemblies. The local game files provide the references and stay out of the repository.

```powershell
dotnet build src/ScheduleCashKit.csproj -c Release "-p:GameDir=D:/SteamLibrary/steamapps/common/Schedule I"
```

The DLL is written to `src/bin/Release/net6.0`.

## راهنمای فارسی

[نصب‌کنندهٔ خودکار ویندوز](https://github.com/Manixpcshot/schedule-i-cash-kit/releases/latest/download/Install-CashKit.cmd) را وقتی بازی بسته است اجرا کن. مسیر شناسایی‌شدهٔ استیم را تأیید کن یا با **Browse** پوشهٔ حاوی `Schedule I.exe` را انتخاب کن. با **Install mod** می‌توانی مراحل نصب مود و پیش‌نیازش را ببینی. بعد بازی را اجرا کن، وارد دنیای تک‌نفره شو و **F5** یا **F8** را بزن.

در تب **Settings** می‌توانی HUD، جای آن، رنگ و انیمیشن را تغییر بدهی. تب **Profiles** سه جای ذخیره برای همین تنظیمات و مبلغ دلخواه دارد. شارژ خودکار پول و استقامت با خروج از دنیای تک‌نفره خاموش می‌شود.

تب **Achievements** فهرست دستاوردهای استیم، جست‌وجو و فیلتر دستاوردهای قفل‌شده را دارد. بازی را از استیم اجرا کن و وارد دنیای تک‌نفره شو. برای ثبت روی پروفایل استیم، **Unlock selected** یا **Unlock all...** را بزن و تا ده ثانیه همان دکمه را دوباره بزن.

در تب **Items** بعد از ورود به دنیای تک‌نفره، آیتم را بر اساس اسم یا شناسه جست‌وجو کن، تعداد را وارد کن و **Add to inventory** را بزن. برای ذخیره در علاقه‌مندی‌ها **Star** را بزن.

در تب **Design** رنگ‌های دلخواه را با کد HEX وارد کن و **Apply colors** را بزن. اندازه، شفافیت، شکل دکمه‌ها و نوع حرکت قابل تغییر است. برای جابه‌جایی، عنوان **CASH KIT** را بکش یا X و Y را وارد کن. طرح‌ها با **Copy theme** و **Paste theme** قابل اشتراک‌اند.

اگر طرح سفارشی داری و می‌خواهی تم مسی جدید را امتحان کنی، در تب **Design** گزینهٔ **Reset design** را بزن. رنگ طرح‌های ذخیره‌شده در **Profiles** حفظ می‌شود.

### نصب دستی

1. [MelonLoader 0.7.3 x64](https://github.com/LavaGang/MelonLoader/releases/tag/v0.7.3) را کنار `Schedule I.exe` نصب کن. برای نسخهٔ پیش‌فرض بازی، [.NET 6 Desktop Runtime x64](https://dotnet.microsoft.com/en-us/download/dotnet/6.0) لازم است.
2. یک‌بار بازی را باز کن تا فایل‌های لازم ساخته شوند، بعد بازی را ببند.
3. [فایل مود](https://github.com/Manixpcshot/schedule-i-cash-kit/releases/latest/download/ScheduleCashKit.dll) را در پوشهٔ `Mods` بازی کپی کن.
4. وارد دنیای تک‌نفره شو و **F5** را بزن. برای مبلغ دلخواه، **Add Cash** آن را به پولت اضافه می‌کند و **Set Cash** موجودی نقد را روی همان عدد می‌گذارد. برای ماندگاری تغییرات، بازی را مثل همیشه ذخیره کن.

## Navigation artwork

The [six-icon transparent atlas](src/Assets/NavigationIcons.png) was created with the built-in ImageGen tool and is embedded in the DLL. In-game item thumbnails come from Schedule I itself.

<details>
<summary>ImageGen prompt</summary>

> Create one transparent raster sprite atlas for a polished dark game overlay called Cash Kit. Exact arrangement: 3 columns by 2 rows, equal square cells, on a square canvas, all 6 objects centered in their cells with generous transparent padding and absolutely no overlap. Row 1 left to right: compact wallet holding two stylized banknotes, closed supply crate with latch, angular player's silhouette with an electric pulse. Row 2 left to right: dashboard adjustment sliders, stacked profile cards with circular portrait mark, two crossed artist tools (paintbrush and drafting pencil). Stylized miniature objects in warm apricot, coral, muted violet and dark graphite, crisp bold bevelled shapes, softly lit, highly legible reduced to 24px, same visual weight and scale, no lettering or numbers, no background, no frames and no grid lines. True alpha outside each shape. The four outermost edges and the two vertical cell boundaries and one horizontal cell boundary must be empty.

</details>
