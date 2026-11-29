using System.Linq;
using System.Reflection;
using CustomNight.Util;

namespace CustomNight;



[AttributeUsage(AttributeTargets.Field)]
public sealed class SettingAttribute(CustomNightPanel.Tab tab, string name, float min = 0, float max = 1, float step = 1) : Attribute
{
    public CustomNightPanel.Tab Tab { get; } = tab;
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
    public float GetAi(AnimatronicID animid) => SelectedAiLevels[(int)animid];
    public void SetAi(AnimatronicID animid,float ai) => SelectedAiLevels[(int)animid] = ai;

    
    public static readonly (FieldInfo Field, SettingAttribute Attr)[] Settings =
        typeof(CustomNightSettings)
            .GetFields(BindingFlags.Public | BindingFlags.Instance)
            .Select(field => (Field: field, Attr: field.GetCustomAttribute<SettingAttribute>()))
            .Where(x => x.Attr != null)
            .ToArray();
    
    private float[] SelectedAiLevels = [.. Enumerable.Repeat(-1f, AiManager.AnimatronicIDs.Length)];

    [Setting(CustomNightPanel.Tab.General, "Night minutes", 1, 360)]
    public float NightTime = 6;

    [Setting(CustomNightPanel.Tab.General, "Grace period", 1, 30)]
    public float GracePeriod = 9;

    [Setting(CustomNightPanel.Tab.General, "Infinite purple guy energy")]
    public bool InfiniteEnergy = false;

    [Setting(CustomNightPanel.Tab.General, "Disable wordle")]
    public bool DisableWordle = false;

    [Setting(CustomNightPanel.Tab.General, "Force janitor last man standing")]
    public bool ForceJanitorLms = false;
    
    [Setting(CustomNightPanel.Tab.General, "Disable freddy winding")]
    public bool DisableFreddyWind = false;

    [Setting(CustomNightPanel.Tab.Power, "Starting power", 0, 10000, 5)]
    public float StartingPower = 100;

    [Setting(CustomNightPanel.Tab.Power, "Max power", 0, 10000, 5)]
    public float MaxPower = 100;

    [Setting(CustomNightPanel.Tab.Power, "Starting generator reserve", 0, 10000, 5)]
    public float StartingReserveEnergy = 0f;
}
