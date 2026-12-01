# Testversion v0.4 – erster Import und erster Funktionstest

**Ziel:** Du testest den aktuellen Stand in Unity, **ohne dein Originalprojekt anzufassen**.
Getestet auf: Kompilierung gegen Unity 6.0 / 6.3 / 6.4 / 6.6. **Ausgeführt in Unity: noch nie.** Du bist der erste
Laufzeittest, deshalb ist jede Rückmeldung wertvoll.

---

## 1. Testkopie anlegen (macOS, 5 Minuten)

1. Unity und den Unity Hub schließen.
2. Im **Finder** deinen Projektordner auswählen → **Ablage → Duplizieren** (⌘D). Die Kopie umbenennen, z. B. in
   `MeinProjekt_PMW_Test`.
3. Im **Unity Hub** → **Projects** → **Add** → **Add project from disk** → die Kopie wählen.
4. Die Kopie öffnen. Prüfen, dass oben im Unity-Fenster der Name der Kopie steht.

> Alles Weitere passiert **nur in der Kopie**. Dein Original bleibt unverändert.

## 2. Testversion importieren

**Weg A – Paket (empfohlen):**
1. *Assets → Import Package → Custom Package …*
2. `Release/PMW_Testversion_v0.4.unitypackage` wählen.
3. **Import**. Alle Häkchen gesetzt lassen.

**Weg B – Ordner:** den Ordner `Assets/_Project` aus dem Repository **mit** den `.meta`-Dateien in den `Assets`-Ordner
der Kopie ziehen.

> Hast du früher schon eine ältere PMW-Version in **dieses** Projekt kopiert, lösche zuerst den alten Ordner
> `Assets/_Project`. Die neue Version bringt feste Unity-IDs (GUIDs) mit, damit spätere Updates Szenen und Assets
> nicht mehr kaputt machen.

**Danach:**
- Bei einem Dialog „Input System installieren“ oder „Active Input Handling umstellen“ jeweils bestätigen.
- Im Menü erscheint **PMW**.
- In der Console (*Window → General → Console*) stehen **keine roten Fehler**.

Benötigte Pakete:

| Paket | Status |
|---|---|
| **Input System** | Pflicht. In Unity-6-Vorlagen enthalten, sonst installiert PMW es auf Nachfrage |
| **Test Framework** | Nur für die automatischen Tests nötig, ebenfalls Standard |
| Weitere Pakete | Keine. Kein Cinemachine, kein AI Navigation, nichts Kostenpflichtiges |

## 3. Funktionstest 1 – Testszene (10 Minuten, unabhängig von der Map)

So trennst du PMW-Probleme von Map-Problemen.

1. **PMW → Komplett-Einrichtung (1 Klick)**.
   - Bei „Ist die geöffnete Szene deine Map?“ → **Nein, überspringen**. Die Map kommt in Test 2.
   - Synty-Figuren, Animationen und die Leben-Assets werden eingerichtet.
2. **PMW → Test → Testszene erstellen**. Es entsteht eine **neue, eigene Szene** `Assets/_Project/Scenes/Sandbox/PMW_Testszene.unity`:
   - Boden und Wände
   - Möbel (Stuhl, Sofa, Bett, Kühlschrank, Herd, Waschbecken, Fernseher, Bank) – Synty-Möbel, wenn vorhanden, sonst
     beschriftete Kisten
   - Spawn Point und gebackenes NavMesh
3. **Play** drücken → Hauptmenü → **Erstellen**.

| # | Was du tust | Was passieren soll | ✓ |
|---|---|---|---|
| T1 | Nichts | Du stehst am Spawn; oben rechts dein Name, die Uhrzeit und 6 Bedürfnis-Balken; 8 Statisten erscheinen | |
| T2 | 20 s zuschauen | Statisten laufen **gezielt** zu Möbeln (Stuhl, Kühlschrank …), weichen Wänden und einander aus, setzen sich, essen, trinken, sprechen miteinander | |
| T3 | Zum Stuhl laufen, ihn ansehen, **E** | Menü „Stuhl / Sessel“ mit *Hinsetzen*, *Entspannen* (+ Wirkung) | |
| T4 | **1** drücken | Figur läuft selbst zum Stuhl, dreht sich, setzt sich; Energie/Freizeit steigen | |
| T5 | **W** drücken | Figur steht auf, du steuerst wieder | |
| T6 | Kühlschrank → E → *Trinken* | Figur geht hin, trinkt, Durst-Balken steigt, danach wieder steuerbar | |
| T7 | Eine Figur ansehen → E → *Ansprechen* | Beide drehen sich zueinander und unterhalten sich | |
| T8 | **C** drücken | Du steuerst die nächste Figur; die vorherige handelt selbstständig weiter | |
| T9 | **N** drücken | Bedürfnis-Balken ein/aus | |
| T10 | **Esc → Einstellungen → Tastenbelegung** | Liste aller Aktionen; „Interagieren (Menü)“ anklicken, **F** drücken → neue Taste. Eine schon belegte Taste (z. B. **C**) zeigt den Konfliktdialog | |
| T11 | Speichern, Play stoppen, Play | Die geänderte Taste gilt noch (Datei `~/Library/Application Support/<Firma>/<Produkt>/pmw_input.json`) | |
| T12 | „Alles auf Standard“ | Standardbelegung wieder da | |
| T13 | **R** (Aufnahme), 10 s spielen, **R**, dann **Tab** | Regiemodus: Take auf der Zeitleiste, Leertaste spielt ab, Figuren wiederholen auch Sitzen/Trinken | |
| T14 | Im Regiemodus eine Figur anklicken | Inspektor zeigt Bedürfnis-Regler; Durst auf 5 ziehen → **Tab** zurück ins Spiel → die Figur geht trinken | |

