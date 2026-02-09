# FreezeDuplicate

FreezeDuplicate is een kleine macOS menubalk-app die je “duplicate screen” kan **bevriezen** op het smartscreen/beamer.

Belangrijk: dit werkt het best als je **niet** de macOS “Spiegel/Sync” (echte mirroring) gebruikt, maar **uitgebreid scherm (extended)**. FreezeDuplicate doet dan zelf de “live mirror” naar het externe scherm en kan die stream pauzeren.

## Wat je krijgt

- Extern scherm toont live beeld van je **main display** (laptop)
- `Freeze` houdt het **laatste beeld** vast op het smartscreen, terwijl jij verderwerkt op je laptop
- `Freeze` zet (tijdelijk) de **desktop-achtergrond** van het doel-scherm op het bevroren beeld en lockt daarna

## Snel starten (dev)

1. Zet je schermen op **Uitgebreid** (Systeeminstellingen → Beeldschermen).
2. Start:
   - `swift run`
3. Geef toestemming voor **Schermopname** als macOS daar om vraagt.
4. In de menubalk: `Start Projectie` → kies eventueel het doel-scherm via `Projecteer Naar`.

Hotkeys:
- `Cmd+Shift+S` start/stop projectie
- `Cmd+Shift+F` freeze (met lock) / unfreeze (resume)

## Over locken (beperking)

macOS toont het lockscreen meestal op **alle** schermen. FreezeDuplicate kan daar niet “overheen tekenen”.

De workaround is: vlak vóór het locken zet de app de **wallpaper** van het doel-scherm op het bevroren frame. Het lockscreen gebruikt die wallpaper als achtergrond (vaak met blur/donker). Na unlock zet de app je originele wallpaper terug.

## App-bundle maken

Maak een `.app` zodat de schermopname-permissie netjes aan FreezeDuplicate zelf hangt:

- `./scripts/make_app.sh`
- Open `build/FreezeDuplicate.app`

## DMG maken (installeren op andere Macs)

- Eerst de app bouwen: `./scripts/make_app.sh`
- Dan DMG maken: `./scripts/make_dmg.sh`
- Resultaat: `build/FreezeDuplicate.dmg` (drag `FreezeDuplicate.app` naar `Applications`)

Let op: zonder code signing/notarization kan macOS Gatekeeper waarschuwen op andere Macs. Je kunt dan meestal via rechtsklik → Open alsnog starten, of je kunt het later netjes signen + notarizen met een Developer ID.

## Windows versie

Er staat ook een Windows (WinForms) variant in `windows/`. Zie `windows/README.md`.
