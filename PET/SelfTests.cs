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
            s.Waste = 3;
            e.Care(CareAction.Clean, now);
            Check(s.Waste == 0 && s.Cleans == 1, "cleaning");
            s.Health = 50;
            e.Care(CareAction.Medicine, now);
            Check(s.Health == 70, "medicine");
            s.Food = 100;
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
            choices.Health = 100; choices.Happiness = 90;
            Check(PetEngine.ChooseSpecies(choices) == Species.Dragon, "rare dragon");
            var adult = new PetState { LastUpdatedUtc = now, AgeMinutes = 1439, Seed = 1, Temperament = Temperament.Curious };
            new PetEngine(adult).AdvanceTo(now.AddMinutes(1));
            Check(adult.Stage == LifeStage.Adult && adult.Discoveries.Contains(adult.Species), "adult discovery");
            foreach (var species in Enum.GetValues<Species>().Where(x => x != Species.Unknown))
            {
                adult.Species = species;
                Check(Sprites.Frame(adult, false, 1, "").SelectMany(x => x).All(c => c >= 32 && c <= 126), "ASCII sprite: " + species);
            }
            var path = Path.Combine(Path.GetTempPath(), "pet-test-" + Guid.NewGuid() + ".json");
            try
            {
                SaveManager.Save(path, adult);
                var restored = SaveManager.Load(path);
                Check(restored.AgeMinutes == adult.AgeMinutes && restored.LastUpdatedUtc == adult.LastUpdatedUtc &&
                      restored.Discoveries.SetEquals(adult.Discoveries), "save round trip");
            }
            finally { File.Delete(path); }
            var offline = new PetState { LastUpdatedUtc = now, Food = 0, Health = 8, AgeMinutes = 10 };
            new PetEngine(offline).AdvanceTo(now.AddHours(1));
            Check(offline.Stage == LifeStage.Dead, "offline starvation");
            return 0;
        }
        catch (Exception e) { Console.Error.WriteLine(e); return 1; }
    }
}
