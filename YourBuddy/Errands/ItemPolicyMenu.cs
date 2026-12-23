using System;
using System.Collections.Generic;

namespace YourBuddy;

/// <summary>
/// Talk-window page for toggling which item categories Buddy may tidy or sell.
/// Changes apply to the current save. docs/items.md
/// </summary>
internal sealed class ItemPolicyMenu
{
    private static readonly (string Label, TidyItemFilter Flag)[] TidyRows =
    [
        ("Tidy trash", TidyItemFilter.Trash),
        ("Tidy packaging", TidyItemFilter.EmptyPackaging),
    ];

    private static readonly (string Label, SellItemFilter Flag)[] SellRows =
    [
        ("Sell trash boxes", SellItemFilter.TrashBoxes),
        ("Sell pipes", SellItemFilter.Pipes),
        ("Sell harvests", SellItemFilter.PlantHarvests),
        ("Sell ores", SellItemFilter.Ores),
    ];

    private readonly DialogSettingsPage<(TidyItemFilter Tidy, SellItemFilter Sell)> page;

    internal ItemPolicyMenu(ItemPolicySettings settings)
    {
        page = new(
            "Items",
            "Choose what Buddy may tidy or sell.",
            () => (settings.Tidy, settings.Sell),
            (state, add) => BuildRows(settings, state, add));
    }

    internal bool Open => page.Open;
    internal bool KeepPage => page.KeepPage;
    internal IReadOnlyList<string> Commands(IReadOnlyList<string> normal) => page.Commands(normal);
    internal string? Answer(string text) => page.Answer(text);
    internal void Reset() => page.Reset();

    private static void BuildRows(
        ItemPolicySettings settings,
        (TidyItemFilter Tidy, SellItemFilter Sell) state,
        Action<string, Func<string>> add)
    {
        foreach ((string name, TidyItemFilter flag) in TidyRows)
        {
            DialogSettingsPage<(TidyItemFilter, SellItemFilter)>.AddToggle(
                add, name, (state.Tidy & flag) != 0, () => settings.Tidy ^= flag);
        }

        foreach ((string name, SellItemFilter flag) in SellRows)
        {
            DialogSettingsPage<(TidyItemFilter, SellItemFilter)>.AddToggle(
                add, name, (state.Sell & flag) != 0, () => settings.Sell ^= flag);
        }

        add("Defaults", () =>
        {
            settings.Tidy = TidyItemFilter.Default;
            settings.Sell = SellItemFilter.Default;
            return "Item rules reset to defaults (disposable trash and trash boxes only).";
        });
    }
}
