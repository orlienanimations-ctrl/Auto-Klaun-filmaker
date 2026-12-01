# 4 · Film-Export

Der Export rendert **Bild für Bild mit festem Zeitschritt**. Deshalb ist er unabhängig von der Rechenleistung:
Ein 60-s-Film ergibt immer exakt 1800 Bilder bei 30 fps. Das funktioniert im Editor **und** im fertigen Build.

## MP4 mit Ton: ffmpeg einrichten

**macOS (Apple Silicon):** `brew install ffmpeg`. PMW findet `/opt/homebrew/bin/ffmpeg` automatisch, auch wenn
Unity aus dem Dock gestartet wurde. Für einen eigenständigen Build kann `ffmpeg` (ohne Endung) zusätzlich nach
`Assets/StreamingAssets/ffmpeg/` gelegt werden.

**Windows:**

ffmpeg wird nicht mitgeliefert, damit es keine Lizenzfragen im Repository gibt.

1. ffmpeg für Windows herunterladen, z. B. einen „release essentials“-Build. Darin liegt `bin/ffmpeg.exe`.
2. Die Datei an **eine** dieser Stellen legen:
   - `Assets/StreamingAssets/ffmpeg/ffmpeg.exe`. Diese Variante empfehle ich, denn dann wird ffmpeg automatisch mit
     dem Build ausgeliefert. Der Ordner ist per `.gitignore` aus Git ausgeschlossen.
   - den vollständigen Pfad in **PMWSettings → Ffmpeg Path** eintragen.
   - ffmpeg in den Windows-`PATH` aufnehmen.
3. Im Export-Dialog steht dann `ffmpeg: <Pfad>`.

Ohne ffmpeg entstehen `frames/frame_000000.jpg …` und `audio.wav`. Beides lässt sich in jedem Schnittprogramm
importieren.

## Ausgabe
`<persistentDataPath>/Exports/<Produktion>_<Datum>/<Produktion>_<Datum>.mp4`. Im Export-Dialog gibt es dafür den
Knopf *Ordner öffnen*.

## Was im Film landet
- Alle Takes der Sequenz mit Figuren, Fahrzeugen und Animationen
- Kameraschnitte, Kamerafahrten, Handkamera-Wackeln, Auf- und Abblenden
- Tageszeit, Look (Volume) und Wetter, so wie sie im Regiemodus eingestellt sind
- Ton: alle Audio-Cues der Zeitleiste, offline gemischt (48 kHz Stereo)
- **Nicht** enthalten: die Bedienoberfläche und die gelben Kamera-Symbole

## Tipps
- 4K-Export braucht viel Speicherplatz für die Zwischenbilder (JPG ≈ 1–2 MB pro Bild).
- Anti-Aliasing richtet sich nach dem URP-Asset (*MSAA*). Für den Export die höchste Qualitätsstufe wählen.
