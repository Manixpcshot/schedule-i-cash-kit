using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Il2CppInterop.Runtime;
using Il2CppScheduleOne;
using Il2CppScheduleOne.ItemFramework;
using Il2CppScheduleOne.PlayerScripts;
using Il2CppTMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace ScheduleCashKit;

public sealed partial class CashMenu
{
    private const int ItemsPerPage = 4;
    private const int MaximumItemQuantity = 999;
    private sealed record CatalogItem(ItemDefinition Definition, string Id, string Name, string Category);
    private sealed record CatalogRow(Button Button, TextMeshProUGUI Label, Image Icon);
    private readonly HashSet<string> favorites = new(StringComparer.OrdinalIgnoreCase);
    private readonly CatalogRow[] itemRows = new CatalogRow[ItemsPerPage];
    private CatalogItem[] catalog = Array.Empty<CatalogItem>();
    private CatalogItem[] itemResults = Array.Empty<CatalogItem>();
    private string[] categories = { "All categories" };
    private CatalogItem? selectedItem;
    private bool favoritesOnly;
    private bool catalogReady;
    private int itemPage;
    private int itemCategory;
    private int itemQuantity = 1;
    private TMP_InputField? itemSearch;
    private TMP_InputField? itemQuantityField;
    private TextMeshProUGUI? resultLabel;
    private TextMeshProUGUI? categoryLabel;
    private TextMeshProUGUI? favoritesToggle;
    private TextMeshProUGUI? itemTitle;
    private TextMeshProUGUI? itemSubtitle;
    private TextMeshProUGUI? itemFavorite;
    private Image? itemPreview;
    private Button? grantItem;
    private Button? favoriteItem;

    private void BuildItems(RectTransform page)
    {
        Text(page, "Item catalog", -160, 160, 270, 42, 30, White, bold: true);
        Text(page, "NAME OR ITEM ID", -160, 125, 225, 21, 12, Muted, bold: true);
        itemSearch = FieldInput(page, "Item search", "", -160, 97, 270, 80, false);
        Action<string> searchChanged = _ => FilterItems(resetPage: true);
        itemSearch.onValueChanged.AddListener(DelegateSupport.ConvertDelegate<UnityAction<string>>(searchChanged));
        MakeButton(page, "Clear", 120, 97, 72, () => itemSearch.text = "");
        MakeButton(page, "All items", 201, 97, 107, () =>
        {
            favoritesOnly = !favoritesOnly;
            FilterItems(resetPage: true);
        }, out var filter);
        favoritesToggle = filter;

        MakeButton(page, "‹", -160, 53, 32, () => StepCategory(-1));
        categoryLabel = Text(page, "", -121, 53, 174, 28, 12, White, centered: true);
        MakeButton(page, "›", 59, 53, 32, () => StepCategory(1));

        for (int i = 0; i < itemRows.Length; i++)
        {
            int row = i;
            var button = MakeButton(page, "", -160, 12 - i * 36, 251, () => SelectItem(row), out var label);
            label.rectTransform.anchoredPosition = new Vector2(16, 0);
            label.rectTransform.sizeDelta = new Vector2(210, 34);
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.overflowMode = TextOverflowModes.Ellipsis;
            var icon = Child(button.transform, "Item icon", -108, 0, 25, 25).gameObject.AddComponent<Image>();
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            itemRows[i] = new CatalogRow(button, label, icon);
        }

        MakeButton(page, "‹", -160, -130, 34, () => StepPage(-1));
        resultLabel = Text(page, "", -123, -130, 177, 24, 12, Muted, centered: true);
        MakeButton(page, "›", 57, -130, 34, () => StepPage(1));

        Block(page, "Item details", 102, -39, 206, 214, Surface);
        itemPreview = Child(page, "Selected item", 205, 33, 54, 54).gameObject.AddComponent<Image>();
        itemPreview.raycastTarget = false;
        itemPreview.preserveAspect = true;
        itemTitle = Text(page, "Select an item", 109, -8, 192, 24, 16, White, bold: true, centered: true);
        itemTitle.overflowMode = TextOverflowModes.Ellipsis;
        itemSubtitle = Text(page, "", 109, -30, 192, 20, 11, Muted, centered: true);
        itemSubtitle.overflowMode = TextOverflowModes.Ellipsis;
        MakeButton(page, "−", 111, -63, 31, () => StepQuantity(-1));
        itemQuantityField = FieldInput(page, "Quantity", itemQuantity.ToString(CultureInfo.InvariantCulture), 148, -63, 65, 3, true);
        MakeButton(page, "+", 219, -63, 31, () => StepQuantity(1));
        MakeButton(page, "×25", 255, -63, 45, () => SetQuantity(25));
        grantItem = MakeButton(page, "Add to inventory", 111, -106, 130, GrantItem, true);
        favoriteItem = MakeButton(page, "Star", 247, -106, 53, ToggleFavorite, out var star);
        itemFavorite = star;
    }

