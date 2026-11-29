using System.Collections.Generic;
using System.Linq;
namespace CustomNight;

public enum AnimatronicID { Freddy, Bonnie, Chica, Foxy, Zap, Golden,Maintenance,Keypad }

public sealed class AnimatronicProfile(float baseCooldown, float decayRate,string displayName = null,string iconName = null,int maxAi = 100,bool isSystem = false, Action<Animatronic, float> onAiSet = null)
{
    public string DisplayName { get; } = displayName;
    public string IconName { get; } = iconName;
    
    public bool IsSystem { get; } = isSystem;

    public readonly int MaxAi = maxAi;
    
    
    public Action<Animatronic, float> OnAiSet { get; } = onAiSet;
    
    
    public float GetCooldown(float ai) => ai switch
    {
        <= 0   => float.PositiveInfinity,
        >= 100 => 0.001f,
        _      => baseCooldown * Mathf.Exp(-decayRate * ai),
    };

    public float GetMaxCooldown(float ai) => GetCooldown(ai) * 3;
}

public static class AiManager
{
    public static readonly AnimatronicID[] AnimatronicIDs = (AnimatronicID[])Enum.GetValues(typeof(AnimatronicID));
    
    
    private static readonly Dictionary<AnimatronicID, AnimatronicProfile> Profiles = new()
    {
        [AnimatronicID.Freddy] = new(20f, 0.0756f, "Freddy","Freddy"),
        [AnimatronicID.Bonnie] = new(6f,  0.0203f , "Bonnie","Bonnie"),
        [AnimatronicID.Chica]  = new(7f,  0.0254f, "Chica","Chica"),
        [AnimatronicID.Foxy] = new(10f, 0.0445f, "Foxy","Foxy", onAiSet:(anim, ai) =>
            anim.Cast<Foxy>().currentAttackAttempt.Value = (byte)GetFoxyPreAttacks(ai)),
        [AnimatronicID.Zap]    = new(15f, 0.0602f , "Endo","Zap"),
        [AnimatronicID.Golden] = new(20f, 0.0756f , "Golden Freddy","Golden"),
        [AnimatronicID.Maintenance] = new(0f, 0f , "Maintenance","Maintenance",50, true),
        [AnimatronicID.Keypad] = new(0f, 0f , "Security keypad","Keypad",50 , true),
    };


    public static void SetCustomAiLevel(this AnimatronicID animID, float ai)
    {
        if (ai < 0) return;
        AnimatronicProfile animProfile = animID.GetProfile();

#if MELON
        Melon<CustomNightCore>.Logger.Msg($"SET {animID.ToString()} AI {ai} || MOVEMENT {animProfile.GetCooldown(ai)}s");
#endif
        
        if (animProfile.IsSystem)
            return;
        
        
        Animatronic animatronic = animID.GetAnimatronic();
        if (ai == 0)
        {
            animatronic.enabled = false;
            if (!animatronic.IsZap) animatronic.Disable();
        }
        
        animProfile.OnAiSet?.Invoke(animatronic,ai);

        animatronic.currentDifficulty.Value = ai;
        animatronic.currentMovementWaitTime.Value = animProfile.GetCooldown(ai);
        animatronic.timeLeftToMove.Value = Mathf.Max(animProfile.GetMaxCooldown(ai), CustomNightManager.NightSettings.GracePeriod);
    }


    public static int GetFoxyPreAttacks(float ai) => Mathf.Max(Mathf.FloorToInt(ai / 100 * 8) - 1, 0);
    public static Animatronic GetAnimatronic(this AnimatronicID id) => !id.GetProfile().IsSystem ? AnimatronicManager.Instance?.Animatronics[(int)id] : null;
    
    public static AnimatronicProfile GetProfile(this AnimatronicID id) =>
        Profiles.TryGetValue(id, out AnimatronicProfile profile) ? profile : new(10f, 0f);
}

