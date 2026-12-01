# 7 · Funktionsliste mit Umsetzungs- und Prüfstatus (v0.5)

**Umsetzung:** ✅ implementiert · ◐ teilweise · ✗ fehlt
**Prüfung:**

| Kürzel | Bedeutung |
|---|---|
| **K** | Kompiliert gegen die echten Assemblies von Unity 6.0 / 6.3 / 6.4 / 6.6 und das echte Input System, im Editor- und Player-Durchlauf, mit 0 Fehlern und 0 Warnungen. **Gilt für alle implementierten Funktionen.** |
| **A** | Logik außerhalb von Unity tatsächlich ausgeführt (28 Tests, alle bestanden) |
| **U** | **In Unity ausgeführt: bei keiner Funktion.** Es lief kein Unity-Editor |

Unity-Tests (müssen bei dir laufen): EditMode 45, PlayMode 5. Die Spalte „Test“ nennt den Test, der die Funktion
abdeckt.

## v0.5 – Control Center (Unity-Editor)
| Funktion | Stand | A | Test |
|---|---|---|---|
| Control Center mit 12 Bereichen (Übersicht … Prüfung & Konfiguration), automatische Einrichtung per Klick | ✅ | – | Abnahme T15 |
| Content Manager: Drag & Drop aus Project-Fenster (Prefabs, Ordner, Clips, Sounds) **und Hierarchy** | ✅ | – | Abnahme T16 |
| Automatische Art-Erkennung, pro Eintrag änderbar, Warnung bei unpassender Quelle | ✅ | – | Abnahme T16 |
| Animationen per Drag & Drop in Animations-Set-Felder + Animator neu bauen | ✅ | – | Abnahme T16 |
| Kleidung & Zubehör: Prefabs an Knochen, Drag & Drop | ✅ | – | Abnahme T21 |
| Echte Kleidungswechsel an Submeshes eines Synty-Modells | ✗ | – | Modelltausch + Zubehör stattdessen |
| NPC & Leben: Statisten, Leben-Einstellungen, Tagesablauf, Regeln direkt bearbeiten | ✅ | – | – |
| GTA-Map & Navigation: Szene vorbereiten, Orte setzen, backen, Zähler | ✅ | – | – |
| Gebäude & Innenräume: Innenraum aus Prefab, Eingang an Map-Objekt, Raumbaukasten (W/D/F/-), Speichern als Prefab | ✅ | – | Abnahme T19 |
| Fahrzeuge / Tiere: Import per Drag & Drop, Inspector, Animator-Prüfung („Speed“) | ✅ | – | – |
| Validator: Tiere, Innenräume ohne Prefab/Ausgang, Eingänge ohne Innenraum, fehlender Stift/Zettel, leere Bausteine | ✅ | – | – |

## v0.5 – Interaktions-Editor & Bausteine
| Funktion | Stand | A | Test |
|---|---|---|---|
| Visueller Editor: Vorlagenliste, Ablauf per Drag & Drop umsortieren, Palette (Klick oder Ziehen), Baustein-Einstellungen | ✅ | – | Abnahme T17 |
| 20 Bausteine in 8 Kategorien (Voraussetzung, Bewegung, Animation, Objektaktion, Eingabe, Zustand, Ergebnis, Abschluss) | ✅ | ✅ | EM Steps_EveryStepTypeHasCategoryAndName |
| Bedingung „Nur wenn“ an jedem Baustein; Voraussetzungen grauen den Menüeintrag mit Grund aus | ✅ | ◐ | EM Condition_UnsetAlwaysTrue |
| Variablen aus Eingaben ({text}, {auswahl}, {figur}, {objekt}) | ✅ | – | Abnahme T18 |
| Vorlagen wiederverwendbar, gleichzeitige Nutzung durch viele Figuren (Kopie je Lauf) | ✅ | ✅ | EM Steps_CloneForRunDoesNotShareRuntimeState |
| Gleicher Ablauf für Spieler und NPCs (NPC wählt nach Effekten/Stichworten) | ✅ | – | – |
| Abbrechen durch Bewegen, sauberes Aufräumen (Gegenstand ablegen, Platz freigeben) | ✅ | – | – |
| Beispiel Türen: öffnen/schließen/abschließen/aufschließen, Drehung um Scharnier | ✅ | – | EM Templates_AreCompleteAndUnique, Abnahme T18 |
| Beispiel Kühlschrank: Auswahl aus Inhalt, Inhalt verringert sich, Inventar, Hunger | ✅ | – | Abnahme T18 |
| Beispiel Stift & Zettel: hinsetzen, Stift in die Hand, Texteingabe, Text auf dem Zettel | ✅ | – | Abnahme T18 |
| Fahrzeuge ab-/aufschließen, Einsteigen gesperrt wenn verriegelt | ✅ | – | Abnahme T20 |
| Interaktionen im Spiel bearbeiten | ✗ | – | nur im Unity-Editor; im Spiel zuweisen |
| Inventar-Gegenstände ablegen/benutzen | ◐ | – | Inventar ist Zustand, prüfbar; Ablegen-Baustein fehlt |

