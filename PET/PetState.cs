namespace PET;

public enum LifeStage { Egg, Baby, Teen, Adult, Dead }
public enum Temperament { Undecided, Playful, Relaxed, Curious }
public enum Species { Unknown, Cat, Dog, Rabbit, Duck, Turtle, Frog, Hamster, Owl, Fox, Dragon, Alien }
public enum CareAction { Feed, Clean, Medicine, Play }

public sealed class PetState
{
    public int Version { get; set; } = 2;
    public DateTimeOffset LastUpdatedUtc { get; set; } = DateTimeOffset.UtcNow;
    public int Seed { get; set; } = Random.Shared.Next();
    // Original PET counters; Count is now measured in elapsed game minutes.
    public int Count { get; set; }
    public int Full { get; set; } = 650;
    public int Poop { get; set; }
    public int Sick { get; set; }
    public int ChanceCheck { get; set; }

    [System.Text.Json.Serialization.JsonIgnore]
    public int Health => Math.Clamp(100 - Sick / 2, 0, 100);

    [System.Text.Json.Serialization.JsonIgnore]
    public string Hunger => Full switch
    {
        < 100 => "Starving!",
        < 200 => "Uncomfortably Hungry",
        < 300 => "Very Hungry",
        < 400 => "A Little Hungry",
        < 500 => "Not That Hungry",
        < 600 => "Satisfied",
        < 700 => "Comfortable",
        < 800 => "Very Full",
        < 900 => "Too Full",
        _ => "In A Food Coma!"
    };
    public int Happiness { get; set; } = 75;
    public int Meals { get; set; }
    public int Plays { get; set; }
    public int Cleans { get; set; }
    public int NeglectMinutes { get; set; }
    public Temperament Temperament { get; set; }
    public Species Species { get; set; }
    public string DeathReason { get; set; } = "";
    public HashSet<Species> Discoveries { get; set; } = new();

    public LifeStage Stage => DeathReason.Length > 0 ? LifeStage.Dead :
        Count < 2 ? LifeStage.Egg : Count < 120 ? LifeStage.Baby :
        Count < 1440 ? LifeStage.Teen : LifeStage.Adult;
}
