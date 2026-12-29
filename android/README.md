# 735 Connect Mobile

### 2.2.4

- **EN** — The dashboard shows USB setup steps when disconnected. Queue Store apps before connecting, or install with Changan signing once connected. A different signature can prevent updates to an existing app. The ADB password starts hidden. Settings now has horizontal tabs. The terminal opens during operations and collapses with a rounded chevron. Text and rounded controls use smoother rendering.
- **AZ** — Cihaz qoşulmayanda əsas paneldə USB bağlantısı üçün addımlar görünür. Mağazadakı tətbiqləri əvvəlcədən növbəyə əlavə et və ya cihazı qoşduqdan sonra Changan imzası ilə quraşdır. Fərqli imza mövcud tətbiqin yenilənməsinə mane ola bilər. ADB parolu ilkin olaraq gizlidir. Ayarlarda üfüqi vərəqlər var. Terminal əməliyyat zamanı açılır və ox düyməsi ilə yığılır. Mətn və dairəvi künarlar daha hamar görünür.
- **RU** — Без подключения на главной странице видна инструкция по настройке USB. Приложения из магазина можно заранее добавить в очередь или установить с подписью Changan после подключения. Другая подпись может помешать обновлению установленного приложения. Пароль ADB по умолчанию скрыт. В настройках появились горизонтальные вкладки. Терминал раскрывается во время операций и сворачивается кнопкой со стрелкой. Сглаживание улучшает отображение текста и скруглённых углов.

### 2.2.1

- **EN** — Open ☰ or USB / ADB on Android to scan, connect, check the active session or disconnect. The phone supports one ADB device at a time.
- **AZ** — Android-də USB cihazını axtarmaq, qoşulmaq, aktiv bağlantını yoxlamaq və ya ayırmaq üçün ☰ və ya USB / ADB düyməsini açın. Telefon eyni vaxtda bir ADB cihazını dəstəkləyir.
- **RU** — На Android откройте ☰ или USB / ADB для поиска, подключения, проверки соединения и отключения. Телефон работает с одним устройством ADB одновременно.

### 2.2.0

- **EN** — Android joins the desktop release at 2.2.0. The USB password field is prefilled and editable. Changan APK v2 signing is selected by default. Change it under ☰ → Settings → APK signing. Your choice persists. Check the signer before confirming each installation. Changing signatures can prevent updates.
- **AZ** — Android də 2.2.0 buraxılışına keçdi. USB parolu əvvəlcədən doldurulur və dəyişdirilə bilər. Standart seçim Changan APK v2 imzasıdır. ☰ → Ayarlar → APK imzası bölməsində seçim yadda saxlanır. Quraşdırmanı təsdiqləməzdən əvvəl imzanı yoxlayın. İmzanın dəyişməsi yeniləməyə mane ola bilər.
- **RU** — Android переходит на общую версию 2.2.0. Поле пароля USB заполнено заранее и доступно для редактирования. По умолчанию выбрана подпись Changan APK v2. Выбор сохраняется в ☰ → Настройки → Подпись APK. Перед установкой проверьте подпись. Её смена может помешать обновлению.

### Android · ☰

- EN — Open ☰ for Dashboard, APK Installer, Tools, Terminal and Settings. Tools groups Wi-Fi, screenshots, device profiles and diagnostics. Settings includes language, accent, text size, vehicle model and updates. The launcher artwork is 19% smaller.
- AZ — ☰ menyusundan idarə panelinə, APK quraşdırmaya, alətlərə, terminala və ayarlara keçin. Wi-Fi, ekran görüntüsü, cihaz profili və diaqnostika Alətlərdədir. Dil, rəng, şrift ölçüsü, model və yeniləmələr Ayarlardadır. İkonun daxilindəki işarə 19% kiçildilib.
- RU — Меню ☰ открывает обзор, установку APK, инструменты, терминал и настройки. В инструментах доступны Wi-Fi, снимки экрана, профиль устройства и диагностика. В настройках можно выбрать язык, цвет, размер текста и модель, а также проверить обновления. Изображение внутри значка уменьшено на 19%.

