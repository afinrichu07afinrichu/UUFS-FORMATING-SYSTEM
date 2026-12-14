# UUFS — Universal USB File System

UUFS is a local-first file companion for Android, Windows and the web. It helps users select files and folders and create ZIP backup copies.

## Project components

- **Web/PWA:** https://uufs-formater.vercel.app (web ZIP backup limit: 512 MB per selection; native apps are intended for larger backups)
- **Android:** native Android app in `android/`; uses Android's Storage Access Framework (SAF) so users explicitly choose files or folders, including supported OTG storage.
- **Windows:** native WinForms desktop app in `windows/UUFS.Windows/`; selects files/folders and creates ZIP backups.
- **Automated builds:** GitHub Actions workflows build an Android debug APK and a self-contained Windows x64 publish artifact when relevant source files change.

## Build locally

### Android
Requirements: JDK 17, Android SDK (API 35), Gradle 8.9.

```sh
cd android
gradle assembleDebug
```

APK output: `android/app/build/outputs/apk/debug/app-debug.apk`.

### Windows
Requirements: Windows and .NET 8 SDK.

```powershell
dotnet publish windows/UUFS.Windows/UUFS.Windows.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish
```

The Windows executable is in `publish/`.

## Download CI builds

Open the repository's **Actions** tab, select the latest successful **Android APK** or **Windows Desktop** run, and download its artifact.

## Important safety and compatibility limits

- This release provides file selection and ZIP backup only. The web backup is limited to 512 MB per selection to reduce browser memory failures. It does **not** format USB drives, change partitions, repair filesystems, or promise data recovery.
- Android USB access depends on the phone, OTG adapter, Android version, device permissions, drive power requirements and filesystem support.
- Windows removable-drive access depends on Windows and the drive's condition and format.
- No filesystem format guarantees that every drive works on every phone or computer.
- Before any future formatting feature, make a second backup, extract it, verify important files, and require a clear user confirmation. Formatting permanently erases data.
- A successful ZIP creation is not proof that the archive is valid. Extract and verify it before deleting the original.

## CI build artifacts

Latest successful builds (14 December 2026):

- [Android APK build run](https://github.com/afinrichu07afinrichu/UUFS-FORMATING-SYSTEM/actions/runs/49206847806) — artifact: `UUFS-Android-debug-APK`.
- [Windows x64 build run](https://github.com/afinrichu07afinrichu/UUFS-FORMATING-SYSTEM/actions/runs/49206850938) — artifact: `UUFS-Windows-x64`.
- [Web validation run](https://github.com/afinrichu07afinrichu/UUFS-FORMATING-SYSTEM/actions/runs/49206961111) — JavaScript syntax, JSON files and sitemap XML passed.

Artifacts are available from the GitHub Actions run page under **Artifacts** and expire according to GitHub's retention period.

## Current release status

The web PWA is deployed and its sample-selection/ZIP-download flow has been exercised in a live browser. Android APK and Windows x64 artifacts have both built successfully in CI. These are build validations, not proof of correct operation on every device: install and test on the target Android phone, Windows PC, and actual USB/OTG drives before relying on backups. This release does not format drives or change partitions and is not a validated USB formatter.
