using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.ValueProps;
using StsGunvoltCopen.StsGunvoltCopenCode.Cards;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Powers;

// Second batch of Image Pulses. Effects that trigger live on their cards (ImagePulseCard.TriggerPulse*); passive ones
// (damage modifiers, play counts) live here and read their cards' values.

public class IpNoriPower : ImagePulsePower
{
    public override DuoMember? Member => DuoMember.Copen;
    public override string SpriteName => "ip_nori";
    public override bool SpriteFacesLeft => true;
    public override (int Width, int Height, int Frames) SpriteStrip => (38, 67, 1);
}

public class IpMytylPower : ImagePulsePower
{
    public override DuoMember? Member => DuoMember.Copen;
    public override string SpriteName => "ip_mytyl";
    public override bool SpriteFacesLeft => true;
    public override (int Width, int Height, int Frames) SpriteStrip => (23, 47, 1);
}

public class IpJoulePower : ImagePulsePower
{
    public override DuoMember? Member => DuoMember.Gunvolt;
    public override string SpriteName => "ip_joule";
    public override bool SpriteFacesLeft => true;
    public override (int Width, int Height, int Frames) SpriteStrip => (21, 52, 1);
}

/// <summary>Zonda: her female form on odd turns (Weak), his male form on even turns (Vigor).</summary>
public class IpZondaPower : ImagePulsePower
{
    public override DuoMember? Member => null;

    private bool OddTurn => (Owner.CombatState?.RoundNumber ?? 1) % 2 == 1;

    public override string SpriteName => OddTurn ? "ip_zonda_female" : "ip_zonda_male";
    // Female Zonda's art faces left, male Zonda's faces right
    public override bool SpriteFacesLeft => OddTurn;

    public override (int Width, int Height, int Frames) SpriteStrip => OddTurn ? (67, 72, 1) : (49, 76, 1);
}

/// <summary>Muse Zonda: incoming damage reduced by each copy's %, and Anthem can't trigger (<see cref="DuoTagIn.DecideOnDeath"/>).</summary>
public class IpMuseZondaPower : ImagePulsePower
{
    public override DuoMember? Member => null;
    public override string SpriteName => "ip_muse_zonda";
    public override bool SpriteFacesLeft => true;
    public override (int Width, int Height, int Frames) SpriteStrip => (32, 58, 1);

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (target != Owner || !IsActive) return 1m;
        return Cards.Aggregate(1m, (m, card) => m * (1m - card.DynamicVars["Percent"].BaseValue / 100m));
    }
}

/// <summary>
/// Asimov: +<see cref="KudosBonus"/> to every Kudos gain while Copen is Tagged-In (<see cref="EpKudos.GainKudos"/>),
/// +<see cref="EpBonus"/> EP per card played while Gunvolt is. Other characters get both. Per copy.
/// </summary>
public class IpAsimovPower : ImagePulsePower
{
    public const int KudosBonus = 20;
    public const int EpBonus = KudosBonus / 2;

    public override DuoMember? Member => null;
    public override string SpriteName => "ip_asimov";
    public override bool SpriteFacesLeft => true;
    public override (int Width, int Height, int Frames) SpriteStrip => (31, 72, 1);

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card.Owner.Creature != Owner || Owner.Player is not { } player) return;
        if (DuoSave.IsDuo(player) && DuoSave.Active(player) != DuoMember.Gunvolt) return;
        await EpKudos.GainEp(player, EpBonus * Amount);
    }
}

/// <summary>
/// Asimov, Azure Striker: your Oversurge cards are played once more per copy (EP paid once), but Exhaust
/// (<see cref="Singletons.DuoCombatSingleton.ModifyCardPlayResultLocation"/>).
/// </summary>
public class IpAsimovAzureStrikerPower : ImagePulsePower
{
    public override DuoMember? Member => DuoMember.Gunvolt;
    public override string SpriteName => "ip_asimov_azure_striker";
    public override bool SpriteFacesLeft => true;
    public override (int Width, int Height, int Frames) SpriteStrip => (44, 84, 1);

    /// <summary>Whether this IP makes <paramref name="card"/> Exhaust (the card's owner's own IP, while active).</summary>
    public bool Affects(CardModel card) => IsActive && card.Owner.Creature == Owner && card is GvcCard { IsOversurge: true };

