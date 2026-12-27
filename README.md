# 735 Connect Mobile

Android USB host companion for Changan and Qiyuan head units. Inspect APKs, transfer them over USB, and manage installed applications from your phone. No wireless ADB or laptop is required for normal use.

[Download the Android beta](https://github.com/mintess-jpg/735-Connect-Mobile/releases/tag/v0.6.0-beta) · [Desktop project](https://github.com/mintess-jpg/Changan-App-Installer) · [Report a bug](https://github.com/mintess-jpg/735-Connect-Mobile/issues)

## Connect

1. Install the release APK on an Android 9+ phone with USB host support. Keep the vehicle parked.
2. Use a compatible data connection to the head unit's supported device-mode ADB port. Avoid connecting two powered host ports.
3. Tap **Scan**, select **Connect**, and approve USB access. If required, authorize the phone on the head unit and enter the shell password in the app.
4. Open **Tools and settings** to choose Azerbaijani, English or Russian, adjust the accent and text size, or choose the vehicle artwork. A manual model selection only changes the display.

## Install an APK

Select up to 20 files. The queue is session-only. Select one entry, review its compatibility report, choose a signing mode, then confirm installation. Each package is confirmed separately. To retry, select the entry and install again. The install command allows updates of existing packages.

The inspector shows the input certificate fingerprint, API, native libraries and available split information. A question mark means information was unavailable. A device can still reject an APK after these checks. Split bundles are not installed as a set.

Keep the original signature whenever possible. Changing signers can prevent updates. The distributed app contains the shared Changan signing material, which can be extracted by anyone with the APK. Do not treat this key as confidential or as proof of publisher identity. Personal PKCS#12 files are read only when selected. The app release key is separate.

## Tools and privacy

- Search third-party packages, launch them or open Android app info. Labels and icons are requested on demand for readable base APKs up to 24 MiB.
- Open Wi-Fi or system settings, inspect the device profile and save a screenshot. Screenshot capture depends on the device shell supporting screencap and base64.
- The diagnostics export includes platform API levels, connection state and counts. It excludes terminal text, passwords and USB identifiers. Review terminal output before sharing it separately.
- The optional catalog opens upstream projects. Check publisher, license and compatibility before installing. The update checker contacts GitHub on request and verifies the signed manifest and SHA-256. Select Preview for beta releases. Android asks before installation.
- After an interruption, reconnect and inspect installed apps before retrying. Installation never resumes automatically. A cable disconnect can leave a temporary file on the head unit.

## Build on Windows

Use PowerShell 7 from the project root. Place JDK 17 in `sdk/jdk-17*`, Android SDK Platform 35 in `sdk/android-35`, and Android Build Tools 35 in `sdk/android-15` (the extracted archive directory). Download [apksig 4.2.2](https://dl.google.com/dl/android/maven2/com/android/tools/build/apksig/4.2.2/apksig-4.2.2.jar) as `sdk/apksig.jar`. Its hash is checked by the build.

Run `./build.ps1`. A local signing identity is generated on first build. Keep the SDK folder private. Locally signed builds cannot update an official installation. The optional shared signing feature requires the matching authorized PKCS#12 file at `assets/cert.jks`. It is excluded from source control.

Run `./test.ps1 -Sample path/to/sample.apk` with a local APK and signing fixture. Tests exercise the USB protocol with mock endpoints, interrupted responses, fragmented prompts, transfer integrity and v2 signing. Hardware validation is still required.

## License

Application code is GPL-3.0-only. Geist fonts are distributed under [OFL](assets/OFL.txt). Vehicle references are listed in [vehicle-sources.txt](vehicle-sources.txt). Third-party artwork and trademarks belong to their respective owners. Android apksig is distributed under the Apache License 2.0.

Independent community project. No affiliation with Changan.
