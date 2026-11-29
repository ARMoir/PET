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
            lines.AddRange(Scene(s, art, width, shift, frame));
            lines.Add(new string('-', width));
            lines.Add("HUNGER " + Bar(s.Full / 10) + "   " + s.Hunger);
            lines.Add("MOOD   " + Bar(s.Happiness) + "   " + s.Happiness);
            lines.Add("HEALTH " + Bar(s.Health) + "   SICK: " + s.Sick);
            lines.Add("POOP   " + Bar(s.Poop, 30) + "   " + s.Poop + "/30");
            lines.Add($"AGE: {s.Count / 1440}d {s.Count / 60 % 24}h {s.Count % 60}m");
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

    // Compose the pet and waste independently, so moving or sleeping never erases a pile.
    internal static string[] Scene(PetState s, string[] art, int width, int shift, int frame)
    {
        var canvas = Enumerable.Range(0, 9).Select(_ => new string(' ', width).ToCharArray()).ToArray();
        int count = s.Stage is LifeStage.Egg or LifeStage.Dead || s.Poop <= 0 ? 0 : s.Poop > 20 ? 2 : 1;
        int artWidth = art.Max(line => line.Length);
        bool sideRoom = width >= artWidth + 20;
        int gutter = count > 0 && sideRoom ? 10 : 0;
        int x = Math.Clamp((width - artWidth) / 2 + shift, gutter, Math.Max(gutter, width - artWidth - gutter));
        int bottom = count > 0 && !sideRoom ? 4 : 8;

        void Put(string[] sprite, int left, int lastRow)
        {
            for (int i = 0; i < sprite.Length; i++)
            {
                int row = lastRow - sprite.Length + 1 + i;
                if (row < 0 || row >= canvas.Length) continue;
                for (int col = 0; col < sprite[i].Length; col++)
                    if (left + col >= 0 && left + col < width && sprite[i][col] != ' ')
                        canvas[row][left + col] = sprite[i][col];
            }
        }

        // Keep every pet row visible in narrow terminals as well.
        if (count > 0 && !sideRoom) bottom = Math.Max(bottom, art.Length - 1);
        Put(art, x, bottom);
        if (count > 0)
        {
            int rows = sideRoom ? 4 : Math.Max(1, 8 - bottom);
            string[] FitPile(string[] pile)
            {
                if (rows >= pile.Length) return pile;
                if (rows == 1) return new[] { pile[^1] };
                // Preserve the stink animation even when a narrow terminal needs a compact pile.
                return new[] { pile[0] }.Concat(pile.TakeLast(rows - 1)).ToArray();
            }
            Put(FitPile(Sprites.Poop(s.Poop > 10, frame)), Math.Max(0, width - 9), 8);
            if (count > 1 && width >= 18)
                Put(FitPile(Sprites.Poop(true, frame + 1)), 0, 8);
        }
        return canvas.Select(row => new string(row)).ToArray();
    }

    internal static string Bar(int value, int maximum = 100)
    {
        int count = Math.Clamp(value, 0, maximum) * 10 / maximum;
        return "[" + new string('#', count) + new string('.', 10 - count) + "]";
    }
}
