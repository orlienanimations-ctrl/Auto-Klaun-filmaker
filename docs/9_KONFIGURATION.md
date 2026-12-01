# 9 · Konfigurationsübersicht – alles ohne Programmieren einstellen

Alle Einstellungen sind **Assets oder Komponenten im Inspector**. Die wichtigsten Assets erreichst du über den
**Setup Wizard** (Knöpfe „… anzeigen“) oder im Project-Fenster unter `Assets/_Project/`.

| Was du ändern willst | Wo |
|---|---|
| Laufgeschwindigkeit einer Figur | `Data/Actors/Characters/CharacterDefinition_*` → Walk/Run Speed |
| Wie schnell Hunger & Co. sinken | `Data/Life/Needs/Need_*` → Decay Per Hour |
| Wie lange ein Spieltag dauert | `Data/Life/LifeSettings` → Hours Per Real Minute |
| Was eine Aktivität bewirkt und wie lange sie dauert | `Data/Life/Activities/Activity_*` |
| Tagesablauf | `Data/Life/Routine_Standard` (oder eigener pro Figur) |
| Welche Objekte interaktiv werden | `Data/Life/SmartObjectRules` |
| Interaktionsreichweite des Spielers | `[PMW]` → PlayerController → Interact Range (im Play-Modus) bzw. SmartObject → Interaction Range |
| Wie entschlossen oder sprunghaft NPCs sind | LifeSettings → KI-Entscheidungen |
| Tasten | im Spiel: Esc → Einstellungen → Tastenbelegung |
| **Alles an einem Ort (v0.5)** | **PMW → Control Center** – jeder Bereich zeigt die zugehörigen Einstellungen direkt |
| Ablauf einer Interaktion (Tür, Kühlschrank, Schreiben …) | PMW → Interaktions-Editor |
| Startzustand eines Objekts (Tür zu, Kühlschrankinhalt …) | Objekt → Object State → Initial |
| Zubehör einer Figur | `CharacterDefinition_*` → Attachments (oder Control Center → Kleidung & Zubehör) |
| Tier-Tempo und -Bedürfnisse | `Data/Actors/Animals/AnimalDefinition_*` |
| Innenraum und Eintrittspunkt | `Data/Interiors/Interior_*` → Prefab, Entry Point Name |

---

## PMWSettings (`Assets/_Project/Resources/PMWSettings`)
| Feld | Wirkung |
|---|---|
| Actors | Katalog aller Figuren, Fahrzeuge und Tiere (vom Import gefüllt) |
| Default Player | Figur, mit der eine neue Produktion startet |
| Character Controller | Animator Controller (vom Wizard erzeugt) |
| Extras Count / Extras Radius | Anzahl der Statisten und der Bereich um den Spawn, in dem sie erscheinen |
| Extras Pool | Welche Figuren als Statisten erscheinen (leer = alle) |
| **Life** | Leben-Einstellungen (siehe unten). Leer = eingebaute Standardwerte |
| Switch Includes Extras | Auch zu Statisten wechseln können (C/X) |
| **Interactions** (v0.5) | Interaktionen, die im Spiel über die Admin-Konsole (F2 → Welt) zugewiesen werden können |
| **Interiors** (v0.5) | Innenräume, die in der Admin-Konsole und mit `interior <id>` wählbar sind |
| Props, Audio, Environment, Missions, Menu Music Id | Inhalte |
| Recording Sample Rate | Aufnahme-Abtastrate (30 = flüssig, 60 = genauer, größere Dateien) |
| Auto Direct New Takes | Nach jeder Aufnahme automatisch Kameraschnitte erzeugen |
| Export Width/Height/Fps, Ffmpeg Path | Export-Standardwerte; ffmpeg-Pfad optional (auf dem Mac wird Homebrew automatisch gefunden) |