    public override int ModifyCardPlayCount(CardModel card, Creature? target, int playCount) =>
        Affects(card) ? playCount + Amount : playCount;
}

/// <summary>Nova: your attack damage +X%, X = your remaining EP % (full for other characters), per copy.</summary>
public class IpNovaPower : ImagePulsePower
{
    public override DuoMember? Member => DuoMember.Gunvolt;
    public override string SpriteName => "ip_nova";
    public override (int Width, int Height, int Frames) SpriteStrip => (30, 50, 12);

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (dealer != Owner || !IsActive || !props.IsPoweredAttack() || Owner.Player is not { } player) return 1m;
        var ep = DuoSave.IsDuo(player) ? EpKudos.Get(player).Ep : EpKudos.MaxEp;
        return 1m + Amount * ep / (decimal)EpKudos.MaxEp;
    }
}

/// <summary>MOTHER: your attack damage +(Kudos / 10)%, per copy.</summary>
public class IpMotherPower : ImagePulsePower
{
    public override DuoMember? Member => DuoMember.Copen;
    public override string SpriteName => "ip_mother";
    public override (int Width, int Height, int Frames) SpriteStrip => (65, 87, 1);

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (dealer != Owner || !IsActive || !props.IsPoweredAttack() || Owner.Player is not { } player) return 1m;
        return 1m + Amount * EpKudos.Get(player).Kudos / 1000m;
    }
}

/// <summary>
/// Kirin and Kirin XX: every copy equipped is its own instance (like The Bomb), its amount counting down the turns left.
/// When a copy's countdown runs out at the start of your turn, it plays its Rite (with Kirin's own cut-in, always
/// shown), then is unequipped (its card goes to the Discard Pile).
/// </summary>
public abstract class KirinRitePower : ImagePulsePower
{
    public override PowerInstanceType InstanceType => PowerInstanceType.Instanced;

    public override (int Width, int Height, int Frames) SpriteStrip => (49, 58, 2);
    public override bool SpriteFacesLeft => true;

    protected abstract string CutinArt { get; }

    protected abstract CardModel CreateRite(Player player, bool upgraded);

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        await base.AfterPlayerTurnStart(choiceContext, player);
        if (player.Creature != Owner || Cards.FirstOrDefault() is not { } card) return;
        if (Amount > 1)
        {
            await PowerCmd.Decrement(this);
            return;
        }

        var rite = CreateRite(player, card.IsUpgraded);
        await CutinOverlay.PlayArt(CutinArt, new Vector2(0.46f, 0.38f), new Color("4fb8ff"),
            rite.TitleLocString.GetFormattedText(), always: true, CutinOverlay.ChantFor(rite));
        await CardCmd.AutoPlay(choiceContext, rite, null);
        await Release(card);
    }
}

public class IpKirinPower : KirinRitePower
{
    public override DuoMember? Member => DuoMember.Gunvolt;
    public override string SpriteName => "ip_kirin";
    protected override string CutinArt => "kirin";

    protected override CardModel CreateRite(Player player, bool upgraded)
    {
        var rite = Owner.CombatState!.CreateCard<DivineRuinArc>(player);
        if (upgraded) CardCmd.Upgrade(rite, CardPreviewStyle.None);
        return rite;
    }
}

/// <summary>Kirin XX: Kirin's sprite, greyed and cold.</summary>
public class IpKirinXxPower : KirinRitePower
{
    public override DuoMember? Member => null;
    public override string SpriteName => "ip_kirin_xx";
    public override Color SpriteTint => new(0.7f, 0.75f, 0.95f);
    protected override string CutinArt => "kirin_xx";

    protected override CardModel CreateRite(Player player, bool upgraded)
    {
        var rite = Owner.CombatState!.CreateCard<PaleMistRefined>(player);
        if (upgraded) CardCmd.Upgrade(rite, CardPreviewStyle.None);
        return rite;
    }
}

public class IpZedPower : ImagePulsePower
{
    public override DuoMember? Member => null;
    public override string SpriteName => "ip_zed";
    public override (int Width, int Height, int Frames) SpriteStrip => (35, 68, 1);
}
