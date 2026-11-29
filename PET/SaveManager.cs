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
        var s = JsonSerializer.Deserialize<PetState>(File.ReadAllText(path), Options)
            ?? throw new InvalidDataException("Empty save.");
        if (s.Version != 1 || s.AgeMinutes < 0 || s.AgeMinutes > PetEngine.MaxAgeMinutes ||
            s.Food is < 0 or > 135 || s.Health is < 0 or > 100 ||
            s.Happiness is < 0 or > 100 || s.Waste is < 0 or > 9 ||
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