## LifeSettings (`Data/Life/LifeSettings`)
| Feld | Standard | Wirkung |
|---|---|---|
| Needs / Activities | 6 / 12 | Welche Bedürfnisse und Aktivitäten es gibt |
| Default Routine | Routine_Standard | Tagesablauf für alle, die keinen eigenen haben |
| Rules | SmartObjectRules | Namensregeln für automatische Interaktionsobjekte |
| Hours Per Real Minute | 2 | Spielstunden pro echter Minute im Spielmodus (2 → ein Tag = 12 Minuten). Im Regiemodus steht die Zeit |
| Player Needs Decay | an | Auch die gesteuerte Figur bekommt Hunger usw. |
| Reconsider Seconds | 4 | Wie oft eine laufende Tätigkeit auf kritische Bedürfnisse geprüft wird |
| Switch Margin | 0,25 | Wie viel besser eine Alternative sein muss, damit die KI wechselt. Höher = beständiger |
| Distance Penalty Per 100m | 0,6 | Höher = NPCs bevorzugen nahe Ziele stärker |
| Max Search Radius | 80 m | Wie weit NPCs nach Objekten suchen |
| Idle Threshold | 0,08 | Unter diesem Wert bummeln NPCs statt gezielt zu handeln |
| Randomness | 0,06 | Zufallsanteil, damit sich nicht alle gleich verhalten |
| Blocked Object Cooldown | 60 s | So lange wird ein unerreichbares Objekt gemieden |
| Pause Between | 0,5–2 s | Kurze Pause zwischen zwei Tätigkeiten |
| Social Radius | 15 m | Entfernung, in der Gesprächspartner gesucht werden |
| Accept Conversation Below | 85 | Ein NPC lehnt Gespräche ab, wenn sein Sozial-Wert darüber liegt |
| Stroll Distance | 8–25 m | Länge von Spaziergängen |
| Home Radius | 20 m | „In der Nähe des Zuhauses bleiben“ (z. B. nachts) |
| Auto Tag Scene Objects / Placed Props | an | Map-Objekte und platzierte Requisiten automatisch interaktiv machen (nur zur Laufzeit) |
| Max Auto Tagged | 3000 | Obergrenze (Performance bei großen Maps) |

## Bedürfnis (`Need_*`)
| Feld | Wirkung |
|---|---|
| Id | Kennung, auf die sich Aktivitäten beziehen (nicht ändern, wenn schon benutzt) |
| Display Name, Color | Anzeige im HUD |
| Decay Per Hour | Verlust pro **Spielstunde** (Skala 0–100) |
| Start Range | Zufälliger Startwert neuer Figuren |
| Critical Below | Darunter unterbrechen NPCs andere Tätigkeiten, und der Balken wird rot |
| Weight | Wichtigkeit gegenüber anderen Bedürfnissen |
| Urgency (Kurve) | Wie dringend sich ein Wert anfühlt (x = Wert 0–100, y = Dringlichkeit 0–1) |

## Aktivität (`Activity_*`)
| Feld | Wirkung |
|---|---|
| Menu Label | Text im Interaktionsmenü |
| Kind | *AtObject* (an einem Objekt), *Conversation*, *Stroll* (Spaziergang), *InPlace* |
| Animation | Sit, Lie, Eat, Drink, Talk, Use, Relax, Wash → Clip aus dem Clip Set |
| Duration | Dauer in Sekunden (zufällig zwischen x und y) |
| Player Until Cancelled | Für den Spieler läuft die Aktivität, bis er sich bewegt (Sitzen, Schlafen, Fernsehen) |
| Effects | Bedürfnis-Id + Menge über die ganze Dauer, z. B. hunger +60 |
| Tags | Stichworte für Tagesabläufe (food, drink, sleep, rest, social, hygiene, fun, outside) |
| Allow Player / Allow NPC | Wer die Aktivität nutzen darf |
| Hours | Nur zu dieser Uhrzeit (0–24 = immer; 22–6 geht über Mitternacht) |
| Align To Slot | An: Figur gleitet exakt auf den Platz (Sitzen/Liegen). Aus: bleibt davor stehen (Kühlschrank) |
| Run | Zum Ziel rennen |

