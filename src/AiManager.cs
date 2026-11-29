using System.Collections.Generic;

namespace CustomNight.Util;

public enum AnimatronicID { Freddy, Bonnie, Chica, Foxy, Zap, Golden }

public sealed class AnimatronicProfile(float baseCooldown, float decayRate,string displayName = null,string iconName = null, Action<Animatronic, float> onAiSet = null)
{
    public string DisplayName { get; } = displayName;
    public string IconName { get; } = iconName;
    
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
        
    };


    public static void SetCustomAiLevel(this AnimatronicID animID, float ai)
    {
        if (ai < 0) return;
        Animatronic animatronic = animID.GetAnimatronic();
        AnimatronicProfile animProfile = animID.GetProfile();

#if MELON
        Melon<CustomNightCore>.Logger.Msg($"SET {animID.ToString()} AI {ai} || MOVEMENT {animProfile.GetCooldown(ai)}s");
#endif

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
    public static Animatronic GetAnimatronic(this AnimatronicID id) => AnimatronicManager.Instance?.Animatronics[(int)id];
    
    public static AnimatronicProfile GetProfile(this AnimatronicID id) =>
        Profiles.TryGetValue(id, out AnimatronicProfile profile) ? profile : new(10f, 0f);
    
    public static float GetMaxMovementCooldown(this AnimatronicID id, float ai) => ai < 0 ? id.GetAnimatronic().currentMovementWaitTime.Value : id.GetProfile().GetMaxCooldown(ai);
}

