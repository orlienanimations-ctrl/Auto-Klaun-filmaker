# 3 · Prüfschritte

## A. Automatische Tests (Unity Test Runner)

*Window → General → Test Runner*

| Tab | Tests | Prüft |
|---|---|---|
| **EditMode** → *Run All* | 25 | EventBus, Services, Ids, Take-Format (Hin-/Rückweg), Interpolation, Schnittlogik (Schnitt einfügen/entfernen, Blenden, Dauer), Auto-Regie-Planung, Tonmischung, WAV, Missionen über Spiel- und Film-Events, Produktions-JSON |
| **PlayMode** → *Run All* | 2 | Aufnahme → Wiedergabe in einer Testwelt; App-Start + Moduswechsel Menü → Spiel → Regie → Spiel |

Alle Tests müssen grün sein. Bei Rot die komplette Meldung des fehlgeschlagenen Tests kopieren und mir schicken.

> **Was bereits geprüft ist** (Details: [8_UNITY6_KOMPATIBILITAET.md](8_UNITY6_KOMPATIBILITAET.md)):
> - **Kompilierung:** Alle 12 Assemblies kompilieren gegen die **echten** Assemblies von Unity 6000.0.86f1,
>   6000.3.29f1, 6000.4.11f1 und 6000.6.11f1 sowie gegen den **Original-Quellcode** des Input Systems
>   (1.19.0 / 1.20.0 / 1.20.1). Geprüft wurden Editor- und Player-Durchlauf, mit 0 Fehlern und 0 Warnungen.
> - **Ausgeführte Tests:** 19 der 25 EditMode-Tests liefen außerhalb von Unity erfolgreich.
> - **Nicht geprüft:** 6 EditMode-Tests (brauchen die native Unity-Laufzeit), beide PlayMode-Tests und das gesamte
>   Verhalten im laufenden Unity. In Unity wurde nichts ausgeführt, das passiert erst bei dir.

## B. Manuelle Abnahme (≈ 20 Minuten)

Voraussetzung: Wizard-Schritt 9 zeigt keine roten Meldungen. Szene öffnen, **Play** drücken.

| # | Aktion | Erwartung |
|---|---|---|
| 1 | Play | Hauptmenü, Kamera kreist über der Map, keine roten Konsolenfehler |
| 2 | *Erstellen* | Figur steht am Spawn Point auf dem Boden (fällt nicht), Statisten laufen herum |
| 3 | WASD, Maus, Shift, Leertaste | Laufen, Rennen, Springen mit Animation; die Kamera kollidiert nicht mit Wänden |
| 4 | 1–4 | Emotes werden abgespielt |
| 5 | Zu einem Fahrzeug gehen, F | „Einsteigen“-Hinweis, Fahren mit WASD, Leertaste bremst, F steigt aus |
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