- EN — On first launch, the app uses the system language (EN, AZ or RU), falling back to English. Manual preferences are preserved.
- AZ — İlk açılışda sistem dili (EN, AZ və ya RU) seçilir. Digər dillər üçün ingilis dili istifadə olunur. Əl ilə edilmiş seçim saxlanılır.
- RU — При первом запуске используется язык системы (EN, AZ или RU), для остальных языков — английский. Выбор пользователя сохраняется.

Android USB host companion for Changan and Qiyuan head units. Inspect APKs, transfer them over USB, and manage installed applications from your phone. No wireless ADB or laptop is required for normal use.

[Download the Android APK](https://github.com/mintess-jpg/735-Connect/releases/tag/v2.2.1) · [Desktop project](https://github.com/mintess-jpg/735-Connect) · [Report a bug](https://github.com/mintess-jpg/735-Connect/issues)

## Connect

1. Install the release APK on an Android 9+ phone with USB host support. Keep the vehicle parked.
2. Use a compatible data connection to the head unit's supported device-mode ADB port. Avoid connecting two powered host ports.
3. Open **☰ → USB / ADB**, tap **Scan**, select **Connect**, and approve USB access. If required, authorize the phone on the head unit and enter the shell password in the app.
4. Open **☰ → Settings** to choose Azerbaijani, English or Russian, adjust the accent and text size, or choose the vehicle artwork. A manual model selection only changes the display.

## Install an APK

Select up to 20 files. The queue is session-only. Select one entry, review its compatibility report, check the signing mode, then confirm installation. Each package is confirmed separately. To retry, select the entry and install again. The install command allows updates of existing packages.

The inspector shows the input certificate fingerprint, API, native libraries and available split information. A question mark means information was unavailable. A device can still reject an APK after these checks. Split bundles are not installed as a set.

To preserve the original signature, select that option in Settings before installing. Changing signers can prevent updates. The distributed app contains the shared Changan signing material, which can be extracted by anyone with the APK. Do not treat this key as confidential or as proof of publisher identity. Personal PKCS#12 files are read only when selected. The app release key is separate.

## Tools and privacy

- Search third-party packages, launch them or open Android app info. Labels and icons are requested on demand for readable base APKs up to 24 MiB.
- Open Wi-Fi or system settings, inspect the device profile and save a screenshot. Screenshot capture depends on the device shell supporting screencap and base64.
- The diagnostics export includes platform API levels, connection state and counts. It excludes terminal text, passwords and USB identifiers. Review terminal output before sharing it separately.
- The optional catalog opens upstream projects. Check publisher, license and compatibility before installing. The update checker contacts GitHub on request and verifies the signed manifest and SHA-256. Select Preview for beta releases. Android asks before installation.
- After an interruption, reconnect and inspect installed apps before retrying. Installation never resumes automatically. A cable disconnect can leave a temporary file on the head unit.

## Build on Windows

Use PowerShell 7 from the android directory. Place JDK 17 in `sdk/jdk-17*`, Android SDK Platform 35 in `sdk/android-35`, and Android Build Tools 35 in `sdk/android-15` (the extracted archive directory). Download [apksig 4.2.2](https://dl.google.com/dl/android/maven2/com/android/tools/build/apksig/4.2.2/apksig-4.2.2.jar) as `sdk/apksig.jar`. Its hash is checked by the build.

Run `./build.ps1`. A local signing identity is generated on first build. Keep the SDK folder private. Locally signed builds cannot update an official installation. The optional shared signing feature requires the matching authorized PKCS#12 file at `assets/cert.jks`. It is excluded from source control.

Run `./test.ps1 -Sample path/to/sample.apk` with a local APK and signing fixture. Tests exercise the USB protocol with mock endpoints, interrupted responses, fragmented prompts, transfer integrity and v2 signing. Hardware validation is still required.

## License

Application code is GPL-3.0-only. Geist fonts are distributed under [OFL](assets/OFL.txt). Vehicle references are listed in [vehicle-sources.txt](vehicle-sources.txt). Third-party artwork and trademarks belong to their respective owners. Android apksig is distributed under the Apache License 2.0.

Independent community project. No affiliation with Changan.
