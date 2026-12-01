using System.Collections.Generic;
using System.Linq;
using PMW.Actors;
using PMW.Core;
using PMW.Life;
using PMW.World;
using UnityEngine;

namespace PMW.App
{
    /// <summary>
    /// Admin functions shared by the Admin Console buttons and the command console (F3).
    /// All of them act on the one shared world – there is no separate admin world.
    /// </summary>
    public static class AdminCommands
    {
        static AppController App => AppController.Instance;

        public static void Register(AppController app)
        {
            PMWCommands.Register("spawn", "spawn <figur-id> [anzahl]", "Figur vor der Kamera erzeugen", a => SpawnCharacter(Arg(a, 0), (int)PMWCommands.F(a, 1, 1)));
            PMWCommands.Register("vehicle", "vehicle <fahrzeug-id>", "Fahrzeug erzeugen", a => SpawnVehicle(Arg(a, 0)));
            PMWCommands.Register("animal", "animal <tier-id> [anzahl]", "Tier erzeugen", a => SpawnAnimal(Arg(a, 0), (int)PMWCommands.F(a, 1, 1)));
            PMWCommands.Register("prop", "prop <requisiten-id>", "Requisite vor der Kamera platzieren", a => SpawnProp(Arg(a, 0)));
            PMWCommands.Register("remove", "remove", "nächste Figur/Fahrzeug/Tier entfernen", a => RemoveNearest());
            PMWCommands.Register("removeall", "removeall", "alle per Admin erzeugten entfernen", a => RemoveAllSpawned());
            PMWCommands.Register("fly", "fly [an|aus]", "Flugmodus der gesteuerten Figur", a => SetFly(a.Length == 0 ? (bool?)null : a[0] == "an" || a[0] == "on" || a[0] == "1"));
            PMWCommands.Register("speed", "speed <faktor>", "Laufgeschwindigkeit × Faktor (1 = normal)", a => SetSpeed(PMWCommands.F(a, 0, 1f)));
            PMWCommands.Register("time", "time <stunde>", "Uhrzeit setzen (0–24)", a => SetHour(PMWCommands.F(a, 0, 12f)));
            PMWCommands.Register("timescale", "timescale <faktor>", "Spielgeschwindigkeit (0.25 Zeitlupe … 3)", a => { Time.timeScale = Mathf.Clamp(PMWCommands.F(a, 0, 1f), 0.05f, 5f); return "Spielgeschwindigkeit " + Time.timeScale; });
            PMWCommands.Register("weather", "weather <nr|klar>", "Wetter wählen", a => SetWeather(Arg(a, 0)));
            PMWCommands.Register("tp", "tp spawn | tp <x> <y> <z>", "gesteuerte Figur teleportieren", a => Teleport(a));
            PMWCommands.Register("needs", "needs [voll | <id> <wert>]", "Bedürfnisse der gesteuerten Figur setzen", a => Needs(a));
            PMWCommands.Register("switch", "switch <name oder id>", "Figur steuern", a => Switch(string.Join(" ", a)));
            PMWCommands.Register("mode", "mode <spiel|regie|menu>", "Modus wechseln", a => Mode(Arg(a, 0)));
            PMWCommands.Register("record", "record", "Aufnahme starten/stoppen", a => { App.ToggleRecording(); return App.Recorder.IsRecording ? "Aufnahme läuft." : "Aufnahme gestoppt."; });
            PMWCommands.Register("save", "save", "Produktion speichern", a => { App.SaveProduction(); return "Gespeichert."; });
            PMWCommands.Register("list", "list <figuren|fahrzeuge|tiere|props|interaktionen|innenraeume|actors>", "verfügbare Ids anzeigen", a => List(Arg(a, 0)));
            PMWCommands.Register("state", "state <schluessel> [wert]", "Zustand des nächsten Objekts lesen/setzen", a => State(a));
            PMWCommands.Register("interior", "interior <id>", "Innenraum betreten (Figur wird teleportiert)", a => EnterInterior(Arg(a, 0)));
            PMWCommands.Register("ai", "ai [an|aus]", "Lebenssimulation pausieren/fortsetzen", a => { App.Life.Running = a.Length == 0 ? !App.Life.Running : a[0] == "an" || a[0] == "on"; return "Lebenssimulation " + (App.Life.Running ? "läuft." : "pausiert."); });
        }

        static string Arg(string[] a, int i) => i < a.Length ? a[i] : "";

        // ---- Spawning ---------------------------------------------------------------------------

