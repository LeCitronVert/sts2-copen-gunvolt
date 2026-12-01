using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using StsGunvoltCopen.StsGunvoltCopenCode.Enums;
using StsGunvoltCopen.StsGunvoltCopenCode.Powers;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Cards;

/// <summary>Tags-In Copen. This turn, every attack hit also makes the enemy lose 2 HP. 1 (0) cost.</summary>
public class PhotonDetonator() : GvcCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override DuoMember? TagsIn => DuoMember.Copen;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("HpLoss", 2M)];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play) =>
        await PowerCmd.Apply<PhotonDetonatorPower>(choiceContext, Owner.Creature, DynamicVars["HpLoss"].BaseValue,
            Owner.Creature, this);

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
