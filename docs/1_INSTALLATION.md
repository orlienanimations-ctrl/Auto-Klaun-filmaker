# 1 · Installationsanleitung (Unity 6, macOS / Apple Silicon)

> **Erst testen?** Für den ersten Test in einer separaten Projektkopie gibt es die Kurzanleitung
> [TESTVERSION.md](TESTVERSION.md). Diese Anleitung hier ist die vollständige Referenz.

| Geprüft (Kompilierung, echte Unity-Assemblies + echtes Input System) | Input System |
|---|---|
| Unity 6000.0.86f1 (6.0 LTS), 6000.3.29f1 (6.3 LTS), 6000.4.11f1, 6000.6.11f1 | 1.19 / 1.20 |

In Unity selbst wurde noch nichts ausgeführt, siehe [7_FUNKTIONSSTATUS.md](7_FUNKTIONSSTATUS.md).

---

> **Ab v0.5:** Fast alles in dieser Anleitung geht auch über **PMW → Control Center** (ein Fenster für Import per Drag & Drop, Charaktere, Map, Innenräume, Interaktionen, Film und Prüfung). Siehe [10_BEDIENUNGSANLEITUNG_v05.md](10_BEDIENUNGSANLEITUNG_v05.md).

## A. Was kommt wohin?

| Aus dem Repository | Ziel in deinem Unity-Projekt | Hinweis |
|---|---|---|
| `Release/PMW_Testversion_v0.4.unitypackage` | *Assets → Import Package → Custom Package* | **Einfachster Weg** |
| *oder* `Assets/_Project/` (mit allen `.meta`) | `<Projekt>/Assets/_Project/` | Im Finder kopieren, `.meta`-Dateien mitnehmen |
| `docs/`, `Tools/`, `README.md` | **nicht** ins Projekt | Anleitungen und Prüfwerkzeuge |

**Pakete:**

| Paket | Status |
|---|---|
| Input System | Pflicht. In Unity 6 vorinstalliert, sonst installiert PMW es auf Nachfrage |
| Test Framework | Optional, nur für die Tests |
| URP | Empfohlen, nur für die Filmlooks nötig |

Kostenpflichtige Pakete oder externe Dienste werden **nicht** verwendet.

**Nach dem Import:**
- Bei den Dialogen „Input System installieren“ und „Active Input Handling umstellen“ jeweils bestätigen.
- Danach gibt es das Menü **PMW** und keine roten Einträge in der Console.

---

## B. Was wird automatisch zugewiesen – und was nicht?

Du musst **keine Skripte von Hand an GameObjects hängen**, um zu spielen. Die Tabelle zeigt, was woher kommt:

| Skript / Komponente | Gehört an | Wer legt es an? |
|---|---|---|
| `WorldRoot`, `EnvironmentController` | `[PMW_World]` in der Map-Szene | **Wizard** (*PMW → World → Aktuelle Szene vorbereiten*) |
| `SpawnPoint` | leeres GameObject auf der Straße | **Wizard** (1. Spawn) / du (weitere per Menü) |
| `NavArea` | leeres GameObject, Box über dem begehbaren Bereich | **Wizard** (fragt) / du per Menü |
| `AppController` + alle Dienste, UI, Kameras | `[PMW]` | **automatisch beim Play** |
| `Actor`, `CharacterMotor`, `CharacterNavigator`, `NavMeshAgent`, `CharacterController`, `CharacterAnimatorBridge`, `CharacterLife` | jede Figur | **automatisch beim Spawnen** aus der `CharacterDefinition` |
| `Actor`, `VehicleController`, `Rigidbody`, `BoxCollider` | jedes Fahrzeug | **automatisch beim Spawnen** aus der `VehicleDefinition` |
| `SmartObject` + `SmartObjectSlot` | Stühle, Betten, Kühlschränke … | **automatisch zur Laufzeit** per Namensregel (Szene bleibt unverändert) – oder dauerhaft per Menü |
| `DoorBehaviour` | Türen (einzelnes Objekt, Pivot an der Angel) | per Regel „Tür“ (standardmäßig aus) oder *Add Component* |
| `Interactable` | beliebiges Objekt mit eigener Aktion (UnityEvent) | **du**, optional |
| `MissionMarker` | Missionsziele | du per Menü, optional |
| Look-Volumes, Wetter-Partikel | Kinder von `[PMW_World]` | du per Menü, optional |

