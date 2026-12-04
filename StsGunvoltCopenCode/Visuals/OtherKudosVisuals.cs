using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.Combat;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

/// <summary>
/// Kudos on characters other than the duo, once they have access to them (<see cref="EpKudos.HasKudosAccess"/>): the
/// duo's <see cref="KudosDisplay"/> above their head, in their character's own colour (its name colour), with its
/// credits and hit squares.
/// </summary>
public static class OtherKudosVisuals
{
    public static void Attach(NCreature node)
    {
        var creature = node.Entity;
        if (creature.Player is not { } player || creature != player.Creature || DuoSave.IsDuo(player)) return;

        var root = DuoVisuals.OtherCharacterHud(node);
        var bounds = node.Visuals.Bounds.GetRect();
        var centerX = bounds.Position.X + bounds.Size.X / 2f;
        var display = new KudosDisplay(new Vector2(centerX - 120f, bounds.Position.Y - 110f), player.Character.NameColor);
        root.AddChild(display.Root);
        DuoVisuals.HookHoverTip(display.Root, () => Tip(player));

        void Refresh()
        {
            if (!GodotObject.IsInstanceValid(display.Root)) return;
            var shown = EpKudos.HasKudosAccess(player);
            display.Root.Visible = shown;
            if (!shown) return;
            var state = EpKudos.Get(player);
            display.Refresh(state.Kudos, state.MaxKudos, 0, false, EpKudos.KudosHitsAllowed - state.KudosHits, 1f);
        }

        void OnChanged(Player changed)
        {
            if (changed == player) Refresh();
        }

        void OnKudosEarned(Player changed, string credit, int amount, bool _)
        {
            if (changed == player && display.Root.Visible) display.AddCredit(credit, amount, false);
        }

        void OnKudosLost(Player changed, bool _)
        {
            if (changed == player && display.Root.Visible) display.PlayLoss(false);
        }

        void OnCombatStateChanged(CombatState _) => Refresh();

        Refresh();
        EpKudos.Changed += OnChanged;
        EpKudos.KudosEarned += OnKudosEarned;
        EpKudos.KudosLost += OnKudosLost;
        CombatManager.Instance.StateTracker.CombatStateChanged += OnCombatStateChanged;
        display.Root.TreeExiting += () =>
        {
            EpKudos.Changed -= OnChanged;
            EpKudos.KudosEarned -= OnKudosEarned;
            EpKudos.KudosLost -= OnKudosLost;
            CombatManager.Instance.StateTracker.CombatStateChanged -= OnCombatStateChanged;
        };
    }

    /// <summary>The hover tip of another character's Kudos, with its current values.</summary>
    private static IHoverTip Tip(Player player)
    {
        var state = EpKudos.Get(player);
        var description = new LocString("static_hover_tips", "STSGUNVOLTCOPEN-OTHER_KUDOS_GAUGE.description");
        description.Add("Kudos", state.Kudos);
        description.Add("MaxKudos", state.MaxKudos);
        description.Add("HitsLeft", EpKudos.KudosHitsAllowed - state.KudosHits);
        description.Add("PerDamage", EpKudos.KudosPerDamage);
        description.Add("PerDebuff", EpKudos.KudosPerDebuff);
        description.Add("PerBuff", EpKudos.KudosPerBuff);
        return new HoverTip(new LocString("static_hover_tips", "STSGUNVOLTCOPEN-KUDOS_GAUGE.title"), description);
    }
}
