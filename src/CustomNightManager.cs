using System.Collections;
using System.Reflection;
using CustomNight.Util;

namespace CustomNight;

public static class CustomNightManager
{

  public static bool IsHost => MultiplayerManager.Instance && MultiplayerManager.Instance.IsHost;
  public static bool IsPlaying => GameManager.Instance && GameManager.Instance.isPlaying;
  public static bool IsPlayingAsHost => IsHost && IsPlaying;
  
  public static bool GracePeriodPassed => GameManager.Instance.currentGameTime.Value >= NightSettings.GracePeriod;
  public static CustomNightSettings NightSettings { get; private set; } = CustomNightSettings.Load();

  internal static IEnumerator SetUpCustomNight()
  {
    if (!IsHost) yield break;
    while (!IsPlaying) yield return null;

    foreach (AnimatronicID animID in AiManager.AnimatronicIDs) animID.SetCustomAiLevel(NightSettings.GetAi(animID));

    SetNightProperties();
    DebugLogs();

    yield return new WaitForSeconds(NightSettings.GracePeriod);
    if (!IsPlayingAsHost) yield break;

    if (!AnimatronicManager.Instance.CanFindNightData(GameManager.Instance.gameNight, "Freddy", out AnimatronicData _)) InitInvalidNight();
  }

  private static void SetNightProperties()
  {
    if (!IsPlayingAsHost) return;

    NightSettings.Save();
    GameManager.Instance.gameEndTime.Value = NightSettings.NightTime * 60;
    PlayerRoleManager.Instance.partsAndServiceBehaviour.generator.server_MaxChargeTime = NightSettings.MaxChargeTime;

    foreach (PlayerRoles role in PlayerRoleManager.Instance.participatingPlayers)
    {
      if (role is PlayerRoles.PurpleGuy or PlayerRoles.None) continue;

      PlayerBehaviour player = PlayerRoleManager.Instance.GetPlayerBehaviourFromRole(role);
      player.SetPower(NightSettings.StartingPower);
    }
    PowerUtil.SetReservePower(NightSettings.StartingReserveEnergy);

    if (NightSettings.DisableWordle)
    {
      WordleSystem.Instance.gameState.Value = WordleSystem.WordleGameState.Loss;
      PurpleGuyWordleSystem.Instance.gameState.Value = PurpleGuyWordleSystem.WordleGameState.Loss;
    }
  }
  internal static void OnUpdateFixes()
  {
    if (!IsPlayingAsHost) return;
    
    if (NightSettings.ForceJanitorLms && PlayerRoleManager.Instance.CountPlayersAlive() > 1) PlayerRoleManager.Instance.janitorBehaviour.oxygenServer = 300;
    
    Zap endo = AnimatronicManager.Instance.zap;
    if (!endo.enabled) endo.moveSpeed = 0;
    
    
    foreach (AnimatronicID animID in AiManager.AnimatronicIDs)
    {
      var AnimProfile = animID.GetProfile();
      if (NightSettings.GetAi(animID) < 0) continue;
      Animatronic animatronic = animID.GetAnimatronic();
      if (!animatronic) continue;
      
      if (animatronic.timeLeftToMove.Value > AnimProfile.GetMaxCooldown(NightSettings.GetAi(animID)) && GracePeriodPassed) animatronic.timeLeftToMove.Value = AnimProfile.GetMaxCooldown(NightSettings.GetAi(animID));
    }
    
    
    if (NightSettings.InfiniteEnergy && PlayerRoleManager.Instance.purpleGuyBehaviour.energy.Value != 800)
    {
      PlayerRoleManager.Instance.purpleGuyBehaviour.energy.Value = 800;
    }

    foreach (PlayerRoles role in PlayerRoleManager.Instance.participatingPlayers)
    {
      if (role == PlayerRoles.PurpleGuy || role == PlayerRoles.None) continue;
      PlayerBehaviour playerBehaviour = PlayerRoleManager.Instance.GetPlayerBehaviourFromRole(role);
      playerBehaviour.SetPower(Mathf.Min(playerBehaviour.server_currentPower, NightSettings.MaxPower));
    }
  }

  public static void ResetNightSettings() => NightSettings = new();
  

  private static void InitInvalidNight()
  {
    foreach (Animatronic anim in AnimatronicManager.Instance.Animatronics)
    {
      if (anim.gameplayLoop != null || anim.IsFoxy)
        continue;

      if (anim.IsZap || anim.IsGoldenFreddy)
        anim.Initialise();
      else
        anim.gameplayLoop = anim.StartCoroutine(anim.GameplayLoop());
    }
  }
  
  
  private static void DebugLogs()
  {
#if MELON
    foreach ((FieldInfo field, SettingAttribute attr) in CustomNightSettings.Settings)
      MelonLogger.Msg($"Set {attr.Name} to {field.GetValue(NightSettings)}");
#endif
  }
}