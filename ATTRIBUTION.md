# Attribution and source provenance

`fusion_pad_win` is maintained as an independent repository and is not an
official Autodesk project. It is a derivative work: portions of its low-level
touchpad implementation were adapted from the MIT-licensed projects listed
below. Keeping the repositories separate does not remove their copyright or
license requirements, so their original notices are retained verbatim.

## fusion_pad_win

- Copyright: Copyright (c) 2026 Takuto Muramatsu and fusion_pad_win contributors
- License: [MIT License](LICENSE)
- New project work includes the Fusion-specific gesture state machine, foreground
  and viewport detection, input-safety logic, settings UI, branding, installer,
  and release tooling.

The project icon and other `fusion_pad_win` branding assets are distributed
under the project MIT License unless a file states otherwise.

## Inherited source

### ThreeFingerDragOnWindows

- Original repository: https://github.com/ClementGre/ThreeFingerDragOnWindows
- Copyright: Copyright (c) 2022 Clément Grennerat
- License: [retained MIT text](third_party/licenses/ThreeFingerDragOnWindows-MIT.txt)
- Adapted areas include Raw Input/HID handling, contact tracking, parts of the
  WinUI application lifecycle, and the mouse-input injection foundation.

### RawInput.Touchpad

- Original repository: https://github.com/emoacht/RawInput.Touchpad
- Copyright: Copyright (c) 2021 emoacht
- License: [retained MIT text](third_party/licenses/RawInput.Touchpad-MIT.txt)
- Portions of the touchpad Raw Input/contact implementation originated here and
  reached this project through ThreeFingerDragOnWindows.

The RawInput.Touchpad documentation also acknowledges
`kamektx/TouchpadGestures_Advanced` and `mfakane/rawinput-sharp` as references.
This note preserves the upstream project's provenance; it does not assert that
`fusion_pad_win` directly redistributes code from those repositories.

## Packaged dependencies

The executable is published self-contained and therefore redistributes runtime
and NuGet components. Their versions, sources, and applicable license families
are recorded in [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md). Package-supplied
license and third-party-notice files are copied into the installed `LICENSES`
directory by `scripts/collect-third-party-licenses.ps1`.

## Trademarks and endorsement

Autodesk and Fusion are trademarks of their respective owner. References to
them describe compatibility only. Autodesk, the inherited projects, and the
dependency authors do not sponsor, endorse, or provide support for
`fusion_pad_win`.

If an attribution is incomplete or inaccurate, please open an issue. It will be
treated as a release-blocking compliance defect.
