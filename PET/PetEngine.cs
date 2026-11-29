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
        return nocturnal ? hour >= 8 && hour < 16 : hour >= 23 || hour < 8;
    }

    public bool AdvanceTo(DateTimeOffset now)
    {
        if (now <= State.LastUpdatedUtc || State.Stage == LifeStage.Dead) return false;
        int minutes = (int)Math.Min(MaxAgeMinutes,
            Math.Floor((now - State.LastUpdatedUtc).TotalMinutes));
        for (int i = 0; i < minutes && State.Stage != LifeStage.Dead; i++)
        {
            State.LastUpdatedUtc = State.LastUpdatedUtc.AddMinutes(1);
            Time_Tick(State.LastUpdatedUtc);
        }
        return minutes > 0;
    }

    // The original Time_Tick loop, with animation moved out and time measured in minutes.
    private void Time_Tick(DateTimeOffset now)
    {
        var s = State;
        s.Count++;
        if (s.Count < 2) return;
        bool sleeping = IsSleeping(now);
        int hungerInterval = s.Species switch
        {
            Species.Rabbit => 7, Species.Turtle => 16, _ => 10
        };
        if (sleeping) hungerInterval *= 2;
        if (s.Count % hungerInterval == 0) s.Full -= 10;
        if (!sleeping && s.Count % (s.Species == Species.Dog ? 12 : 20) == 0)
            s.Happiness = Math.Max(0, s.Happiness - 1);

        // Original 0-9 chance table, sampled every five awake minutes.
        // A stable per-minute seed also makes offline catch-up reproducible.
        if (!sleeping && s.Count % 5 == 0)
        {
            s.ChanceCheck = new Random(unchecked(s.Seed * 397 ^ s.Count)).Next(10);
            switch (s.ChanceCheck)
            {
                case 0:
                case 1:
                    s.Full--;
                    break;
                case 2:
                case 3:
                    s.Poop = Math.Min(30, s.Poop + 1);
                    break;
                case 4:
                case 5:
                    s.Sick++;
                    break;
            }
        }

        if (s.Full < 200 || s.Poop > 10 || s.Happiness < 15) s.NeglectMinutes++;
        if (s.Count % 10 == 0)
        {
            // Original cumulative dirty-environment penalties, on a slower care clock.
            if (s.Poop > 10) s.Sick += 2;
            if (s.Poop > 20) s.Sick += 4;
            if (s.Full < 200 || s.Full > 1000) s.Sick += 4;
            else if (s.Full >= 400 && s.Poop == 0 && s.Happiness >= 30)
                s.Sick = Math.Max(0, s.Sick - 2);
            if (s.Sick > 100) s.Full -= 25;
        }
        s.Full = Math.Max(0, s.Full);
        s.Sick = Math.Clamp(s.Sick, 0, 200);
        if (s.Full == 0) { Dead("Your pet starved."); return; }
        if (s.Sick >= 200) { Dead("Your pet was too unwell."); return; }
        if (s.Count >= MaxAgeMinutes) { Dead("Your pet reached old age."); return; }

        switch (s.Count)
        {
            case 120:
                s.Temperament = s.Plays >= 3 ? Temperament.Playful :
                    s.Cleans >= 1 || s.Meals >= 2 ? Temperament.Curious : Temperament.Relaxed;
                break;
            case 1440:
                s.Species = ChooseSpecies(s);
                s.Discoveries.Add(s.Species);
                break;
        }
    }

    private void Dead(string reason)
    {
        State.DeathReason = reason;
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
        if (State.Stage == LifeStage.Dead) return "Your pet has passed away. Press N for a new egg.";
        if (State.Stage == LifeStage.Egg) return "The egg is not ready yet.";
        return action switch
        {
            CareAction.Feed => Feed(),
            CareAction.Clean => Clean(),
            CareAction.Medicine => Medicine(),
            CareAction.Play => IsSleeping(now) ? "Shh... your pet is sleeping." : Play(),
            _ => ""
        };
    }

    // The original Feed_Click, Clean_Click and Medicine_Click actions,
    // independent of Windows Forms.
    private string Feed()
    {
        if (State.Full <= 800) State.Meals++;
        State.Full += 50;
        State.Poop = Math.Min(30, State.Poop + 1);
        if (State.Full > 1050)
        {
            State.Sick = 200;
            Dead("Your pet was overfed.");
            return State.DeathReason;
        }
        return State.Full >= 900 ? "Too much food!" : "Yum!";
    }

    private string Clean()
    {
        bool dirty = State.Poop > 0;
        if (dirty) State.Cleans++;
        State.Poop = 0;
        State.Sick = Math.Max(0, State.Sick - 5);
        return dirty ? "Much better!" : "Already clean.";
    }

    private string Medicine()
    {
        if (State.Sick == 0) return "No medicine needed.";
        State.Sick = 0;
        return "Feeling much better.";
    }

    private string Play()
    {
        if (State.Happiness >= 90) return "Already having a great time.";
        State.Happiness = Math.Min(100, State.Happiness + 20);
        State.Full = Math.Max(0, State.Full - 30);
        State.Plays++;
        if (State.Full == 0) Dead("Your pet starved.");
        return "That was fun!";
    }
}
