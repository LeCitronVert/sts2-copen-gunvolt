using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using StsGunvoltCopen.StsGunvoltCopenCode.Cards;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using StsGunvoltCopen.StsGunvoltCopenCode.Enums;
using StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Powers;

// ── Gunvolt sidelined (Dogvolt, Pupvolt) ─────────────────────────────────────

/// <summary>Powers that stop Gunvolt from Tagging-In (<see cref="DuoTagIn.CanTagIn"/>).</summary>
public interface IBlocksGunvoltTagIn;

/// <summary>
/// Dogvolt: Gunvolt can't Tag-In for <c>Amount</c> turns, or until Copen is KO'd (<see cref="DuoTagIn.AfterDeathPrevented"/>).
/// Gunvolt waits behind Copen in his dog form (<see cref="DuoVisuals"/>).
/// </summary>
public class DogvoltPower : TurnsPower, IDuoSharedPower, IBlocksGunvoltTagIn
{
    public override PowerType Type => PowerType.Buff;
}

/// <summary>
/// Pupvolt: Gunvolt can't Tag-In for the rest of the fight (so you lose if Copen is KO'd: <see cref="DuoTagIn.DecideOnDeath"/>),
/// and Copen deals double damage. Gunvolt flies behind Copen in his puppy form (<see cref="DuoVisuals"/>).
/// </summary>
public class PupvoltPower : StsGunvoltCopenPower, IDuoSharedPower, IBlocksGunvoltTagIn
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (dealer != Owner || target == Owner || !props.IsPoweredAttack()) return 1m;
        if (Owner.Player is { } player && DuoSave.IsDuo(player) && DuoSave.Active(player) != DuoMember.Copen) return 1m;
        return 2m;
    }
}

// ── Avenger Form ─────────────────────────────────────────────────────────────

/// <summary>
/// Avenger Form (Copen's buff): Copen can absorb damage with Gunvolt's EP (<see cref="EpKudos.CanAbsorb"/>), and at the end
/// of each of your turns Gunvolt grants him the next effect of the cycle:
/// <list type="number">
/// <item>Double your Kudos and recover <see cref="Ep"/> EP.</item>
/// <item>Gain <see cref="Strength"/> Strength and <see cref="Dexterity"/> Dexterity.</item>
/// <item>Heal each of your Image Pulses by 1 hit and gain <see cref="Block"/> Block.</item>
/// </list>
/// If Copen is KO'd while it's on, every Avenger Form is removed from your deck (<see cref="DuoTagIn.AfterDeathPrevented"/>,
/// <see cref="AfterDeath"/>). Gunvolt stands behind Copen and casts each time (<see cref="DuoVisuals"/>).
/// </summary>
public class AvengerFormPower : StsGunvoltCopenPower
{
    public const int Ep = 20;
    public const int Strength = 1;
    public const int Dexterity = 1;
    public const int Block = 10;

    /// <summary>Gunvolt grants an effect (visual listeners only: his cast animation).</summary>
    public static event Action<Creature>? Granted;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;

    /// <summary>The next effect of the cycle (0, 1, 2).</summary>
    public int Step { get; private set; }

    public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player || !participants.Contains(Owner) || Owner.Player is not { } player) return;
        Flash();
        Granted?.Invoke(Owner);
        await Cmd.CustomScaledWait(0.2f, 0.4f);
        switch (Step)
        {
            case 0:
                EpKudos.DoubleKudos(player, Title.GetFormattedText());
                await EpKudos.GainEp(player, Ep);
                break;
            case 1:
                await PowerCmd.Apply<StrengthPower>(choiceContext, Owner, Strength, Owner, null);
                await PowerCmd.Apply<DexterityPower>(choiceContext, Owner, Dexterity, Owner, null);
                break;
            default:
                foreach (var pulse in Owner.Powers.OfType<ImagePulsePower>().ToList()) pulse.HealHit();
                await CreatureCmd.GainBlock(Owner, Block, ValueProp.Unpowered, null);
                break;
        }
        Step = (Step + 1) % 3;
    }

    /// <summary>Copen (or another character) died for good with it on: Avenger Form leaves the deck.</summary>
