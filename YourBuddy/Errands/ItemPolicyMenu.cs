using System;
using System.Collections.Generic;

namespace YourBuddy
{
    /// <summary>
    /// Talk-window page for toggling which item categories Buddy may tidy or sell.
    /// Changes apply to the current save. docs/items.md
    /// </summary>
    internal sealed class ItemPolicyMenu(ItemPolicySettings settings)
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

        internal bool Open { get; private set; }
        internal bool KeepPage { get; private set; }
        private readonly Dictionary<string, Action> actions = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, string> replies = new(StringComparer.OrdinalIgnoreCase);

        internal IReadOnlyList<string> Commands(IReadOnlyList<string> normal)
        {
            actions.Clear();
            replies.Clear();
            if (!Open) return [.. normal, "Items"];

            TidyItemFilter tidy = settings.Tidy;
            SellItemFilter sell = settings.Sell;
            List<string> labels = [];

            foreach ((string name, TidyItemFilter flag) in TidyRows)
            {
                bool on = (tidy & flag) != 0;
                string label = $"{name}: {(on ? "on" : "off")}";
                labels.Add(label);
                actions[label] = () => settings.Tidy ^= flag;
                replies[label] = $"{name} {(on ? "off" : "on")}.";
            }

            foreach ((string name, SellItemFilter flag) in SellRows)
            {
                bool on = (sell & flag) != 0;
                string label = $"{name}: {(on ? "on" : "off")}";
                labels.Add(label);
                actions[label] = () => settings.Sell ^= flag;
                replies[label] = $"{name} {(on ? "off" : "on")}.";
            }

            labels.Add("Defaults");
            actions["Defaults"] = () =>
            {
                settings.Tidy = TidyItemFilter.Default;
                settings.Sell = SellItemFilter.Default;
            };
            replies["Defaults"] = "Item rules reset to defaults (disposable trash and trash boxes only).";

            return labels;
        }

        internal string? Answer(string text)
        {
            text = text.Trim();
            if (text.Equals("items", StringComparison.OrdinalIgnoreCase))
            {
                Open = KeepPage = true;
                return "Choose what Buddy may tidy or sell.";
            }
            if (!Open || !actions.TryGetValue(text, out Action? run))
            {
                Reset();
                return null;
            }
            string reply = replies[text];
            run();
            return reply;
        }

        internal void Reset()
        {
            Open = KeepPage = false;
            actions.Clear();
            replies.Clear();
        }
    }
}
