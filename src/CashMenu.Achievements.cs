using System;
using System.Collections.Generic;
using System.Linq;
using Il2CppInterop.Runtime;
using Il2CppSteamworks;
using Il2CppTMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace ScheduleCashKit;

public sealed partial class CashMenu
{
    private const uint ScheduleAppId = 3164500;
    private const int AchievementPageSize = 4;
    private const string AllAchievementKey = "*";
    private sealed record AchievementEntry(string Id, string Name, string Description, bool Unlocked);

    private AchievementEntry[] achievements = Array.Empty<AchievementEntry>();
    private AchievementEntry[] achievementResults = Array.Empty<AchievementEntry>();
    private string? selectedAchievement;
    private string? achievementConfirmation;
    private float confirmAchievementUntil;
    private float refreshAchievementsAt;
    private float achievementSaveDeadline;
    private int acceptedAchievements;
    private int refusedAchievements;
    private bool achievementsReady;
    private bool lockedAchievementsOnly;
    private bool awaitingAchievementSave;
    private bool achievementReadErrorLogged;
    private int achievementPage;
    private Callback<UserStatsStored_t>? achievementCallback;
    private TMP_InputField? achievementSearch;
    private TextMeshProUGUI? achievementCounter;
    private TextMeshProUGUI? achievementPageLabel;
    private TextMeshProUGUI? achievementFilterLabel;
    private TextMeshProUGUI? achievementName;
    private TextMeshProUGUI? achievementDescription;
    private TextMeshProUGUI? achievementState;
    private TextMeshProUGUI? unlockOneLabel;
    private TextMeshProUGUI? unlockAllLabel;
    private Button? unlockOneButton;
    private Button? unlockAllButton;
    private Button? previousAchievementPage;
    private Button? nextAchievementPage;
    private readonly Button[] achievementRows = new Button[AchievementPageSize];
    private readonly TextMeshProUGUI[] achievementLabels = new TextMeshProUGUI[AchievementPageSize];
    private readonly TextMeshProUGUI[] achievementStates = new TextMeshProUGUI[AchievementPageSize];

    private void BuildAchievements(RectTransform page)
    {
        Text(page, "Achievements", -160, 160, 270, 42, 29, White, bold: true);
        achievementCounter = Text(page, "", -160, 126, 450, 21, 12, Muted);
        achievementSearch = FieldInput(page, "Achievement search", "", -160, 94, 252, 80, false);
        Action<string> searchChanged = _ => FilterAchievements(resetPage: true);
        achievementSearch.onValueChanged.AddListener(DelegateSupport.ConvertDelegate<UnityAction<string>>(searchChanged));
        MakeButton(page, "All states", 102, 94, 95, () =>
        {
            lockedAchievementsOnly = !lockedAchievementsOnly;
            FilterAchievements(resetPage: true);
        }, out var filter);
        achievementFilterLabel = filter;
        MakeButton(page, "Refresh", 207, 94, 101, () => RefreshAchievements(force: true));

        for (int i = 0; i < achievementRows.Length; i++)
        {
            int row = i;
            var button = MakeButton(page, "", -160, 47 - i * 37, 240, () => SelectAchievement(row), out var label);
            label.rectTransform.anchoredPosition = new Vector2(-30, 0);
            label.rectTransform.sizeDelta = new Vector2(158, 33);
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.overflowMode = TextOverflowModes.Ellipsis;
            achievementRows[i] = button;
            achievementLabels[i] = label;
            achievementStates[i] = Text(button.transform, "", 51, 0, 62, 24, 10, Muted, centered: true);
        }

        previousAchievementPage = MakeButton(page, "‹", -160, -115, 34, () => ChangeAchievementPage(-1));
        nextAchievementPage = MakeButton(page, "›", 46, -115, 34, () => ChangeAchievementPage(1));
        achievementPageLabel = Text(page, "", -122, -115, 164, 24, 12, Muted, centered: true);

        Block(page, "Achievement details", 91, -32, 217, 193, Surface);
        achievementName = Text(page, "Select an achievement", 102, 40, 194, 27, 15, White, bold: true);
        achievementName.overflowMode = TextOverflowModes.Ellipsis;
        achievementDescription = Text(page, "", 102, 4, 194, 42, 12, Muted);
        achievementDescription.enableWordWrapping = true;
        achievementDescription.overflowMode = TextOverflowModes.Ellipsis;
        achievementState = Text(page, "", 102, -28, 194, 19, 11, Muted);
        unlockOneButton = MakeButton(page, "Unlock selected", 102, -59, 195, () => ConfirmAchievementUnlock(all: false), out var one);
        unlockAllButton = MakeButton(page, "Unlock all...", 102, -102, 195, () => ConfirmAchievementUnlock(all: true), out var all, true);
        unlockOneLabel = one;
        unlockAllLabel = all;
    }

    private static bool IsScheduleSteam() =>
        Il2Cpp.SteamManager.Initialized && SteamUtils.GetAppID().m_AppId == ScheduleAppId;

