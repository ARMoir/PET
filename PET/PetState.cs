namespace PET;

public enum LifeStage { Egg, Baby, Teen, Adult, Dead }
public enum Temperament { Undecided, Playful, Relaxed, Curious }
public enum Species { Unknown, Cat, Dog, Rabbit, Duck, Turtle, Frog, Hamster, Owl, Fox, Dragon, Alien }
public enum CareAction { Feed, Clean, Medicine, Play }

public sealed class PetState
{
    public int Version { get; set; } = 1;
    public DateTimeOffset LastUpdatedUtc { get; set; } = DateTimeOffset.UtcNow;
    public int Seed { get; set; } = Random.Shared.Next();
    public int AgeMinutes { get; set; }
    public int Food { get; set; } = 75;
    public int Happiness { get; set; } = 75;
    public int Health { get; set; } = 100;
    public int Waste { get; set; }
    public int Meals { get; set; }
    public int Plays { get; set; }
    public int Cleans { get; set; }
    public int NeglectMinutes { get; set; }
    public Temperament Temperament { get; set; }
    public Species Species { get; set; }
    public string DeathReason { get; set; } = "";
    public HashSet<Species> Discoveries { get; set; } = new();

    public LifeStage Stage => DeathReason.Length > 0 ? LifeStage.Dead :
        AgeMinutes < 2 ? LifeStage.Egg : AgeMinutes < 120 ? LifeStage.Baby :
        AgeMinutes < 1440 ? LifeStage.Teen : LifeStage.Adult;
}
