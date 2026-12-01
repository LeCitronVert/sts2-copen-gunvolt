using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using StsGunvoltCopen.StsGunvoltCopenCode.Cards;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Powers;

/// <summary>
/// Indigo Duet (Lumen and Lola's Song): for <c>Amount</c> turns, whoever Tags-In gains <see cref="Strength"/> Strength
/// and 1 Dexterity (<see cref="DuoTagIn.TagIn"/>), once per turn for each character. Sung for both, so it isn't paused by
/// Tag-Ins.
/// </summary>
public class IndigoDuetPower : TurnsPower, IDuoSharedPower
{
    public override PowerType Type => PowerType.Buff;

    /// <summary>Strength per Tag-In (the highest Indigo Duet played).</summary>
    public int Strength { get; set; } = 1;

    public const int Dexterity = 1;

    /// <summary>Who already got the bonus this turn (other characters count as Copen).</summary>
    private HashSet<DuoMember> _gainedThisTurn = new();

    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _gainedThisTurn = new HashSet<DuoMember>();
    }

    public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player.Creature == Owner) _gainedThisTurn.Clear();
        return Task.CompletedTask;
    }

    public async Task OnTagIn(PlayerChoiceContext choiceContext)
    {
        if (Amount <= 0) return;
        var member = Owner.Player is { } player && DuoSave.IsDuo(player) ? DuoSave.Active(player) : DuoMember.Copen;
        if (!_gainedThisTurn.Add(member)) return;
        Flash();
        await PowerCmd.Apply<StrengthPower>(choiceContext, Owner, Strength, Owner, null);
        await PowerCmd.Apply<DexterityPower>(choiceContext, Owner, Dexterity, Owner, null);
    }

    public override Task AfterRemoved(Creature oldOwner)
    {
        SongMusic.Stop();
        return Task.CompletedTask;
    }
}
