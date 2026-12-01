using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using StsGunvoltCopen.StsGunvoltCopenCode.Enums;
using StsGunvoltCopen.StsGunvoltCopenCode.Powers;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Cards;

/// <summary>
/// Image Pulse: Gunvolt. Still active 5 turns after being equipped: plays 92nd Rite - Divine Ruin Arc (+) and is
/// unequipped (<see cref="KirinRitePower"/>).
/// </summary>
public class IpKirin() : ImagePulseCard(2, CardRarity.Uncommon)
{
    public override DuoMember? PulseMember => DuoMember.Gunvolt;
    public override bool TriggersAtTurnEnd => false;

    protected override IEnumerable<IHoverTip> CardHoverTips => [HoverTipFactory.FromCard<DivineRuinArc>(IsUpgraded)];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Turns", 5M), new DamageVar(50M, ValueProp.Move)];

    protected override async Task<ImagePulsePower?> Summon(PlayerChoiceContext choiceContext) =>
        await PowerCmd.Apply<IpKirinPower>(choiceContext, Owner.Creature, DynamicVars["Turns"].BaseValue, Owner.Creature, this);

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(10M);
}
