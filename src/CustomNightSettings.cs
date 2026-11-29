using System.Linq;
using System.Reflection;
using CustomNight.Util;

namespace CustomNight;

public enum SettingType
{
    AI,
    General,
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

public sealed class CustomNightSettings
{
    public int GetAi(AnimatronicID animid) => SelectedAiLevels[(int)animid];
    public void SetAi(AnimatronicID animid,int ai) => SelectedAiLevels[(int)animid] = ai;

    
    public static readonly (FieldInfo Field, SettingAttribute Attr)[] Settings =
        typeof(CustomNightSettings)
            .GetFields(BindingFlags.Public | BindingFlags.Instance)
            .Select(field => (Field: field, Attr: field.GetCustomAttribute<SettingAttribute>()))
            .Where(x => x.Attr != null)
            .ToArray();
    
    private int[] SelectedAiLevels = [.. Enumerable.Repeat(-1, AiManager.AnimatronicIDs.Length)];

    [Setting(SettingType.General, "Night minutes", 1, 360)]
    public float NightTime = 6;
    
    [Setting(SettingType.General, "Starting power", 0, 10000, 5)]
    public float StartingPower = 100;

    [Setting(SettingType.General, "Max power", 0, 10000, 5)]
    public float MaxPower = 100;

    [Setting(SettingType.General, "Starting generator reserve", 0, 10000, 5)]
    public float StartingReserveEnergy = 0f;

    [Setting(SettingType.General, "Grace period", 1, 30)]
    public float GracePeriod = 9;
    
    [Setting(SettingType.General, "Freddy wind rate", 0, 10,0.01f)]
    public float WindRate = 0.2f;
    
    [Setting(SettingType.General, "Freddy unwind rate", 0, 10, 0.01f)]
    public float UnWindRate = 0.06f;

    [Setting(SettingType.General, "Infinite purple guy energy")]
    public bool InfiniteEnergy = false;

    [Setting(SettingType.General, "Disable wordle")]
    public bool DisableWordle = false;

    [Setting(SettingType.General, "Force janitor last man standing")]
    public bool ForceJanitorLms = false;
    
    [Setting(SettingType.General, "Alternative freddy movement")]
    public bool AlternativeFreddy = false;
    
}
