using System;
using System.Collections.Generic;

namespace YourBuddy;

internal sealed class ResourceDutyMenu
{
    internal bool Open { get; private set; }
    internal bool KeepPage { get; private set; }
    private readonly Dictionary<string, Func<string>> buttons = new(StringComparer.OrdinalIgnoreCase);
    private IReadOnlyList<string>? displayed;
    private (ResourceDutySettings Settings, bool Oxygen, bool Fuel, bool Energy, bool Buying, int Budget) displayedRules;

    internal IReadOnlyList<string> Commands(IReadOnlyList<string> normal)
    {
        if (!Open) return [.. normal, "Resources"];

        ResourceDutySettings s = ResourceDuty.Settings;
        var rules = (s, s.Oxygen.Enabled, s.Fuel.Enabled, s.Energy.Enabled, s.Buying, s.Budget);
        if (displayed != null && displayedRules == rules) return displayed;

        displayed = null;
        List<string> labels = BuildCommands(s);
        displayedRules = rules;
        return displayed = labels;
    }

    private List<string> BuildCommands(ResourceDutySettings s)
    {
        buttons.Clear();
        List<string> labels = [];
        void Add(string label, Func<string> action) { labels.Add(label); buttons[label] = action; }
        for (int i = 0; i < ResourceKinds.Count; i++)
        {
            int kind = i;
            string label = ResourceKinds.Label(kind);
            Add($"{char.ToUpperInvariant(label[0])}{label[1..]}: {(s.Rule(kind).Enabled ? "on" : "off")}", () =>
            {
                ResourceRule rule = s.Rule(kind);
                rule.Enabled = !rule.Enabled;
                return $"{ResourceKinds.Label(kind)} duty {(rule.Enabled ? "on" : "off")}.";
            });
        }
        Add($"Buying: {(s.Buying ? "on" : "off")}", () =>
        {
            s.Buying = !s.Buying;
            return s.Buying ? "Buying allowed within the limit." : "Buying off.";
        });
        Add($"Limit: {s.Budget}", () =>
        {
            s.CycleBudget();
            return $"Spending limit: {s.Budget}.";
        });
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
        if (!Open || !buttons.TryGetValue(text, out Func<string>? action)) { Reset(); return null; }
        ResourceDuty.Settings.Paused = false;
        return action();
    }

    internal void Reset()
    {
        Open = KeepPage = false;
        buttons.Clear();
        displayed = null;
        displayedRules = default;
    }
}
