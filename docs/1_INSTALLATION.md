# 1 · Installationsanleitung (Unity 6)

Diese Anleitung bringt POLYGON MOVIE WORLD in **dein bestehendes Unity-6-Projekt** mit der San-Andreas-Map und
deinen Synty-POLYGON-Assets. Jeder Schritt nennt genau das Unity-Menü und das erwartete Ergebnis.

| Geprüfte Unity-Versionen (Kompilierung) | Input System |
|---|---|
| 6000.0.86f1 (Unity 6.0 LTS) | 1.20.0 |
| 6000.3.29f1 (Unity 6.3 LTS) | 1.20.1 |
| 6000.4.11f1 (Unity 6.4) | 1.19.0 |
| 6000.6.11f1 (Unity 6.6) | 1.20.1 |

Jede andere Unity-6-Version (6000.x) ist ebenfalls vorgesehen. Wie du deine exakte Version selbst prüfst, steht in
[8_UNITY6_KOMPATIBILITAET.md](8_UNITY6_KOMPATIBILITAET.md).

---

## Teil A – Vorbereitung (5 Minuten)

**A1. Sicherung.** Projekt schließen und den Projektordner kopieren, oder einen Git-Commit machen.
Die Map wird von PMW nicht verändert. Eine Ausnahme bildet der optionale Schritt „Collider ergänzen“ (D3), der sich
mit Strg+Z rückgängig machen lässt.

**A2. Unity-Version notieren.** *Help → About Unity* oder Unity Hub → Projekte → Spalte „Editor-Version“.

**A3. Render-Pipeline prüfen.** *Edit → Project Settings → Graphics → Default Render Pipeline*: Hier sollte ein
URP-Asset stehen. PMW funktioniert auch ohne URP. Die Filmlooks (Volumes) setzen allerdings URP voraus.

---

## Teil B – Dateien einfügen (5 Minuten)

**B1.** Aus diesem Repository den kompletten Ordner `Assets/_Project/` in den `Assets/`-Ordner deines Projekts
kopieren. Im Explorer sieht das so aus:

```
DeinProjekt/
├─ Assets/
│  ├─ _Project/        ← neu (Scripts, Editor, Tests, Ordner)
│  ├─ <deine Map>/
│  └─ <Synty-Pakete>/
├─ Packages/
└─ ProjectSettings/
```

Den Ordner `Tools/` nicht nach `Assets/` kopieren. Er enthält Prüfwerkzeuge, die außerhalb von Unity laufen.

**B2.** Unity öffnen bzw. zu Unity wechseln. Unity importiert und kompiliert automatisch (Fortschrittsbalken unten
rechts).

**B3. Mögliche Dialoge:**

| Dialog | Aktion |
|---|---|
| „Das Paket 'Input System' fehlt …“ | **Installieren**. Danach kompiliert Unity erneut |
| „Active Input Handling steht auf 'Input Manager (Old)' …“ | **Umstellen & Neustart** |
| „This project is using the new input system package but the native platform backends … are not enabled“ | **Yes** (Unity startet neu) |

**B4. Kontrolle.**
- Im Hauptmenü erscheint **PMW**.
- *Window → General → Console*: keine roten Einträge.
- Fehlt das PMW-Menü, aber **PMW → Installer** ist da, dann ist das Input System nicht installiert. In dem Fall
  **PMW → Installer → 1. Input System installieren** ausführen.

**B5. Test Framework (für Teil E).** *Window → Package Manager → Unity Registry → Test Framework* muss installiert
sein. In Unity-6-Vorlagen ist es Standard. Fehlt es, werden nur die PMW-Tests ausgelassen, alles andere funktioniert.

---

## Teil C – Inhalte automatisch einbinden (10–30 Minuten, je nach Asset-Menge)

**C1.** Die **Map-Szene** öffnen (*File → Open Scene*).

**C2. Startpunkt festlegen.** In der **Scene View** dorthin navigieren, wo der Spieler starten soll. Die Mitte der
Scene View sollte auf eine Straße zeigen: Doppelklick auf ein Straßenobjekt in der Hierarchy oder `F` fokussiert es.

**C3.** **PMW → Komplett-Einrichtung (1 Klick)** ausführen. Diese Schritte laufen nacheinander ab:

| Schritt | Ergebnis | Frage an dich |
|---|---|---|
| Basis-Assets | `Assets/_Project/Resources/PMWSettings.asset` + Kataloge; Color Space wird auf **Linear** gestellt | – |
| Synty-Erkennung | sucht in **allen** Ordnern, deren Pfad `Polygon` oder `Synty` enthält, nach Charakter-, Fahrzeug- und Requisiten-Prefabs | – |
| Charaktere | eine `CharacterDefinition` je Synty-Charakter; die FBX-Rigs werden auf **Humanoid** gestellt; die erste Figur wird Spielfigur | – |
| Fahrzeuge, Requisiten | `VehicleDefinition`s und `PropDefinition`s | – |
| Animationen | sucht Idle/Walk/Run/Jump/Fall/Sit/Emotes im ganzen Projekt; baut `PMW_Humanoid.controller` | – |
| Szene vorbereiten | `[PMW_World]`, Sonne, Spawn Point am Scene-View-Punkt, Build Settings | „Ist die geöffnete Szene deine Map?“ → **Ja** |
| Collider | MeshCollider für alle Meshes ohne Collider | **Collider ergänzen**, falls die Map keine Collider hat. Bei Unsicherheit trotzdem Ja, bestehende Collider bleiben erhalten |
| Nav Area | 300 × 300 m NavMesh um den Spawn Point (für Statisten) | **Anlegen + backen** |
| Prüfung | Liste aller Probleme | – |

Zum Schluss zeigt ein Dialog die Zusammenfassung. Danach öffnet sich der **Setup Wizard** (PMW → Setup Wizard).

