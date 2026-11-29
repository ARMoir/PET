namespace PET;

public sealed class PetEngine(PetState state)
{
    public PetState State { get; } = state;
    public const int MaxAgeMinutes = 30 * 24 * 60;

    public bool IsSleeping(DateTimeOffset time)
    {
        if (State.Stage is LifeStage.Egg or LifeStage.Dead) return false;
        int hour = time.ToLocalTime().Hour;
        bool nocturnal = State.Species is Species.Owl or Species.Hamster;
        return nocturnal ? hour >= 8 && hour < 16 : hour >= 23 || hour < 7;
    }

    public bool AdvanceTo(DateTimeOffset now)
    {
        if (now <= State.LastUpdatedUtc || State.Stage == LifeStage.Dead) return false;
        int minutes = (int)Math.Min(MaxAgeMinutes,
            Math.Floor((now - State.LastUpdatedUtc).TotalMinutes));
        for (int i = 0; i < minutes && State.Stage != LifeStage.Dead; i++)
        {
            State.LastUpdatedUtc = State.LastUpdatedUtc.AddMinutes(1);
            Step(State.LastUpdatedUtc);
        }
        return minutes > 0;
    }

    private void Step(DateTimeOffset now)
    {
        var s = State;
        s.AgeMinutes++;
        if (s.AgeMinutes < 2) return;
        bool asleep = IsSleeping(now);
        int hungerInterval = s.Species switch
        {
            Species.Rabbit => 7, Species.Turtle => 16, _ => 10
        };
        if (asleep) hungerInterval *= 2;
        if (s.AgeMinutes % hungerInterval == 0) s.Food = Math.Max(0, s.Food - 1);
        if (!asleep && s.AgeMinutes % (s.Species == Species.Dog ? 12 : 20) == 0)
            s.Happiness = Math.Max(0, s.Happiness - 1);
        if (!asleep && s.AgeMinutes % 90 == 0) s.Waste = Math.Min(9, s.Waste + 1);
        bool neglected = s.Food < 20 || s.Waste >= 3 || s.Happiness < 15;
        if (neglected) s.NeglectMinutes++;
        if (s.AgeMinutes % 10 == 0)
        {
            if (s.Food == 0) s.Health = Math.Max(0, s.Health - 8);
            else if (s.Food < 20 || s.Waste >= 3 || s.Food > 100)
                s.Health = Math.Max(0, s.Health - 2);
            else if (s.Food >= 40 && s.Waste == 0 && s.Happiness >= 30)
                s.Health = Math.Min(100, s.Health + 1);
        }
        if (s.Health == 0) { s.DeathReason = "Your pet was too unwell."; return; }
        if (s.AgeMinutes >= MaxAgeMinutes) { s.DeathReason = "Your pet reached old age."; return; }
        if (s.AgeMinutes == 120)
            s.Temperament = s.Plays >= 3 ? Temperament.Playful :
                s.Cleans >= 1 || s.Meals >= 2 ? Temperament.Curious : Temperament.Relaxed;
        if (s.AgeMinutes == 1440)
        {
            s.Species = ChooseSpecies(s);
            s.Discoveries.Add(s.Species);
        }
    }

    public static Species ChooseSpecies(PetState s)
    {
        if (s.Seed % 97 == 0) return Species.Alien;
        if (s.Health >= 95 && s.Happiness >= 85 && s.NeglectMinutes < 30 &&
            s.Plays >= 8 && s.Meals >= 5 && s.Cleans >= 3) return Species.Dragon;
        Species[] options = s.Temperament switch
        {
            Temperament.Playful => new[] { Species.Dog, Species.Rabbit, Species.Frog },
            Temperament.Curious => new[] { Species.Fox, Species.Hamster, Species.Duck },
            _ => new[] { Species.Cat, Species.Turtle, Species.Owl }
        };
        return options[(int)((uint)s.Seed % (uint)options.Length)];
    }

    public string Care(CareAction action, DateTimeOffset now)
    {
        var s = State;
        if (s.Stage == LifeStage.Dead) return "Your pet has passed away. Press N for a new egg.";
        if (s.Stage == LifeStage.Egg) return "The egg is not ready yet.";
        if (IsSleeping(now) && action is CareAction.Feed or CareAction.Play)
            return "Shh... your pet is sleeping.";
        switch (action)
        {
            case CareAction.Feed:
                if (s.Food <= 80) s.Meals++;
                s.Food += 20;
                if (s.Food > 115)
                {
                    s.Health = 0;
                    s.DeathReason = "Your pet was overfed.";
                    return s.DeathReason;
                }
                if (s.Food > 100) { s.Health = Math.Max(1, s.Health - 10); return "Too much food!"; }
                return "Yum!";
            case CareAction.Clean:
                if (s.Waste == 0) return "Already clean.";
                s.Waste = 0;
                s.Cleans++;
                return "Much better!";
            case CareAction.Medicine:
                if (s.Health >= 90) return "No medicine needed.";
                s.Health = Math.Min(100, s.Health + 20);
                return "Feeling a little better.";
            case CareAction.Play:
                if (s.Happiness >= 90) return "Already having a great time.";
                s.Happiness = Math.Min(100, s.Happiness + 20);
                s.Food = Math.Max(0, s.Food - 3);
                s.Plays++;
                return "That was fun!";
            default: return "";
        }
    }
}