        public static string SpawnCharacter(string id, int count = 1)
        {
            var cat = App.Settings.Actors;
            var def = cat != null ? (cat.FindCharacter(id) ?? cat.Characters.FirstOrDefault(c => c != null && c.Label.ToLowerInvariant().Contains(id.ToLowerInvariant()))) : null;
            if (def == null) return "Figur nicht gefunden: " + id + " (list figuren)";
            for (int i = 0; i < Mathf.Clamp(count, 1, 20); i++) { var a = App.AddCharacter(def); if (a != null) AdminSpawned.Add(a.Id); }
            return $"{count}× {def.Label} erzeugt.";
        }

        public static string SpawnVehicle(string id)
        {
            var cat = App.Settings.Actors;
            var def = cat != null ? (cat.FindVehicle(id) ?? cat.Vehicles.FirstOrDefault(v => v != null && v.Label.ToLowerInvariant().Contains(id.ToLowerInvariant()))) : null;
            if (def == null) return "Fahrzeug nicht gefunden: " + id + " (list fahrzeuge)";
            var a = App.AddVehicle(def);
            if (a != null) AdminSpawned.Add(a.Id);
            return def.Label + " erzeugt.";
        }

        public static string SpawnAnimal(string id, int count = 1)
        {
            var cat = App.Settings.Actors;
            var def = cat != null ? (cat.FindAnimal(id) ?? cat.Animals.FirstOrDefault(v => v != null && v.Label.ToLowerInvariant().Contains(id.ToLowerInvariant()))) : null;
            if (def == null) return "Tier nicht gefunden: " + id + " (list tiere)";
            for (int i = 0; i < Mathf.Clamp(count, 1, 20); i++) { var a = App.AddAnimal(def); if (a != null) AdminSpawned.Add(a.Id); }
            return $"{count}× {def.Label} erzeugt.";
        }

        public static string SpawnProp(string id)
        {
            var cat = App.Settings.Props;
            var def = cat != null ? (cat.Find(id) ?? cat.Props.FirstOrDefault(p => p != null && p.Label.ToLowerInvariant().Contains(id.ToLowerInvariant()))) : null;
            if (def == null) return "Requisite nicht gefunden: " + id + " (list props)";
            var p = App.Props.Spawn(def, App.PointInView(), Quaternion.Euler(0f, App.Rig.transform.eulerAngles.y + 180f, 0f));
            return p != null ? def.Label + " platziert." : "Fehlgeschlagen.";
        }

        static List<string> AdminSpawned => App.AdminSpawned;

        public static string RemoveNearest()
        {
            var a = App.NearestActor();
            return App.RemoveActor(a, out var why) ? "Entfernt." : why;
        }

        public static string RemoveAllSpawned()
        {
            int n = 0;
            foreach (var id in AdminSpawned.ToList())
                if (App.RemoveActor(ActorRegistry.Get(id), out _)) n++;
            AdminSpawned.Clear();
            return n + " entfernt.";
        }

        // ---- Cheats -------------------------------------------------------------------------

        public static string SetFly(bool? on)
        {
            var m = App.Player.Character != null ? App.Player.Character.Motor : null;
            if (m == null) return "Keine gesteuerte Figur.";
            m.Flying = on ?? !m.Flying;
            return "Flugmodus " + (m.Flying ? "an (hoch: Springen, runter: " + PlayerKey(PMWInput.FlyDescend) + ")" : "aus");
        }

        public static string SetSpeed(float f)
        {
            var m = App.Player.Character != null ? App.Player.Character.Motor : null;
            if (m == null) return "Keine gesteuerte Figur.";
            m.SpeedMultiplier = Mathf.Clamp(f, 0.1f, 20f);
            return "Geschwindigkeit × " + m.SpeedMultiplier.ToString("0.##");
        }

        public static string SetHour(float h) { App.Environment.SetHour(h); return $"Uhrzeit {Mathf.Repeat(h, 24f):0.0} h"; }

        public static string SetWeather(string w)
        {
            if (w == "klar" || w == "") { App.Environment.SetWeather(-1); return "Wetter: klar"; }
            int i = (int)PMWCommands.F(new[] { w }, 0, -1);
            App.Environment.SetWeather(i);
            return "Wetter: " + App.Environment.WeatherName(App.Environment.WeatherIndex);
        }

        static string Teleport(string[] a)
        {
            var c = App.Player.Character;
            if (c == null || c.Motor == null) return "Keine gesteuerte Figur.";
            Pose p;
            if (a.Length == 0 || a[0] == "spawn") p = App.World != null ? App.World.PlayerSpawnPose : new Pose(Vector3.up, Quaternion.identity);
            else p = new Pose(new Vector3(PMWCommands.F(a, 0, 0), PMWCommands.F(a, 1, 0), PMWCommands.F(a, 2, 0)), c.transform.rotation);
            c.Motor.Teleport(AppController.GroundSnap(p.position), p.rotation);
            return "Teleportiert.";
        }

