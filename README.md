# Cat Menu

GTA VI story mode mod menu by Zyeq. See-through black design with a cat, simplified menu, 11 languages that switch live.

**Cat Menu is a modified version of [Kerosene](https://github.com/ACDevkit/Kerosene) 0.15.5-alpha, by ACDevkit and the Kerosene contributors (MIT License).**

## How CatMenu.asi is made

Cat Menu was not rewritten from scratch, and it is not compiled from C++ here. `CatMenu.asi` is the `Kerosene.asi` 0.15.5-alpha binary, modified by the program in this repository:

- [`src/Renommer.cs`](src/Renommer.cs) contains every change made to the file. It checks the original bytes before replacing them, and stops if they are not the expected ones.
- The C++ source of the original menu is in the [Kerosene repository](https://github.com/ACDevkit/Kerosene).

The program changes:

- the name, folder and texts of the menu
- the pages and rows shown (some are removed)
- the theme handling (one design only) and the radio icon
- the language setting, which now applies without a restart
- a "Made by Zyeq" page, with two rows that open my GTA6 Mods profile and my Discord in the browser

The comments in the code are in French.

## Build it yourself

You need Windows and the Kerosene 0.15.5-alpha files (`Kerosene.asi` and its `Kerosene\locales` folder). Nothing to install: PowerShell compiles the program.

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1 -Kerosene "C:\path\to\the\folder\with\Kerosene.asi"
```

The result is written to `build\mods`. Kerosene's own files are not changed.

| File | SHA-256 |
|---|---|
| `Kerosene.asi` (input) | `B829E283186A5D10AF119DC0B3C52FF1F030C204FAE2B76675667CF26CC1F743` |
| `CatMenu.asi` (output, same as in the 1.0 release) | `B6111AEF3048BA296CE47AA7A2135E25B28F5559866E1B7D1619A9074FE1B5A3` |

## Files

- `src/Renommer.cs`: the program that makes the changes
- `src/icone-radio.bin`: the radio icon
- `theme/Cat Menu Chat`: the design (settings and pictures)
- `LICENSE`: MIT License
- `LICENCES.txt`: every licence and credit, also included in the release zip

## Licence and credits

MIT License, see [`LICENSE`](LICENSE). The cat photo in `theme/Cat Menu Chat/banniere.png` is not covered by it: it belongs to its author and is used with permission.

- Kerosene: ACDevkit and the Kerosene contributors (MIT)
- ViceHook: 0x000NULL (MIT), https://github.com/0x000NULL/vicehook
- Design proportions: Mango Menu, by Lorkydey (MIT)
- Body Shape method and data: KLVS and Z-ROX

Story mode only. Not affiliated with Rockstar Games or Take-Two.
