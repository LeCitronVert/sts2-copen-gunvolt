using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.Combat;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using StsGunvoltCopen.StsGunvoltCopenCode.Powers;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

/// <summary>
/// Mistic Noct's and Septimal Gift's EP on characters other than the duo: the duo's EP arc (<see cref="EpGauge"/>,
/// violet while Mistic Noct's are in it, cyan for a gift alone) under the feet, shown only while they have some. (The duo's Copen shows his in <see cref="DuoVisuals"/>.) Hides and fades with the
/// health bar like the duo's HUD.
/// </summary>
public static class NoctEpVisuals
{
    public static void Attach(NCreature node)
    {
        var creature = node.Entity;
        if (creature.Player is not { } player || creature != player.Creature || DuoSave.IsDuo(player)) return;

        var visuals = node.Visuals;
        var bounds = visuals.Bounds.GetRect();
        var root = DuoVisuals.OtherCharacterHud(node);

        var centerX = bounds.Position.X + bounds.Size.X / 2f;
        var radii = new Vector2(Math.Max(90f, bounds.Size.X * 0.55f + 20f), 0f);
        radii.Y = radii.X * 0.38f;
        var gauge = new EpGauge(new Vector2(centerX, bounds.End.Y - radii.Y - 4f), radii,
            EpKudos.BaseMaxEp / (float)EpKudos.EpPerTurn);
        root.AddChild(gauge.Root);
        DuoVisuals.HookHoverTip(gauge.HoverArea, () => EpKudos.NoctEp(player) > 0 ? Tip(player) : GiftTip(player));

        void Refresh()
        {
            if (!GodotObject.IsInstanceValid(root)) return;
            var ep = EpKudos.OwnEp(player);
            gauge.Root.Visible = ep > 0;
            if (ep > 0)
            {
                gauge.Set(ep, Math.Max(EpKudos.BaseMaxEp, ep), EpKudos.ForecastAbsorbed(player).Noct, false,
                    noct: EpKudos.NoctEp(player) > 0);
            }
        }

        void OnChanged(Player changed)
        {
            if (changed == player) Refresh();
        }

        void OnCombatStateChanged(CombatState _) => Refresh();

        Refresh();
        EpKudos.Changed += OnChanged;
        CombatManager.Instance.StateTracker.CombatStateChanged += OnCombatStateChanged;
        root.TreeExiting += () =>
        {
            EpKudos.Changed -= OnChanged;
            CombatManager.Instance.StateTracker.CombatStateChanged -= OnCombatStateChanged;
        };
    }

    /// <summary>The hover tip of a Mistic Noct EP gauge, with its current values.</summary>
    public static IHoverTip Tip(Player player)
    {
        var description = new LocString("static_hover_tips", "STSGUNVOLTCOPEN-NOCT_EP_GAUGE.description");
        description.Add("Ep", EpKudos.NoctEp(player));
        description.Add("PerDamage", EpKudos.EpPerAbsorbedDamage);
        return new HoverTip(new LocString("static_hover_tips", "STSGUNVOLTCOPEN-NOCT_EP_GAUGE.title"), description);
    }

    /// <summary>The hover tip of a Septimal Gift EP gauge, with its current values.</summary>
    public static IHoverTip GiftTip(Player player)
    {
        var description = new LocString("static_hover_tips", "STSGUNVOLTCOPEN-GIFT_EP_GAUGE.description");
        description.Add("Ep", EpKudos.GiftEp(player));
        description.Add("PerDamage", EpKudos.EpPerAbsorbedDamage);
        return new HoverTip(new LocString("static_hover_tips", "STSGUNVOLTCOPEN-GIFT_EP_GAUGE.title"), description);
    }
}
