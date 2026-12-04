using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using StsGunvoltCopen.StsGunvoltCopenCode.Enums;
using StsGunvoltCopen.StsGunvoltCopenCode.Powers;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Cards;

/// <summary>
/// Multiplayer only. Tags-In Gunvolt. Image Pulse: Gunvolt. Gunvolt gets +100% max EP (and as many EP), and takes
/// the attack damage meant for the other players while he's Tagged-In; unequipped when he Overheats
/// (<see cref="IpDragonSavioursPower"/>). 2 (1) cost.
/// </summary>
public class IpDragonSaviours() : ImagePulseCard(2, CardRarity.Uncommon)
{
    public override CardMultiplayerConstraint MultiplayerConstraint => CardMultiplayerConstraint.MultiplayerOnly;

    public override DuoMember? PulseMember => DuoMember.Gunvolt;

    public override bool TriggersAtTurnEnd => false;

    protected override IEnumerable<IHoverTip> CardHoverTips =>
        [HoverTipFactory.FromKeyword(GvcKeywords.Ep), HoverTipFactory.FromKeyword(GvcKeywords.ImagePulse)];

    protected override async Task<ImagePulsePower?> Summon(PlayerChoiceContext choiceContext) =>
        await PowerCmd.Apply<IpDragonSavioursPower>(choiceContext, Owner.Creature, 1M, Owner.Creature, this);

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        var equipped = Owner.Creature.Powers.OfType<IpDragonSavioursPower>().Sum(p => p.Cards.Count);
        await base.OnPlayEffect(choiceContext, play);
        // The EP grow with the max: as many as it added
        if (Owner.Creature.Powers.OfType<IpDragonSavioursPower>().Sum(p => p.Cards.Count) > equipped)
        {
            await EpKudos.GainEp(Owner, EpKudos.UnboostedMaxEp(Owner));
        }
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
