# 7 · Funktionsliste mit Prüfstatus

## Was die Spalten bedeuten

| Spalte | Bedeutung |
|---|---|
| **K** – gegen Unity 6 kompiliert | Der Code kompiliert gegen die echten Assemblies von Unity 6000.0 / 6.3 / 6.4 / 6.6 und das echte Input System, im Editor- und Player-Durchlauf, ohne Fehler und Warnungen ([Bericht](8_UNITY6_KOMPATIBILITAET.md)). **Gilt für alle Funktionen.** |
| **A** – außerhalb Unity ausgeführt | Die Logik wurde durch automatische Tests tatsächlich ausgeführt (.NET 8 mit Unity-6-Engine-Bibliotheken, ohne Unity-Editor). 19 von 25 EditMode-Tests. |
| **U** – in Unity getestet | **Bei keiner Funktion der Fall.** Es lief kein Unity-Editor. Das passiert erst bei dir (Tests + Abnahme). |
| Unity-Test | Automatischer Test, der in Unity laufen muss: EM = EditMode, PM = PlayMode |
| Abnahme | Punkt der manuellen Abnahme in [3_PRUEFSCHRITTE.md](3_PRUEFSCHRITTE.md) |

Status: ✅ ja · — nein

---

## Core
| Funktion | K | A | U | Unity-Test | Abnahme |
|---|---|---|---|---|---|
| Service-Registry | ✅ | ✅ | — | EM | – |
| Typisierter EventBus (inkl. Abmelden während eines Events) | ✅ | ✅ | — | EM | – |
| Ids / Dateinamen bereinigen | ✅ | ✅ | — | EM | – |
| Steuerung im Code (Tastatur/Maus + Gamepad, Input System) | ✅ | — | — | – | B3 |
| Kamera-Rig: eine Main Camera, Quellen mit Priorität, Überblendung | ✅ | — | — | – | B3, B7, B9 |
| Atomares Speichern von Dateien | ✅ | — | — | – | B14 |

## World
| Funktion | K | A | U | Unity-Test | Abnahme |
|---|---|---|---|---|---|
| WorldRoot: automatischer Start in jeder Map-Szene | ✅ | — | — | PM | B1 |
| Spawn Points | ✅ | — | — | PM | B2 |
| Nav Areas: NavMesh backen ohne AI-Navigation-Paket | ✅ | — | — | – | Statisten in B2 |
| Tageszeit (Sonne, Farbe, Intensität), Looks (Volumes), Wetter | ✅ | — | — | – | B13 |
| Requisiten: Katalog, platzieren, speichern, laden | ✅ | — | — | – | B12, B14 |

## Actors
| Funktion | K | A | U | Unity-Test | Abnahme |
|---|---|---|---|---|---|
| Figuren zur Laufzeit aus Synty-Prefabs bauen (Collider, Motor, Animator) | ✅ | — | — | PM (Ersatzmodell) | B2 |
| Charakter-Motor: laufen, rennen, springen, Schwerkraft | ✅ | — | — | PM | B3 |
| Animator-Brücke (Parameter, Emotes, Sitzen) | ✅ | — | — | – | B3, B4 |
| Austauschbare Steuerung: Spieler / KI / Wiedergabe / eingefroren | ✅ | — | — | PM | B7, B8 |
| KI-Statisten (Wegfindung ohne NavMeshAgent) | ✅ | — | — | – | B2 |
| Fahrzeuge: Arcade-Physik, Ein-/Aussteigen, Räder, Aufrichten | ✅ | — | — | – | B5 |

## Recording
| Funktion | K | A | U | Unity-Test | Abnahme |
|---|---|---|---|---|---|
| Aufnahme mit 30 Hz (Position, Rotation, Animator-Zustand, Sichtbarkeit, Sitzen) | ✅ | — | — | PM | B6 |
| Aktionen mitschneiden (Emote, Interaktion, Fahrzeug) | ✅ | — | — | – | B6 |
| Binärformat `.take`: Schreiben/Lesen | ✅ | — | — | EM | B14 |
| Binärformat: ungültige Dateien abweisen | ✅ | ✅ | — | EM | – |
| Wiedergabe mit Interpolation, Zustandswechsel | ✅ | — | — | EM, PM | B8 |
| Fehlende Actors beim Laden automatisch erzeugen | ✅ | — | — | – | B14 |

## Gameplay
| Funktion | K | A | U | Unity-Test | Abnahme |
|---|---|---|---|---|---|
| Spielersteuerung, 3rd-Person-Kamera mit Kollision und Zoom | ✅ | — | — | – | B3 |
| Interaktion (`Interactable`) | ✅ | — | — | – | – |
| Fahrzeuge betreten und verlassen | ✅ | — | — | – | B5 |
| Missionen über Spiel- **und** Film-Ereignisse, Freischaltungen | ✅ | — | — | EM | B16 |
| Missions-Marker mit Leuchtsäule | ✅ | — | — | – | B16 |
| Rücksetzen beim Fall unter die Map | ✅ | — | — | – | – |

