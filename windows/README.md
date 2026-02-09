# FreezeDuplicate (Windows)

Dit is een Windows-versie van FreezeDuplicate als losse WinForms app.

## Wat doet het?

- Toont een fullscreen “projector”-venster op je 2e scherm (beamer/smartscreen)
- Streamt live het beeld van een gekozen **source screen** naar dat projector-venster
- `Freeze` stopt de capture en laat het **laatste frame** staan
- Bij `Freeze` zet de app (best-effort) alvast:
  - de **desktop wallpaper** van het projector-scherm op het frozen frame (per monitor)
  - de **Windows lock screen image** op het frozen frame (systeem-breed)
  Zodat wanneer jij zelf Windows lockt, de kans groter is dat het projector-scherm dat beeld als achtergrond blijft tonen.

## Bouwen (op Windows)

Vereisten:
- Windows 10/11
- .NET SDK 8+ (of Visual Studio 2022)

Build:
- `cd windows\\FreezeDuplicate.WinForms`
- `dotnet build -c Release -p:Platform=x64`

Publish (portable exe-map):
- `dotnet publish -c Release -p:Platform=x64 -r win-x64 --self-contained true /p:PublishSingleFile=true`

De output staat dan in `bin\\Release\\net8.0-windows10.0.19041.0\\win-x64\\publish\\`.

Of gebruik het script:
- `powershell -ExecutionPolicy Bypass -File ..\\build.ps1`

## Hotkeys

- `Ctrl+Shift+S` start/stop projectie
- `Ctrl+Shift+F` freeze/unfreeze

## Notities / beperkingen

- Dit is best-effort: als je lock screen/wallpaper door beleid (MDM/Group Policy) vastgezet is, kan het falen.
- Windows lock/signon kan op extra schermen alsnog een (bijna) zwarte achtergrond tonen; dat is Windows-gedrag en niet altijd te overriden.

## Installeren op andere Macs?

Dit is Windows-only. Voor macOS gebruik de Swift app in de repo-root.