#if STS2_BETA
    public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source,
        bool wasRemovalPrevented, float deathAnimLength)
#else
    public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, bool wasRemovalPrevented,
        float deathAnimLength)
#endif
    {
        if (creature != Owner || wasRemovalPrevented || Owner.Player is not { } player) return;
        await RemoveFromDeck(player);
    }

    public static async Task RemoveFromDeck(Player player)
    {
        var copies = player.Deck.Cards.OfType<AvengerForm>().Cast<CardModel>().ToList();
        if (copies.Count > 0) await CardPileCmd.RemoveFromDeck(copies);
    }
}

// ── Copen ────────────────────────────────────────────────────────────────────

/// <summary>Blaster Master: Copen's Razor damage is multiplied by 1 + <c>Amount</c> (x2, x3 upgraded).</summary>
public class BlasterMasterPower : StsGunvoltCopenPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (dealer != Owner || cardSource == null || !props.IsPoweredAttack()) return 1m;
        if (!cardSource.CanonicalKeywords.Contains(GvcKeywords.Razor)) return 1m;
        if (Owner.Player is { } player && DuoSave.IsDuo(player) && DuoSave.Active(player) != DuoMember.Copen) return 1m;
        return 1m + Amount;
    }
}

/// <summary>Vector Scrapper: this turn, gain Block equal to the unblocked attack damage you deal (x <c>Amount</c>).</summary>
public class VectorScrapperPower : StsGunvoltCopenPower, IDuoSharedPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterDamageGiven(PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result,
        ValueProp props, Creature target, CardModel? cardSource)
    {
        if (dealer != Owner || !target.IsEnemy || result.UnblockedDamage <= 0 || !props.IsPoweredAttack()) return;
        Flash();
        await CreatureCmd.GainBlock(Owner, result.UnblockedDamage * Amount, ValueProp.Unpowered, null);
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (side == CombatSide.Player && participants.Contains(Owner)) await PowerCmd.Remove(this);
    }
}

/// <summary>Spiral Dune: the enemy loses Strength until the end of its turn.</summary>
public class SpiralDunePower : GvcTemporaryPower<StrengthPower>
{
    protected override bool IsPositive => false;
}

/// <summary>
/// Mistic Noct (Copen's buff): <c>Amount</c> EP of his own, which absorb unblocked attack damage like Gunvolt's EP
/// (<see cref="EpKudos.AbsorbDamage"/>), until the start of your next turn.
/// </summary>
public class MisticNoctPower : StsGunvoltCopenPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player.Creature == Owner) await PowerCmd.Remove(this);
    }
}

// ── Gunvolt ──────────────────────────────────────────────────────────────────

/// <summary>QUILL Signet: while Overheated, EP comes back 1 + <c>Amount</c> times as fast (<see cref="EpKudos.OnTurnStart"/>).</summary>
public class QuillSignetPower : StsGunvoltCopenPower, IDuoSharedPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
}

/// <summary>
/// Prevasion Chain: EP absorbing damage costs <c>Amount</c>% less (up to <see cref="MaxPercent"/>%,
/// <see cref="EpKudos.AbsorbRate"/>).
/// </summary>
public class PrevasionChainPower : StsGunvoltCopenPower, IDuoSharedPower
{
    public const int MaxPercent = 75;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
}

// ── Both ─────────────────────────────────────────────────────────────────────

/// <summary>
/// Cychronicle (Lumen and Lola's Song, for every player): draw 1 card at the start of each of your turns, for <c>Amount</c>
/// turns (the card gives the first one).
/// </summary>
public class CychroniclePower : TurnsPower, IDuoSharedPower
{
    public override PowerType Type => PowerType.Buff;

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player.Creature != Owner || Amount <= 0) return;
        Flash();
        await CardPileCmd.Draw(choiceContext, 1, player);
    }

    public override Task AfterRemoved(Creature oldOwner)
    {
        SongMusic.Stop();
        return Task.CompletedTask;
    }
}

