using System;
using System.Globalization;
using System.IO;
using Il2CppFishNet;
using Il2CppScheduleOne.GameTime;
using Il2CppScheduleOne.Levelling;
using Il2CppScheduleOne.Money;
using Il2CppScheduleOne.PlayerScripts.Health;
using Il2CppScheduleOne.Persistence;
using Il2CppScheduleOne.PlayerScripts;
using MelonLoader;
using MelonLoader.Utils;
using UnityEngine;

[assembly: MelonInfo(typeof(ScheduleCashKit.CashMenu), "Schedule I Cash Kit", "0.4.1", "Manixpcshot")]
[assembly: MelonGame("TVGS", "Schedule I")]

namespace ScheduleCashKit;

public sealed partial class CashMenu : MelonMod
{
    private const int MaximumCash = 1_000_000;
    private readonly string settingsPath = Path.Combine(MelonEnvironment.UserDataDirectory, "ScheduleCashKit.json");
    private KitSettings settings = new();
    private KitOptions Options => settings.Options;
    private bool open;
    private bool cursorWasVisible;
    private CursorLockMode previousLock;
    private float visibility;
    private int tab;
    private int amountValue = 1000;
    private bool holdCash;
    private bool holdStamina;
    private (Func<bool> Confirm, string Success, float Deadline)? pendingChange;
    private float nextMaintenance;
    private float nextRefresh;
    private string message = "";
    private bool failed;

    public override void OnInitializeMelon()
    {
        try { settings = KitSettings.Read(settingsPath); }
        catch (Exception exception) { LoggerInstance.Warning("Settings could not be loaded: " + exception.Message); }
        amountValue = Options.Amount;
        favorites.UnionWith(settings.Favorites);
        LoggerInstance.Msg("F5 or F8 opens Cash Kit. Gameplay controls require a solo world.");
    }

    public override void OnUpdate()
    {
        if (Input.GetKeyDown(KeyCode.F5) || Input.GetKeyDown(KeyCode.F8))
        {
            if (open) Close();
            else Open();
        }

        UpdateHud();
        AnimateButton();
        MaintainPlayer();
        VerifyPendingChange();
        CheckAchievementSave();
        if (overlay == null)
            return;

        visibility = Options.Motion
            ? Mathf.MoveTowards(visibility, open ? 1f : 0f, Time.unscaledDeltaTime * 7f * Design.Speed / 100f)
            : open ? 1f : 0f;
        AnimateCard();
        if (!open && visibility <= 0f)
        {
            if (overlay.activeSelf) overlay.SetActive(false);
            return;
        }

        if (open)
        {
            UpdateMenuDrag();
            AnimatePage();
        }

        if (open && Time.unscaledTime >= nextRefresh)
        {
            nextRefresh = Time.unscaledTime + 0.18f;
            Refresh();
        }
    }

    public override void OnLateUpdate()
    {
        if (!open)
            return;
        if (Cursor.lockState != CursorLockMode.None) Cursor.lockState = CursorLockMode.None;
        if (!Cursor.visible) Cursor.visible = true;
    }

    public override void OnSceneWasUnloaded(int buildIndex, string sceneName)
    {
        Close();
        visibility = 0f;
        if (overlay != null) overlay.SetActive(false);
        holdCash = false;
        holdStamina = false;
        pendingChange = null;
        ResetItemCatalog();
    }

    public override void OnApplicationQuit()
    {
        Close();
        DisposeAchievementCallback();
    }

    private void Open()
    {
        try
        {
            var loads = LoadManager.Instance;
            if (loads != null && loads.IsLoading)
                return;
            if (overlay == null) BuildPanel();
            previousLock = Cursor.lockState;
            cursorWasVisible = Cursor.visible;
            message = "";
            overlay!.SetActive(true);
            fade!.blocksRaycasts = true;
            open = true;
            Refresh();
        }
        catch (Exception exception)
        {
            if (overlay != null) UnityEngine.Object.Destroy(overlay);
            overlay = null;
            Close();
            LoggerInstance.Error(exception.ToString());
        }
    }

