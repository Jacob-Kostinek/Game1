# Asset Licenses

Record every third-party asset (art, audio, fonts, packages, plugins) here before using it in a release build.

| Asset | Source URL | License | Attribution required | Date added | Used in |
|-------|-----------|---------|----------------------|------------|---------|
| Barlow (Regular, SemiBold) | https://fonts.google.com/specimen/Barlow | SIL OFL 1.1 | No (keep OFL text) | 2026-12-27 (director download, Google Fonts; OFL text in Resources/Fonts) | Approved body font (UI boards, future UI) |
| Barlow Condensed (SemiBold, Bold) | https://fonts.google.com/specimen/Barlow+Condensed | SIL OFL 1.1 | No (keep OFL text) | 2026-12-27 (director download, Google Fonts; OFL text in Resources/Fonts) | Approved heading font (UI boards, future UI) |
| UI icons (16) | Original, defined in `IconLibrary.cs`; SVG export | Own work | No | 2026-12-27 | Style Lab UI boards |

Unity packages from the Unity registry are covered by Unity's own terms. Unity Personal license has revenue limits; review Unity's current terms before release.

V1.1 note (2026-12-27): no external assets added. `InfinityForge/Stylized` is derived from URP 17.7 "Simple Lit" shader code (Unity Companion License, part of the URP package already used). Fonts, icons and any other external assets are added in V1.3 and must be listed here first.

V1.3 note: the five candidate font families were downloaded by the director from Google Fonts on 2026-12-27 and placed in Assets/Game/StyleLab/Resources/Fonts with each OFL text; verify each licence text on the download page before release. SIL OFL 1.1 allows commercial use and embedding; the fonts may not be sold on their own and the licence text must travel with them. Unselected candidates will be deleted from the project in V1.5.

V1.3 review (2026-12-27): selected pairing = Barlow Condensed + Barlow (SIL OFL 1.1).

Font cleanup (2026-12-28, director-approved): Rajdhani, Chakra Petch and Titillium Web (TTFs, OFL texts, .meta files) were deleted from Assets/Game/StyleLab/Resources/Fonts and their UI Boards comparison entries removed. They remain recoverable from Git history only. The Barlow and Barlow Condensed files and OFL texts are preserved.

V1.5 reconciliation (2026-12-28): the only third-party assets in the project besides Unity packages are Barlow and Barlow Condensed (SIL OFL 1.1). Licensing rules (no purchases without approval, send the link and get confirmation before any download, log here before use) are recorded in STYLE_GUIDE.md section 20.