**Neue Aktivität anlegen:**
1. *Assets → Create → PMW → Leben → Aktivität*.
2. Felder ausfüllen.
3. In LifeSettings → Activities eintragen.
4. In einer Regel oder an einem SmartObject anbieten.

## Tagesablauf (`Routine_*`)
Liste von Blöcken: *Label*, *From/To Hour*, *Preferred Tags*, *Bonus* (0–1,5), *Stay Near Home*.

Beispiel „Nachtruhe 23–7, sleep, 0,8, in der Nähe bleiben“: Nachts wird Schlafen stark bevorzugt, und NPCs suchen nur
Objekte nahe ihrem Zuhause.

Eigener Tagesablauf pro Figur: Figur im Play-Modus auswählen → Komponente **CharacterLife** → *Routine*. Für
dauerhaft eigene Abläufe pro Charaktertyp bitte melden, das ist ein kleiner Zusatz.

## Smart-Object-Regeln (`SmartObjectRules`)
| Feld | Wirkung |
|---|---|
| Keywords | Objekt passt, wenn sein **Name** eines der Wörter enthält (z. B. chair, bench, bed, fridge) |
| Exclude | Ausnahmen (z. B. lod1) |
| Activities | Was man dort tun kann |
| Layout | Seat, Bench (mehrere Plätze), Bed, Front (davor stehen), Around (Tisch) |
| Front Distance | Abstand des Stehplatzes (Fernseher: 2,2 m) |

> Tipp für die GTA-Map: Mit **PMW → Leben → Interaktionsobjekte in Szene finden (Vorschau)** siehst du, was erkannt
> wird. Fehlen Objekte, trage das Namensstück aus der Hierarchy als Keyword ein.

## SmartObject (Komponente) und SmartObjectSlot
| Feld | Wirkung |
|---|---|
| Activities | Angebotene Aktivitäten |
| Interaction Range | Ab dieser Entfernung erscheint das Objekt beim Spieler im Menü |
| Auto Layout / Auto Front Distance | Platzanordnung, falls keine Slots als Kinder existieren |
| On Activity Started / Finished | UnityEvents, z. B. Licht an, Sound abspielen (bekommen die Aktivitäts-Id) |
| Slot → Only For | Platz nur für bestimmte Aktivitäten |
| Slot → Approach Offset | Anlaufpunkt relativ zum Platz (grüner Punkt) |

![SmartObject](img/smart_object.svg)

## CharacterNavigator (an jeder Figur, automatisch)
| Feld | Standard | Wirkung |
|---|---|---|
| Stopping Distance | 0,3 m | Ab wann ein Ziel als erreicht gilt |
| Stuck Seconds | 2 s | Zeit ohne Fortschritt bis zur Neuplanung |
| Max Repaths | 3 | Neuplanungen, bevor ein Weg als blockiert gilt |
| Sample Radius | 2 m | Wie weit Ziele auf das NavMesh „gezogen“ werden |

Das Ausweichen anderer Figuren erledigt der NavMeshAgent (*High Quality Obstacle Avoidance*). Den Agentenradius
stellst du unter *Window → AI → Navigation → Agents* ein; danach die Nav Areas neu backen.

## CharacterDefinition / VehicleDefinition
| Charakter | Fahrzeug |
|---|---|
| Model Prefab, Avatar Override, Controller Override | Model Prefab |
| Height, Radius (Kapsel) | Mass, Max Speed, Reverse Speed, Acceleration, Brake |
| Walk Speed, Run Speed, Jump Height | Steer Degrees Per Second, Grip, Spin Wheels |
| Required Unlock | Driver Seat, Exit Point, Camera Distance/Height, Required Unlock |

## NavArea, SpawnPoint, WorldRoot, EnvironmentController
| Komponente | Wichtige Felder |
|---|---|
| NavArea | Size, Use Colliders, Included Layers → **NavMesh backen** |
| SpawnPoint | Is Player Start |
| WorldRoot | Menu Orbit Center/Radius/Height/Speed, Kill Height |
| EnvironmentController | Hour (Startzeit), Looks, Weathers. *Hours Per Minute* wird im Spielmodus aus LifeSettings gesetzt |