    private void RefreshAchievements(bool force = false)
    {
        if (Time.unscaledTime >= refreshAchievementsAt || force)
        {
            refreshAchievementsAt = Time.unscaledTime + 2f;
            try
            {
                if (TryReadAchievements(out var current))
                {
                    if (!achievementsReady)
                        LoggerInstance.Msg($"Loaded {current.Length} Steam achievements.");
                    achievements = current;
                    achievementsReady = true;
                    achievementReadErrorLogged = false;
                    AttachAchievementCallback();
                    FilterAchievements(resetPage: false);
                }
                else
                {
                    achievementsReady = false;
                    achievements = Array.Empty<AchievementEntry>();
                    FilterAchievements(resetPage: false);
                }
            }
            catch (Exception exception)
            {
                achievementsReady = false;
                achievements = Array.Empty<AchievementEntry>();
                FilterAchievements(resetPage: false);
                if (!achievementReadErrorLogged)
                {
                    achievementReadErrorLogged = true;
                    LoggerInstance.Warning("Steam achievements: " + exception);
                }
            }
        }

        DrawAchievementActions();
    }

    private static bool TryReadAchievements(out AchievementEntry[] entries)
    {
        entries = Array.Empty<AchievementEntry>();
        if (!IsScheduleSteam())
            return false;

        uint total = SteamUserStats.GetNumAchievements();
        if (total == 0)
            return false;

        var result = new List<AchievementEntry>();
        for (uint index = 0; index < total; index++)
        {
            string id = SteamUserStats.GetAchievementName(index);
            if (string.IsNullOrEmpty(id) || !SteamUserStats.GetAchievement(id, out bool unlocked))
                return false;

            string name = SteamUserStats.GetAchievementDisplayAttribute(id, "name");
            string description = SteamUserStats.GetAchievementDisplayAttribute(id, "desc");
            result.Add(new AchievementEntry(id, string.IsNullOrWhiteSpace(name) ? id : name, description ?? "", unlocked));
        }
        entries = result.ToArray();
        return true;
    }

    private void FilterAchievements(bool resetPage)
    {
        if (resetPage)
        {
            CancelAchievementConfirmation();
            achievementPage = 0;
        }

        string query = achievementSearch?.text.Trim() ?? "";
        achievementResults = achievements.Where(entry => (!lockedAchievementsOnly || !entry.Unlocked) &&
            (entry.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
             entry.Description.Contains(query, StringComparison.OrdinalIgnoreCase) ||
             entry.Id.Contains(query, StringComparison.OrdinalIgnoreCase))).ToArray();
        achievementPage = Math.Clamp(achievementPage, 0, AchievementPages - 1);
        if (!achievementResults.Any(result => result.Id == selectedAchievement))
            selectedAchievement = null;
        DrawAchievements();
    }

    private int AchievementPages => Math.Max(1, (achievementResults.Length + AchievementPageSize - 1) / AchievementPageSize);

    private void ChangeAchievementPage(int direction)
    {
        CancelAchievementConfirmation();
        achievementPage = Math.Clamp(achievementPage + direction, 0, AchievementPages - 1);
        DrawAchievements();
    }

    private void SelectAchievement(int row)
    {
        int position = achievementPage * AchievementPageSize + row;
        if (position >= achievementResults.Length) return;
        CancelAchievementConfirmation();
        selectedAchievement = achievementResults[position].Id;
        DrawAchievements();
    }

    private void DrawAchievements()
    {
        int unlocked = achievements.Count(entry => entry.Unlocked);
        achievementCounter!.text = achievementsReady
            ? $"{unlocked} / {achievements.Length} unlocked"
            : "Steam achievements unavailable. Launch Schedule I from Steam.";
        achievementFilterLabel!.text = lockedAchievementsOnly ? "Locked only" : "All states";
        achievementPageLabel!.text = $"{achievementResults.Length} results   /   {achievementPage + 1} of {AchievementPages}";
        previousAchievementPage!.interactable = achievementPage > 0;
        nextAchievementPage!.interactable = achievementPage + 1 < AchievementPages;
        for (int row = 0; row < AchievementPageSize; row++)
        {
            var button = achievementRows[row];
            int position = achievementPage * AchievementPageSize + row;
            button.gameObject.SetActive(position < achievementResults.Length);
            if (position >= achievementResults.Length) continue;

            var entry = achievementResults[position];
            Color fill = entry.Id == selectedAchievement ? Color.Lerp(ThemeCard, Accent, .27f) : ThemeCard;
            button.image.color = fill;
            achievementLabels[row].color = ReadableLabel(fill);
            achievementLabels[row].text = entry.Name;
            achievementStates[row].text = entry.Unlocked ? "Unlocked" : "Locked";
            achievementStates[row].color = entry.Unlocked ? Accent : Color.Lerp(ThemeText, ThemePanel, .20f);
        }

        var selected = achievements.FirstOrDefault(entry => entry.Id == selectedAchievement);
        achievementName!.text = selected?.Name ?? "Select an achievement";
        achievementDescription!.text = selected?.Description ?? "";
        achievementState!.text = selected == null ? "" : selected.Unlocked ? "UNLOCKED" : "LOCKED";
        achievementState.color = selected?.Unlocked == true ? Accent : ThemeText;
        DrawAchievementActions();
    }

