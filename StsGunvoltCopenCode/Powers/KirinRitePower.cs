using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.ValueProps;
using StsGunvoltCopen.StsGunvoltCopenCode.Cards;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Powers;

/// <summary>
/// Kirin and Kirin XX: its amount counts down the turns left (like The Bomb).
/// When a copy's countdown runs out at the start of your turn, it plays its Rite (with Kirin's own cut-in, always
/// shown), then is unequipped (its card goes to the Discard Pile).
/// </summary>
public abstract class KirinRitePower : ImagePulsePower
{
    public override PowerStackType StackType => PowerStackType.Counter;

    public override (int Width, int Height, int Frames) SpriteStrip => (49, 58, 2);

    protected abstract string CutinArt { get; }

    protected abstract CardModel CreateRite(Player player, bool upgraded);

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        await base.AfterPlayerTurnStart(choiceContext, player);
        if (player.Creature != Owner || Cards.FirstOrDefault() is not { } card) return;
        if (Amount > 1)
        {
            await PowerCmd.Decrement(this);
            return;
        }

        var rite = CreateRite(player, card.IsUpgraded);
        await CutinOverlay.PlayArt(CutinArt, new Vector2(0.46f, 0.38f), new Color("ffd21f"),
            rite.TitleLocString.GetFormattedText(), always: true, CutinOverlay.ChantFor(rite));
        await CardCmd.AutoPlay(choiceContext, rite, null);
        await Release(card);
    }
}