    private void Close()
    {
        if (!open)
            return;
        CancelAchievementConfirmation();
        FinishDrag();
        RememberAmount();
        open = false;
        if (fade != null) fade.blocksRaycasts = false;
        Cursor.lockState = previousLock;
        Cursor.visible = cursorWasVisible;
    }

    private static Player? SoloPlayer()
    {
        var loads = LoadManager.Instance;
        if (loads == null || !loads.IsGameLoaded || loads.IsLoading ||
            !InstanceFinder.IsServer || !InstanceFinder.IsClient)
            return null;

        var clients = InstanceFinder.ServerManager?.Clients;
        return clients != null && clients.Count == 1 ? Player.Local : null;
    }

    private void InSolo(Func<Player, string> action)
    {
        var player = SoloPlayer();
        if (player == null)
        {
            Report("Load a solo world to use gameplay controls.", true);
            return;
        }

        try
        {
            string result = action(player);
            Report(result);
            LoggerInstance.Msg(result);
        }
        catch (Exception exception)
        {
            Report(exception.Message, true);
            LoggerInstance.Warning(exception.ToString());
        }
    }

    private void ChangeCash(bool set, int? preset = null)
    {
        if (preset == null && !TryAmount(out _))
        {
            Report("Enter a whole-dollar amount from 0 to 1,000,000.", true);
            return;
        }

        int value = preset ?? amountValue;
        InSolo(_ =>
        {
            var wallet = MoneyManager.Instance ?? throw new InvalidOperationException("Wallet unavailable.");
            float current = wallet.cashBalance;
            double target = set ? value : (double)current + value;
            if ((!set && value == 0) || target < 0 || target > MaximumCash)
                throw new InvalidOperationException("The resulting cash must be between $0 and $1,000,000.");
            if (Math.Abs(target - current) < 0.01)
                return $"Cash is already {FormatCash(current)}.";
            wallet.ChangeCashBalance((float)target - current, true, false);
            float actual = wallet.cashBalance;
            if (Math.Abs(actual - target) > 0.08)
                throw new InvalidOperationException("The game did not apply that amount.");
            return $"Cash updated from {FormatCash(current)} to {FormatCash(actual)}.";
        });
    }

    private void AddBank() => InSolo(_ =>
    {
        RequireNoPendingChange();
        if (!TryAmount(out int value) || value <= 0)
            throw new InvalidOperationException("Enter a positive whole-dollar amount.");
        var wallet = MoneyManager.Instance ?? throw new InvalidOperationException("Wallet unavailable.");
        float before = wallet.sync___get_value_onlineBalance();
        double target = (double)before + value;
        if (target > MaximumCash)
            throw new InvalidOperationException("The resulting bank balance cannot exceed $1,000,000.");
        wallet.CreateOnlineTransaction("Cash Kit", value, 1, "Solo deposit");
        pendingChange = (() => wallet != null && wallet.sync___get_value_onlineBalance() >= target - 0.08,
            $"Bank deposit confirmed: {FormatCash(value)}.", Time.unscaledTime + 2f);
        return "Bank deposit submitted.";
    });

    private void AddXp(int value) => InSolo(_ =>
    {
        RequireNoPendingChange();
        var levels = LevelManager.Instance ?? throw new InvalidOperationException("XP is unavailable.");
        int before = levels.TotalXP;
        levels.AddXP(value);
        pendingChange = (() => levels != null && levels.TotalXP >= (long)before + value,
            $"XP boost confirmed: +{value:N0} XP.", Time.unscaledTime + 2f);
        return "XP boost submitted.";
    });

    private void RequireNoPendingChange()
    {
        if (pendingChange != null)
            throw new InvalidOperationException("Wait for the previous bank or XP change to finish.");
    }

