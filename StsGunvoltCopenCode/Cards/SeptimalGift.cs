using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using StsGunvoltCopen.StsGunvoltCopenCode.Enums;
using StsGunvoltCopen.StsGunvoltCopenCode.Powers;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Cards;

/// <summary>
/// Multiplayer only. Oversurge: every other player gets 50% of your current EP (+2% per level; other characters: of
/// <see cref="EpKudos.BaseMaxEp"/>). Your own EP aren't spent. An ally's Gunvolt gains them as EP; a character without EP
/// gets them as <see cref="SeptimalGiftPower"/>, lost once they Overheat.
/// </summary>
public class SeptimalGift() : OversurgeCard(2, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override CardMultiplayerConstraint MultiplayerConstraint => CardMultiplayerConstraint.MultiplayerOnly;

    protected override IEnumerable<IHoverTip> CardHoverTips => [HoverTipFactory.FromKeyword(GvcKeywords.Ep)];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Percent", 50M)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        if (CombatState is not { } combatState) return;
        var ep = DuoSave.IsDuo(Owner) ? EpKudos.Get(Owner).Ep : EpKudos.BaseMaxEp;
        var amount = ep * DynamicVars["Percent"].IntValue / 100;
        if (amount <= 0) return;

        foreach (var ally in combatState.PlayerCreatures.Where(c => c != Owner.Creature && c.IsAlive).ToList())
        {
            if (ally.Player is not { } player) continue;
            if (DuoSave.IsDuo(player)) await EpKudos.GainEp(player, amount);
            else await PowerCmd.Apply<SeptimalGiftPower>(choiceContext, ally, amount, Owner.Creature, this);
        }
    }

    protected override void OnUpgrade() => DynamicVars["Percent"].UpgradeValueBy(2M);
}
