# 735 Connect

### Android v0.6.0 Beta 2

- EN — Open ☰ for Dashboard, APK Installer, Tools, Terminal and Settings. Tools groups Wi-Fi, screenshots, device profiles and diagnostics. Settings includes language, accent, text size, vehicle model and updates. The launcher artwork is 19% smaller.
- AZ — ☰ menyusundan idarə panelinə, APK quraşdırmaya, alətlərə, terminala və ayarlara keçin. Wi-Fi, ekran görüntüsü, cihaz profili və diaqnostika Alətlərdədir. Dil, rəng, şrift ölçüsü, model və yeniləmələr Ayarlardadır. İkonun daxilindəki işarə 19% kiçildilib.
- RU — Меню ☰ открывает обзор, установку APK, инструменты, терминал и настройки. В инструментах доступны Wi-Fi, снимки экрана, профиль устройства и диагностика. В настройках можно выбрать язык, цвет, размер текста и модель, а также проверить обновления. Изображение внутри значка уменьшено на 19%.

- EN — On first launch, the app uses the system language (EN, AZ or RU), falling back to English. Manual preferences are preserved.
- AZ — İlk açılışda sistem dili (EN, AZ və ya RU) seçilir. Digər dillər üçün ingilis dili istifadə olunur. Əl ilə edilmiş seçim saxlanılır.
- RU — При первом запуске используется язык системы (EN, AZ или RU), для остальных языков — английский. Выбор пользователя сохраняется.

**735 Connect (formerly Changan App Installer)** is an open-source USB APK installer for Changan and Qiyuan Android head units. Connect from Windows, Linux or an Android phone. Inspect APKs, check compatibility, install trusted apps and manage your head unit without wireless ADB.

[Project website](https://mintess-jpg.github.io/735-Connect/) · [Releases](https://github.com/mintess-jpg/735-Connect/releases) · [Android guide](android/) · [GPL-3.0](LICENSE) · [Telegram](https://t.me/changan_club_101)

### Downloads

| Platform | Packages |
|---|---|
| Windows 10/11 | [Stable ZIP](https://github.com/mintess-jpg/735-Connect/releases/tag/v2.0.0) · [735 Connect v2.2.0 Beta 2](https://github.com/mintess-jpg/735-Connect/releases/tag/v2.2.0-beta.2) |
| Linux x86-64 | [Portable archive and DEB](https://github.com/mintess-jpg/735-Connect/releases/tag/v2.2.0-beta.2) · [Setup](linux/README.txt) |
| Android 9+ phone with USB host | [735 Connect Mobile beta](https://github.com/mintess-jpg/735-Connect/releases/tag/v0.6.0-beta.2) |

Desktop v2.2.0 Beta 2 is available for Windows and Linux. For manual installation, extract the entire 735 Connect Windows ZIP and open `735 Connect.exe`. The legacy ZIP is for older updaters. Linux needs glibc, X11 or XWayland and system ADB.

![735 Connect Windows preview with Qiyuan A05 pixel artwork](docs/windows.png)

### Connect and install

1. Park the vehicle, enable USB debugging and use a data cable. Approve the computer on the head unit.
2. Refresh, select the device and connect. Check the model on the dashboard.
3. Add trusted APKs and choose standard or streaming installation. Use signing only if required. The bundled compatibility key is publicly distributed and cannot establish publisher identity.
4. Use Apps to launch, inspect or export packages. Clearing app data removes its local settings and files.

**AZ** — Arxivi tam açın. USB sazlamasına icazə verin, cihazı seçib qoşulun və APK fayllarını əlavə edin.

**RU** — Распакуйте архив целиком. Разрешите отладку по USB, выберите устройство, подключитесь и добавьте APK.

![Linux preview](docs/linux.png)

### Build from source

**Android** — see [Android build instructions](android/README.md#build-on-windows).

**Windows** — run `src\build.bat` with .NET Framework 4.8 installed. For USB support copy the tools directory from the Windows release into the repository root.

**Linux** — with the .NET 8 SDK, run from the repository root

~~~sh
cd linux
dotnet publish -c Release -r linux-x64 --self-contained true -o portable -p:DebugType=None -p:DebugSymbols=false
node package.cjs
~~~

For APK signing and release packaging, copy cert.jks from the official ZIP to the repository root before building. Keep it out of Git. The packaging script requires Node.js 18 or newer.

### License

Copyright 735. The application code is licensed under [GPL-3.0-only](LICENSE), without warranty. Geist fonts use the [OFL](fonts/OFL.txt). Third-party dependencies, vehicle imagery and trademarks retain their respective rights. See [vehicle sources](references/vehicle-sources.txt).


