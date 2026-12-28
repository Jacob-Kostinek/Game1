# Asset Licenses

Record every third-party asset (art, audio, fonts, packages, plugins) here before using it in a release build.

| Asset | Source URL | License | Attribution required | Date added | Used in |
|-------|-----------|---------|----------------------|------------|---------|
| Rajdhani (SemiBold, Bold) | https://fonts.google.com/specimen/Rajdhani | SIL OFL 1.1 | No (keep OFL text with the font) | 2026-12-27 (director download, Google Fonts; OFL text in Resources/Fonts) | Style Lab UI boards candidate A |
| Barlow (Regular, SemiBold) | https://fonts.google.com/specimen/Barlow | SIL OFL 1.1 | No (keep OFL text) | 2026-12-27 (director download, Google Fonts; OFL text in Resources/Fonts) | Candidates A and C |
| Chakra Petch (SemiBold, Bold) | https://fonts.google.com/specimen/Chakra+Petch | SIL OFL 1.1 | No (keep OFL text) | 2026-12-27 (director download, Google Fonts; OFL text in Resources/Fonts) | Candidate B |
| Titillium Web (Regular, SemiBold) | https://fonts.google.com/specimen/Titillium+Web | SIL OFL 1.1 | No (keep OFL text) | 2026-12-27 (director download, Google Fonts; OFL text in Resources/Fonts) | Candidate B |
| Barlow Condensed (SemiBold, Bold) | https://fonts.google.com/specimen/Barlow+Condensed | SIL OFL 1.1 | No (keep OFL text) | 2026-12-27 (director download, Google Fonts; OFL text in Resources/Fonts) | Candidate C |
| UI icons (16) | Original, defined in `IconLibrary.cs`; SVG export | Own work | No | 2026-12-27 | Style Lab UI boards |

Unity packages from the Unity registry are covered by Unity's own terms. Unity Personal license has revenue limits; review Unity's current terms before release.

V1.1 note (2026-12-27): no external assets added. `InfinityForge/Stylized` is derived from URP 17.7 "Simple Lit" shader code (Unity Companion License, part of the URP package already used). Fonts, icons and any other external assets are added in V1.3 and must be listed here first.

V1.3 note: the five candidate font families were downloaded by the director from Google Fonts on 2026-12-27 and placed in Assets/Game/StyleLab/Resources/Fonts with each OFL text; verify each licence text on the download page before release. SIL OFL 1.1 allows commercial use and embedding; the fonts may not be sold on their own and the licence text must travel with them. Unselected candidates will be deleted from the project in V1.5.

V1.3 review (2026-12-27): selected pairing = Barlow Condensed + Barlow (SIL OFL 1.1). Rajdhani, Chakra Petch and Titillium Web are to be removed from the project in V1.5 so they are not shipped.
