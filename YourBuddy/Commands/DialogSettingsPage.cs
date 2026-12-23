using System;
using System.Collections.Generic;

namespace YourBuddy;

/// <summary>
/// Shared state machine for talk-window settings subpages (Items, Resources).
/// Caches the rendered command labels against a state snapshot so repeated reads allocate nothing.
/// </summary>
internal sealed class DialogSettingsPage<TState>(
    string trigger,
    string intro,
    Func<TState> readState,
    Action<TState, Action<string, Func<string>>> build,
    Action? beforeAction = null) where TState : struct, IEquatable<TState>
{
    internal bool Open { get; private set; }
    internal bool KeepPage { get; private set; }

    private readonly Dictionary<string, Func<string>> actions = new(StringComparer.OrdinalIgnoreCase);
    private IReadOnlyList<string>? displayed;
    private TState displayedState;
    private bool hasDisplayedState;
    private IReadOnlyList<string>? closedSource;
    private IReadOnlyList<string> closedCommands = [];

    internal IReadOnlyList<string> Commands(IReadOnlyList<string> normal)
    {
        if (!Open)
        {
            if (!ReferenceEquals(closedSource, normal))
            {
                closedSource = normal;
                closedCommands = [.. normal, trigger];
            }
            return closedCommands;
        }

        TState state = readState();
        if (displayed != null && hasDisplayedState && displayedState.Equals(state)) return displayed;

        actions.Clear();
        List<string> labels = [];
        build(state, (label, action) =>
        {
            labels.Add(label);
            actions[label] = action;
        });
        displayedState = state;
        hasDisplayedState = true;
        return displayed = labels;
    }

    internal string? Answer(string text)
    {
        text = text.Trim();
        if (text.Equals(trigger, StringComparison.OrdinalIgnoreCase))
        {
            Open = KeepPage = true;
            return intro;
        }
        if (!Open || !actions.TryGetValue(text, out Func<string>? action))
        {
            Reset();
            return null;
        }
        beforeAction?.Invoke();
        return action();
    }

    internal void Reset()
    {
        Open = KeepPage = false;
        actions.Clear();
        displayed = null;
        hasDisplayedState = false;
        displayedState = default;
    }

    internal static void AddToggle(
        Action<string, Func<string>> add,
        string name,
        bool isOn,
        Action toggle,
        string? reply = null)
    {
        string label = $"{name}: {(isOn ? "on" : "off")}";
        string message = reply ?? $"{name} {(isOn ? "off" : "on")}.";
        add(label, () =>
        {
            toggle();
            return message;
        });
    }
}
