using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using StsGunvoltCopen.StsGunvoltCopenCode.Cards;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Powers;

/// <summary>
/// An active Image Pulse: every copy equipped is its own instance, with its own squares (Kirin's amount is its countdown).
/// <list type="bullet">
/// <item>At the end of your turn, its character appears and each copy's card effect triggers (<see cref="ImagePulseCard.TriggerPulse"/>), only while
/// its character is Tagged-In for restricted IPs (<see cref="ImagePulseCard.PulseMember"/>). It stays through Tag-Ins.</item>
/// <item><see cref="Health"/> squares: every unblocked attack hit taken empties one (on every active IP). When they're
/// all gone, the IP is destroyed and its card is shuffled into the Discard Pile. Another copy is a separate IP with its own.</item>
/// </list>
/// The card is put aside in the <see cref="ImagePulsePile"/> while its IP is active; the power knows which ones are its.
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
    /// <summary>A copy was just summoned: the IP's character shows up for a moment.</summary>
    public static event Action<ImagePulsePower>? Summoned;

    // Not readonly: models are cloned with MemberwiseClone, so each instance needs its own list (DeepCloneFields)
    private List<ImagePulseCard> _cards = new();

    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _cards = new List<ImagePulseCard>();
    }

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override PowerInstanceType InstanceType => PowerInstanceType.Instanced;

    /// <summary>The character the IP is restricted to (null: both).</summary>
    public abstract DuoMember? Member { get; }

    /// <summary>Its idle animation: images/sprites/(name)_idle.png, a vertical strip of frames (read each time it shows).</summary>
    public abstract string SpriteName { get; }

    public abstract (int Width, int Height, int Frames) SpriteStrip { get; }

    /// <summary>True when the art faces left: it's then flipped so the IP faces the enemies (to the right).</summary>
    public virtual bool SpriteFacesLeft => false;

    /// <summary>Extra scale on the sprite, for art drawn bigger than the others (Lola Bot).</summary>
    public virtual float SpriteScale => 1f;

    /// <summary>Its current tint (Kirin XX is greyed), applied to the sprite.</summary>
    public virtual Godot.Color SpriteTint => Godot.Colors.White;

    /// <summary>Unblocked attack hits taken since the IP was summoned.</summary>
    public int HitsTaken { get; private set; }

    /// <summary>Gives back one of its squares (Avenger Form).</summary>
    public void HealHit()
    {
        if (HitsTaken <= 0) return;
        HitsTaken--;
        Changed?.Invoke(this);
    }

    /// <summary>
    /// Whether <paramref name="creature"/> benefits from this IP's passive effects: its owner, and with Mission Control
    /// every other player too (only while the IP is active, i.e. its owner's Tagged-In character's).
    /// </summary>
    public bool Benefits(Creature? creature) =>
        creature != null && IsActive
        && (creature == Owner || (creature.IsPlayer && Owner.HasPower<MissionControlPower>()));

    /// <summary>The other players its triggered effects are shared with (Mission Control).</summary>
    private List<Player> SharedWith()
    {
        if (!Owner.HasPower<MissionControlPower>() || Owner.CombatState is not { } combatState) return [];
        return combatState.PlayerCreatures
            .Where(c => c != Owner && c.IsAlive && c.Player != null)
            .Select(c => c.Player!)
            .ToList();
    }

    private async Task Share(PlayerChoiceContext choiceContext, List<Player> others, bool turnStart)
    {
        foreach (var other in others)
        {
            foreach (var card in _cards.ToList()) await card.SharePulse(choiceContext, this, other, turnStart);
        }
    }

    public int HealthLeft => Math.Max(0, Health - HitsTaken);

    /// <summary>Whether its effects apply now: always, unless it's restricted to the partner.</summary>
    public bool IsActive => Owner.Player is not { } player || !DuoSave.IsDuo(player) || Member is not { } member
                            || DuoSave.Active(player) == member;

    /// <summary>The cards of the active copies (in the <see cref="ImagePulsePile"/>).</summary>
    public IReadOnlyList<ImagePulseCard> Cards => _cards;

    public void AddCard(ImagePulseCard card)
    {
        _cards.Add(card);
        HitsTaken = 0;
        OnCardAdded(card);
        Changed?.Invoke(this);
        Summoned?.Invoke(this);
    }

    /// <summary>A copy joined (Kirin's countdowns start here).</summary>
    protected virtual void OnCardAdded(ImagePulseCard card)
    {
    }

    /// <summary>
    /// Unequips one copy without destroying the IP (Kirin's Rites): its card goes to the Discard Pile, and the IP
    /// leaves once no copy is left.
    /// </summary>
    protected async Task Release(ImagePulseCard card)
    {
        if (!_cards.Remove(card)) return;
        if (_cards.Count == 0) await PowerCmd.Remove(this);
        else
        {
            await PowerCmd.ModifyAmount(new ThrowingPlayerChoiceContext(), this, -1m, Owner, null, silent: true);
            Changed?.Invoke(this);
        }
        await ReturnToDiscard(card);
    }

    /// <summary>Back to the Discard Pile (unless something else already moved it out of the Image Pulse pile).</summary>
    private static async Task ReturnToDiscard(ImagePulseCard card)
    {
        if (!CombatManager.Instance.IsInProgress || card.Pile?.Type != ImagePulsePile.ImagePulse) return;
        await CardPileCmd.Add(card, PileType.Discard);
    }

    /// <summary>Start of your turn: the copies with a start-of-turn effect trigger (the IP's character shows up).</summary>
    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player.Creature != Owner || !IsActive) return;
        var others = _cards.Any(c => c.SharesAtTurnStart) ? SharedWith() : [];
        if (!_cards.Any(c => c.TriggersAtTurnStart) && others.Count == 0) return;
        Flash();
        Triggering?.Invoke(this);
        await Cmd.CustomScaledWait(0.15f, 0.35f);
        foreach (var card in _cards.Where(c => c.TriggersAtTurnStart).ToList())
        {
            await card.TriggerPulseTurnStart(choiceContext, this);
        }
        await Share(choiceContext, others, turnStart: true);
        await Cmd.CustomScaledWait(0.15f, 0.3f);
        Triggered?.Invoke(this);
    }

    public override async Task AfterRemoved(Creature oldOwner)
    {
        Dismissed?.Invoke(this, oldOwner);

        // Removed by something else (Destroy and Release empty the list first): its cards still come back
        var cards = _cards.ToList();
        _cards.Clear();
        foreach (var card in cards) await ReturnToDiscard(card);
    }

    public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (!participants.Contains(Owner) || !IsActive) return;
        var others = _cards.Any(c => c.SharesAtTurnEnd) ? SharedWith() : [];
        if (!_cards.Any(c => c.TriggersAtTurnEnd) && others.Count == 0) return;
        Flash();

        // The IP's character only shows up while its effect triggers
        Triggering?.Invoke(this);
        await Cmd.CustomScaledWait(0.15f, 0.35f);
        foreach (var card in _cards.Where(c => c.TriggersAtTurnEnd).ToList())
        {
            await card.TriggerPulse(choiceContext, this);
        }
        await Share(choiceContext, others, turnStart: false);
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

        // The IP's character appears and shatters before it goes
        Shattering?.Invoke(this);
        await Cmd.CustomScaledWait(0.4f, 0.8f);
        await PowerCmd.Remove(this);
        foreach (var card in cards) await ReturnToDiscard(card);
    }
}

public class IpKohakuPower : ImagePulsePower
{
    public override DuoMember? Member => DuoMember.Copen;
    public override string SpriteName => "ip_kohaku";
    public override bool SpriteFacesLeft => true;
    public override (int Width, int Height, int Frames) SpriteStrip => (31, 57, 4);
}

public class IpNullPower : ImagePulsePower
{
    public override DuoMember? Member => DuoMember.Copen;
    public override string SpriteName => "ip_null";
    public override bool SpriteFacesLeft => true;
    public override (int Width, int Height, int Frames) SpriteStrip => (28, 60, 6);
}

public class IpCopenAdeptSlayerPower : ImagePulsePower
{
    public override DuoMember? Member => DuoMember.Copen;
    public override string SpriteName => "ip_copen_adept_slayer";
    public override (int Width, int Height, int Frames) SpriteStrip => (45, 65, 6);
}
