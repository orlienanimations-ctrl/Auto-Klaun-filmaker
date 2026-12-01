# 3 · Prüfschritte

## A. Automatische Tests (Unity Test Runner)

*Window → General → Test Runner*

| Tab | Tests | Prüft |
|---|---|---|
| **EditMode** → *Run All* | 35 | EventBus, Services, Ids, Take-Format (Hin-/Rückweg), Interpolation, Schnittlogik (Schnitt einfügen/entfernen, Blenden, Dauer), Auto-Regie-Planung, Tonmischung, WAV, Missionen über Spiel- und Film-Events, Produktions-JSON |
| **PlayMode** → *Run All* | 5 | Aufnahme → Wiedergabe; App-Start + Moduswechsel; Figur läuft um eine Wand; NPC mit Durst benutzt Kühlschrank; Spieler setzt sich und ist danach wieder steuerbar |

Alle Tests müssen grün sein. Bei Rot die komplette Meldung des fehlgeschlagenen Tests kopieren und mir schicken.

> **Was bereits geprüft ist** (Details: [8_UNITY6_KOMPATIBILITAET.md](8_UNITY6_KOMPATIBILITAET.md)):
> - **Kompilierung:** Alle 13 Assemblies kompilieren gegen die echten Assemblies von Unity 6000.0.86f1,
>   6000.3.29f1, 6000.4.11f1 und 6000.6.11f1 und gegen den Original-Quellcode des Input Systems, im Editor- und
>   Player-Durchlauf, mit 0 Fehlern und 0 Warnungen.
> - **Ausgeführte Tests:** 20 der 35 EditMode-Tests liefen außerhalb von Unity erfolgreich.
> - **Nicht geprüft:** 15 EditMode-Tests (brauchen die Unity-Laufzeit), alle 5 PlayMode-Tests und das gesamte
>   Verhalten in Unity.
>
> Für den ersten Test der neuen Leben-/Interaktionsfunktionen: [TESTVERSION.md](TESTVERSION.md), Tabelle T1–T14.

## B. Manuelle Abnahme (≈ 20 Minuten)

Voraussetzung: Wizard-Schritt 9 zeigt keine roten Meldungen. Szene öffnen, **Play** drücken.

| # | Aktion | Erwartung |
|---|---|---|
| 1 | Play | Hauptmenü, Kamera kreist über der Map, keine roten Konsolenfehler |
| 2 | *Erstellen* | Figur steht am Spawn Point auf dem Boden (fällt nicht), Statisten laufen herum |
| 3 | WASD, Maus, Shift, Leertaste | Laufen, Rennen, Springen mit Animation; die Kamera kollidiert nicht mit Wänden |
| 4 | 1–4 | Emotes werden abgespielt |
| 5 | Fahrzeug ansehen, E → Einsteigen | Fahren mit WASD, Leertaste bremst, E steigt aus |
| 6 | R, 8 s spielen, R | REC-Anzeige, danach „Take gespeichert“ |
| 7 | Tab | Regiemodus: Flugkamera, Take auf der Zeitleiste, Auto-Shots in der Kamera-Spur |
| 8 | Leertaste | Szene läuft ab, Figuren wiederholen exakt das Gespielte |
| 9 | *Filmkamera-Ansicht* an | Bild schneidet zwischen den Kameras |
| 10 | Tab *Kameras* → *Neue Kamera aus aktueller Ansicht*; Zeitcursor setzen; K | Neuer Shot in der Kamera-Spur |
| 11 | Figur anklicken → *Ebene aufnehmen*, spielen, R | Die alte Szene läuft mit, die neue Figur kommt als zweiter Take dazu |
| 12 | Tab *Requisiten* → Prop → absetzen (Klick) | Prop steht in der Welt; G verschiebt, R + Maus dreht |
| 13 | Tab *Umgebung* → Abend | Lichtstimmung ändert sich |
| 14 | *Speichern*, Play stoppen, Play, Produktion *Laden* | Alles ist wieder da (Takes, Shots, Kameras, Props, Missionsstand) |
| 15 | *Export …* → 720p / 30 → *Export starten* | Fortschrittsbalken mit Vorschau; danach MP4 (mit ffmpeg) oder Bildordner |
| 16 | Beispielmission | Marker erreichen → Take aufnehmen → 3 Shots → Export ⇒ „Mission abgeschlossen“ |

## C. Was ich bei Problemen brauche
1. Die **Konsolenausgabe** als Text, mindestens die erste rote Meldung mit vollem Stacktrace.
2. Die **Nummer des Prüfschritts** (B-Tabelle) und was stattdessen passiert ist.
3. Bei optischen Problemen einen Screenshot.
4. Die Ausgabe von **PMW → Projekt prüfen**.