## 4. Funktionstest 2 – deine GTA-SA-Map

1. Die Map-Szene öffnen und die Scene View auf eine Straße richten.
2. **PMW → Komplett-Einrichtung** → jetzt bei „Ist die geöffnete Szene deine Map?“ **Ja**. Collider und Nav Area
   nach Bedarf bestätigen. Diese Schritte ändern die Szene **nur nach Rückfrage**.
3. **PMW → Leben → Interaktionsobjekte in Szene finden (Vorschau)**. Die Konsole zeigt, wie viele Map-Objekte
   (Stühle, Bänke, Betten …) zur Laufzeit interaktiv werden.
4. **Play**, dann T1–T8 wiederholen.
   - Typische Map-Probleme: fehlende Collider, nicht gebackenes NavMesh, Objektnamen ohne Stichwort.
   - Lösung: **PMW → Projekt prüfen**. Jede Meldung enthält einen Lösungsschritt.

## 5. Automatische Tests

*Window → General → Test Runner*:

| Tab | Erwartet |
|---|---|
| **EditMode → Run All** | 35 grün |
| **PlayMode → Run All** | 5 grün (u. a. „Figur läuft um eine Wand“, „NPC mit Durst benutzt Kühlschrank“, „Spieler setzt sich und ist danach wieder steuerbar“) |

## 6. Was ich von dir zurück brauche

1. Unity-Version (*Unity → About Unity*).
2. Tabelle T1–T14 mit ✓/✗ und bei ✗ einen Satz, was stattdessen passiert ist.
3. Die erste rote Console-Meldung mit **komplettem Text** (Rechtsklick → *Copy*).
4. Ergebnis des Test Runners.
5. Ausgabe von **PMW → Projekt prüfen**.

---

## Stand der Funktionen (ehrlich)

| Bereich | Status |
|---|---|
| Bedürfnisse (6 Stück, Inspector-konfigurierbar), Verfall, Anzeige, Speichern | **implementiert** |
| NPC-Entscheidungen (Bedürfnis × Wirkung + Tagesablauf − Entfernung, Hysterese, Meiden blockierter Ziele) | **implementiert** |
| Navigation (NavMesh-Pfade, Ausweichen, Blockade-Erkennung, Neuplanung, kein Durchlaufen) | **implementiert** |
| Gespräche NPC↔NPC und Spieler→NPC | **implementiert** (ohne Ton/Untertitel) |
| Tagesabläufe (Blöcke mit bevorzugten Aktivitäten, „in der Nähe bleiben“) | **implementiert** |
| Interaktionsmenü (E) für Smart Objects, Fahrzeuge, Figuren | **implementiert** |
| Automatische Interaktionsobjekte per Namensregel (Map und Props) | **implementiert** (Treffer hängen von den Objektnamen deiner Map ab) |
| Türen | **teilweise**: Drehen um den Pivot; Regel standardmäßig aus, weil Map-Türen oft nicht einzeln sind |
| Tastenbelegung (alle Tastatur-/Mausaktionen, Konflikte, Speichern, Standard) | **implementiert**; Gamepad-Belegung fest |
| Charakterwechsel, autonomes Weiterhandeln, gemeinsame Welt für Spiel und Film | **implementiert** |
| Aufnahme/Wiedergabe der Aktivitäten im Film | **implementiert** (über Animator-Zustände) |
| Aktivitäts-Animationen | **abhängig von deinen Clips**: ohne passenden Clip steht die Figur nur am Platz |
| Gegenstände tragen/aufheben, Inventar | **fehlt** |
| „Zuhause“ als eigenes Objekt (Arbeitsplatz/Wohnung je NPC) | **teilweise**: Spawn-Position gilt als Zuhause |
| Fahrende NPC-Autos (Verkehr) | **fehlt** |
| Sprachausgabe / Sprechblasen bei Gesprächen | **fehlt** |
| Gamepad im Interaktionsmenü | **teilweise**: Öffnen/Schließen ja, Auswahl per Maus/Ziffern |
