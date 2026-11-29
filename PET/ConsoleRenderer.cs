namespace PET;

public sealed class ConsoleRenderer
{
    private int oldWidth, oldHeight;
    private string Space = "Left", NextSpace = "Left";
    private int lastMovementFrame = -1;

    public void Draw(PetEngine engine, DateTimeOffset now, int frame, string activity, string notice, bool demo, bool journal)
    {
        int width = Math.Min(68, Console.WindowWidth - 1);
        int height = Math.Min(23, Console.WindowHeight - 1);
        if (width < 1 || height < 1) return;
        if (width != oldWidth || height != oldHeight)
        {
            Console.Clear();
            oldWidth = width;
            oldHeight = height;
        }
        var s = engine.State;
        var lines = new List<string> { "PET 2.0" + (demo ? " [DEMO]" : "") +
            "    " + now.ToLocalTime().ToString("HH:mm"),
            new string('-', width) };
        if (journal)
        {
            lines.Add("DISCOVERIES: " + s.Discoveries.Count + "/11");
            foreach (var species in Enum.GetValues<Species>().Where(x => x != Species.Unknown))
                lines.Add("  " + (s.Discoveries.Contains(species) ? species.ToString() : "???"));
            lines.Add("Press E to return.");
        }
        else
        {
            bool sleeping = engine.IsSleeping(now);
            var art = Sprites.Frame(s, sleeping, frame, activity);
            // Original Left -> GoRight -> Right -> GoLeft movement cycle.
            if (frame / 4 != lastMovementFrame)
            {
                lastMovementFrame = frame / 4;
                Space = NextSpace;
                NextSpace = Space switch
                {
                    "Left" => "GoRight",
                    "GoRight" => "Right",
                    "Right" => "GoLeft",
                    _ => "Left"
                };
            }
            int shift = sleeping || s.Stage is LifeStage.Egg or LifeStage.Dead ? 0 :
                Space switch { "Left" => -5, "Right" => 5, _ => 0 };
            int maxArtWidth = art.Max(line => line.Length);
            int padding = Math.Max(0, (width - maxArtWidth) / 2 + shift);
            for (int i = 0; i < 9; i++)
            {
                string line = i < art.Length ? new string(' ', padding) + art[i] : "";
                if (i == 7 && s.Poop > 10 && s.Stage != LifeStage.Dead)
                    line = new string(' ', Math.Max(0, width - 12)) + (frame % 2 == 0 ? " @@@!" : "!@@@ ");
                if (i == 8 && s.Poop > 20 && s.Stage != LifeStage.Dead)
                    line = frame % 2 == 0 ? " @@@!" : "!@@@ ";
                lines.Add(line);
            }
            lines.Add(new string('-', width));
            lines.Add("HUNGER " + Bar(s.Full / 10) + "   " + s.Hunger);
            lines.Add("MOOD   " + Bar(s.Happiness) + "   " + s.Happiness);
            lines.Add("HEALTH " + Bar(s.Health) + "   SICK: " + s.Sick);
            lines.Add($"AGE: {s.Count / 1440}d {s.Count / 60 % 24}h {s.Count % 60}m  POOP: {s.Poop}");
            lines.Add($"STAGE: {s.Stage}  TYPE: {(s.Species == Species.Unknown ? s.Temperament.ToString() : s.Species.ToString())}");
            lines.Add(s.Stage == LifeStage.Dead ? s.DeathReason :
                sleeping ? "Sleeping..." : notice);
            lines.Add(s.Stage == LifeStage.Dead ? "[N] New egg  [E] Journal  [Q] Quit" :
                "[F] Feed  [C] Clean  [M] Medicine  [P] Play");
            lines.Add("[E] Journal  [Q] Save and quit");
        }
        for (int i = 0; i < height; i++)
        {
            string line = i < lines.Count ? lines[i] : "";
            if (line.Length > width) line = line[..width];
            Console.SetCursorPosition(0, i);
            Console.Write(line.PadRight(width));
        }
    }

    private static string Bar(int value)
    {
        int count = Math.Clamp(value, 0, 100) / 10;
        return "[" + new string('#', count) + new string('.', 10 - count) + "]";
    }
}
