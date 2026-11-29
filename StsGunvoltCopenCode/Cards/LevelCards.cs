using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using StsGunvoltCopen.StsGunvoltCopenCode.Powers;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Cards;

/// <summary>
/// Copen Lv. / Gunvolt Lv.: when added to the deck, or when played, the card is removed and that character's damage
/// dealt goes up by <see cref="Percent"/>% for the rest of the run (<see cref="DuoSave.CopenLevelBonus"/>, shown in fights
/// as <see cref="LevelUpPower"/>). The deck part is <see cref="Singletons.DuoRunSingleton.ShouldAddToDeck"/>.
/// </summary>
public abstract class LevelCard(CardRarity rarity, int percent, string image) :
    GvcCard(0, CardType.Power, rarity, TargetType.Self)
{
    public const string PercentVar = "Percent";

    public abstract DuoMember Member { get; }

    protected override string ImageName => image;

    public int Percent => DynamicVars[PercentVar].IntValue;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar(PercentVar, percent)];

    protected override IEnumerable<IHoverTip> CardHoverTips =>
        [Member == DuoMember.Copen ? HoverTipFactory.FromPower<CopenLevelUpPower>() : HoverTipFactory.FromPower<GunvoltLevelUpPower>()];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        DuoSave.AddLevelBonus(Owner, Member, Percent);
        await ApplyBonusPower(Owner, Member, Percent);
    }

    protected override void OnUpgrade()
    {
        DynamicVars[PercentVar].UpgradeValueBy(1M);
    }

    /// <summary>Adds <paramref name="percent"/> to the character's Level Up power (start of fight, or a Level card played).</summary>
    public static async Task ApplyBonusPower(Player player, DuoMember member, int percent)
    {
        if (percent <= 0) return;
        var context = new ThrowingPlayerChoiceContext();
        if (member == DuoMember.Copen)
            await PowerCmd.Apply<CopenLevelUpPower>(context, player.Creature, percent, player.Creature, null, silent: true);
        else
            await PowerCmd.Apply<GunvoltLevelUpPower>(context, player.Creature, percent, player.Creature, null, silent: true);
    }
}

/// <summary>Copen Lv.+1: +1% (2%) damage for Copen, permanently.</summary>
public class CopenLvPlus1() : LevelCard(CardRarity.Common, 1, "copen_lv_1")
{
    public override DuoMember Member => DuoMember.Copen;
}

/// <summary>Copen Lv.+3: +3% (4%) damage for Copen, permanently.</summary>
public class CopenLvPlus3() : LevelCard(CardRarity.Uncommon, 3, "copen_lv_2")
{
    public override DuoMember Member => DuoMember.Copen;
}

/// <summary>Copen Lv.+5: +5% (6%) damage for Copen, permanently.</summary>
public class CopenLvPlus5() : LevelCard(CardRarity.Rare, 5, "copen_lv_3")
{
    public override DuoMember Member => DuoMember.Copen;
}

/// <summary>Gunvolt Lv.+1: +1% (2%) damage for Gunvolt, permanently.</summary>
public class GunvoltLvPlus1() : LevelCard(CardRarity.Common, 1, "gunvolt_lv_1")
{
    public override DuoMember Member => DuoMember.Gunvolt;
}

/// <summary>Gunvolt Lv.+3: +3% (4%) damage for Gunvolt, permanently.</summary>
public class GunvoltLvPlus3() : LevelCard(CardRarity.Uncommon, 3, "gunvolt_lv_2")
{
    public override DuoMember Member => DuoMember.Gunvolt;
}

/// <summary>Gunvolt Lv.+5: +5% (6%) damage for Gunvolt, permanently.</summary>
public class GunvoltLvPlus5() : LevelCard(CardRarity.Rare, 5, "gunvolt_lv_3")
{
    public override DuoMember Member => DuoMember.Gunvolt;
}
