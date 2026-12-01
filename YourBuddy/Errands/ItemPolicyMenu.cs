using System;
using System.Collections.Generic;

namespace YourBuddy
{
    /// <summary>
    /// Talk-window page for toggling which item categories Buddy may tidy or sell.
    /// Changes write straight through to TidyItems / SellItems config. docs/items.md
    /// </summary>
    internal sealed class ItemPolicyMenu(
        Func<TidyItemFilter> getTidy, Action<TidyItemFilter> setTidy,
        Func<SellItemFilter> getSell, Action<SellItemFilter> setSell)
    {
        private static readonly (string Label, TidyItemFilter Flag)[] TidyRows =
        [
            ("Tidy Trash", TidyItemFilter.Trash),
            ("Tidy Packaging", TidyItemFilter.EmptyPackaging),
            ("Tidy Pipes", TidyItemFilter.Pipes),
        ];

        private static readonly (string Label, SellItemFilter Flag)[] SellRows =
        [
            ("Sell Trash boxes", SellItemFilter.TrashBoxes),
            ("Sell Trash", SellItemFilter.Trash),
            ("Sell Packaging", SellItemFilter.EmptyPackaging),
            ("Sell Pipes", SellItemFilter.Pipes),
            ("Sell Harvests", SellItemFilter.PlantHarvests),
            ("Sell Ores", SellItemFilter.Ores),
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

            TidyItemFilter tidy = getTidy();
            SellItemFilter sell = getSell();
            List<string> labels = [];

            foreach ((string name, TidyItemFilter flag) in TidyRows)
            {
                bool on = (tidy & flag) != 0;
                string label = $"{name}: {(on ? "on" : "off")}";
                labels.Add(label);
                actions[label] = () => setTidy(getTidy() ^ flag);
                replies[label] = $"{name} {(on ? "off" : "on")}.";
            }

            foreach ((string name, SellItemFilter flag) in SellRows)
            {
                bool on = (sell & flag) != 0;
                string label = $"{name}: {(on ? "on" : "off")}";
                labels.Add(label);
                actions[label] = () => setSell(getSell() ^ flag);
                replies[label] = $"{name} {(on ? "off" : "on")}.";
            }

            labels.Add("Defaults");
            actions["Defaults"] = () =>
            {
                setTidy(TidyItemFilter.Default);
                setSell(SellItemFilter.Default);
            };
            replies["Defaults"] = "Item rules reset to defaults (disposable trash and trash boxes only).";

            labels.Add("Orders");
            actions["Orders"] = () => { Reset(); KeepPage = true; };
            replies["Orders"] = "Choose an order.";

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
