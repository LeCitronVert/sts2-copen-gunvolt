using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using StsGunvoltCopen.StsGunvoltCopenCode.Powers;
using StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Cards;

/// <summary>
/// Copen Lv. / Gunvolt Lv.: when added to the deck, or when played, the card is removed, that character's damage
/// dealt goes up by <see cref="Percent"/>% for the rest of the run and they gain <see cref="MaxHp"/> max HP (<see cref="DuoSave.CopenLevelBonus"/>, shown in fights
/// as <see cref="LevelUpPower"/>). The deck part is <see cref="Singletons.DuoRunSingleton.ShouldAddToDeck"/>.
/// </summary>
public abstract class LevelCard(CardRarity rarity, int percent, int maxHp, string image) :
    GvcCard(0, CardType.Power, rarity, TargetType.Self)
{
    public const string PercentVar = "Percent";
    public const string MaxHpVar = "MaxHp";

    public abstract DuoMember Member { get; }

    protected override string ImageName => image;

    public int Percent => DynamicVars[PercentVar].IntValue;

    public int MaxHp => DynamicVars[MaxHpVar].IntValue;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar(PercentVar, percent), new DynamicVar(MaxHpVar, maxHp)];

    protected override IEnumerable<IHoverTip> CardHoverTips =>
        [Member == DuoMember.Copen ? HoverTipFactory.FromPower<CopenLevelUpPower>() : HoverTipFactory.FromPower<GunvoltLevelUpPower>()];

    protected override async Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play)
    {
        DuoSave.AddLevelBonus(Owner, Member, Percent);
        LevelUpNotice.LevelUp(Owner, Member);
        await ApplyBonusPower(Owner, Member, Percent);
        await DuoHpMirror.GainMaxHp(Owner, Member, MaxHp);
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