![Hierarchy nach der Einrichtung](img/szene_hierarchie.svg)

---

## C. Automatische Einrichtung (Synty + Animationen + Leben)

1. Die **Map-Szene** öffnen.
2. Die **Scene View** auf die Straße richten, auf der du starten willst.
3. **PMW → Komplett-Einrichtung (1 Klick)**.

| Schritt | Ergebnis | Ändert die Szene? |
|---|---|---|
| Basis-Assets | `Resources/PMWSettings` + Kataloge, Color Space Linear | nein |
| Leben-Assets | `Data/Life/…`: 6 Bedürfnisse, 12 Aktivitäten, Tagesablauf, Objektregeln | nein |
| Synty-Erkennung | alle Ordner mit „Polygon“ oder „Synty“ im Pfad | nein |
| Charaktere, Fahrzeuge, Requisiten | Definitionen + Kataloge; Charakter-Rigs auf Humanoid | nein (nur Import-Einstellung der FBX) |
| Animationen | `PMW_Humanoid.controller` mit Laufen/Springen/Sitzen/Liegen/Essen/Trinken/Reden/Benutzen/Entspannen/Waschen | nein |
| Szene vorbereiten | `[PMW_World]`, Sonne, Spawn Point, Build Settings | **ja, nur nach Rückfrage** |
| Collider | MeshCollider für Meshes ohne Collider | **ja, nur nach Rückfrage**, Undo möglich |
| Nav Area | 300 × 300 m NavMesh um den Spawn | **ja, nur nach Rückfrage** |
| Prüfung | Liste aller Probleme mit Lösungsschritt | nein |

Danach den **Setup Wizard** (*PMW → Setup Wizard*) durchgehen:
- **Schritt 2 – Clip Set prüfen.** Für jede Zeile (Idle, Walk, Run, Sit, Lie, Eat, Drink, Talk, Use, Relax, Wash,
  Emotes) einen passenden Humanoid-Clip setzen und **Animator Controller bauen** klicken. Fehlende Clips sind kein
  Fehler; die Figur steht dann nur am Platz.
- **Schritt 3 – Standard-Spielfigur** wählen.
- **Leben & Interaktion → Interaktionsobjekte finden (Vorschau).** Zeigt, welche Map-Objekte erkannt werden.
- **Schritt 9 – Prüfen.** Jede Meldung nennt die Lösung. Ein Klick markiert das Objekt.

---

## D. Inspector-Felder, die du kennen solltest

Alle Felder mit Bedeutung stehen in [9_KONFIGURATION.md](9_KONFIGURATION.md). Hier die wichtigsten nach Objekttyp.

### Spieler
| Asset / Komponente | Feld | Was eintragen |
|---|---|---|
| PMWSettings | Default Player | Deine Hauptfigur |
| CharacterDefinition | Walk/Run Speed, Jump Height | Bewegung |
| PMWSettings | Switch Includes Extras | Auch Statisten steuerbar (C/X) |

### NPCs
| Asset | Feld | Wirkung |
|---|---|---|
| PMWSettings | Extras Count / Radius / Pool | Anzahl, Bereich und Aussehen der Statisten |
| LifeSettings | KI-Entscheidungen, Soziales, Spazieren | Verhalten |
| Need_* | Decay Per Hour, Critical Below | Wie schnell Bedürfnisse entstehen |
| Routine_Standard | Blöcke | Tagesablauf |

