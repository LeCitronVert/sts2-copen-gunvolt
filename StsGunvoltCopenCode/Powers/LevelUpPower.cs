using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Powers;

/// <summary>Powers that don't count as "gaining a buff" for Kudos (they're re-applied every fight).</summary>
public interface INoKudosPower;

/// <summary>
/// Shows (and applies) a character's permanent damage bonus from the Copen Lv. / Gunvolt Lv. cards: +Amount% damage
/// dealt while that character is Tagged-In (always, for characters other than the duo). Applied at the start of every
/// fight from <see cref="DuoSave.CopenLevelBonus"/> / <see cref="DuoSave.GunvoltLevelBonus"/>.
/// </summary>
public abstract class LevelUpPower : StsGunvoltCopenPower, IDuoSharedPower, INoKudosPower
{
    protected abstract DuoMember Member { get; }

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (dealer != Owner || Amount <= 0) return 1m;
        if (Owner.Player is { } player && DuoSave.IsDuo(player) && DuoSave.Active(player) != Member) return 1m;
        return 1m + Amount / 100m;
    }
}

public class CopenLevelUpPower : LevelUpPower
{
    protected override DuoMember Member => DuoMember.Copen;
}

public class GunvoltLevelUpPower : LevelUpPower
{
    protected override DuoMember Member => DuoMember.Gunvolt;
}
