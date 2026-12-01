# 1 · Integration in dein Unity-Projekt

Ziel: Dein bestehendes Unity-6-Projekt (San-Andreas-Map + Synty POLYGON) wird zu POLYGON MOVIE WORLD.
Die Map selbst wird **nicht verändert**. PMW fügt nur eigene Objekte hinzu: `[PMW_World]`, Spawn Points, Nav Areas
und Marker. Auf Wunsch ergänzt PMW außerdem Collider.

Dauer: ca. 1–2 Stunden, je nachdem, wie viele Assets importiert werden.

---

## Schritt 0 – Voraussetzungen

| Was | Wert |
|---|---|
| Unity | 6000.0 LTS oder neuer, Projekt mit **URP** |
| Paket | **Input System** (in Unity-6-Vorlagen enthalten; sonst installiert PMW es) |
| Weitere Pakete | **keine** (kein Cinemachine, kein AI Navigation, kein Recorder nötig) |
| Optional | `ffmpeg` für MP4-Export (siehe [4_EXPORT.md](4_EXPORT.md)) |

Vorher ein Backup bzw. einen Git-Commit des Projekts machen.

## Schritt 1 – Dateien kopieren

Kopiere aus diesem Repository den Ordner

```
Assets/_Project/
```

in den `Assets/`-Ordner deines Projekts. Sonst nichts. Unity kompiliert danach automatisch.

- **Konsole zeigt keine Fehler** → weiter mit Schritt 2.
- **Dialog „Input System fehlt“** → *Installieren* klicken.
- **Dialog „Active Input Handling“** → *Umstellen & Neustart*.
- Manuell geht es über das Menü **PMW → Installer → 1 / 2**.

> Ist das Input System nicht installiert, werden alle PMW-Assemblies absichtlich übersprungen. Dadurch gibt es keine
> roten Fehler, sondern nur das kleine Installer-Menü.

## Schritt 2 – Setup Wizard

Menü **PMW → Setup Wizard**. Die Schritte von oben nach unten ausführen. Jeder Schritt lässt sich gefahrlos
wiederholen.

| # | Knopf | Ergebnis |
|---|---|---|
| 1 | *Basis-Assets anlegen* | `Assets/_Project/Resources/PMWSettings.asset` mit Actor-Katalog, Prop-Katalog, Audio Library und Environment Settings; Color Space wird auf Linear gestellt |
| 2 | *Clip Set anlegen + Clips automatisch suchen* | `LocomotionClipSet` sucht im Projekt nach Idle/Walk/Run/Jump/Fall/Sit/Emotes. **Danach prüfen** und falsche Clips per Drag & Drop ersetzen |
| 2 | *Animator Controller bauen* | `Art/Animations/PMW_Humanoid.controller` wird erzeugt und in den PMWSettings eingetragen |
| 3 | Ordner der Synty-Charakter-Prefabs wählen → *Charaktere importieren* | Pro Prefab eine `CharacterDefinition`; die FBX-Rigs werden auf **Humanoid** gestellt; die erste Figur wird Standard-Spielfigur |
| 4 | Fahrzeug-Ordner → *Fahrzeuge importieren* | `VehicleDefinition`s |
| 5 | Requisiten-Ordner → *Requisiten importieren* | `PropDefinition`s mit Kategorie nach Synty-Präfix (SM_Prop_, SM_Bld_ …) |
| 6 | Audio-Ordner → *Audio importieren* | Einträge in der Audio Library; Load Type wird auf *Decompress On Load* gestellt (für den Export nötig) |
| 7 | siehe Schritt 3 unten | Welt vorbereiten |
| 8 | *Beispielmission anlegen* | Mission „Erster Dreh“ und ein Marker `set_1` an der Scene-View-Position |
| 9 | *Projekt + Szene prüfen* | Liste aller Probleme. Ein Klick auf eine Meldung markiert das betroffene Objekt |

**Typische Synty-Ordner** (je nach Paket):
`Assets/PolygonCity/Prefabs/Characters`, `…/Prefabs/Vehicles`, `…/Prefabs/Props`.
Für Animationen eignen sich Synty **Animation Base Locomotion** oder Mixamo-Clips. Mixamo-Clips beim Import auf
*Humanoid* stellen.

## Schritt 3 – Die San-Andreas-Map vorbereiten

1. Die Map-Szene öffnen.
2. Die **Scene View** an die Stelle bewegen, an der der Spieler starten soll (Pivot auf der Straße).
3. Im Wizard unter Punkt 7:
   - **a) Szene vorbereiten.** Legt `[PMW_World]` (WorldRoot + Environment Controller), die Sonne, einen
     Spawn Point an der Scene-View-Position und den Eintrag in den Build Settings an.
   - **b) Collider ergänzen.** Wählst du vorher den Map-Root in der Hierarchy aus, wirkt der Knopf nur darauf, sonst
     auf die ganze Szene. Er fügt jedem Mesh ohne Collider einen MeshCollider hinzu (rückgängig mit Strg+Z).
     **Pflicht**, falls die Map keine Collider hat, sonst fällt die Figur durch den Boden.
   - **c) Nav Area hier anlegen.** Die Box (Standard 300 × 80 × 300 m) im Inspector auf den Bereich ziehen, in dem
     Statisten laufen sollen.
   - **d) Alle Nav Areas backen.** Mehrere kleine Bereiche sind schneller als ein riesiger.
4. Optional:
   - **Missions-Marker hier**: Id im Inspector setzen, z. B. `set_1`.
   - **Look-Volume anlegen**: Am erzeugten Objekt *Add Component → Volume*, *Global*, Profil mit Color Adjustments,
     Bloom oder Vignette. Jeder Look ist später im Regiemodus wählbar.
   - **Wetter**: Ein Partikelsystem (z. B. Regen) als Kind anlegen und im `Environment Controller` unter *Weathers*
     eintragen.
5. Die Szene speichern und den Wizard **Schritt 9 – Prüfen** ausführen, bis keine roten Meldungen mehr erscheinen.

> Die Szene braucht **eine** Kamera mit Tag `MainCamera`. Fehlt sie, erzeugt PMW eine. Weitere Kameras aus der Map
> deaktivieren.

## Schritt 4 – Starten

**Play** drücken. PMW startet in jeder Szene mit `WorldRoot` automatisch, ein extra Boot-Szene oder Prefab ist nicht
nötig.

Hauptmenü → *Neuer Film* → *Erstellen* → du spielst. Weiter geht es mit [3_PRUEFSCHRITTE.md](3_PRUEFSCHRITTE.md).

## Schritt 5 – Build

*File → Build Profiles* → Windows → Build. Die Map-Szene steht durch Schritt 3a bereits in der Szenenliste.
Speicherorte im Build:

- Produktionen: `%USERPROFILE%/AppData/LocalLow/<Firma>/<Produkt>/Productions/`
- Exporte: `…/Exports/`

---

### Hinweis zur San-Andreas-Map
Die Map ist geistiges Eigentum von Rockstar Games. Für die private Nutzung und Entwicklung ist das unkritisch.
Einen öffentlichen oder kommerziellen Release solltest du rechtlich klären oder dafür eine eigene Map verwenden.
PMW ist bewusst map-unabhängig, jede Szene mit `WorldRoot` funktioniert.