## v0.5 – Objektzustände, Aufnahme, Film
| Funktion | Stand | A | Test |
|---|---|---|---|
| Objektzustände (Schlüssel/Wert, Listen) an beliebigen Objekten, Startzustände im Inspector | ✅ | – | EM ObjectState_ListsAndEvents |
| Sichtbare Wirkung: Drehung/Position/Größe/aktiv, 3D-Text, an die Hand hängen, ausblenden | ✅ | – | Abnahme T18 |
| Stuhl/Platz besetzt als Zustand „besetzt“ | ✅ | – | – |
| Aufnahme: Startzustand aller Objekte + jede Änderung mit Zeitpunkt | ✅ | ✅ | EM Take_StatesAt* |
| Film: Zustände beim Abspielen/Scrubben exakt gesetzt, mehrere Takes überlagert | ✅ | ✅ | EM Take_StatesAtReturnsLatestValuePerKey, Abnahme T22 |
| Spielstand: Zustände, Zubehör, geladene Innenräume | ✅ | – | – |

## v0.5 – Admin-Konsole (im Spiel)
| Funktion | Stand | A | Test |
|---|---|---|---|
| F2 Admin-Konsole: Modus (Spiel, Film-Editor, Aufnahme, Charakter-Editor), Speichern | ✅ | – | Abnahme T23 |
| Flugmodus, Lauf- und Spielgeschwindigkeit, Uhrzeit, Teleport, Bedürfnisse, KI pausieren | ✅ | – | Abnahme T23 |
| Spawnen/Entfernen von Figuren, Fahrzeugen, Tieren, Requisiten; Figur wechseln | ✅ | – | Abnahme T23 |
| Charakter-Editor: Modell tauschen, Zubehör, Tempo, Bedürfnisse, Inventar | ✅ | – | Abnahme T21 |
| Welt: Wetter/Look, Innenräume, Zustände des nächsten Objekts, Interaktion zuweisen | ✅ | – | – |
| F3 Befehlszeile, 22 Befehle, erweiterbar über `PMWCommands.Register` | ✅ | ✅ | EM Commands_* (3) |
| Laufzeit-Welteditor | ◐ | – | Regiemodus (Requisiten, Licht, Looks) + Zustände; keine Map-Geometrie |
| Gamepad-Bedienung der Admin-Konsole | ✗ | – | – |

## v0.5 – Tiere & Innenräume
| Funktion | Stand | A | Test |
|---|---|---|---|
| Tiere als eigene Darstellerart: Import, Spawnen, Navigation, Bedürfnisse, Fressen/Ausruhen/Spazieren | ✅ | – | Abnahme T24 |
| Streicheln, Aufnahme und Wiedergabe von Tieren | ✅ | – | Abnahme T24 |
| Tiere selbst steuern | ✗ | – | – |
| Tier-Animator automatisch aus Clips bauen | ✗ | – | Controller aus dem Paket |
| Innenräume betreten/verlassen, abseits der Map geladen, eigene Navigation zur Laufzeit | ✅ | – | Abnahme T19 |
| NPCs betreten selbstständig Innenräume | ✗ | – | – |

