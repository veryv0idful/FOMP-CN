using System.Collections;
using CustomNight.Util;

namespace CustomNight;

public static class CustomNightManager
{

  public static bool IsHost => MultiplayerManager.Instance && MultiplayerManager.Instance.IsHost;
  public static bool IsPlaying => GameManager.Instance && GameManager.Instance.isPlaying;
  public static bool IsPlayingAsHost => IsHost && IsPlaying;
  
  public static bool GracePeriodPassed => GameManager.Instance.currentGameTime.Value >= NightSettings.GracePeriod;
  public static CustomNightSettings NightSettings { get; private set; } = new();

  internal static IEnumerator SetUpCustomNight()
  {
    if (!IsHost) yield break;
    while (!IsPlaying) yield return null;

    foreach (AnimatronicID animID in AiManager.AnimatronicIDs) animID.SetCustomAiLevel(animID.GetSelectedAiLevel());

    SetNightProperties();
    DebugLogs();

    yield return new WaitForSeconds(NightSettings.GracePeriod);
    if (!IsPlayingAsHost) yield break;

    if (!AnimatronicManager.Instance.CanFindNightData(GameManager.Instance.gameNight, "Freddy", out AnimatronicData _)) InitInvalidNight();
  }

  private static void SetNightProperties()
  {
    if (!IsPlayingAsHost) return;

    GameManager.Instance.gameEndTime.Value = NightSettings.NightTime * 60;

    foreach (PlayerRoles role in PlayerRoleManager.Instance.participatingPlayers)
    {
      if (role is PlayerRoles.PurpleGuy or PlayerRoles.None) continue;

      PlayerBehaviour player = PlayerRoleManager.Instance.GetPlayerBehaviourFromRole(role);
      player.SetPower(NightSettings.StartingPower);
    }
    PowerUtil.SetReservePower(NightSettings.StartingReserveEnergy);

    if (NightSettings.DisableWordle == 1)
    {
      WordleSystem.Instance.gameState.Value = WordleSystem.WordleGameState.Loss;
      PurpleGuyWordleSystem.Instance.gameState.Value = PurpleGuyWordleSystem.WordleGameState.Loss;
    }
  }
  internal static void OnUpdateFixes()
  {
    if (!IsPlayingAsHost) return;
    
    if (NightSettings.ForceJanitorLms == 1 && PlayerRoleManager.Instance.CountPlayersAlive() > 1) PlayerRoleManager.Instance.janitorBehaviour.oxygenServer = 300;
    
    foreach (AnimatronicID animID in AiManager.AnimatronicIDs)
    {
      if (animID.GetSelectedAiLevel() == -1) continue;
      Animatronic animatronic = animID.GetAnimatronic();
      
      if (animatronic.timeLeftToMove.Value > animID.GetMaxMovementCoolDown(animID.GetSelectedAiLevel()) && GracePeriodPassed) animatronic.timeLeftToMove.Value = animID.GetMaxMovementCoolDown(animID.GetSelectedAiLevel());
    }

    if (NightSettings.DisableFreddyWind == 1) GlobalCameraSystem.Instance.server_FreddyWind = 0;

    if (NightSettings.InfiniteEnergy == 1 && PlayerRoleManager.Instance.purpleGuyBehaviour.energy.Value != 800)
    {
      PlayerRoleManager.Instance.purpleGuyBehaviour.energy.Value = 800;
    }

    foreach (PlayerRoles role in PlayerRoleManager.Instance.participatingPlayers)
    {
      if (role == PlayerRoles.PurpleGuy || role == PlayerRoles.None) continue;
      PlayerBehaviour playerBehaviour = PlayerRoleManager.Instance.GetPlayerBehaviourFromRole(role);
      playerBehaviour.SetPower(Mathf.Min(playerBehaviour.server_currentPower, NightSettings.MaxPower));
    }

    Zap endo = AnimatronicManager.Instance.zap;

    if (endo.enabled) endo.moveSpeed = 0;;
    
  }
  

  public static void InitInvalidNight()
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
    Melon<CustomNightCore>.Logger.Msg($"SET NIGHT TIME TO {NightSettings.NightTime * 60}s");
    Melon<CustomNightCore>.Logger.Msg($"SET GRACE PERIOD TO {NightSettings.GracePeriod}s");
    Melon<CustomNightCore>.Logger.Msg($"SET FOXY PREATTACKS TO {AiManager.GetFoxyPreAttacks(AnimatronicID.Foxy.GetSelectedAiLevel())} ATTACKS");
    Melon<CustomNightCore>.Logger.Msg($"SET MAX POWER TO {NightSettings.MaxPower}%");
    Melon<CustomNightCore>.Logger.Msg($"SET STARTING POWER TO {NightSettings.StartingPower}%");
    Melon<CustomNightCore>.Logger.Msg($"SET STARTING RESERVE POWER TO {NightSettings.StartingReserveEnergy}%");
    Melon<CustomNightCore>.Logger.Msg($"SET INFINITE PURPLE ENERGY TO {NightSettings.InfiniteEnergy == 1}");
    Melon<CustomNightCore>.Logger.Msg($"SET DISABLE WORDLE TO {NightSettings.DisableWordle == 1}");
#endif
  }
}