        public static string FillNeeds(Actor a)
        {
            var life = a != null ? a.GetComponent<CharacterLife>() : null;
            if (life == null) return "Keine Bedürfnisse.";
            foreach (var n in life.Needs) n.Value = 100f;
            return "Alle Bedürfnisse aufgefüllt.";
        }

        static string Needs(string[] a)
        {
            var c = App.Player.Character;
            if (a.Length == 0 || a[0] == "voll") return FillNeeds(c);
            var life = c != null ? c.GetComponent<CharacterLife>() : null;
            if (life == null || life.Find(a[0]) == null) return "Unbekanntes Bedürfnis: " + a[0];
            life.Set(a[0], PMWCommands.F(a, 1, 100f));
            return $"{a[0]} = {life.Get(a[0]):0}";
        }

        static string Switch(string name)
        {
            var target = ActorRegistry.All.FirstOrDefault(x => x != null && x.Kind == ActorKind.Character &&
                (x.Id == name || x.Label.ToLowerInvariant().Contains(name.ToLowerInvariant())));
            if (target == null) return "Figur nicht gefunden: " + name;
            if (App.Mode != AppMode.Play) App.EnterPlay();
            App.Player.TakeControl(target);
            return "Steuere " + target.Label;
        }

        static string Mode(string m)
        {
            switch (m)
            {
                case "spiel": case "play": App.EnterPlay(); return "Spielmodus.";
                case "regie": case "film": case "director": App.EnterDirector(); return "Film-Editor.";
                case "menu": App.SaveProduction(true); App.EnterMainMenu(); return "Hauptmenü.";
                default: return "mode spiel | regie | menu";
            }
        }

        static string List(string what)
        {
            var cat = App.Settings.Actors;
            switch (what)
            {
                case "figuren": return cat == null ? "-" : string.Join(", ", cat.Characters.Where(c => c != null).Select(c => c.Id));
                case "fahrzeuge": return cat == null ? "-" : string.Join(", ", cat.Vehicles.Where(c => c != null).Select(c => c.Id));
                case "tiere": return cat == null ? "-" : string.Join(", ", cat.Animals.Where(c => c != null).Select(c => c.Id));
                case "props": return App.Settings.Props == null ? "-" : string.Join(", ", App.Settings.Props.Props.Where(c => c != null).Take(80).Select(c => c.Id));
                case "interaktionen": return string.Join(", ", App.Settings.Interactions.Where(c => c != null).Select(c => c.Id));
                case "innenraeume": return string.Join(", ", App.Interiors.Known.Where(c => c != null).Select(c => c.Id));
                case "actors": return string.Join(", ", ActorRegistry.All.Where(a => a != null).Select(a => $"{a.Id} ({a.Kind})"));
                default: return "list figuren | fahrzeuge | tiere | props | interaktionen | innenraeume | actors";
            }
        }

        public static ObjectState NearestState(float range = 4f)
        {
            Vector3 from = App.Player.Character != null ? App.Player.Character.transform.position : App.Rig.transform.position;
            ObjectState best = null;
            float bestD = range * range;
            foreach (var s in ObjectState.All)
            {
                if (s == null || s.Id.StartsWith("actor:")) continue;
                float d = (s.transform.position - from).sqrMagnitude;
                if (d < bestD) { bestD = d; best = s; }
            }
            return best;
        }

        static string State(string[] a)
        {
            var st = NearestState();
            if (st == null) return "Kein Objekt mit Zuständen in 4 m.";
            if (a.Length == 0) return st.name + ": " + string.Join(", ", st.Values.Select(kv => kv.Key + "=" + kv.Value));
            if (a.Length == 1) return $"{st.name}.{a[0]} = {st.Get(a[0])}";
            st.Set(a[0], string.Join(" ", a.Skip(1)));
            return $"{st.name}.{a[0]} = {st.Get(a[0])}";
        }

        static string EnterInterior(string id)
        {
            var def = App.Interiors.Find(id);
            var c = App.Player.Character;
            if (def == null) return "Innenraum nicht gefunden: " + id + " (list innenraeume)";
            if (c == null || c.Motor == null) return "Keine gesteuerte Figur.";
            var pose = App.Interiors.EntryPose(def);
            c.Motor.Teleport(pose.position, pose.rotation);
            return "Im Innenraum " + def.Label + ". Zurück: tp spawn oder Ausgang benutzen.";
        }

        static string PlayerKey(UnityEngine.InputSystem.InputAction a) => PMW.Gameplay.PlayerController.KeyName(a);
    }
}