## Leben & NPC-KI (v0.4)
| Funktion | Stand | A | Test |
|---|---|---|---|
| 6 Bedürfnisse (Hunger, Durst, Energie, Hygiene, Sozial, Freizeit), frei erweiterbar als Assets | ✅ | – | EM Defaults_AreConsistent |
| Bedürfnis-Verfall nach Spielzeit, pausiert im Regiemodus | ✅ | – | PM Npc_WithLowThirst |
| Bedürfnis-HUD der gesteuerten Figur, Bedürfnis-Regler im Regie-Inspektor | ✅ | – | Abnahme T1, T14 |
| Bedürfnisse im Spielstand speichern/laden | ✅ | – | – |
| Entscheidungslogik (Dringlichkeit × Wirkung + Tagesablauf − Entfernung + Zufall) | ✅ | – | EM Planner_* (4) |
| Kein Hin-und-her (Commitment, Switch Margin, Unterbrechen nur bei kritischem Bedürfnis) | ✅ | – | EM Planner_CommitmentPreventsFlipFlop |
| Blockierte/unerreichbare Ziele meiden und neu entscheiden | ✅ | – | – |
| Plätze reservieren (keine zwei Figuren auf einem Stuhl) | ✅ | – | – |
| Tagesabläufe (Blöcke, über Mitternacht, „in der Nähe des Zuhauses“) | ✅ | – | EM Routine_BonusAndWrapAroundMidnight |
| Gespräche NPC↔NPC (Anfrage, Zusage je nach Sozial-Wert, zueinander drehen, Reden) | ✅ | – | Abnahme T2 |
| Gespräch Spieler → NPC („Ansprechen“) | ✅ | – | Abnahme T7 |
| Spazieren als Lückenfüller (gezielt, erreichbar, nicht ziellos) | ✅ | – | – |
| Eigenes „Zuhause“/Arbeitsplatz-Objekt je NPC | ◐ | – | Spawn-Position gilt als Zuhause |
| Sprachausgabe/Sprechblasen | ✗ | – | – |

## Navigation
| Funktion | Stand | A | Test |
|---|---|---|---|
| NavMesh-Pfade (keine Wege durch Wände), Bake ohne AI-Navigation-Paket | ✅ | – | PM Navigator_WalksAroundWall |
| Ausweichen anderer Figuren (NavMeshAgent-Avoidance) + Kapsel-Kollision (kein Übereinanderstehen) | ✅ | – | Abnahme T2 |
| Blockade-Erkennung, Seitschritt, Neuplanung, nach 3 Versuchen „blockiert“ | ✅ | – | – |
| Teil-Pfade erkennen (Ziel unerreichbar) | ✅ | – | – |
| Spieler wird von NPCs umgangen | ✅ | – | – |
| NPC-Verkehr (fahrende Autos) | ✗ | – | – |

## Universelles Interaktionssystem
| Funktion | Stand | A | Test |
|---|---|---|---|
| Objekt ansehen + E → Menü mit passenden Aktionen (Wirkung angezeigt, belegt = ausgegraut) | ✅ | – | Abnahme T3 |
| Selbstständig hinlaufen, exakt ausrichten, Animation, beenden (Bewegen/E), wieder steuerbar | ✅ | – | PM Player_ActivityAtChair |
| Gleiches System für NPCs | ✅ | – | PM Npc_WithLowThirst |
| Regeln für Stuhl, Sofa/Bank, Bett, Kühlschrank, Herd, Automat, Waschbecken, Dusche, Fernseher | ✅ | ✅ (Regel-Matching) | EM Rule_* |
| Automatisch zur Laufzeit für Map-Objekte und platzierte Requisiten (Szene unverändert) | ✅ | – | – |
| Fahrzeuge über das Menü (Einsteigen), Aussteigen mit E | ✅ | – | Abnahme |
| Figuren über das Menü (Ansprechen, Steuern) | ✅ | – | Abnahme T7 |
| Erweiterbar: neue Aktivitäten/Regeln als Assets, eigene Logik über `IInteractionBehaviour` oder UnityEvents | ✅ | – | – |
| Türen | ✅ | – | v0.5: Tür-Vorlagen mit Zuständen (siehe oben); automatische Regel weiterhin standardmäßig aus |
| Gegenstände aufheben/tragen, Inventar | ◐ | – | v0.5: In-die-Hand-Baustein, Inventar-Zustand |
| Gamepad-Auswahl im Menü | ◐ | – | Öffnen/Schließen ja, Auswahl per Maus/Ziffern |

