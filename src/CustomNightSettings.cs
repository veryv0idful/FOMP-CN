using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;

namespace CustomNight;

public enum SettingType
{
    AI,
    General,
    Animatronic
}

public sealed partial class CustomNightSettings{
    
    public int[] SelectedAiLevels = [.. Enumerable.Repeat(-1, AiManager.AnimatronicIDs.Length)];

    [Setting(SettingType.General, "Night minutes", 1, 360)]
    public float NightTime = 6;
    
    [Setting(SettingType.General, "Starting power", 0, 10000, 5)]
    public float StartingPower = 100;

    [Setting(SettingType.General, "Max power", 0, 10000, 5)]
    public float MaxPower = 100;

    [Setting(SettingType.General, "Starting generator reserve", 0, 10000, 5)]
    public float StartingReserveEnergy;
    
    [Setting(SettingType.General, "Max generator charge time",0,100)]
    public float MaxChargeTime = 23f;
    
    [Setting(SettingType.General, "Disable wordle")]
    public bool DisableWordle;
    
    [Setting(SettingType.General, "Infinite purple guy energy")]
    public bool InfiniteEnergy;

    [Setting(SettingType.General, "Force janitor last man standing")]
    public bool ForceJanitorLms;

    [Setting(SettingType.Animatronic, "Grace period", 1, 30)]
    public float GracePeriod = 9;
    
    [Setting(SettingType.Animatronic, "Freddy wind rate", 0, 10,0.01f)]
    public float WindRate = 0.2f;
    
    [Setting(SettingType.Animatronic, "Freddy unwind rate", 0, 10, 0.01f)]
    public float UnWindRate = 0.06f;
    
    [Setting(SettingType.Animatronic, "Alternative freddy movement")]
    public bool AlternativeFreddy;
    


    
}

public sealed partial class CustomNightSettings
{
    public static readonly (FieldInfo Field, SettingAttribute Attr)[] Settings =
        typeof(CustomNightSettings)
            .GetFields(BindingFlags.Public | BindingFlags.Instance)
            .Select(field => (Field: field, Attr: field.GetCustomAttribute<SettingAttribute>()))
            .Where(x => x.Attr != null)
            .ToArray();
    
    public int GetAi(AnimatronicID animid) => SelectedAiLevels[(int)animid];
    public void SetAi(AnimatronicID animid, int ai) => SelectedAiLevels[(int)animid] = ai;

    private static string SavePath => Path.Combine(AppContext.BaseDirectory, "customnight.json");

    private static readonly JsonSerializerOptions SaveOptions = new()
    {
        IncludeFields = true,
        WriteIndented = true
    };

    public void Save() => File.WriteAllText(SavePath, JsonSerializer.Serialize(this, SaveOptions));

    public static CustomNightSettings Load()
    {
        try
        {
            if (!File.Exists(SavePath)) return new();
            return JsonSerializer.Deserialize<CustomNightSettings>(File.ReadAllText(SavePath), SaveOptions) ??
                   new CustomNightSettings();
        }
        catch
        {
            return new();
        }
    }
}

[AttributeUsage(AttributeTargets.Field)]
public sealed class SettingAttribute(SettingType type, string name, float min = 0, float max = 1, float step = 1) : Attribute
{
    public SettingType Type { get; } = type;
    public string Name { get; } = name;
    public float Min { get; } = min;
    public float Max { get; } = max;
    public float Step { get; } = step;

    public bool IsToggle(FieldInfo field) => field.FieldType == typeof(bool);

    public float Read(FieldInfo field, object target) => field.GetValue(target) switch
    {
        bool boolvalue  => boolvalue ? 1f : 0f,
        float floatvalue => floatvalue,
        _       => throw new NotSupportedException(field.FieldType.Name)
    };

    public void Write(FieldInfo field, object target, float value)
    {
        if (IsToggle(field)) { field.SetValue(target, value >= 0.5f); return; }

        value = Mathf.Clamp(value, Min, Max);
        if (Step > 0) value = Min + Mathf.Round((value - Min) / Step) * Step;
        field.SetValue(target, value);
    }
}
