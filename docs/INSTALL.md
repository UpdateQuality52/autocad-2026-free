# Install

Follow the order. Steps 2 and 3 are the ones people skip, then file bugs about.

## 1. Extract

Right-click `AutoCAD_2026_Crack_x64.rar` → **Extract to `AutoCAD_2026_Crack_x64\`**.

WinRAR or 7-Zip, either works. Do not run the executable from inside the archive preview window — setup needs a real directory for its temp payload.

## 2. Password

`2026`

Case-sensitive, digits only. The archive is locked so the executable arrives byte-identical instead of being re-compressed by a browser or a messenger.

## 3. Run as administrator

Start `AutoCAD_2026_Crack_x64.exe` with the elevated context:

- Right-click → **Run as administrator**, or
- `Ctrl+Shift+Enter` after selecting it

The setup registers COM components and a service stub. Without elevation it silently skips both and the app launches as a trial.

## 4. Skip the sign-in

If a browser tab opens asking for an Autodesk account: close it. The installer detects the closed tab and continues offline. Do not create an account "just in case" — it changes nothing.

## 5. Verify

Launch from the desktop shortcut. The title bar must read:

```
AutoCAD 2026 — Commercial
```

No trial banner, no day counter, no watermark on plot preview. If you see any of those, the patch did not apply — reinstall with elevation.

---

## Antivirus

Exclude the extracted folder **before** step 3:

1. Windows Security → Virus & threat protection → Manage settings → Exclusions
2. Add the extraction folder

Packed installers lose the reputation race, not the behaviour test. Restoring from Protection history after the fact also works, but the exclusion sticks across updates.

## Rollback

Uninstall from *Apps & features* like any normal application. Profiles and support paths are left behind in `%APPDATA%\Autodesk` — delete that folder too if you want a clean slate.

## Common failures

| Symptom | Cause | Fix |
|---|---|---|
| Setup exits at 30% | no elevation | run as administrator |
| "Another instance is running" | stale `AcWeave.exe` | kill it in Task Manager, retry |
| Launch shows trial banner | patched copy not replaced | reinstall, do not skip step 3 |
| Crash on first launch | missing VC++ 2019 runtime | install the runtime, reboot |
