using System.Text.Json.Serialization;

namespace DesktopPets;

public sealed class PetConfig
{
    public double PetWidth { get; set; } = 112;
    public double PetHeight { get; set; } = 148;
    public double WalkSpeed { get; set; } = 65;
    public double ChaseSpeed { get; set; } = 105;
    public double AnimationFps { get; set; } = 6;
    public double RelayIntervalSeconds { get; set; } = 8;
    public double EatDurationSeconds { get; set; } = 2;
    public double IdleChance { get; set; } = .08;
    public double SleepChance { get; set; } = .025;
    public List<string> Lines { get; set; } = [];
    public List<PetDefinition> Pets { get; set; } = [];
}

public sealed class PetDefinition
{
    public string Name { get; set; } = "桌宠";
    public string Color { get; set; } = "#7C5CFC";
    public Dictionary<string, List<string>> Animations { get; set; } = [];
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum PetAction { Walk, Idle, Sleep, Drag, Poop, Chase, Eat }
