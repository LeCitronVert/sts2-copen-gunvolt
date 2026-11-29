using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using StsGunvoltCopen.StsGunvoltCopenCode.Cards;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Powers;

/// <summary>
/// An active Image Pulse (one power per kind; its amount is how many copies are active).
/// <list type="bullet">
/// <item>At the end of your turn, its character appears and each copy's card effect triggers (<see cref="ImagePulseCard.TriggerPulse"/>), only while
/// its character is Tagged-In for restricted IPs (<see cref="ImagePulseCard.PulseMember"/>). It stays through Tag-Ins.</item>
/// <item><see cref="Health"/> squares: every unblocked attack hit taken empties one (on every active IP). When they're
/// all gone, the IP is destroyed and its cards are shuffled into the Discard Pile. Playing another copy refills them.</item>
/// </list>
/// The card leaves play while its IP is active (<see cref="ImagePulseCard"/>); the power keeps a clone to give back.
/// </summary>
public abstract class ImagePulsePower : StsGunvoltCopenPower, IDuoSharedPower
{
    public const int Health = 3;

    /// <summary>Raised when the IP's effect is about to trigger, has triggered, takes a hit (still standing), is about to
    /// be destroyed, changes (squares, copies) or disappears (visual listeners only).</summary>
    public static event Action<ImagePulsePower>? Triggering;
    public static event Action<ImagePulsePower>? Triggered;
    public static event Action<ImagePulsePower>? Hit;
    public static event Action<ImagePulsePower>? Shattering;
    public static event Action<ImagePulsePower>? Changed;
    public static event Action<ImagePulsePower, Creature>? Dismissed;

    private readonly List<ImagePulseCard> _cards = new();

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    /// <summary>The character the IP is restricted to (null: both).</summary>
    public abstract DuoMember? Member { get; }

    /// <summary>Its idle animation: images/sprites/(name)_idle.png, a vertical strip of frames.</summary>
    public abstract string SpriteName { get; }

    public abstract (int Width, int Height, int Frames) SpriteStrip { get; }

    /// <summary>Unblocked attack hits taken since the IP was summoned (or refilled).</summary>
    public int HitsTaken { get; private set; }

    public int HealthLeft => Math.Max(0, Health - HitsTaken);

    /// <summary>Whether its effects apply now: always, unless it's restricted to the partner.</summary>
    public bool IsActive => Owner.Player is not { } player || !DuoSave.IsDuo(player) || Member is not { } member
                            || DuoSave.Active(player) == member;

    public void AddCard(ImagePulseCard card)
    {
        _cards.Add(card);
        HitsTaken = 0;
        Changed?.Invoke(this);
    }

    public override Task AfterRemoved(Creature oldOwner)
    {
        Dismissed?.Invoke(this, oldOwner);
        return Task.CompletedTask;
    }

    public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (!participants.Contains(Owner) || !IsActive || _cards.Count == 0) return;
        Flash();

        // The IP's character only shows up while its effect triggers
        Triggering?.Invoke(this);
        await Cmd.CustomScaledWait(0.15f, 0.35f);
        foreach (var card in _cards.ToList())
        {
            await card.TriggerPulse(choiceContext, this);
        }
        await Cmd.CustomScaledWait(0.15f, 0.3f);
        Triggered?.Invoke(this);
    }

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target,
        DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Owner || result.UnblockedDamage <= 0 || !props.IsPoweredAttack()) return;
        if (!CombatManager.Instance.IsInProgress) return;
        HitsTaken++;
        Changed?.Invoke(this);
        if (HitsTaken >= Health) await Destroy();
        else Hit?.Invoke(this);
    }

    /// <summary>The IP is destroyed: its cards are shuffled into the Discard Pile.</summary>
    private async Task Destroy()
    {
        var cards = _cards.ToList();
        _cards.Clear();
        var player = Owner.Player;

        // The IP's character appears and shatters before it goes
        Shattering?.Invoke(this);
        await Cmd.CustomScaledWait(0.4f, 0.8f);
        await PowerCmd.Remove(this);
        foreach (var card in cards)
        {
            await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Discard, player);
        }
    }
}

public class IpKohakuPower : ImagePulsePower
{
    public override DuoMember? Member => DuoMember.Copen;
    public override string SpriteName => "ip_kohaku";
    public override (int Width, int Height, int Frames) SpriteStrip => (31, 57, 4);
}

public class IpNullPower : ImagePulsePower
{
    public override DuoMember? Member => DuoMember.Copen;
    public override string SpriteName => "ip_null";
    public override (int Width, int Height, int Frames) SpriteStrip => (28, 60, 6);
}

public class IpCopenAdeptSlayerPower : ImagePulsePower
{
    public override DuoMember? Member => DuoMember.Copen;
    public override string SpriteName => "ip_copen_adept_slayer";
    public override (int Width, int Height, int Frames) SpriteStrip => (45, 65, 6);
}
