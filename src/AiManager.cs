using System.Collections.Generic;
using System.Linq;
namespace CustomNight;

public enum AnimatronicID { Freddy, Bonnie, Chica, Foxy, Zap, Golden}

public sealed class AnimatronicProfile(float baseCooldown, float night7Cooldown,string displayName = null,string iconName = null,int maxAi = 100,bool isSystem = false, Action<Animatronic, float> onAiSet = null)
{
    public string DisplayName { get; } = displayName;
    public string IconName { get; } = iconName;
    
    public bool IsSystem { get; } = isSystem;

    public readonly int MaxAi = maxAi;

    private readonly float _decayRate = Mathf.Log(baseCooldown / night7Cooldown) / 20f;
    
    
    public Action<Animatronic, float> OnAiSet { get; } = onAiSet;
    
    
    public float GetCooldown(float ai) => ai switch
    {
        <= 0   => float.PositiveInfinity,
        >= 100 => 0.001f,
        _      => baseCooldown * Mathf.Exp(-_decayRate * ai),
    };

    public float GetMaxCooldown(float ai) => GetCooldown(ai) * 3;
}

public static class AiManager
{
    public static readonly AnimatronicID[] AnimatronicIDs = (AnimatronicID[])Enum.GetValues(typeof(AnimatronicID));
    
    
    private static readonly Dictionary<AnimatronicID, AnimatronicProfile> Profiles = new()
    {
        [AnimatronicID.Freddy] = new(15f, 5f, "Freddy","Freddy"),
        [AnimatronicID.Bonnie] = new(6f,  3.5f , "Bonnie","Bonnie"),
        [AnimatronicID.Chica]  = new(7f,  3.8f, "Chica","Chica"),
        [AnimatronicID.Foxy] = new(7f, 4.11f, "Foxy","Foxy", onAiSet:(anim, ai) =>
            anim.Cast<Foxy>().currentAttackAttempt.Value = (byte)GetFoxyPreAttacks(ai)),
        [AnimatronicID.Zap]    = new(10f, 4f , "Endo","Zap"),
        [AnimatronicID.Golden] = new(15f, 5f , "Golden Freddy","Golden"), //yeah i have no idea how golden freddy moves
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
        Profiles.TryGetValue(id, out AnimatronicProfile profile) ? profile : throw new ArgumentOutOfRangeException(nameof(id), id, "No profile registered for this animatronic.");
}

