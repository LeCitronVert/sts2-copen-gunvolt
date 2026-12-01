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
/// Image Pulse: Gunvolt. When Gunvolt's EP absorbs damage and he doesn't Overheat, gain 10 (15) EP
/// (<see cref="IpJoulePower.AfterAbsorbWithoutOverheat"/>).
/// </summary>
public class IpJoule() : ImagePulseCard(2, CardRarity.Rare)
{
    public const string EpGainVar = "EpGain";

    public override DuoMember? PulseMember => DuoMember.Gunvolt;

    public override bool TriggersAtTurnEnd => false;

    protected override IEnumerable<IHoverTip> CardHoverTips =>
        [HoverTipFactory.FromKeyword(GvcKeywords.Ep), HoverTipFactory.FromPower<OverheatPower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar(EpGainVar, 10M)];

    protected override async Task<ImagePulsePower?> Summon(PlayerChoiceContext choiceContext) =>
        await PowerCmd.Apply<IpJoulePower>(choiceContext, Owner.Creature, 1M, Owner.Creature, this);

    protected override void OnUpgrade() => DynamicVars[EpGainVar].UpgradeValueBy(5M);
}
