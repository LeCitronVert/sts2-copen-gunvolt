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
/// Image Pulse: Copen. If it's still equipped when you win the fight, Copen heals HP equal to his Kudos / 10 (8)
/// (<see cref="IpMytylPower.AfterCombatVictory"/>).
/// </summary>
public class IpMytyl() : ImagePulseCard(2, CardRarity.Rare)
{
    public override bool UsesKudos => true;

    public const string KudosDivisorVar = "KudosDivisor";

    public override DuoMember? PulseMember => DuoMember.Copen;

    public override bool TriggersAtTurnEnd => false;

    protected override IEnumerable<IHoverTip> CardHoverTips => [HoverTipFactory.FromKeyword(GvcKeywords.Apex)];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar(KudosDivisorVar, 10M),
        new CalculationBaseVar(0M),
        new CalculationExtraVar(1M),
        new CalculatedVar("HealAmount").WithMultiplier((card, _) => ((IpMytyl)card).HealAmount),
    ];

    /// <summary>Copen's current Kudos / the divisor.</summary>
    public int HealAmount => EpKudos.Get(Owner).Kudos / Math.Max(1, DynamicVars[KudosDivisorVar].IntValue);

    protected override async Task<ImagePulsePower?> Summon(PlayerChoiceContext choiceContext) =>
        await PowerCmd.Apply<IpMytylPower>(choiceContext, Owner.Creature, 1M, Owner.Creature, this);

    protected override void OnUpgrade() => DynamicVars[KudosDivisorVar].UpgradeValueBy(-2M);
}