    private void DrawAchievementActions()
    {
        bool solo = SoloPlayer() != null;
        bool canUnlock = achievementsReady && !awaitingAchievementSave && solo;
        if (achievementConfirmation != null && Time.unscaledTime >= confirmAchievementUntil)
            CancelAchievementConfirmation();
        unlockOneButton!.interactable = canUnlock && achievements.Any(entry => entry.Id == selectedAchievement && !entry.Unlocked);
        unlockAllButton!.interactable = canUnlock && achievements.Any(entry => !entry.Unlocked);
        unlockOneLabel!.text = achievementConfirmation != null && achievementConfirmation == selectedAchievement
            ? "Confirm unlock" : "Unlock selected";
        unlockAllLabel!.text = achievementConfirmation == AllAchievementKey ? "Confirm unlock all" : "Unlock all...";
    }

    private void CancelAchievementConfirmation()
    {
        if (achievementConfirmation == null) return;
        achievementConfirmation = null;
        if (message == AchievementConfirmMessage)
            Report("");
    }

    private const string AchievementConfirmMessage = "This writes to your Steam profile. Press again to confirm.";

    private void ConfirmAchievementUnlock(bool all)
    {
        string? key = all ? AllAchievementKey : selectedAchievement;
        if (key == null || !achievementsReady || awaitingAchievementSave || SoloPlayer() == null)
            return;
        if (achievementConfirmation != key || Time.unscaledTime >= confirmAchievementUntil)
        {
            achievementConfirmation = key;
            confirmAchievementUntil = Time.unscaledTime + 10f;
            Report(AchievementConfirmMessage);
            return;
        }

        CancelAchievementConfirmation();
        try
        {
            if (!IsScheduleSteam() || !SteamUser.BLoggedOn() || !TryReadAchievements(out var current))
            {
                Report("Steam is offline or the achievement list has not loaded.", true);
                return;
            }

            var targets = current.Where(entry => !entry.Unlocked && (all || entry.Id == key)).ToArray();
            if (targets.Length == 0)
            {
                Report("All selected achievements are already unlocked.");
                return;
            }

            acceptedAchievements = 0;
            refusedAchievements = 0;
            foreach (var target in targets)
            {
                if (SteamUserStats.SetAchievement(target.Id)) acceptedAchievements++;
                else refusedAchievements++;
            }

            if (acceptedAchievements == 0)
            {
                Report("Steam did not accept the requested unlocks.", true);
                return;
            }

            awaitingAchievementSave = achievementCallback != null;
            achievementSaveDeadline = Time.unscaledTime + 15f;
            if (!SteamUserStats.StoreStats())
                FinishAchievementSave("Steam could not start saving the unlocks.", error: true);
            else if (awaitingAchievementSave)
                Report("Waiting for Steam to save the unlocks...");
            else
                FinishAchievementSave($"Submitted {acceptedAchievements} unlock(s) to Steam. Check your Steam profile.", error: refusedAchievements > 0);
        }
        catch (Exception exception)
        {
            FinishAchievementSave("Steam returned an error. Check the MelonLoader log.", error: true);
            LoggerInstance.Warning("Steam unlock: " + exception);
        }
    }

    private bool triedAchievementCallback;

    private void AttachAchievementCallback()
    {
        if (triedAchievementCallback) return;
        triedAchievementCallback = true;
        try
        {
            achievementCallback = Callback<UserStatsStored_t>.Create(
                DelegateSupport.ConvertDelegate<Callback<UserStatsStored_t>.DispatchDelegate>(new Action<UserStatsStored_t>(OnAchievementStatsStored)));
            LoggerInstance.Msg("Steam achievement save callback registered.");
        }
        catch (Exception exception)
        {
            LoggerInstance.Warning("Steam achievement save callback unavailable: " + exception.Message);
        }
    }

    private void OnAchievementStatsStored(UserStatsStored_t stored)
    {
        if (!awaitingAchievementSave || new CGameID(stored.m_nGameID).AppID().m_AppId != ScheduleAppId)
            return;

        if (stored.m_eResult != EResult.k_EResultOK)
        {
            FinishAchievementSave($"Steam save result: {stored.m_eResult}.", error: true);
            return;
        }

        string skipped = refusedAchievements > 0 ? $" {refusedAchievements} refused." : "";
        FinishAchievementSave($"Steam saved {acceptedAchievements} unlock(s).{skipped}", error: refusedAchievements > 0);
    }

    private void CheckAchievementSave()
    {
        if (awaitingAchievementSave && Time.unscaledTime >= achievementSaveDeadline)
            FinishAchievementSave("Steam did not confirm the save. Check your Steam profile.", error: true);
    }

    private void FinishAchievementSave(string detail, bool error)
    {
        awaitingAchievementSave = false;
        refreshAchievementsAt = 0f;
        Report(detail, error);
    }

    private void DisposeAchievementCallback()
    {
        achievementCallback?.Dispose();
        achievementCallback = null;
    }
}
