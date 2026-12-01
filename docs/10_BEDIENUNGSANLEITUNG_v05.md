# 10 · Bedienungsanleitung v0.5 – Control Center, Admin-Konsole, Interaktions-Editor

Diese Anleitung beschreibt die Werkzeuge, die mit v0.5 dazugekommen sind. Alle Werkzeuge arbeiten auf derselben
Welt und denselben Darstellerdaten wie Spiel und Film. Es gibt kein zweites Projekt.

> **Prüfstand:** Alles in dieser Anleitung kompiliert gegen Unity 6.0, 6.3, 6.4 und 6.6. **In einem laufenden
> Unity-Editor wurde es noch nicht bedient.** Die Abnahme dafür steht in [TESTVERSION.md](TESTVERSION.md),
> Schritte T15–T24.

## Inhalt
1. [PMW Control Center (Unity-Editor)](#1-pmw-control-center)
2. [Content Manager mit Drag & Drop](#2-content-manager)
3. [Charaktere, Animationen, Kleidung & Zubehör](#3-charaktere-animationen-kleidung)
4. [GTA-Map, Gebäude und Innenräume](#4-gta-map-gebäude-und-innenräume)
5. [Interaktions-Editor (Bausteine)](#5-interaktions-editor)
6. [Die mitgelieferten Beispiele](#6-mitgelieferte-beispiele)
7. [Objektzustände – Spiel, Aufnahme, Film](#7-objektzustände)
8. [Tiere](#8-tiere)
9. [Admin-Konsole im Spiel (F2) und Befehle (F3)](#9-admin-konsole)
10. [Was noch nicht geht](#10-was-noch-nicht-geht)

---

## 1. PMW Control Center

**Öffnen:** Menü **PMW → Control Center**.

Links stehen die Bereiche, rechts die Einstellungen des gewählten Bereichs. Was du hier einstellst, wird in
`Assets/_Project` gespeichert. Deine Map-Szene wird nur verändert, wenn du dort ausdrücklich etwas anwendest,
zum Beispiel „Eingang setzen“ oder „Interaktion zuweisen“. Alle Szenenänderungen lassen sich mit Strg/Cmd+Z
rückgängig machen.

| Bereich | Wofür |
|---|---|
| **Übersicht** | Automatische Einrichtung mit einem Klick, Zähler für alle Inhalte, Prüfergebnis, Sprung zum Setup Wizard und zur Testszene |
| **Content Manager** | Alles per Drag & Drop hineinziehen; PMW erkennt die Art und legt die passenden Assets an ([Abschnitt 2](#2-content-manager)) |
| **Charaktere & Animationen** | Spielfigur zum Start, Animator; Charakterliste mit Inspector; Animations-Set mit Auto-Suche und „Animator neu bauen“ |
| **Kleidung & Zubehör** | Zubehör-Teile je Charakter (Prefab an einen Knochen); Prefabs hineinziehen |
| **NPC & Leben** | Statisten (Anzahl, Radius, Figurenpool); Leben-Einstellungen, Tagesablauf und Regeln direkt bearbeiten; Interaktionsobjekte in der Szene finden und anlegen |
| **GTA-Map & Navigation** | Szene vorbereiten, Spawnpunkte, Missions-Marker, Nav-Bereiche setzen und backen, Collider ergänzen, Zähler der Szenenobjekte |
| **Gebäude & Innenräume** | Innenräume anlegen (Prefab hineinziehen), Gebäudeeingänge an Map-Objekte hängen, **Raumbaukasten** |
| **Fahrzeuge** | Import per Drag & Drop, Fahrwerte, Sitz- und Ausstiegspunkt |
| **Tiere** | Import per Drag & Drop, Werte, Prüfung des Animators |
| **Interaktionen** | Vorlagen anlegen, Interaktions-Editor öffnen, Interaktion durch Hineinziehen von Hierarchy-Objekten zuweisen |
| **Filmstudio & Kamera** | Aufnahme-Abtastrate, Auto-Regie, Export-Auflösung und -Bildrate, ffmpeg, Umgebung, Musik, Speicherort |
| **Prüfung & Konfiguration** | Alle Prüfergebnisse mit Lösungsschritt und „Zeigen“-Knopf; darunter sämtliche PMWSettings |

**Automatische Einrichtung** (Übersicht → großer Knopf, oder PMW → Komplett-Einrichtung):
1. Synty-Inhalte finden: Charaktere, Fahrzeuge, Tiere und Requisiten.
2. Assets anlegen und die Humanoid-Rigs reparieren.
3. Animator bauen.
4. Leben-Assets anlegen.
5. Interaktions-Vorlagen anlegen.

Die Szene wird dabei nur nach Rückfrage verändert.

## 2. Content Manager

1. Control Center → **Content Manager**.
2. Hineinziehen, was übernommen werden soll:
   - Aus dem **Project-Fenster**: Prefabs, ganze Ordner (alle Prefabs, Animationen und Sounds darin), AnimationClips (auch aus FBX-Dateien) und AudioClips.
   - Aus der **Hierarchy**: Objekte deiner Map, zum Beispiel eine Tür, einen Kühlschrank, einen Hauseingang oder eine Stelle für einen Spawnpunkt.
   - Alternativ alles markieren und „Aktuelle Auswahl hinzufügen“ klicken.
3. In jeder Zeile steht die vorgeschlagene Art. Stimmt sie nicht, wähle im Aufklappmenü eine andere:

| Art | Woher | Ergebnis |
|---|---|---|
| Charakter | Prefab | CharacterDefinition, Humanoid-Rig repariert, im Katalog |
| Fahrzeug | Prefab | VehicleDefinition im Katalog |
| Tier | Prefab | AnimalDefinition (Controller wird aus dem Prefab übernommen) |
| Requisite | Prefab | PropDefinition (im Regiemodus und mit `prop` platzierbar) |
| Audio | AudioClip | in der Audio-Bibliothek |
| Animation | AnimationClip | in das gewählte Feld des Animations-Sets (Idle, Walk, Sit, Eat …), danach wird der Animator neu gebaut |
| Innenraum | Prefab | InteriorDefinition |
| Interaktionsobjekt | Hierarchy | bekommt die oben gewählte Interaktion; ohne Auswahl wird es über die Leben-Regeln eingerichtet (Name → Aktivität) |
| Gebäudeeingang | Hierarchy | Komponente *Building Entrance* mit dem oben gewählten Innenraum |
| Spawnpunkt | Hierarchy | Komponente *Spawn Point* |
| Ignorieren | – | wird übersprungen |

4. Passt eine Art nicht zur Quelle, zeigt die Zeile eine gelbe Warnung, zum Beispiel „Gebäudeeingang“ bei einem Prefab. Solche Zeilen werden nicht übernommen.
5. **Alles übernehmen** klicken. Unten erscheint eine Zusammenfassung, etwa „3 Charaktere, 12 Animationen …“; dieselbe Meldung steht in der Konsole.

**Wie die Art erkannt wird:**
- Objekt aus der Hierarchy → Interaktionsobjekt.
- Prefab mit SkinnedMeshRenderer und einem Tierwort im Namen oder Pfad (dog, cat, horse, hund …) → Tier.
- `SM_Chr_…`, `Characters/` oder ein anderes Prefab mit SkinnedMeshRenderer → Charakter.
- `SM_Veh_…`, `Vehicles/`, car, truck oder bike → Fahrzeug.
- interior oder room → Innenraum.
- Alle übrigen Prefabs → Requisite.
- Bei Animationen wird das Feld aus dem Namen erraten (walk, run, sit, eat …). Was nicht passt, landet in „Emote1“.

## 3. Charaktere, Animationen, Kleidung

**Charaktere & Animationen**
- **Spielfigur zum Start** und **Animator Controller** stehen ganz oben.
- Charakter-Prefabs in die Fläche ziehen = Import.
- Einen Charakter anklicken, um seinen vollständigen Inspector anzuzeigen: Größe, Tempo, Sprunghöhe, Freischaltung und Zubehör.
- **Animations-Set:** Clips in die Felder ziehen, oder „Leere Felder automatisch suchen“ nutzen. Danach **Animator neu bauen**. Der neue Controller wird automatisch als Standard eingetragen.

**Kleidung & Zubehör**
1. Charakter wählen.
2. „Knochen für neue Teile“ wählen, zum Beispiel Head für einen Hut oder Spine für einen Rucksack.
3. Zubehör-Prefabs in die Fläche ziehen.
4. Für jedes Teil die Felder einstellen: *Name*, *Bone*, *Position/Euler/Scale* (Feinjustierung) und *DefaultOn* (beim Erzeugen sichtbar).
5. Im Spiel: **F2 → Charakter**. Dort lassen sich die Teile ein- und ausschalten und das Modell tauschen.
6. Der Zustand wird im Spielstand gespeichert.
7. Synty-Outfits, die als eigene Modelle vorliegen, als eigene Charaktere importieren und im Charakter-Editor mit *Modell tauschen* wechseln.

## 4. GTA-Map, Gebäude und Innenräume

**Map vorbereiten:** Bereich **GTA-Map & Navigation**.
1. Map-Szene öffnen.
2. **Aktuelle Szene vorbereiten**. Es wird nur ein `PMW`-Objekt hinzugefügt.
3. Die Scene View an die gewünschte Stelle bewegen und dort Spawnpunkt, Nav-Bereich oder Missions-Marker setzen.
4. **Alle Nav-Bereiche backen**.

**Innenräume:** Innenräume werden beim Betreten weit abseits der Map geladen, bei Position (15000, 0, 15000), und bekommen dort eine eigene Navigation. Die Map selbst bleibt unverändert.

*Weg A – fertiges Prefab* (zum Beispiel ein Synty-Interior):
1. Bereich **Gebäude & Innenräume** öffnen und das Prefab in die Fläche ziehen. Es entsteht eine InteriorDefinition.
2. Im Prefab ein leeres Kindobjekt **„Eingang“** anlegen. Dort erscheint die Figur, mit Blickrichtung = blaue Achse.
3. An die Tür des Prefabs ein Objekt mit der Komponente **Interior Exit** setzen. Das ist der Menüpunkt „Verlassen“.
4. In der Map die Haustür oder das Gebäude in der Hierarchy anklicken und **„Ausgewähltes Map-Objekt wird Eingang zu diesem Innenraum“** klicken.

*Weg B – Raumbaukasten:*
1. **Neuen Bausatz anlegen**. Darin Boden, Decke, Wand, Wand mit Tür und Wand mit Fenster setzen (modulare Synty-Teile). Dazu kommen Kachelgröße und Wandhöhe, sowie *Pivot Centered* und *Wall Yaw Offset*, falls die Teile anders ausgerichtet sind.
2. Name, Breite und Tiefe in Kacheln wählen.
3. Pro Wandseite eine Buchstabenfolge eingeben: **W** Wand, **D** Tür, **F** Fenster, **-** offen. Beispiel: Süd `WDWW` = Tür in der zweiten Kachel.
4. **Raum in der Szene bauen**. Der Raum entsteht an der Scene-View-Mitte, mit Eingang und Ausgang an der ersten Südtür.
5. Möbel hineinstellen und Interaktionen zuweisen (siehe unten).
6. **Als Innenraum speichern**. Das erzeugt ein Prefab und eine InteriorDefinition in `Assets/_Project/Data/Interiors`. Den Raum in der Szene danach löschen.
7. Eingang an der Map setzen wie bei Weg A, Schritt 4.

**Im Spiel:**
- Vor dem Eingang **E → Betreten**.
- Drinnen an der Tür **E → Verlassen**. Die Figur steht wieder vor dem Eingang.
- NPCs bleiben in der Map.
- Admins können mit `interior <id>` direkt hineinspringen.

## 5. Interaktions-Editor

**Öffnen:** **PMW → Interaktions-Editor**, oder im Control Center → Interaktionen → *Bearbeiten*.

![Aufbau Interaktions-Editor](img/interaktions_editor.svg)

| Spalte | Inhalt |
|---|---|
| **Links** | Alle Interaktionen, gruppiert. *Neu* legt eine leere an, *Duplizieren* kopiert die gewählte, zum Beispiel „Tür öffnen“ → „Tor öffnen“ |
| **Mitte** | Kopfdaten (Text im Menü, Gruppe, für Spieler/NPCs, ausgegraut zeigen, abbrechbar, Bedürfnis-Effekte, Stichworte für Tagesabläufe) und der **Ablauf**: die Bausteine von oben nach unten. Am Griff links **ziehen = umsortieren**; mit **–** entfernen |
| **Rechts oben** | **Bausteinpalette**, farbig nach Kategorie. **Klick** fügt hinter dem markierten Baustein ein; **ziehen** in den Ablauf geht ebenfalls |
| **Rechts unten** | Einstellungen des markierten Bausteins, inklusive *Nur wenn* (Bedingung) und *Notiz* |

**Bausteine:**

| Kategorie | Bausteine |
|---|---|
| Voraussetzung (Auslöser-Bedingung) | Zustand prüfen · Gegenstand im Inventar |
| Bewegung (Bewegungsziel + Charakterbewegung) | Zum Platz gehen (optional exakt ausrichten) · Zum Objekt drehen · Zurücktreten/Aufstehen |
| Animation | Animation abspielen (Sitzen, Essen, Benutzen …; Dauer oder „läuft weiter“) · Animation beenden · Warten |
| Objektaktion | In die Hand nehmen · Ablegen · Zeigen/Verstecken · Ton abspielen |
| Eingabe (Spielereingabe) | Texteingabe · Auswahl (feste Liste oder aus einem Zustand, z. B. Kühlschrankinhalt) |
| Zustand (Zustandsänderung) | Zustand setzen · Liste ändern (hinzufügen/entfernen) · Bedürfnis ändern |
| Ergebnis | Gegenstand geben (Inventar) · Meldung anzeigen |
| Abschluss | Beenden (Effekte anwenden) |

- **Auslöser:** Interaktionen starten über das E-Menü des Spielers, oder durch die NPC-Entscheidungslogik (wenn *NPCs* an ist und Bedürfnis-Effekte oder Stichworte passen). Die Admin-Konsole startet keine Interaktionen, kann aber mit `state` dieselben Zustände direkt setzen.
- **Ziel des Bausteins:** *Objekt* ist das Objekt mit der Interaktion. *KindObjekt* ist ein Kindobjekt mit dem eingetragenen Namen, zum Beispiel „Zettel“. *Figur* ist die handelnde Figur; ihr Zustand liegt unter `actor:<id>`.
- **Variablen** in Texten und Werten:
  - `{text}`, `{auswahl}` – oder welcher Name im Eingabe-Baustein eingetragen ist
  - `{figur}` – Name der Figur
  - `{objekt}` – Name des Objekts
- **Nur wenn:** Jeder Baustein kann übersprungen werden, wenn eine Bedingung nicht erfüllt ist. Mögliche Vergleiche: Gleich, Ungleich, Enthält, Leer, NichtLeer.
- **Voraussetzungen am Anfang** werden schon im Menü geprüft. Ist eine nicht erfüllt, erscheint der Eintrag ausgegraut mit Grund, etwa „Die Tür ist abgeschlossen.“, oder er wird ausgeblendet.
- **Abbrechen:** Bewegen oder Springen bricht eine laufende Interaktion ab, sofern *Abbrechbar* an ist. Gehaltene Gegenstände werden dann abgelegt und der Platz freigegeben.
- **Vorlagen wiederverwenden:** Eine Interaktion ist ein Asset und kann beliebig vielen Objekten zugewiesen werden. Viele Figuren können dieselbe Vorlage gleichzeitig benutzen, denn jeder Lauf arbeitet auf einer eigenen Kopie.

**Zuweisen:**
- Objekte in der Hierarchy markieren und **„Auf Auswahl in der Szene anwenden“** klicken.
- Oder Control Center → Interaktionen: Vorlage anklicken und Objekte aus der Hierarchy in die Fläche ziehen.
- Im Spiel: F2 → Welt → *Interaktion zuweisen* (nächstes Objekt). Das gilt nur für diese Sitzung.

**Eigene Bausteine (für Programmierer):** eine `[Serializable]`-Klasse, die von `InteractionStep` erbt. Die Palette listet sie automatisch.

## 6. Mitgelieferte Beispiele

**Anlegen:** Control Center → Interaktionen → *Mitgelieferte Vorlagen anlegen*, oder **PMW → Interaktionen → Vorlagen anlegen**.

Beim Zuweisen wird das Objekt automatisch ausgestattet:

| Vorlage | Ablauf | Was beim Zuweisen eingerichtet wird |
|---|---|---|
| **Türen**: öffnen, schließen, abschließen, aufschließen | Voraussetzung (Zustand `tuer`) → hingehen → Benutzen-Animation → `tuer = offen / geschlossen / abgeschlossen` | Zustand `tuer = geschlossen`. Drehung um 95° bei „offen“; der **Pivot der Tür muss am Scharnier liegen**. Alle vier Interaktionen auf einmal |
| **Kühlschrank** „Etwas nehmen“ | Inhalt nicht leer → hingehen → Tür auf → **Auswahl aus dem Inhalt** → aus der Liste entfernen → ins Inventar → Tür zu → Meldung; Hunger +30 | Zustände `tuer`, `inhalt = Apfel;Sandwich;Wasser;Joghurt;Saft`. Ein Kindobjekt mit „door“/„tür“ im Namen schwingt auf |
| **Stift & Zettel** „Etwas aufschreiben“ | Hingehen und ausrichten → hinsetzen → **Stift in die rechte Hand** → **Texteingabe** → Text auf den **Zettel** → Stift ablegen → aufstehen | Legt „Zettel“ (mit 3D-Text) und „Stift“ auf die Tischplatte, falls sie fehlen. Eigene Modelle gehen auch: Kindobjekte einfach so benennen |
| **Streicheln** (Tiere) | Zum Tier drehen → Benutzen-Animation → Spaß +10, Sozial +6 | automatisch an jedem Tier |

**Fahrzeuge:** Bei Fahrzeugen bietet das E-Menü *Einsteigen*, *Abschließen* und *Aufschließen*. Ein verriegeltes Fahrzeug zeigt *Einsteigen* ausgegraut. Zustand: `verriegelt` am Objekt `veh:<id>`. *Aussteigen* geht wie bisher mit E.

## 7. Objektzustände

Jedes Objekt mit der Komponente **Object State** hat benannte Zustände, zum Beispiel `tuer = offen`,
`inhalt = Apfel;Milch`, `text = Einkaufsliste`, `verriegelt = ja` oder `besetzt = Anna`.

**Startzustände:** im Inspector unter *Initial*. Die *Id* ist leer = automatisch aus dem Hierarchy-Pfad. Für Objekte, deren Pfad sich ändern kann, eine feste Id eintragen.

**Sichtbare Wirkung über Komponenten:**

| Komponente | Wirkung |
|---|---|
| **State Visual** | Regel „wenn `Key = Value`, dann Drehung/Position/Größe/aktiv von *Target*“. Weich animiert; im Film sofort gesetzt |
| **State Text** | zeigt den Zustand `text` als 3D-Schrift |
| **State Attach** | hängt das Objekt an die Hand der Figur, deren Id in `gehalten_von` steht |
| **State Visibility** | `sichtbar = nein` blendet das Objekt aus |

**Aufnahme & Film:**
- Beim Start einer Aufnahme wird der Zustand **aller** Objekte gespeichert. Danach wird jede Änderung mit Zeitpunkt aufgezeichnet.
- Im Film-Editor werden die Zustände beim Abspielen und Scrubben exakt an der Zeitposition gesetzt. Die Tür ist zu, geht bei 0:04 auf, der Zettel zeigt ab 0:12 den Text.
- Liegen mehrere Takes übereinander, gewinnt bei gleichen Schlüsseln der später beginnende Clip.

**Speichern:** Alle Objektzustände, angelegtes Zubehör und geladene Innenräume stehen im Spielstand der Produktion.

## 8. Tiere

- **Eigene Darstellerart:** Tiere sind weder Charakter noch Fahrzeug.
- **Import:** Control Center → Tiere, oder per Content Manager.
- **Animator:** braucht einen **Float-Parameter „Speed“** (Meter pro Sekunde). Die Prüfung meldet, wenn er fehlt.
- **Bedürfnisse:** Hunger, Durst und Energie, oder eigene Ids im Feld *NeedIds*.
- **Aktivitäten:**
  - „Fressen“ an Objekten namens *Futternapf*, *Napf*, *bowl* oder *trough*.
  - „Ausruhen“.
  - Spazieren (Aktivitäten mit *AnimalsOnly* oder *AllowAnimals*).
- **Navigation:** wie Figuren – NavMesh, Ausweichen und Blockade-Erkennung.
- **Streicheln:** vor dem Tier E → Streicheln. Ein Tier selbst zu steuern ist nicht möglich (siehe Abschnitt 10).
- **Film:** Tiere werden wie Figuren aufgenommen und im Film abgespielt.
- **Spawnen:** `animal <id> [anzahl]` oder F2 → Spawnen.

## 9. Admin-Konsole

**F2** öffnet die Admin-Konsole, **F3** direkt die Befehlszeile. Beide Tasten sind änderbar: Esc → Einstellungen → Tastenbelegung.

| Reiter | Inhalt |
|---|---|
| **Modus** | Spielmodus, Film-Editor, Aufnahme starten/stoppen, Charakter-Editor, Speichern, Hauptmenü |
| **Admin** | **Flugmodus** (Leertaste hoch, linke Strg runter), Laufgeschwindigkeit, Spielgeschwindigkeit, Uhrzeit, Teleport zum Spawn, Bedürfnisse auffüllen, Lebenssimulation pausieren |
| **Spawnen** | Figuren, Fahrzeuge, Tiere und Requisiten vor der Kamera erzeugen; nächste Figur entfernen; alle per Admin erzeugten entfernen; Figur wechseln |
| **Charakter** | Modell tauschen, Zubehör an/aus, Tempo, Bedürfnisse, Inventar der gesteuerten Figur |
| **Welt** | Wetter/Look, Innenräume betreten, **Zustände des nächsten Objekts** ansehen und ändern, Interaktion zuweisen |
| **Befehle** | Befehlszeile mit Verlauf |

**Befehle** (Groß-/Kleinschreibung egal; Text mit Leerzeichen in Anführungszeichen; `help <befehl>`):

```
spawn <figur-id> [anzahl]     vehicle <fahrzeug-id>       animal <tier-id> [anzahl]
prop <requisiten-id>          remove                      removeall
fly [an|aus]                  speed <faktor>              timescale <faktor>
time <stunde>                 weather <nr|klar>           tp spawn | tp <x> <y> <z>
needs [voll | <id> <wert>]    switch <name oder id>       mode <spiel|regie|menu>
record                        save                        ai [an|aus]
list <figuren|fahrzeuge|tiere|props|interaktionen|innenraeume|actors>
state <schluessel> [wert]     interior <id>               help
```

Beispiele:
- `state tuer offen` öffnet die nächste Tür.
- `state inhalt "Milch;Eier"` füllt den Kühlschrank.
- `list tiere` zeigt die Ids der Tiere.

**Erweitern (für Programmierer):** `PMWCommands.Register("name", "usage", "hilfe", args => "Antwort");` an beliebiger Stelle registrieren, zum Beispiel in einem eigenen `Awake`.

**Weltänderung zur Laufzeit:** Dafür ist der Regiemodus (Tab) zuständig. Dort werden Requisiten platziert, verschoben, gedreht und gelöscht und Licht und Looks eingestellt, gemeinsam mit den Zuständen aus der Admin-Konsole. Einen eigenen Laufzeit-Welteditor für Map-Geometrie gibt es nicht (siehe Abschnitt 10).

## 10. Was noch nicht geht

| Funktion | Stand |
|---|---|
| Laufzeit-Welteditor für Map-Geometrie (Wände/Gebäude im Spiel bauen) | ✗ – Requisiten und Zustände ja; Map-Geometrie nur im Unity-Editor |
| Interaktionen im Spiel **bearbeiten** | ✗ – nur zuweisen; bearbeiten im Unity-Editor |
| Gegenstände aus dem Inventar wieder ablegen oder benutzen | ◐ – Inventar ist ein Zustand (`inventar`) und prüfbar; ein Ablegen-Baustein fehlt |
| NPCs betreten selbstständig Innenräume | ✗ – NPCs bleiben in der Map |
| Mehrere Türen in einem Durchgang (Doppeltür als eine) | ◐ – jede Tür einzeln |
| Echte Kleidungswechsel an einem Synty-Mesh (Submeshes) | ✗ – Zubehör-Prefabs und Modelltausch ja |
| Tier-Animator aus Clips automatisch bauen | ✗ – Controller aus dem Tierpaket oder von Hand |
| Gamepad-Bedienung der Admin-Konsole | ✗ – Maus/Tastatur |
| Tiere selbst steuern | ✗ – Tiere handeln autonom; Spawnen, Entfernen, Streicheln ja |
