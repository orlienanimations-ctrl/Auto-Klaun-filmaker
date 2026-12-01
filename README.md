# POLYGON MOVIE WORLD

Spiel und Filmstudio in einem Unity-6-Projekt: Was gespielt wird, kann aufgenommen, neu gefilmt, geschnitten und exportiert werden.

## Dokumentation

| Dokument | Inhalt |
|---|---|
| [01 Architektur](docs/01_Architektur.md) | Leitprinzip, Stack, Schichten, Modi, Datenmodell |
| [02 Ordnerstruktur](docs/02_Ordnerstruktur.md) | Ordner, Dateien, Namenskonventionen |
| [03 Systeme & Abhängigkeiten](docs/03_Systeme_und_Abhaengigkeiten.md) | Alle Systeme, Prioritäten, Schnittstellen, Pakete |
| [04 Entwicklungsplan](docs/04_Entwicklungsplan_14_Tage.md) | 14 Tage, Meilensteine, Risiken |
| [05 Benötigte Infos](docs/05_Benoetigte_Infos.md) | Was noch fehlt |

## Setup (Tag 1)

Voraussetzungen: Unity Hub, **Unity 6 LTS (6000.0.x)**, Git, **Git LFS**.

1. Repo klonen und LFS aktivieren:
   ```bash
   git lfs install
   ```
2. In Unity Hub ein neues Projekt mit Vorlage **Universal 3D** in einem *temporären* Ordner anlegen
   (der Hub akzeptiert keinen bereits gefüllten Ordner).
3. Aus dem temporären Projekt die Ordner `Packages/` und `ProjectSettings/` sowie den Inhalt von `Assets/`
   (Settings, Szenen-Vorlage usw.) in dieses Repo kopieren. `Assets/_Project/` aus dem Repo bleibt erhalten.
4. Projekt aus dem Repo-Ordner im Hub öffnen.
5. Im Package Manager installieren: **Input System**, **Cinemachine** (3.x), **AI Navigation**, **Timeline**, **Recorder**, **Test Framework**
   (URP ist durch die Vorlage schon da). Input-System-Abfrage „Backends aktivieren“ mit *Yes* bestätigen.
6. Synty-/Fremdpakete importieren (unverändert lassen).
7. Konsole muss fehlerfrei sein → `Packages/`, `ProjectSettings/`, `Assets/` inkl. `.meta`-Dateien committen.
