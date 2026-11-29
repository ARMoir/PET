namespace PET;

internal static class SelfTests
{
    private static void Check(bool condition, string name)
    {
        if (!condition) throw new Exception("FAILED: " + name);
        Console.WriteLine("PASS: " + name);
    }

    public static int Run()
    {
        try
        {
            var now = new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
            var s = new PetState { LastUpdatedUtc = now, Seed = 1 };
            var e = new PetEngine(s);
            Check(s.Stage == LifeStage.Egg, "starts as egg");
            e.AdvanceTo(now.AddMinutes(2));
            Check(s.Stage == LifeStage.Baby, "hatches");
            Check(!e.AdvanceTo(now.AddMinutes(1)), "clock rollback ignored");
            s.Plays = 3;
            e.AdvanceTo(now.AddMinutes(120));
            Check(s.Stage == LifeStage.Teen && s.Temperament == Temperament.Playful, "care-dependent teen");
            s.Poop = 12;
            s.Sick = 20;
            e.Care(CareAction.Clean, now);
            Check(s.Poop == 0 && s.Cleans == 1 && s.Sick == 15, "original cleaning");
            e.Care(CareAction.Feed, now);
            Check(s.Poop == 1, "feeding creates poop");
            s.Full = 650;
            e.Care(CareAction.Feed, now);
            Check(s.Full == 700 && s.Hunger == "Very Full", "original fullness and hunger thresholds");
            s.Sick = 100;
            e.Care(CareAction.Medicine, now);
            Check(s.Sick == 0, "medicine");
            s.Full = 1050;
            // Pick a local daytime hour to ensure feeding is available.
            var daytime = new DateTimeOffset(DateTime.Today.AddHours(12));
            e.Care(CareAction.Feed, daytime);
            Check(s.Stage == LifeStage.Dead && s.Health == 0, "overfeeding is terminal");
            e.Care(CareAction.Medicine, daytime);
            Check(s.Health == 0, "dead pet cannot be revived");
            var choices = new PetState { Seed = 1, Temperament = Temperament.Playful };
            Check(PetEngine.ChooseSpecies(choices) == Species.Rabbit, "playful species");
            choices.Temperament = Temperament.Relaxed;
            Check(PetEngine.ChooseSpecies(choices) == Species.Turtle, "relaxed species");
            choices.Seed = 97;
            Check(PetEngine.ChooseSpecies(choices) == Species.Alien, "rare alien");
            choices.Seed = 1; choices.Plays = 8; choices.Meals = 5; choices.Cleans = 3;
            choices.Sick = 0; choices.Happiness = 90;
            Check(PetEngine.ChooseSpecies(choices) == Species.Dragon, "rare dragon");
            var adult = new PetState { LastUpdatedUtc = now, Count = 1439, Seed = 1, Temperament = Temperament.Curious };
            new PetEngine(adult).AdvanceTo(now.AddMinutes(1));
            Check(adult.Stage == LifeStage.Adult && adult.Discoveries.Contains(adult.Species), "adult discovery");
            foreach (var species in Enum.GetValues<Species>().Where(x => x != Species.Unknown))
            {
                adult.Species = species;
                Check(Sprites.Frame(adult, false, 1, "").SelectMany(x => x).All(c => c >= 32 && c <= 126), "ASCII sprite: " + species);
            }
            Check(ConsoleRenderer.Bar(0, 30) == "[..........]" &&
                  ConsoleRenderer.Bar(12, 30) == "[####......]" &&
                  ConsoleRenderer.Bar(21, 30) == "[#######...]" &&
                  ConsoleRenderer.Bar(30, 30) == "[##########]", "poop bar scales from 0 to 30");
            var dirty = new PetState { Count = 1440, Species = Species.Cat, Poop = 1 };
            var body = Sprites.Frame(dirty, false, 1, "");
            string[] scene = ConsoleRenderer.Scene(dirty, body, 40, 5, 0);
            Check(scene[^1].Contains("@@@@@") && scene.Any(line => line.Contains("! ~")) && scene.Any(line => line.Contains("o.o")), "small poop visible without covering pet");
            dirty.Poop = 11;
            scene = ConsoleRenderer.Scene(dirty, body, 40, -5, 0);
            Check(scene[^1].Split("@@@@@@@", StringSplitOptions.None).Length == 2, "one large poop pile");
            dirty.Poop = 21;
            scene = ConsoleRenderer.Scene(dirty, body, 40, 5, 1);
            Check(scene[^1].Split("@@@@@@@", StringSplitOptions.None).Length == 3, "two poop piles");
            new PetEngine(dirty).Care(CareAction.Clean, now);
            Check(ConsoleRenderer.Scene(dirty, body, 40, 0, 0).All(line => !line.Contains('@')), "cleaning removes all poop");
            Check(!Sprites.Poop(true, 0).SequenceEqual(Sprites.Poop(true, 1)) && !Sprites.Poop(false, 0).SequenceEqual(Sprites.Poop(false, 1)), "stink animates on both pile sizes");
            dirty.Poop = 21;
            Check(ConsoleRenderer.Scene(dirty, body, 20, 0, 0).All(line => line.Length == 20), "poop fits narrow terminal");
            Check(ConsoleRenderer.Scene(dirty, body, 20, 0, 0).Any(line => line.Contains("!")), "stink visible in narrow terminal");
            dirty.DeathReason = "Test";
            Check(ConsoleRenderer.Scene(dirty, Sprites.Frame(dirty, false, 1, ""), 40, 0, 0).All(line => !line.Contains('@')), "no poop on death screen");
            var path = Path.Combine(Path.GetTempPath(), "pet-test-" + Guid.NewGuid() + ".json");
            try
            {
                SaveManager.Save(path, adult);
                var restored = SaveManager.Load(path);
                Check(restored.Count == adult.Count && restored.LastUpdatedUtc == adult.LastUpdatedUtc &&
                      restored.Discoveries.SetEquals(adult.Discoveries) && restored.Full == adult.Full, "save round trip");
                File.WriteAllText(path, """{"Version":1,"AgeMinutes":1440,"Food":65,"Health":75,"Waste":2,"Species":"Fox","Discoveries":["Fox"]}""");
                var migrated = SaveManager.Load(path);
                Check(migrated.Version == 2 && migrated.Count == 1440 && migrated.Full == 650 && migrated.Sick == 50 && migrated.Poop == 6 && migrated.Discoveries.Contains(Species.Fox), "version 1 save migration");
            }
            finally { File.Delete(path); }
            var offline = new PetState { LastUpdatedUtc = now, Full = 0, Sick = 184, Count = 10 };
            new PetEngine(offline).AdvanceTo(now.AddHours(1));
            Check(offline.Stage == LifeStage.Dead, "offline starvation");
            return 0;
        }
        catch (Exception e) { Console.Error.WriteLine(e); return 1; }
    }
}