## Tastenbelegung
Im Spiel: **Esc → Einstellungen → Tastenbelegung**.
- Jede Taste anklicken und neue Taste drücken (Esc bricht ab).
- **Konflikte** werden erkannt, wenn beide Aktionen gleichzeitig aktiv sein können (Spieler + Kamera + Allgemein,
  oder Regie + Allgemein). Dann kannst du *tauschen*, *beide behalten* oder *rückgängig* machen.
- „Speichern“ schreibt `pmw_input.json` in den Persistent-Data-Ordner, „Alles auf Standard“ stellt die Standardwerte
  wieder her.
- Maus- und Gamepad-Empfindlichkeit und Invert Y stehen unter „Allgemein“.

## v0.5 – neue Assets und Komponenten

### InteractionDefinition (`Data/Interactions/Interaction_*`)
| Feld | Wirkung |
|---|---|
| Id | Eindeutige Kennung (Vorlagen: door_open, door_close, door_lock, door_unlock, fridge_take, write_note, pet_animal) |
| Menu Label / Category / Description | Text im E-Menü, Gruppe im Editor, Beschreibung |
| Allow Player / Allow NPC | Wer die Interaktion benutzen darf |
| Show When Unavailable | Bei nicht erfüllter Voraussetzung ausgegraut zeigen (sonst ausblenden) |
| Player Can Cancel | Bewegen/Springen bricht ab |
| Effects | Bedürfnis-Wirkung am Ende (auch Grundlage der NPC-Entscheidung) |
| Tags | Stichworte für Tagesabläufe (z. B. food, fun) |
| Steps | Die Bausteine – im Interaktions-Editor bearbeiten |

### AnimalDefinition (`Data/Actors/Animals/AnimalDefinition_*`)
| Feld | Standard | Wirkung |
|---|---|---|
| Model Prefab / Controller | – | Modell und Animator (Float „Speed“ nötig) |
| Height / Radius | 0 = automatisch | Kollisionskapsel; automatisch aus den Modellmaßen |
| Walk / Run Speed | 1,2 / 4 m/s | Tempo |
| Need Ids | leer = hunger, thirst, energy | Welche Bedürfnisse das Tier hat |
| Tags / Required Unlock | – | Wie bei Figuren |

### InteriorDefinition (`Data/Interiors/Interior_*`)
| Feld | Standard | Wirkung |
|---|---|---|
| Id / Display Name | – | Kennung (`interior <id>`) und Anzeigename |
| Prefab | – | Der Innenraum |
| Entry Point Name | Eingang | Kindobjekt, an dem die Figur erscheint |
| Build Nav Mesh | an | Navigation beim Laden erzeugen |

### ModularKit (Raumbaukasten)
| Feld | Standard | Wirkung |
|---|---|---|
| Tile Size | 2,5 m | Kachelgröße der Teile |
| Floor / Ceiling / Wall / Wall Door / Wall Window | – | Modulare Teile |
| Wall Height | 3 m | Höhe der Decke |
| Pivot Centered | aus | an, wenn der Pivot der Teile in der Mitte liegt (sonst an der Ecke) |
| Wall Yaw Offset | 0° | Drehung, falls Wände anders ausgerichtet sind |

### Komponenten an Szenenobjekten
| Komponente | Felder |
|---|---|
| Object State | Id (leer = Hierarchy-Pfad), Initial (Startzustände) |
| State Visual | Rules: Key, Value, Target, Mode (Rotation/Position/Active/Scale), Vector, Active |
| State Text | zeigt Zustand „text“ (Position, Größe, Farbe, Zeilenlänge) |
| State Attach | Key (gehalten_von), Bone, Hand Position/Euler |
| State Visibility | Zustand „sichtbar“ = nein blendet aus |
| Building Entrance | Interior, Label, Return Point (optional), Range |
| Interior Exit | Label, Range |
| SmartObject | v0.5 zusätzlich: Interactions (Liste der Interaktionen) |
