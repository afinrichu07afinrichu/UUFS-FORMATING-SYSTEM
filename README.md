# UUFS — Universal USB File Companion

UUFS is a local-first file companion for Android, Windows and the web. This release lets users select files and folders and create ZIP backup copies.

## Project components

- **Web/PWA:** https://uufs-formater.vercel.app — browser-based file selection and ZIP backup (512 MB per selection limit).
- **Android:** native Android app in `android/`; uses Android's Storage Access Framework (SAF) for user-selected files and folders, including compatible OTG storage.
- **Windows:** native WinForms desktop app in `windows/UUFS.Windows/`; selects files/folders and creates ZIP backups.

## Current verified build and test status

- Web/PWA production deployment is live. A browser smoke test passed page loading, sample-file selection, ZIP-download initiation, and clearing the selection. The ZIP bytes were not independently extracted and validated.
- Android debug APK workflow completed successfully. This is a **debug build**, not a release-signed APK and not Play Store-ready.
- Windows x64 self-contained publish workflow completed successfully.
- These CI/build checks do not replace installation and real-device testing.

### Latest build artifacts

- [Android debug APK workflow](https://github.com/afinrichu07afinrichu/UUFS-FORMATING-SYSTEM/actions/runs/49318223499) — artifact: `UUFS-Android-debug-APK`.
- [Windows x64 workflow](https://github.com/afinrichu07afinrichu/UUFS-FORMATING-SYSTEM/actions/runs/49318273984) — artifact: `UUFS-Windows-x64`.

Download the relevant artifact from the **Artifacts** section on each GitHub Actions run page. Artifacts expire according to GitHub retention settings.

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

## Important feature and compatibility limits

- This release provides file selection and ZIP backup only. It does **not** format USB drives, change partitions, repair filesystems, or provide data recovery.
- A web browser/PWA cannot perform unrestricted raw USB formatting or partition operations.
- Android OTG support depends on the phone, adapter, Android version, permissions, drive power and filesystem support.
- Windows removable-drive access depends on Windows and the drive's condition and filesystem.
- No single filesystem format is guaranteed to work on every phone and computer.
- Before any future formatting feature, make a second backup, extract and verify important files, and require explicit confirmation. Formatting permanently erases data.
- A successful ZIP download is not proof that the archive is valid. Extract and verify it before deleting originals.

## Remaining release checks

1. Install and test the Android debug APK on the target phone.
2. Test compatible USB/OTG drives on the actual Android phone.
3. Run the Windows build on a real Windows PC and test with removable drives.
4. Create a release-signed Android APK only after the owner creates and securely stores their own signing key; never share the keystore or passwords in chat.
5. Confirm Google indexing in Search Console. Verification and sitemap availability do not guarantee that Google has indexed the site.

**Release status:** Web deployment and CI builds are available, but UUFS is not yet a production-validated universal USB formatter.