    private void ResetItemCatalog()
    {
        catalogReady = false;
        catalog = itemResults = Array.Empty<CatalogItem>();
        categories = new[] { "All categories" };
        itemCategory = itemPage = 0;
        selectedItem = null;
        if (overlay != null && itemTitle != null)
            DrawItems();
    }

    private void RefreshItemCatalog(bool solo)
    {
        if (!catalogReady && solo)
        {
            var definitions = Registry.Instance?.GetAllItems();
            if (definitions != null && definitions.Count > 0)
            {
                var entries = new Dictionary<string, CatalogItem>(StringComparer.OrdinalIgnoreCase);
                foreach (var definition in definitions)
                {
                    if (definition == null || string.IsNullOrWhiteSpace(definition.ID) || definition.ID == "cash")
                        continue;
                    string name = string.IsNullOrWhiteSpace(definition.Name) ? definition.ID : definition.Name;
                    entries.TryAdd(definition.ID, new CatalogItem(definition, definition.ID, name, definition.Category.ToString()));
                }
                catalog = entries.Values.OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase).ToArray();
                categories = new[] { "All categories" }.Concat(catalog.Select(item => item.Category)
                    .Distinct().OrderBy(category => category, StringComparer.OrdinalIgnoreCase)).ToArray();
                catalogReady = true;
                FilterItems(resetPage: true);
            }
        }