**C4. Ergebnis kontrollieren** (im Setup Wizard):
- **Schritt 2 → Clip Set**: Das automatisch zugeordnete Clip Set anklicken und prüfen, ob *Idle*, *Walk* und *Run*
  sinnvolle Clips enthalten. Falsche Clips per Drag & Drop ersetzen und **Animator Controller bauen** erneut
  klicken.
- **Schritt 3 → Standard-Spielfigur**: Wunschfigur auswählen.
- **Schritt 9 → Projekt + Szene prüfen**: Alles mit rotem Symbol beheben. Ein Klick auf eine Meldung markiert das
  betroffene Objekt.

**C5. Szene speichern** (Strg+S).

> **Keine Synty-Pakete gefunden?** Dann liegen sie in Ordnern ohne „Polygon“ oder „Synty“ im Namen. In dem Fall im
> Setup Wizard bei Schritt 3–5 den jeweiligen Prefab-Ordner wählen und *importieren* klicken.
> Alternativ den Ordner im Project-Fenster auswählen → **PMW → Content → Charaktere aus Auswahl erstellen**.

---

## Teil D – Map-Feinschliff (nach Bedarf)

**D1. Weitere Spawn Points:** Scene View hinbewegen → **PMW → World → Spawn Point an Scene-View-Position**. Der
Haken *Is Player Start* markiert den Startpunkt.

**D2. Weitere Nav Areas** für Statisten in anderen Stadtteilen:
1. **PMW → World → Nav Area an Scene-View-Position**.
2. Im Inspector die *Size* anpassen.
3. **NavMesh backen**.

Mehrere Bereiche mit 300–600 m sind schneller zu backen als ein großer.

**D3. Collider gezielt ergänzen:** Den Map-Root (oder Teile davon) in der Hierarchy markieren → **PMW → World →
Collider ergänzen**. Ohne Auswahl wirkt der Befehl auf die ganze Szene.

**D4. Missions-Marker:** **PMW → World → Missions-Marker an Scene-View-Position**, dann die *Id* setzen (z. B.
`set_1`). Mit **Setup Wizard → Schritt 8** legst du eine Beispielmission inklusive Marker an.

**D5. Filmlooks:**
1. **PMW → World → Look-Volume anlegen**.
2. Am neuen Objekt *Add Component → Volume*, *Mode = Global*, *Profile → New*.
3. Effekte hinzufügen, z. B. Color Adjustments, Bloom oder Vignette.

**D6. Wetter:**
1. Ein Partikelsystem (z. B. Regen) als Kind von `[PMW_World]` anlegen.
2. Im `Environment Controller` → *Weathers* eintragen.

**D7. Interaktive Objekte:** An ein Map-Objekt *Add Component → Interactable* hängen und *Id* und *Prompt* setzen.
Optional *On Interact* belegen.

**D8. Kamera:** Die Szene braucht genau **eine** aktive Kamera mit Tag `MainCamera`. Fehlt sie, erzeugt PMW eine.
Zusätzliche Kameras der Map deaktivieren.

---

## Teil E – Tests (5 Minuten)

**E1.** *Window → General → Test Runner*.

**E2.** Tab **EditMode** → **Run All**. Erwartung: 25 grüne Tests.

**E3.** Tab **PlayMode** → **Run All**. Erwartung: 2 grüne Tests. Unity erzeugt dafür eine leere Testszene, deine Map
wird nicht verändert.

**E4.** Bei roten Tests: Den Test anklicken, die Meldung unten im Test Runner kopieren und mir schicken.

---

## Teil F – Starten

**F1.** Map-Szene geöffnet lassen → **Play**.

**F2.** Hauptmenü → Name eingeben → **Erstellen**. Danach weiter mit der 16-Punkte-Abnahme in
[3_PRUEFSCHRITTE.md](3_PRUEFSCHRITTE.md).

**F3. Build:**
1. *File → Build Profiles* → **Windows** → Szene ist bereits eingetragen → **Build**.
2. Für MP4-Export im Build: `ffmpeg.exe` nach `Assets/StreamingAssets/ffmpeg/` legen (siehe [4_EXPORT.md](4_EXPORT.md)).

---

## Häufige Probleme

| Symptom | Ursache | Lösung |
|---|---|---|
| Kein Menü **PMW** | Kompilierfehler oder Input System fehlt | Console prüfen; **PMW → Installer** |
| Figur fällt durch den Boden | Map ohne Collider an dieser Stelle | D3, dann Wizard Schritt 9 |
| Figur in T-Pose | Clip Set leer / falsche Clips / Rig nicht Humanoid | C4; im Clip Set Humanoid-Clips verwenden |
| Figur bewegt sich, Animation „rutscht“ | Walk/Run-Schwellen passen nicht zu den Clips | Clip Set → *Walk Speed* / *Run Speed* anpassen, Controller neu bauen |
| Animation friert nach einem Zyklus ein | Clip nicht auf Loop gestellt | Clip-FBX → Animation → *Loop Time* (Wizard Schritt 9 meldet das) |
| Statisten stehen still | Keine gebackene Nav Area am Spawn | D2 |
| Hauptmenü-Kamera schaut ins Leere | Spawn Point weit weg von der Map-Mitte | `WorldRoot` → *Menu Orbit Center* setzen |
| Export ohne MP4 | ffmpeg nicht gefunden | [4_EXPORT.md](4_EXPORT.md) |

---

### Hinweis zur San-Andreas-Map
Die Map ist geistiges Eigentum von Rockstar Games. Für private Nutzung und Entwicklung ist das unkritisch; vor einem
öffentlichen Release bitte die Rechte klären. PMW funktioniert mit jeder Szene, die einen `WorldRoot` enthält.
