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

/// <summary>Image Pulse. Still active 8 turns after being equipped: plays 88th Rite - Pale Mist Refined (+) and is unequipped.</summary>
public class IpKirinXx() : ImagePulseCard(2, CardRarity.Rare)
{
    public override DuoMember? PulseMember => null;
    public override bool TriggersAtTurnEnd => false;

    protected override IEnumerable<IHoverTip> CardHoverTips => [HoverTipFactory.FromCard<PaleMistRefined>(IsUpgraded)];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Turns", 8M), new DamageVar(99M, ValueProp.Move)];

    protected override async Task<ImagePulsePower?> Summon(PlayerChoiceContext choiceContext) =>
        await PowerCmd.Apply<IpKirinXxPower>(choiceContext, Owner.Creature, DynamicVars["Turns"].BaseValue, Owner.Creature, this);

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(21M);
}
