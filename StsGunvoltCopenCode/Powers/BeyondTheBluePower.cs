using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.ValueProps;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Powers;

/// <summary>
/// Beyond the Blue (Lumen's Song, Gunvolt): +1 energy at the start of each of your turns, for <c>Amount</c> turns
/// (the card gives the first one). Paused while Gunvolt is Tagged out; its song plays meanwhile (<see cref="SongMusic"/>).
/// </summary>
public class BeyondTheBluePower : TurnsPower
{
    public override PowerType Type => PowerType.Buff;

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player.Creature != Owner || Amount <= 0) return;
        Flash();
        await PlayerCmd.GainEnergy(1m, player);
    }

    public override Task AfterRemoved(Creature oldOwner)
    {
        SongMusic.Stop();
        return Task.CompletedTask;
    }
}
