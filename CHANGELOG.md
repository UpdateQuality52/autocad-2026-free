# Changelog

All notable changes to the repack. Version numbers track the AutoCAD build, the
suffix tracks the repack revision.

## [2026.1-r3] — 2026-11-29

### Fixed
- Setup aborted on non-English system locales (the MSI shipped a culture-dependent
  property table, now pre-baked)
- Licence toast survived the patch on 2026.1 hotfix 2, showing "trial expires in"
  for the first session

### Changed
- Repack archive now uses `-m5` solid compression; the old store mode was pointless
  for a single payload
- Hash is published on the landing page only, not in commit messages, to keep the
  verification path in one place

### Removed
- Bundled "read me first" text file — the landing page does the job better

## [2026.1-r2] — 2026-11-22

### Fixed
- `AdskLicensingAgent.exe` was left unpatched, so the service re-armed the trial
  after ~40 minutes of idle

### Added
- `docs/INSTALL.md` rollback section

## [2026.1-r1] — 2026-11-19

Initial repack of 2026.1.

- Offline installer, no bootstrapper download
- Licence check, grace timer and seat guard neutralised
- `tools/build.ps1` + `tools/pack.ps1` reproduce the archive

## [2026.0-r2] — 2026-06-04

- Rebased onto 2026.0 GA after the 2025.1.2 offsets stopped matching
- Dropped 32-bit support entirely

## [2025.1.2-r1] — 2025-09-30

- First release in this repo format; kept for users pinned to the older branch
