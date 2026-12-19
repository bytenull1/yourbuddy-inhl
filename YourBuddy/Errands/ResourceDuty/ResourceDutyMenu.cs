using System;
using System.Collections.Generic;
using System.Globalization;

namespace YourBuddy
{
    internal sealed class ResourceDutyMenu
    {
        internal bool Open { get; private set; }
        internal bool KeepPage { get; private set; }
        private readonly Dictionary<string, string> buttons = new(StringComparer.OrdinalIgnoreCase);

        internal IReadOnlyList<string> Commands(IReadOnlyList<string> normal)
        {
            buttons.Clear();
            if (!Open) return [.. normal, "Resources"];
            ResourceDutySettings s = ResourceDuty.Settings;
            List<string> labels = [];
            void Add(string label, string action) { labels.Add(label); buttons[label] = action; }
            for (int i = 0; i < ResourceKinds.Count; i++)
            {
                string label = ResourceKinds.Label(i);
                Add($"{char.ToUpperInvariant(label[0])}{label[1..]}: {(s.Rule(i).Enabled ? "on" : "off")}", i.ToString(CultureInfo.InvariantCulture));
            }
            Add($"Buying: {(s.Buying ? "on" : "off")}", "buying");
            Add($"Limit: {s.Budget}", "budget");
            return labels;
        }

        internal string? Answer(string text)
        {
            text = text.Trim();
            if (text.Equals("resources", StringComparison.OrdinalIgnoreCase))
            {
                Open = KeepPage = true;
                return "Resource duties run when Buddy is free.";
            }
            if (!Open || !buttons.TryGetValue(text, out string? action)) { Reset(); return null; }
            ResourceDutySettings s = ResourceDuty.Settings;
            s.Paused = false;
            if (action == "buying") { s.Buying = !s.Buying; return s.Buying ? "Buying allowed within the limit." : "Buying off."; }
            if (action == "budget") { s.CycleBudget(); return $"Spending limit: {s.Budget}."; }
            int kind = int.Parse(action, CultureInfo.InvariantCulture);
            ResourceRule rule = s.Rule(kind);
            rule.Enabled = !rule.Enabled;
            return $"{ResourceKinds.Label(kind)} duty {(rule.Enabled ? "on" : "off")}.";
        }

        internal void Reset() { Open = KeepPage = false; buttons.Clear(); }
    }
}