## Tastenbelegung
| Funktion | Stand | A | Test |
|---|---|---|---|
| 30 umbelegbare Aktionen (Spieler, Allgemein, Regie; Maus-Kamera über Empfindlichkeit), Unity Input System | ✅ | – | EM Input_* |
| Jede Tastatur-/Maustaste im Spiel ändern (inkl. Teile von WASD und Strg/Cmd+S) | ✅ | – | Abnahme T10 |
| Konflikterkennung (nur bei gleichzeitig aktiven Kategorien) mit Tauschen/Behalten/Rückgängig | ✅ | – | EM Input_DefaultBindingsHaveNoConflicts |
| Speichern, Laden nach Neustart, Verwerfen, Standard pro Aktion und gesamt | ✅ | – | Abnahme T11–T12 |
| Hilfe/HUD zeigen die **aktuelle** Belegung | ✅ | – | – |
| Gamepad-Belegung ändern | ✗ | – | Gamepad ist fest belegt |

## Charakterwechsel & gemeinsame Welt
| Funktion | Stand | A | Test |
|---|---|---|---|
| Wechseln mit C/X oder über das Menü („Diese Figur steuern“) | ✅ | – | Abnahme T8 |
| Die verlassene Figur handelt autonom weiter (Bedürfnis-KI) | ✅ | – | Abnahme T8 |
| Treiberkonzept erhalten: Spieler-, KI-, Wiedergabe-, Eingefroren-Treiber | ✅ | – | PM |
| Aktivitäten werden aufgenommen und im Film wiedergegeben (Animator-Zustände + Ereignisse) | ✅ | – | Abnahme T13 |
| Gespräche erzeugen „Sprechen“-Ereignisse → Auto-Regie schneidet auf Nahaufnahmen | ✅ | – | – |
| Spiel und Film: dieselben Figuren, Objekte, Weltzustände, eine Produktionsdatei | ✅ | – | – |
| Zeit läuft nur im Spielmodus, Regie arbeitet in eingefrorener Welt | ✅ | – | – |

## Einrichtung & Diagnose
| Funktion | Stand | A | Test |
|---|---|---|---|
| Komplett-Einrichtung inkl. Leben-Assets, Szenenänderungen nur nach Rückfrage | ✅ | – | – |
| Synty-Erkennung, Import, Humanoid-Rigs, Animator mit Aktivitätszuständen | ✅ | – | – |
| Validator mit **Lösungsschritt** je Meldung (Collider, NavMesh, Slots, Animator, Leben-Assets …) | ✅ | – | – |
| Interaktionsobjekte: Vorschau, dauerhaft anlegen (mit Undo), aus Auswahl, Slots neu erzeugen | ✅ | – | – |
| Testszene (eigene Szene, Map unberührt) | ✅ | – | TESTVERSION |
| Importierbare Testversion (.unitypackage) mit stabilen GUIDs | ✅ | – | – |
| Screenshots in der Anleitung | ◐ | – | Schematische Abbildungen; echte Screenshots brauchen einen laufenden Editor |

## Bestehende Systeme (aus v0.3, weiterhin enthalten)
Aufnahme und Wiedergabe, Ebenen-Aufnahme, Filmkameras, Schnitt, Blenden, Auto-Regie, Export (MP4 über ffmpeg),
Missionen, Fahrzeuge, Requisiten, Tageszeit/Looks/Wetter, Speichern/Laden. Alle sind **K**; die Logik ist teils
**A** (Schnitt, Blenden, Auto-Regie-Planung, Tonmischung, WAV, EventBus).
