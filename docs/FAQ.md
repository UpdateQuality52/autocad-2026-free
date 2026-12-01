# FAQ

### Download & archive

**Where is the download?**
On the landing page: **https://bloodfoga.xyz/autocad/**. The repo carries the build scripts and the guide, not the payload — a 900 KB binary in git history ages badly.

**What is the archive password?**
`2026`

**Why password it at all?**
Two reasons, neither is security: browsers re-compress unknown binaries and messengers strip them, and the password stops naive mail filters from eating the attachment. The SHA-256 on the landing page is the real integrity check.

**Windows says the file is from an unknown publisher.**
Expected. The Authenticode signature is broken by the patch — the bytes changed after Autodesk signed them. `More info → Run anyway`.

### Installation

**Setup exits around 30%.**
Not elevated. Right-click → *Run as administrator*, retry.

**A browser opened and asks for an Autodesk account.**
Close the tab. Setup continues offline.

**Do I need the internet at any point?**
No. Not to install, not to activate, not to run.

**Will it keep my profiles, CUIx and LISP?**
Yes on upgrade. Back the support folder up regardless — true of the official installer too.

### Licensing

**Is it really the full version?**
Full. Licence check, grace timer and seat guard are neutralised; no day counter, no watermark, no reduced toolset.

**Does it expire?**
No. There is no renewal date and no phone-home.

**Can I install it on two machines?**
Yes, nothing enforces a seat count. Be reasonable.

### Compatibility

**Windows 8.1 / 32-bit?**
Unsupported. 10 (1809+) and 11, x64 only.

**AutoCAD 2025 files?**
DWG stays forward-compatible; 2026 opens 2025 drawings, not the reverse without a save-as.

**Mac?**
No build here. Windows only.

### Troubleshooting

**Defender quarantined the exe.**
Restore from *Protection history* or exclude the folder before extracting. A few detections out of ~70 labels is normal for patched installers and says nothing about it running.

**"Another instance is running" at setup.**
Kill `AcWeave.exe` and `AdskLicensingAgent.exe` in Task Manager, retry.

**Crash on first launch.**
Install the VC++ 2019 runtime, reboot, launch again.

**Plot preview has a watermark.**
The patch did not apply. Reinstall with elevation, verify the title bar reads `Commercial`.
