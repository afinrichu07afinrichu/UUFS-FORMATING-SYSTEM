# UUFS — Universal USB File Companion

UUFS is a local-first file companion for Android, Windows and the web. This release lets users select files and folders and create ZIP backup copies.

## Project components

- **Web/PWA:** https://uufs-formater.vercel.app — browser-based file selection and ZIP backup (512 MB per selection limit).
- **Android:** native Android app in `android/`; uses Android's Storage Access Framework (SAF) for user-selected files and folders, including compatible OTG storage.
- **Windows:** native WinForms desktop app in `windows/UUFS.Windows/`; selects files/folders, creates ZIP backups, detects Windows removable drives, and offers guarded exFAT/FAT32/NTFS formatting with administrator elevation and typed drive-letter confirmation.

## Current verified build and test status

- Web/PWA production deployment is live. A browser smoke test passed page loading, sample-file selection, ZIP-download initiation, and clearing the selection. The ZIP bytes were not independently extracted and validated.
- Android debug APK workflow completed successfully. This is a **debug build**, not a release-signed APK and not Play Store-ready.
- Windows x64 self-contained publish workflow completed successfully after adding the Windows USB formatting interface and guarded format operation (CI build passed; real USB formatting has not yet been device-tested).
- These CI/build checks do not replace installation and real-device testing.

### Latest build artifacts

- [Android debug APK workflow](https://github.com/afinrichu07afinrichu/UUFS-FORMATING-SYSTEM/actions/runs/49318223499) — artifact: `UUFS-Android-debug-APK`.
- [Windows x64 workflow with formatting feature](https://github.com/afinrichu07afinrichu/UUFS-FORMATING-SYSTEM/actions/runs/49326331183) — artifact: `UUFS-Windows-x64`.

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

- Windows desktop includes a guarded removable-drive format action for exFAT, FAT32, and NTFS. It lists drives detected by Windows as removable, shows the drive letter/name/capacity, requires a destructive-operation confirmation and typed drive-letter confirmation, then requests administrator elevation. This feature has passed a CI compile/publish build but has **not** yet been tested against physical USB drives.
- Android does not expose a universal public API for third-party apps to format arbitrary USB/OTG drives. Android formatting must be completed through the phone's own supported system storage interface where available; direct app formatting is not included.
- A web browser/PWA cannot perform unrestricted raw USB formatting or partition operations.
- OTG support depends on the phone, adapter, Android version, permissions, drive power and filesystem support.
- No single filesystem format is guaranteed to work on every phone and computer. FAT32 may have volume/file-size limitations.
- Formatting permanently erases data. Back up files, extract and verify the backup, and double-check the target drive before formatting.
- A successful ZIP download is not proof that the archive is valid. Extract and verify it before deleting originals.

## Android release signing

The Android workflow now always builds a debug APK for device testing. It also builds and uploads a **signed release APK** only when the project owner configures all four GitHub Actions repository secrets:

- `UUFS_KEYSTORE_BASE64`: base64-encoded private Android signing keystore.
- `UUFS_KEYSTORE_PASSWORD`: keystore password.
- `UUFS_KEY_ALIAS`: signing key alias.
- `UUFS_KEY_PASSWORD`: signing key password.

Create and back up the signing keystore securely on a trusted device. Never commit it, upload it to the repository, or send the keystore/passwords in chat. Losing the key can prevent future updates from installing over the existing app. If these secrets are not configured, the workflow deliberately skips the signed release artifact and produces only the debug APK.

## Remaining release checks

1. Configure the owner-controlled Android signing secrets securely; then run the Android workflow and verify that `UUFS-Android-release-signed` is produced.
2. Install the signed APK on the target Android phone and test file selection, folder selection, large ZIP backups, cancellation, and failure handling.
3. Test compatible USB/OTG drives on the actual Android phone.
4. Run the Windows x64 build on a real Windows PC and test removable-drive access and backup extraction.
5. Extract and verify ZIP backups on more than one device before relying on them.
6. Confirm Google indexing in Search Console. Verification and sitemap availability do not guarantee that Google has indexed the site.

**Release status:** Web deployment and CI builds are available. Android release signing is now supported through owner-managed secrets, but no signed production APK has been generated until those secrets are configured. Real-device validation is still required. UUFS includes a guarded Windows removable-drive formatter. Android direct formatting and web/PWA formatting are not supported; real USB device validation remains required.