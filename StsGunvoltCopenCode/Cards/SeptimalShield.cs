using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using StsGunvoltCopen.StsGunvoltCopenCode.Enums;
using StsGunvoltCopen.StsGunvoltCopenCode.Powers;
using StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Cards;

/// <summary>Tags-In Gunvolt. Copen and Gunvolt gain 2 (3) Buffer each.</summary>
public class SeptimalShield() : GvcCard(1, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    public override DuoMember? TagsIn => DuoMember.Gunvolt;

    protected override IEnumerable<IHoverTip> CardHoverTips => [HoverTipFactory.FromPower<BufferPower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<BufferPower>(2M)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        var amount = DynamicVars["BufferPower"].BaseValue;
        await PowerCmd.Apply<BufferPower>(choiceContext, Owner.Creature, amount, Owner.Creature, this);
        await DuoTagIn.ApplyToPartner<BufferPower>(choiceContext, Owner, amount, this);
    }

    protected override void OnUpgrade() => DynamicVars["BufferPower"].UpgradeValueBy(1M);
}