    private void VerifyPendingChange()
    {
        if (pendingChange is not { } change)
            return;

        if (SoloPlayer() == null)
        {
            pendingChange = null;
            return;
        }

        if (change.Confirm())
        {
            pendingChange = null;
            Report(change.Success);
            LoggerInstance.Msg(change.Success);
        }
        else if (Time.unscaledTime >= change.Deadline)
        {
            pendingChange = null;
            Report("The game did not confirm the requested change.", true);
        }
    }

    private void Heal() => InSolo(player =>
    {
        var health = player.Health;
        if (health == null || health.CurrentHealth <= 0f)
            throw new InvalidOperationException("Heal requires a living player.");
        health.SetHealth(PlayerHealth.MaxHealth);
        return $"Health is now {health.CurrentHealth:0}/{PlayerHealth.MaxHealth:0}.";
    });

    private void ClearWanted() => InSolo(player =>
    {
        var crime = player.CrimeData ?? throw new InvalidOperationException("Wanted status is unavailable.");
        crime.SetPursuitLevel(default);
        return $"Pursuit level: {crime.CurrentPursuitLevel}.";
    });

    private void SetClock(int value) => InSolo(_ =>
    {
        var clock = TimeManager.Instance ?? throw new InvalidOperationException("Clock is unavailable.");
        clock.SetTime_Server(value);
        return $"Clock set to {value / 100:00}:{value % 100:00}.";
    });

    private void ToggleCash() => InSolo(_ =>
    {
        holdCash = !holdCash;
        return holdCash ? "Cash will refill below $99,999 in this session." : "Cash refill disabled.";
    });

    private void ToggleStamina() => InSolo(_ =>
    {
        holdStamina = !holdStamina;
        return holdStamina ? "Stamina refill enabled for this session." : "Stamina refill disabled.";
    });

    private void MaintainPlayer()
    {
        if ((!holdCash && !holdStamina) || Time.unscaledTime < nextMaintenance)
            return;
        nextMaintenance = Time.unscaledTime + 0.2f;
        var player = SoloPlayer();
        if (player == null)
        {
            holdCash = holdStamina = false;
            return;
        }

        try
        {
            if (holdCash && MoneyManager.Instance is { } wallet && wallet != null && wallet.cashBalance < 99_999f)
                wallet.ChangeCashBalance(99_999f - wallet.cashBalance, false, false);
            if (holdStamina && PlayerMovement.Instance is { } movement && movement != null &&
                movement.CurrentStaminaReserve < PlayerMovement.StaminaReserveMax)
                movement.SetStamina(PlayerMovement.StaminaReserveMax);
        }
        catch (Exception exception)
        {
            holdCash = holdStamina = false;
            Report("Automatic refills stopped. See the MelonLoader log.", true);
            LoggerInstance.Warning(exception.ToString());
        }
    }

    private bool TryAmount(out int value)
    {
        if (!int.TryParse(amount?.text, NumberStyles.None, CultureInfo.InvariantCulture, out value) ||
            value < 0 || value > MaximumCash)
            return false;
        amountValue = value;
        return true;
    }

    private void RememberAmount()
    {
        if (amount != null && TryAmount(out int value) && Options.Amount != value)
            SetOptions(Options with { Amount = value });
    }

    private bool SetOptions(KitOptions updated)
    {
        settings.Options = updated.Validate();
        ApplyAppearance();
        return SaveSettings();
    }

    private bool SaveSettings()
    {
        try { settings.Write(settingsPath); return true; }
        catch (Exception exception)
        {
            Report("Settings could not be saved.", true);
            LoggerInstance.Warning(exception.ToString());
            return false;
        }
    }

    private void Report(string text, bool error = false)
    {
        message = text;
        failed = error;
        nextRefresh = 0;
    }

    private static string FormatCash(float value) => "$" + value.ToString("N2", CultureInfo.InvariantCulture);
}
