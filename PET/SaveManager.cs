using System.Text.Json;
using System.Text.Json.Serialization;

namespace PET;

public static class SaveManager
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public static string DefaultPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PET", "pet.json");

    public static PetState Load(string path)
    {
        if (!File.Exists(path)) return new PetState();
        string json = File.ReadAllText(path);
        using var document = JsonDocument.Parse(json);
        var s = JsonSerializer.Deserialize<PetState>(json, Options)
            ?? throw new InvalidDataException("Empty save.");
        if (s.Version == 1)
        {
            // Preserve the first console version's age, discovery journal and care history.
            var root = document.RootElement;
            int age = root.GetProperty("AgeMinutes").GetInt32();
            int food = root.GetProperty("Food").GetInt32();
            int health = root.GetProperty("Health").GetInt32();
            int waste = root.GetProperty("Waste").GetInt32();
            if (age < 0 || age > PetEngine.MaxAgeMinutes || food is < 0 or > 135 ||
                health is < 0 or > 100 || waste is < 0 or > 9)
                throw new InvalidDataException("Invalid version 1 save.");
            s.Count = age;
            s.Full = Math.Min(1050, food * 10);
            s.Sick = (100 - health) * 2;
            s.Poop = waste * 3;
            s.Version = 2;
        }
        if (s.Version != 2 || s.Count < 0 || s.Count > PetEngine.MaxAgeMinutes ||
            s.Full is < 0 or > 1100 || s.Sick is < 0 or > 200 ||
            s.Happiness is < 0 or > 100 || s.Poop is < 0 or > 30 ||
            s.DeathReason is null || s.Discoveries is null ||
            !Enum.IsDefined(s.Species) || !Enum.IsDefined(s.Temperament))
            throw new InvalidDataException("Invalid or unsupported PET save.");
        return s;
    }

    public static void Save(string path, PetState state)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temp, JsonSerializer.Serialize(state, Options));
            File.Move(temp, path, true);
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }
}