        grantItem!.interactable = solo && selectedItem != null;
        favoriteItem!.interactable = selectedItem != null;
        if (!catalogReady)
            resultLabel!.text = "Load a solo world";
    }

    private void FilterItems(bool resetPage)
    {
        string query = (itemSearch?.text ?? "").Trim().TrimStart('#');
        itemResults = catalog.Where(item =>
            (itemCategory == 0 || item.Category == categories[itemCategory]) &&
            (!favoritesOnly || favorites.Contains(item.Id)) &&
            (item.Name.Contains(query, StringComparison.OrdinalIgnoreCase) || item.Id.Contains(query, StringComparison.OrdinalIgnoreCase)))
            .ToArray();

        if (resetPage) itemPage = 0;
        if (selectedItem != null && !itemResults.Contains(selectedItem)) selectedItem = null;
        DrawItems();
    }

    private void StepCategory(int direction)
    {
        itemCategory = (itemCategory + direction + categories.Length) % categories.Length;
        FilterItems(resetPage: true);
    }

    private int ItemPages => Math.Max(1, (itemResults.Length + ItemsPerPage - 1) / ItemsPerPage);

    private void StepPage(int offset)
    {
        itemPage = Math.Clamp(itemPage + offset, 0, ItemPages - 1);
        DrawItems();
    }

    private void SelectItem(int row)
    {
        int index = itemPage * ItemsPerPage + row;
        if (index >= itemResults.Length) return;
        selectedItem = itemResults[index];
        DrawItems();
    }

    private void DrawItems()
    {
        itemPage = Math.Clamp(itemPage, 0, ItemPages - 1);
        categoryLabel!.text = categories[itemCategory];
        favoritesToggle!.text = favoritesOnly ? "Starred only" : "All items";
        string count = itemResults.Length == 1 ? "1 item" : $"{itemResults.Length} items";
        resultLabel!.text = $"{count}    ·    {itemPage + 1}/{ItemPages}";
        for (int i = 0; i < itemRows.Length; i++)
        {
            int index = itemPage * ItemsPerPage + i;
            var row = itemRows[i];
            row.Button.gameObject.SetActive(index < itemResults.Length);
            if (index >= itemResults.Length) continue;
            var item = itemResults[index];
            row.Label.text = (favorites.Contains(item.Id) ? "Fav · " : "") + item.Name;
            row.Icon.sprite = item.Definition.Icon;
            row.Icon.enabled = row.Icon.sprite != null;
            Color fill = item == selectedItem ? Color.Lerp(ThemeCard, Accent, 0.27f) : ThemeCard;
            row.Button.targetGraphic.color = fill;
            row.Label.color = ReadableLabel(fill);
        }
        itemTitle!.text = selectedItem?.Name ?? "Select an item";
        itemSubtitle!.text = selectedItem == null ? "" : $"{selectedItem.Category}  ·  #{selectedItem.Id}";
        itemPreview!.sprite = selectedItem?.Definition.Icon;
        itemPreview.enabled = itemPreview.sprite != null;
        itemFavorite!.text = selectedItem != null && favorites.Contains(selectedItem.Id) ? "Unstar" : "Star";
        nextRefresh = 0;
    }

    private void ToggleFavorite()
    {
        if (selectedItem == null) return;
        if (!favorites.Remove(selectedItem.Id)) favorites.Add(selectedItem.Id);
        settings.Favorites = favorites.OrderBy(id => id, StringComparer.OrdinalIgnoreCase).ToArray();
        SaveSettings();
        FilterItems(resetPage: false);
    }

    private void SetQuantity(int quantity)
    {
        itemQuantity = Math.Clamp(quantity, 1, MaximumItemQuantity);
        itemQuantityField!.text = itemQuantity.ToString(CultureInfo.InvariantCulture);
    }

    private void StepQuantity(int offset)
    {
        if (int.TryParse(itemQuantityField?.text, out int typed) && typed is > 0 and <= MaximumItemQuantity)
            itemQuantity = typed;
        SetQuantity(itemQuantity + offset);
    }

    private void GrantItem()
    {
        if (selectedItem is not { } item) return;
        InSolo(_ =>
        {
            if (!int.TryParse(itemQuantityField?.text, NumberStyles.None, CultureInfo.InvariantCulture, out int requested) ||
                requested is < 1 or > MaximumItemQuantity)
                throw new InvalidOperationException("Enter a quantity from 1 to 999.");
            var inventory = PlayerInventory.Instance ?? throw new InvalidOperationException("Inventory unavailable.");
            var example = item.Definition.GetDefaultInstance(1);
            if (example == null || !inventory.CanItemFitInInventory(example, requested))
                throw new InvalidOperationException("There is not enough room for that quantity.");

            long before = inventory.GetAmountOfItem(item.Id);
            int remaining = requested;
            int stackLimit = Math.Max(1, item.Definition.StackLimit);
            while (remaining > 0)
            {
                int stack = Math.Min(remaining, stackLimit);
                inventory.AddItemToInventory(item.Definition.GetDefaultInstance(stack));
                remaining -= stack;
            }

            SetQuantity(requested);
            long added = inventory.GetAmountOfItem(item.Id) - before;
            if (added != requested)
                throw new InvalidOperationException($"Inventory received {added} of {requested} {item.Name}.");
            return $"Added {added} × {item.Name} to inventory.";
        });
    }
}
