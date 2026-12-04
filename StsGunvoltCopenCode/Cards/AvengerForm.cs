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
using StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Cards;

/// <summary>
/// Tags-In Copen. Upgraded: played automatically at the start of combat, or when drawn. Copen can absorb damage with
/// Gunvolt's EP, and Gunvolt grants him a cycle of effects at the end of each turn (<see cref="AvengerFormPower"/>).
/// If Copen is KO'd with it on, every copy leaves your deck.
/// </summary>
public class AvengerForm() : GvcCard(3, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    public override bool UsesKudos => true;

    public override DuoMember? TagsIn => DuoMember.Copen;

    protected override IEnumerable<IHoverTip> CardHoverTips =>
    [
        HoverTipFactory.FromKeyword(GvcKeywords.Ep), HoverTipFactory.FromKeyword(GvcKeywords.Apex),
        HoverTipFactory.FromKeyword(GvcKeywords.ImagePulse), HoverTipFactory.FromPower<StrengthPower>(),
        HoverTipFactory.FromPower<DexterityPower>(),
    ];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("EpGain", AvengerFormPower.Ep),
        new DynamicVar("Strength", AvengerFormPower.Strength),
        new DynamicVar("Dexterity", AvengerFormPower.Dexterity),
        new DynamicVar("BlockGain", AvengerFormPower.Block),
    ];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        // Copen's eyes shine red
        if (DuoSave.IsDuo(Owner)) SkillFx.AvengerEyes(Owner.Creature);
        await PowerCmd.Apply<AvengerFormPower>(choiceContext, Owner.Creature, 1M, Owner.Creature, this);
    }

    public override async Task AfterCardDrawn(PlayerChoiceContext choiceContext, CardModel card, bool fromHandDraw)
    {
        if (!IsUpgraded || card != this || CombatState == null || Pile?.Type != PileType.Hand) return;
        await CardCmd.AutoPlay(choiceContext, this, null);
    }

    /// <summary>Upgraded: played when drawn (above), or from the Draw Pile before the first hand is drawn.</summary>
    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        if (!IsUpgraded || player != Owner || combatState.RoundNumber != 1 || Pile?.Type != PileType.Draw) return;
        await CardCmd.AutoPlay(choiceContext, this, null);
    }
}
