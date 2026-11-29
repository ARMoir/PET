namespace PET;

public sealed class ConsoleRenderer
{
    private int oldWidth, oldHeight;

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
            int shift = sleeping || s.Stage is LifeStage.Egg or LifeStage.Dead ? 0 :
                new[] { -5, 0, 5, 0 }[(frame / 4) % 4];
            int maxArtWidth = art.Max(line => line.Length);
            int padding = Math.Max(0, (width - maxArtWidth) / 2 + shift);
            for (int i = 0; i < 9; i++)
            {
                string line = i < art.Length ? new string(' ', padding) + art[i] : "";
                if (i == 7 && s.Waste > 0 && s.Stage != LifeStage.Dead)
                    line = new string(' ', Math.Max(0, width - 12)) + new string('@', Math.Min(9, s.Waste));
                lines.Add(line);
            }
            lines.Add(new string('-', width));
            lines.Add("FOOD   " + Bar(s.Food) + "   " + s.Food);
            lines.Add("MOOD   " + Bar(s.Happiness) + "   " + s.Happiness);
            lines.Add("HEALTH " + Bar(s.Health) + "   " + s.Health);
            lines.Add($"AGE: {s.AgeMinutes / 1440}d {s.AgeMinutes / 60 % 24}h {s.AgeMinutes % 60}m  WASTE: {s.Waste}");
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