### Fahrzeuge
| Asset | Feld | Was eintragen |
|---|---|---|
| VehicleDefinition | Model Prefab | Synty-Fahrzeug (vom Import gesetzt) |
| | Driver Seat / Exit Point | Lokale Positionen für Sitz und Ausstieg |
| | Max Speed, Grip, Steer | Fahrverhalten |

### Interaktionsobjekte
| Wo | Feld | Was eintragen |
|---|---|---|
| SmartObjectRules | Keywords | Namensteile deiner Map-Objekte (z. B. `bench`, `chair`) |
| SmartObject | Activities, Interaction Range | Was man tun kann, Reichweite |
| SmartObjectSlot | Position/Rotation, Approach Offset | Sitz-/Stehplatz und Anlaufpunkt |

---

## E. Map einbinden – Spawn, Navigation, Interaktionsbereiche

1. **Spawn Points:** Scene View hinbewegen → *PMW → World → Spawn Point an Scene-View-Position*. Einer bekommt
   *Is Player Start*.
2. **Collider:** Map-Root markieren → *PMW → World → Collider ergänzen*. Ohne Collider fallen Figuren durch den Boden,
   Autos ebenso, und das NavMesh bleibt leer.
3. **Navigation:**
   1. *PMW → World → Nav Area an Scene-View-Position* → *Size* auf den Stadtteil ziehen (300–600 m) → **NavMesh backen**.
   2. Für weitere Stadtteile weitere Nav Areas anlegen.
   3. Bei engen Durchgängen: *Window → AI → Navigation → Agents → Radius 0.3–0.4*, dann neu backen.
4. **Interaktionsbereiche:**
   - **Automatisch:** Objekte, deren Name zu einer Regel passt, werden beim Start interaktiv. Das prüfst du mit
     *PMW → Leben → Interaktionsobjekte in Szene finden*.
   - **Gezielt:** Objekt(e) markieren → *PMW → Leben → Interaktionsobjekt aus Auswahl …* → Typ wählen → *Anwenden*.
     Danach lassen sich die Slots (blau = Platz, grün = Anlaufpunkt) verschieben.
   - **Eigenes Verhalten:** *Add Component → SmartObject* und unter *On Activity Started* z. B. ein Licht einschalten.
5. **Prüfen:** *PMW → Projekt prüfen*. Gemeldet werden u. a. Slots außerhalb des NavMesh, fehlende Collider unter dem
   Spawn und ein veralteter Animator.

---

## F. Starten, Speichern, Build

- **Play** → Hauptmenü → *Erstellen*. Spiel, Film, Figuren und Bedürfnisse liegen in **einer** Produktionsdatei.
- Speicherort auf dem Mac: `~/Library/Application Support/<Firma>/<Produkt>/Productions/`.
- **Build:** *File → Build Profiles → macOS* → *Build*. Für MP4-Export im Build: `brew install ffmpeg` (wird
  automatisch gefunden) oder `ffmpeg` nach `Assets/StreamingAssets/ffmpeg/ffmpeg` legen.

## Häufige Probleme

| Symptom | Lösung |
|---|---|
| Kein Menü PMW | Console lesen; *PMW → Installer* |
| Figur fällt durch | Abschnitt E2, dann *Projekt prüfen* |
| NPCs stehen nur herum | Nav Area fehlt oder ist nicht gebacken (E3); keine Interaktionsobjekte in 80 m (E4) |
| NPC läuft nicht zum Stuhl | grüner Anlaufpunkt nicht auf dem NavMesh → Slot verschieben (Validator meldet das) |
| Figur sitzt neben/hinter dem Stuhl | Slot im Inspector verschieben/drehen (Stuhl „vorne“ = +Z) |
| T-Pose / steht beim Schlafen | Clip Set ergänzen → Animator Controller bauen |
| „Animator ist veraltet“ | Wizard Schritt 2 → Animator Controller bauen |
| Taste reagiert nicht | Esc → Einstellungen → Tastenbelegung → „Alles auf Standard“ |
