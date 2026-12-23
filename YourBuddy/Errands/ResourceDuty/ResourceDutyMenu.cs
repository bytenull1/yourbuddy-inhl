using System;
using System.Collections.Generic;

namespace YourBuddy;

internal sealed class ResourceDutyMenu
{
    private readonly DialogSettingsPage<(ResourceDutySettings Settings, bool Oxygen, bool Fuel, bool Energy, bool Buying, int Budget)> page = new(
        "Resources",
        "Resource duties run when Buddy is free.",
        static () =>
        {
            ResourceDutySettings s = ResourceDuty.Settings;
            return (s, s.Oxygen.Enabled, s.Fuel.Enabled, s.Energy.Enabled, s.Buying, s.Budget);
        },
        static (state, add) => BuildCommands(state.Settings, add),
        static () => ResourceDuty.Settings.Paused = false);

    internal bool Open => page.Open;
    internal bool KeepPage => page.KeepPage;
    internal IReadOnlyList<string> Commands(IReadOnlyList<string> normal) => page.Commands(normal);
    internal string? Answer(string text) => page.Answer(text);
    internal void Reset() => page.Reset();

    private static void BuildCommands(ResourceDutySettings s, Action<string, Func<string>> add)
    {
        for (int i = 0; i < ResourceKinds.Count; i++)
        {
            int kind = i;
            string label = ResourceKinds.Label(kind);
            add($"{char.ToUpperInvariant(label[0])}{label[1..]}: {(s.Rule(kind).Enabled ? "on" : "off")}", () =>
            {
                ResourceRule rule = s.Rule(kind);
                rule.Enabled = !rule.Enabled;
                return $"{ResourceKinds.Label(kind)} duty {(rule.Enabled ? "on" : "off")}.";
            });
        }
        add($"Buying: {(s.Buying ? "on" : "off")}", () =>
        {
            s.Buying = !s.Buying;
            return s.Buying ? "Buying allowed within the limit." : "Buying off.";
        });
        add($"Limit: {s.Budget}", () =>
        {
            s.CycleBudget();
            return $"Spending limit: {s.Budget}.";
        });
    }
}