## Film
| Funktion | K | A | U | Unity-Test | Abnahme |
|---|---|---|---|---|---|
| Schnittdaten: Shot am Zeitpunkt, Schnitt einfügen, Shot entfernen | ✅ | ✅ | — | EM | B10 |
| Auf- und Abblenden | ✅ | ✅ | — | EM | B15 |
| Sequenzdauer (Takes, Shots, Ton) | ✅ | ✅ | — | EM | – |
| Auto-Regie: Planung (lückenlos, Mindest-/Maximallänge, Dialog → Nahaufnahme) | ✅ | ✅ | — | EM | B7 |
| Auto-Regie: Kameras anlegen und folgen lassen | ✅ | — | — | – | B7, B9 |
| Filmkameras: Brennweite (→ Bildwinkel), Folgen, Blickziel, Handkamera, Kamerafahrt | ✅ | Brennweite ✅ | — | EM | B10 |
| Sequenz-Player: Vorschau, Scrubben, Schleife, Ton-Vorschau | ✅ | — | — | – | B8, B9 |
| Ebenen-Aufnahme (alte Szene läuft, neue Figur wird dazu aufgenommen) | ✅ | — | — | – | B11 |
| Flugkamera, Auswahl, Greifen, Drehen, Höhe, Löschen, Fokus | ✅ | — | — | – | B10, B12 |

## Media
| Funktion | K | A | U | Unity-Test | Abnahme |
|---|---|---|---|---|---|
| Offline-Tonmischung (Versatz, Summe, Begrenzung, Umrechnung der Abtastrate) | ✅ | ✅ | — | EM | B15 |
| WAV-Export | ✅ | ✅ | — | EM | B15 |
| Audio-Bibliothek, Musik, Einzelsounds, Cue-Vorschau | ✅ | — | — | – | B15 |
| Export Bild für Bild mit festem Zeitschritt, Vorschau, Abbruch | ✅ | — | — | – | B15 |
| MP4 über ffmpeg (mit Ton), Fallback auf Bildsequenz | ✅ | — | — | – | B15 |

## App / UI
| Funktion | K | A | U | Unity-Test | Abnahme |
|---|---|---|---|---|---|
| Moduswechsel Menü ↔ Spiel ↔ Regie ↔ Export ohne Neuladen | ✅ | — | — | PM | B7 |
| Produktion: neu, speichern, laden, löschen (eine Datei für Spiel + Film) | ✅ | — | — | EM (JSON), PM | B14 |
| Zustand der Live-Szene beim Wechsel in die Regie sichern und zurücksetzen | ✅ | — | — | – | B7 |
| Hauptmenü, HUD, Pause, Einstellungen, Hilfe, Meldungen | ✅ | — | — | – | B1–B6 |
| Regie-Oberfläche: Bibliotheken, Inspektor, Zeitleiste (Ziehen, Scrubben, Zoom) | ✅ | — | — | – | B7–B13 |
| Export-Dialog + Fortschritt | ✅ | — | — | – | B15 |

## Editor-Werkzeuge
| Funktion | K | A | U | Unity-Test | Abnahme |
|---|---|---|---|---|---|
| Komplett-Einrichtung (1 Klick) | ✅ | — | — | – | Installation C3 |
| Synty-Erkennung über alle Pakete | ✅ | — | — | – | C3 |
| Import Charaktere (inkl. Humanoid-Rig), Fahrzeuge, Requisiten, Audio | ✅ | — | — | – | C3 |
| Animator-Generator + Clip-Suche | ✅ | — | — | – | C4 |
| Szene vorbereiten, Collider, Spawn, Marker, Nav Areas, Looks, Build Settings | ✅ | — | — | – | C3, D1–D6 |
| Validator (Projekt + Szene) | ✅ | — | — | – | C4 |
| Installer (Input System, Input Handling) | ✅ | — | — | – | B3 |

---

### Zusammenfassung
- **Alle** Funktionen: gegen Unity 6 kompiliert (K).
- **19 automatische Tests** liefen tatsächlich, ohne Fehler. Sie decken EventBus, Services, Ids, die gesamte
  Schnittlogik, Blenden, die Auto-Regie-Planung, die Brennweitenumrechnung, Tonmischung, WAV und die
  Take-Fehlererkennung ab.
- **Nicht ausgeführt:** 6 EditMode-Tests, die die native Unity-Laufzeit brauchen (JSON, Quaternion-Interpolation,
  Missionen, Take-Hin-/Rückweg), beide PlayMode-Tests und das gesamte Laufzeitverhalten in Unity.
