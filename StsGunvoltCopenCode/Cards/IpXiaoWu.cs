using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.ValueProps;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using StsGunvoltCopen.StsGunvoltCopenCode.Enums;
using StsGunvoltCopen.StsGunvoltCopenCode.Helpers;
using StsGunvoltCopen.StsGunvoltCopenCode.Powers;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Cards;

/// <summary>
/// Image Pulse: Gunvolt. When Gunvolt loses HP, deal that much (twice that) damage to ALL enemies. When it's unequipped,
/// deal all of it to ALL enemies again (<see cref="IpXiaoWuPower"/>).
/// </summary>
public class IpXiaoWu() : ImagePulseCard(1, CardRarity.Uncommon)
{
    public override DuoMember? PulseMember => DuoMember.Gunvolt;
    public override bool TriggersAtTurnEnd => false;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Multiplier", 1M)];

    protected override async Task<ImagePulsePower?> Summon(PlayerChoiceContext choiceContext) =>
        await PowerCmd.Apply<IpXiaoWuPower>(choiceContext, Owner.Creature, 1M, Owner.Creature, this);

    protected override void OnUpgrade() => DynamicVars["Multiplier"].UpgradeValueBy(1M);
}
