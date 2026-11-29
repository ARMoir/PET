namespace PET;

internal static class Program
{
    private static volatile bool quit;

    public static int Main(string[] args)
    {
        if (args.Contains("--self-test")) return SelfTests.Run();
        if (args.Contains("--help"))
        {
            Console.WriteLine("PET: run with no arguments to play; --demo for accelerated unsaved play; --self-test for checks.");
            return 0;
        }
        if (Console.IsInputRedirected || Console.IsOutputRedirected)
        {
            Console.Error.WriteLine("PET requires an interactive terminal. Try --self-test or --help.");
            return 1;
        }
        bool demo = args.Contains("--demo");
        string path = SaveManager.DefaultPath;
        PetState state;
        try { state = demo ? new PetState() : SaveManager.Load(path); }
        catch (Exception e)
        {
            Console.Error.WriteLine($"Cannot load {path}: {e.Message}. The save has not been changed.");
            return 1;
        }
        var engine = new PetEngine(state);
        var renderer = new ConsoleRenderer();
        string notice = "Welcome to PET!", activity = "";
        int frame = 0, activityUntil = 0, Eating = 0;
        bool journal = false;
        DateTimeOffset now = DateTimeOffset.UtcNow;
        var timer = System.Diagnostics.Stopwatch.StartNew();
        long nextFrame = 0, nextDemo = 1000;
        ConsoleCancelEventHandler onCancel = (_, e) => { e.Cancel = true; quit = true; };
        Console.CancelKeyPress += onCancel;
        try
        {
            Console.CursorVisible = false;
            Console.Clear();
            if (!demo)
            {
                engine.AdvanceTo(now);
                SaveManager.Save(path, engine.State);
            }
            while (!quit)
            {
                long elapsed = timer.ElapsedMilliseconds;
                if (demo && elapsed >= nextDemo)
                {
                    long ticks = (elapsed - nextDemo) / 1000 + 1;
                    now = now.AddMinutes(ticks * 10);
                    nextDemo += ticks * 1000;
                }
                else if (!demo) now = DateTimeOffset.UtcNow;
                if (engine.AdvanceTo(now) && !demo) SaveManager.Save(path, engine.State);
                while (Console.KeyAvailable && !quit)
                {
                    var key = Console.ReadKey(true).Key;
                    switch (key)
                    {
                        case ConsoleKey.Q: quit = true; break;
                        case ConsoleKey.E: journal = !journal; break;
                        case ConsoleKey.N when engine.State.Stage == LifeStage.Dead:
                            engine = new PetEngine(new PetState
                            {
                                LastUpdatedUtc = now,
                                Discoveries = new HashSet<Species>(engine.State.Discoveries)
                            });
                            notice = "A new egg!";
                            activity = "";
                            Eating = 0;
                            if (!demo) SaveManager.Save(path, engine.State);
                            break;
                        case ConsoleKey.F:
                        case ConsoleKey.C:
                        case ConsoleKey.M:
                        case ConsoleKey.P:
                            if (journal) break;
                            var action = key switch
                            {
                                ConsoleKey.F => CareAction.Feed,
                                ConsoleKey.C => CareAction.Clean,
                                ConsoleKey.M => CareAction.Medicine,
                                _ => CareAction.Play
                            };
                            notice = engine.Care(action, now);
                            Eating = key == ConsoleKey.F && (notice == "Yum!" || notice == "Too much food!") ? 3 : 0;
                            activity = Eating > 0 ? "feed" : notice == "That was fun!" ? "play" : "";
                            activityUntil = frame + 6;
                            if (!demo) SaveManager.Save(path, engine.State);
                            break;
                    }
                }
                if (elapsed >= nextFrame)
                {
                    frame++;
                    if (Eating > 0)
                    {
                        activity = "feed";
                        Eating--;
                    }
                    else if (activity == "feed" || frame >= activityUntil) activity = "";
                    try { renderer.Draw(engine, now, frame, activity, notice, demo, journal); }
                    catch (ArgumentOutOfRangeException) { /* Terminal resized mid-frame. */ }
                    nextFrame = elapsed + 350;
                }
                Thread.Sleep(50);
            }
            if (!demo) SaveManager.Save(path, engine.State);
            return 0;
        }
        catch (Exception e)
        {
            Console.Error.WriteLine("PET: " + e.Message);
            return 1;
        }
        finally
        {
            Console.CancelKeyPress -= onCancel;
            try { Console.CursorVisible = true; Console.Clear(); } catch (IOException) { }
        }
    }
}