/// <summary>
/// Mission Control: every other player benefits from your active Image Pulses too (<see cref="ImagePulsePower.Benefits"/>,
/// <see cref="ImagePulseCard.SharePulse"/>).
/// </summary>
public class MissionControlPower : StsGunvoltCopenPower, IDuoSharedPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
}

// ── Image Pulses ─────────────────────────────────────────────────────────────

/// <summary>Quinn: when Gunvolt Tags-In, Copen gains Kudos and Gunvolt EP (<see cref="DuoTagIn"/>), per copy.</summary>
public class IpQuinnPower : ImagePulsePower
{
    public override DuoMember? Member => DuoMember.Gunvolt;
    public override string SpriteName => "ip_quinn";
    public override bool SpriteFacesLeft => true;
    public override (int Width, int Height, int Frames) SpriteStrip => (26, 59, 1);

    public async Task OnGunvoltTaggedIn()
    {
        if (Owner.Player is not { } player || !IsActive || Cards.Count == 0) return;
        Flash();
        foreach (var card in Cards.OfType<IpQuinn>())
        {
            EpKudos.GainKudosForCopen(player, card.DynamicVars["Kudos"].IntValue, Title.GetFormattedText());
            await EpKudos.GainEp(player, card.DynamicVars["EpGain"].IntValue);
        }
    }
}

/// <summary>
/// Xiao Wu: when Gunvolt loses HP, ALL enemies take that much damage (x the copy's multiplier). When the IP goes away
/// (destroyed or unequipped), ALL enemies take everything it dealt again.
/// </summary>
public class IpXiaoWuPower : ImagePulsePower
{
    public override DuoMember? Member => DuoMember.Gunvolt;
    public override string SpriteName => "ip_xiao_wu";
    public override bool SpriteFacesLeft => true;
    public override (int Width, int Height, int Frames) SpriteStrip => (30, 54, 1);

    /// <summary>All the damage it dealt so far (dealt again when it goes).</summary>
    public int Dealt { get; private set; }

    private int Multiplier => Cards.OfType<IpXiaoWu>().Sum(c => c.DynamicVars["Multiplier"].IntValue);

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target,
        DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        // The retaliation first: the hit may then destroy the IP (which deals everything again)
        if (target == Owner && result.UnblockedDamage > 0 && IsActive && CombatManager.Instance.IsInProgress
            && result.UnblockedDamage * Multiplier is var damage and > 0)
        {
            Flash();
            Dealt += damage;
            await HitAll(choiceContext, damage);
        }
        await base.AfterDamageReceived(choiceContext, target, result, props, dealer, cardSource);
    }

    public override async Task AfterRemoved(Creature oldOwner)
    {
        await base.AfterRemoved(oldOwner);
        if (Dealt <= 0 || !CombatManager.Instance.IsInProgress) return;
        var damage = Dealt;
        Dealt = 0;
        await HitAll(new ThrowingPlayerChoiceContext(), damage);
    }

    private async Task HitAll(PlayerChoiceContext choiceContext, int damage)
    {
        if (Owner.CombatState is not { } combatState) return;
        var enemies = combatState.HittableEnemies.ToList();
        if (enemies.Count == 0) return;
        await CreatureCmd.Damage(choiceContext, enemies, damage, ValueProp.Unpowered, Owner, null, null);
    }
}

/// <summary>Lola Bot (a giant robot: drawn smaller).</summary>
public class IpLolaBotPower : ImagePulsePower
{
    public override DuoMember? Member => DuoMember.Copen;
    public override string SpriteName => "ip_lola_bot";
    public override bool SpriteFacesLeft => true;
    public override float SpriteScale => 0.35f;
    public override (int Width, int Height, int Frames) SpriteStrip => (251, 212, 1);
}
