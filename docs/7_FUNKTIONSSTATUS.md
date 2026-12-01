# 7 · Funktionsliste mit Umsetzungs- und Prüfstatus (v0.4)

**Umsetzung:** ✅ implementiert · ◐ teilweise · ✗ fehlt
**Prüfung:**

| Kürzel | Bedeutung |
|---|---|
| **K** | Kompiliert gegen die echten Assemblies von Unity 6.0 / 6.3 / 6.4 / 6.6 und das echte Input System, im Editor- und Player-Durchlauf, mit 0 Fehlern und 0 Warnungen. **Gilt für alle implementierten Funktionen.** |
| **A** | Logik außerhalb von Unity tatsächlich ausgeführt (20 Tests, alle bestanden) |
| **U** | **In Unity ausgeführt: bei keiner Funktion.** Es lief kein Unity-Editor |

Unity-Tests (müssen bei dir laufen): EditMode 35, PlayMode 5. Die Spalte „Test“ nennt den Test, der die Funktion
abdeckt.

## Leben & NPC-KI (neu)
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
| Türen | ◐ | – | Drehung um den Pivot; Regel standardmäßig aus |
| Gegenstände aufheben/tragen, Inventar | ✗ | – | – |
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
