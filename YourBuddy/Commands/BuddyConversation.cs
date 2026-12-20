using System;
using System.Collections.Generic;
using NPC.Core;
using NPC.Core.Interaction;

namespace YourBuddy;

/// <summary>
/// One buddy's side of NPC.Core's talk window. The orders are in BuddyDialogCommands.
/// See docs/dialog.md.
/// </summary>
internal sealed class BuddyConversation(BuddyBehaviour buddy) : INpcConversation, INpcCommandPage, INpcCommandBack
{
    private readonly ResourceDutyMenu resources = new();
    private readonly ItemPolicyMenu items = new(YourBuddyPlugin.ItemSettings);
    private IReadOnlyList<string>? currentOrders;
    private IReadOnlyList<string> ordersWithSettings = [];

    public bool KeepCommandsOpen => resources.KeepPage || items.KeepPage;

    public bool TryGoBack()
    {
        if (!resources.Open && !items.Open) return false;

        resources.Reset();
        items.Reset();
        return true;
    }

    public INpc Npc => buddy.Agent;

    // Not while it is gone or frozen staring at you. docs/anomalies.md
    public bool CanTalk => YourBuddyPlugin.ConfigDialog.Value && !buddy.Asleep && !buddy.Hiding && !buddy.IgnoresYou;

    // Once, the wrong name. docs/anomalies.md#wrongname
    public string Title => buddy.TitleOverride ?? buddy.Name;

    public string Greeting => buddy.ConversationStatus;

    public IReadOnlyList<string> Commands
    {
        get
        {
            IReadOnlyList<string> normal = BuddyDialogCommands.NamesFor(buddy);
            if (resources.Open) return resources.Commands(normal);
            if (items.Open) return items.Commands(normal);

            if (!ReferenceEquals(currentOrders, normal))
            {
                currentOrders = normal;
                ordersWithSettings = [.. normal, "Resources", "Items"];
            }
            return ordersWithSettings;
        }
    }

    public string Answer(string text)
    {
        string trimmed = text.Trim();
        bool isResources = trimmed.Equals("resources", StringComparison.OrdinalIgnoreCase);
        if (isResources) items.Reset();
        else if (trimmed.Equals("items", StringComparison.OrdinalIgnoreCase)) resources.Reset();

        return (resources.Open || isResources
                   ? resources.Answer(text)
                   : items.Answer(text))
               ?? BuddyDialogCommands.Run(buddy, text);
    }

    /// <summary>
    /// While open, untargeted console commands mean this buddy, and it holds still facing you.
    /// </summary>
    public void SetOpen(bool open)
    {
        if (buddy == null) return;

        if (open) BuddyManager.SetFocus(buddy);
        buddy.InDialog = open;
        if (!open)
        {
            resources.Reset();
            items.Reset();
        }
        if (open) buddy.OnTalkOpened();
    }
}
