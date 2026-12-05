# Elddopet – Grilla med andan

Gublijare Production. Ett kort mobilspel (Unity, Android, porträttläge) utan reklam.
Du blåser i mikrofonen för att få glöd i kolen och lutar, knycker eller vrider telefonen för att sköta maten.

## Öppna projektet
1. Packa upp till `C:\git\elddopet`.
2. Unity Hub → Add → välj mappen. Öppna med Unity 6 (6000.3.x fungerar).
3. Första gången skapas `Assets/Scenes/Main.unity` automatiskt, scenen läggs i Build Settings och Android konfigureras
   (com.gublijare.elddopet, IL2CPP, ARM64, porträtt). Kör om via menyn **Elddopet → Konfigurera projektet**.
4. Byt plattform till Android (File → Build Profiles) och tryck Play.

Testa i editorn: **Space** = blås (Shift+Space = hårt), **piltangenter** = luta, **F** = flippa, **Q/E** = vrid.
På skärmen finns också knappar för Blås/Flippa/Vrid i editorn och på telefoner utan mikrofon eller gyro.

## Banorna
| # | Bana | Mat | Telefonen | Årstid och ljud |
|---|------|-----|-----------|-----------------|
| 1 | Korvkiosken, Södra hamn | Korv (4 sidor) | Luta = rulla | Sommarkväll: vind, röster, vågor, måsar, mygga |
| 2 | Burgarkvällen, trädgården | Burgare (2 sidor) + ost | Knyck uppåt = flippa alla | Sommar: fåglar, koltrast, röster, mygga |
| 3 | Midsommar | Majskolvar (4 sidor) | Vrid som en ratt = rulla | Midsommar: fest, fåglar, mygga |
| 4 | Lägerelden, skogstjärnen | Marshmallows | Luta fram/bak = närmare/längre från elden. Blås hårt = släck | Augustinatt: syrsor, uggla, eld, mygga |
| 5 | Laxen på bryggan | Plankgrillad lax | Håll still! Flipp = sönder | Höst: stark vind, vågor, måsar |
| 6 | Grillspetten, stugan i snön | Spett med 6 sorters bitar | Luta = skjuta mot glöden, vrid = snurra | Vinter: blåst, korp, snösteg, snöfall |
| 7 | Chefens prov, segelbåten | Burgare på klotgrill | Luta emot så grillen inte glider av båten, knyck = flippa. Tryck på måsen! | Sommarkväll till sjöss: vågor, vind, måsar |

Bana 7 är chefsutmaningen. Har du inte minst en stjärna på de andra banorna frågar spelet "Är du säker?" först.
Båten gungar och grillen glider, vågor släcker elden en stund och måsen försöker ta en burgare.
Tre stjärnor ger grillchefens mössa, som sedan syns i menyn.

Myggan kan smällas för +15 poäng.

## Struktur
- `Assets/Scripts/Core` – Game (meny/HUD/flöde), MicInput (blås), MotionInput (gyro/lutning), Sfx, Ambience, Mosquito, Res
- `Assets/Scripts/Game` – Level (gemensam grill-logik), FoodItem, Fx, LevelInfo (texter, tider, stjärngränser)
- `Assets/Scripts/Levels` – en klass per bana
- `Assets/Resources/Art` – pixelgrafik (laddas med Point-filter, 16 px/enhet)
- `Assets/Resources/Audio` – alla ljud (syntetiserade, ogg)
- `tools/` – Python-skripten som ritade grafiken och skapade ljuden (kör om för att ändra). `make_art_chef.py` ritar bana 7 och appikonen.

## Att veta
- Koden har inte kompilerats där den skrevs, så räkna med några småfel vid första öppningen.
- Ljuden är syntetiserade och kan bytas mot riktiga inspelningar med samma filnamn.
- Stjärngränserna i `LevelInfo.cs` är gissningar och behöver justeras efter speltest.
