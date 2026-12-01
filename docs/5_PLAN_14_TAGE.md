# 5 · 14-Tage-Plan (rückwärts vom Ziel geplant)

**Ziel an Tag 14:** ein Windows-Build von POLYGON MOVIE WORLD auf deiner San-Andreas-Map mit Synty-Figuren, in dem
diese Kette ohne Fehler funktioniert:

> Spielen → Aufnehmen → Regie (Kameras, Schnitt, Ebenen, Set, Licht, Ton) → Export als MP4 → Mission abgeschlossen

Alle Systeme sind bereits als Code geliefert. Die 14 Tage sind **Integrations-, Inhalts- und Stabilisierungszeit**,
nicht Programmierzeit. Was du an einem Tag meldest, korrigiere ich am selben Tag.

| Tag | Du (in Unity) | Ich | Abnahme am Tagesende |
|---|---|---|---|
| **14** | Finaler Build, Abnahme B1–B16 im Build | letzte Fixes | **Release** |
| **13** | Build testen, Bugliste | Fixes, Performance-Tipps | Build läuft ohne Blocker |
| **12** | Erster Build, Abnahme komplett | Fixes | Kette läuft im Build |
| **11** | Export + ffmpeg, eigener Kurzfilm | Fixes Export/Ton | MP4 mit Ton (B15) |
| **10** | Missionen bauen (Marker, Interactables) | Missionswünsche umsetzen | Mission spielbar (B16) |
| **9** | Looks, Wetter, Requisiten-Auswahl | Feinschliff UI/Regie | B12–B13 |
| **8** | Längere Szenen, Ebenen-Aufnahmen | Fixes Recording/Playback | B11 |
| **7** | Regiemodus intensiv testen | Fixes, gewünschte Komfortfunktionen | B7–B10 |
| **6** | Fahrzeuge einstellen (Sitz, Ausstieg, Handling) | Fixes Fahrzeuge | B5 |
| **5** | Statisten: Nav Areas auf der Map | Fixes KI/NavMesh | Statisten laufen |
| **4** | Animationen prüfen, Clip Set korrigieren | Animator-Anpassungen | B3–B4 sauber |
| **3** | Map vorbereiten: Collider, Spawn, Kamera | Fixes Map-Integration | B1–B2 |
| **2** | Clip Set prüfen, Test Runner (Teil E) | Fixes Import/Tests | 25 + 2 Tests grün |
| **1** | Installation Teil A–C ([1_INSTALLATION](1_INSTALLATION.md)), Komplett-Einrichtung, Konsole | Meldungen sofort beheben | Konsole ohne Fehler, Wizard Schritt 9 ohne Rot |

**Puffer:** Tag 12–13 sind bewusst für Unvorhergesehenes reserviert.

## Kürzungsreihenfolge, falls es eng wird
1. Wetter und Looks (Optik, nicht funktionskritisch)
2. Missionen über die Beispielmission hinaus
3. Statisten (der Film funktioniert auch ohne)
4. Fahrzeuge

**Nie gekürzt:** Spielen, Aufnehmen, Regie, Export.
