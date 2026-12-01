# Known problems

## B1. Five themes have text below 4.5:1 contrast

`ThemeTests.EveryTheme_TextIsReadable` fails, on purpose. The UI style guide (repo-standards
`standards/UI-STYLE-GUIDE.md`, section 9) asks for text at least 4.5:1 against what it stands on. The
themes carried over from RetroAdmin, RetroCommander and RetroTerm do not all meet it:

| Theme | Pairs below 4.5:1 |
|---|---|
| Light | accent text on panel (4.50, just under), warning text on panel (1.40) |
| Dark | accent on panel (4.20), fault on panel (3.27) |
| Solarized Dark | secondary and muted text on window, panel and raised (2.5 to 3.4), main text on raised, selected and hover (3.4 to 4.2), accent, warning and fault on panel (2.8 to 4.1) |
| Nord | secondary and muted text on panel and raised (3.4 to 4.0), fault on panel (2.46) |
| Synthwave '84 | fault on panel (4.48) |

"On panel" is the bottom row, where status lights are coloured text. Retro Dark (the guide's own palette),
Retro Green, Amber CRT and High Contrast pass.

Fixing it changes how those themes look, so the colours are waiting for Ronny's decision. The test stays
red until then.
