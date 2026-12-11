using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using StsGunvoltCopen.StsGunvoltCopenCode.Cards;
using StsGunvoltCopen.StsGunvoltCopenCode.Powers;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Duo;

/// <summary>
/// Per-combat state of a player. Every player has one (anyone can end up with EP or ApeX cards), but only the duo
/// shows the gauges. Reset by <see cref="Singletons.DuoRunSingleton.BeforeCombatStart"/>.
/// </summary>
public sealed class DuoCombatState
{
    public int Ep;

    public int Kudos;

    public int MaxKudos;

    /// <summary>Another character was gifted Kudos (IP: Kamizono Family): they get a Kudos display.</summary>
    public bool KudosGifted;

    /// <summary>Unblocked attack hits taken since Kudos were last lost (3 = Kudos lost).</summary>
    public int KudosHits;

    /// <summary>Kudos Gunvolt gathered for Copen (Sprinting Through Darkness), given to him on the next Tag-In.</summary>
    public int GunvoltKudos;

    /// <summary>Unblocked attack hits Gunvolt took since his Kudos were last lost or given (Sprinting Through Darkness).</summary>
    public int GunvoltKudosHits;

    /// <summary>The partner's buffs while they're Tagged out, as the same power instances.</summary>
    public readonly List<PowerModel> PartnerBuffs = new();

    /// <summary>True while Tag-In moves powers around, so it doesn't count as gaining buffs.</summary>
    public bool Swapping;

    /// <summary>What <see cref="DuoTagIn.DecideOnDeath"/> picked, for <see cref="DuoTagIn.AfterDeathPrevented"/>.</summary>
    public DuoTagIn.DeathOutcome PendingDeath;

    /// <summary>EP just absorbed a hit (<see cref="EpKudos.AbsorbDamage"/>): play the visual once the hit is resolved.</summary>
    public bool AbsorbPending;

    /// <summary>Fateful Reincarnation's end: Gunvolt's KO can't be prevented by Anthem or Djinn's Wish.</summary>
    public bool ForcedKo;

    /// <summary>That absorption used up the last EP: Overheat once the hit is resolved.</summary>
    public bool AbsorbOverheat;

    /// <summary>Mistic Noct EP spent on hits, taken off its power once the hit is resolved.</summary>
    public int NoctSpentPending;

    /// <summary>Septimal Gift EP spent (hits or EP cards), taken off its power once the hit or card is resolved.</summary>
    public int GiftSpentPending;

    /// <summary>That hit used up the last Septimal Gift EP: Overheat once it's resolved.</summary>
    public bool GiftOverheat;
}

/// <summary>
/// Gunvolt's EP and Copen's Kudos.
/// <list type="bullet">
/// <item>EP: max <see cref="BaseMaxEp"/> (+<see cref="TalkGunvoltEp"/> per Talk with Gunvolt), +<see cref="EpPerTurn"/> every turn (from turn 2). "EP X:" cards spend X EP; with
/// less, they spend what's left and you Overheat after the card. While Overheated, EP cards can't be played until EP is
/// full again. Other characters always have enough EP but Overheat for 1 turn per <see cref="EpPerTurn"/> EP used.
/// While Gunvolt is Tagged-In (and not Overheated), EP absorbs unblocked attack damage: <see cref="EpPerAbsorbedDamage"/>
/// EP per damage, up to all of it; using up the last EP this way Overheats (<see cref="AbsorbDamage"/>).</item>
/// <item>Kudos: +<see cref="KudosPerDamage"/> per unblocked damage dealt, +<see cref="KudosPerDebuff"/> per debuff
/// applied to an enemy, +<see cref="KudosPerBuff"/> per buff gained. All lost on the 3rd unblocked attack hit taken.
/// For the duo, only Copen gains them; with Sprinting Through Darkness, Gunvolt gathers his own (with his own hit count)
/// and gives them to Copen when Copen Tags-In.
/// "ApeX X:" cards need X Kudos and don't spend them. Max = the higher of (Act number) x 300 and the highest ApeX
/// in the deck.</item>
/// </list>
/// </summary>
public static class EpKudos
{
    public const int BaseMaxEp = 50;
    public const int EpPerTurn = 20;
    public const int KudosPerDamage = 5;
    public const int KudosPerDebuff = 20;
    public const int KudosPerBuff = 20;
    public const int KudosHitsAllowed = 3;
    public const int MaxKudosPerAct = 300;
    public const int TalkGunvoltEp = 10;
    public const int TalkCopenKudos = 50;
    public const int EpPerAbsorbedDamage = 3;

    public static readonly SpireField<Player, DuoCombatState> State = new(() => new DuoCombatState());

    public static DuoCombatState Get(Player player) => State[player]!;

    /// <summary>
    /// Gunvolt's max EP: <see cref="BaseMaxEp"/> + <see cref="TalkGunvoltEp"/> per Talk with Gunvolt
    /// (<see cref="UnboostedMaxEp"/>), +100% per equipped IP: Dragon Saviours.
    /// </summary>
    public static int MaxEp(Player player) =>
        UnboostedMaxEp(player) * (1 + player.Creature.Powers.OfType<IpDragonSavioursPower>().Sum(p => p.Cards.Count));

    /// <summary>Gunvolt's max EP without IP: Dragon Saviours.</summary>
    public static int UnboostedMaxEp(Player player) => BaseMaxEp + TalkGunvoltEp * DuoSave.TalkGunvolt[player];

    /// <summary>Max EP went down (IP: Dragon Saviours gone): EP over it are lost.</summary>
    public static void ClampEp(Player player)
    {
        var state = Get(player);
        var max = MaxEp(player);
        if (state.Ep <= max) return;
        state.Ep = max;
        NotifyChanged(player);
    }

    /// <summary>Raised whenever EP, Kudos, Overheat or the Kudos hits change (visual listeners only).</summary>
    public static event Action<Player>? Changed;

    public static void NotifyChanged(Player player) => Changed?.Invoke(player);

    /// <summary>
    /// Raised when Kudos are earned, before <see cref="Changed"/> (visual listeners only: the credit notifications).
    /// Credit: what earned them (a card or power name, shown upper-case); amount; whether they went to Gunvolt's pool
    /// (Sprinting Through Darkness).
    /// </summary>
    public static event Action<Player, string, int, bool>? KudosEarned;

    /// <summary>
    /// Raised when Kudos are lost to the 3rd hit, before <see cref="Changed"/> (visual listeners only: the number
    /// crashes to 0 in red). The bool: Gunvolt's pool rather than Copen's.
    /// </summary>
    public static event Action<Player, bool>? KudosLost;

    // ── Setup ────────────────────────────────────────────────────────────────

    public static void ResetForCombat(Player player)
    {
        var state = new DuoCombatState
        {
            Ep = Math.Min(MaxEp(player), StartingEp(player)),
        };
        state.MaxKudos = ComputeMaxKudos(player);
        state.Kudos = Math.Min(state.MaxKudos, StartingKudos(player));
        // Still KO'd from an event: their gauge starts empty
        if (GunvoltDown(player)) state.Ep = 0;
        if (CopenDown(player)) state.Kudos = 0;
        State[player] = state;
        NotifyChanged(player);
    }

    /// <summary>A % of max EP from the relics (Indigo Duo: 50%, Indigo Destiny: 100%).</summary>
    private static int StartingEp(Player player) =>
        MaxEp(player) * player.Relics.OfType<IGvcCombatStartBonus>().Sum(r => r.StartingEpPercent) / 100;

    private static int StartingKudos(Player player) =>
        player.Relics.OfType<IGvcCombatStartBonus>().Sum(r => r.StartingKudos)
        + TalkCopenKudos * DuoSave.TalkCopen[player];

    /// <summary>The higher of (Act number) x 300 (+50 per Talk with Copen) and the highest ApeX in the deck.</summary>
    public static int ComputeMaxKudos(Player player)
    {
        var fromAct = (player.RunState.CurrentActIndex + 1) * MaxKudosPerAct + TalkCopenKudos * DuoSave.TalkCopen[player];
        var fromDeck = player.Deck.Cards.OfType<GvcCard>().Select(c => c.HighestApex).DefaultIfEmpty(0).Max();
        return Math.Max(fromAct, fromDeck);
    }

    // ── KO ───────────────────────────────────────────────────────────────────

    /// <summary>
    /// The duo's Gunvolt is KO'd (0 HP): his EP count as 0 and can't be gained. Only HP counts: Pupvolt and Dogvolt
    /// keep him out of play, but he's still alive and keeps his EP.
    /// </summary>
    public static bool GunvoltDown(Player player) => IsDown(player, DuoMember.Gunvolt);

    /// <summary>The duo's Copen is KO'd (0 HP): his Kudos (and those Gunvolt gathers for him) count as 0 and can't be gained.</summary>
    public static bool CopenDown(Player player) => IsDown(player, DuoMember.Copen);

    // The partner's HP isn't set up until it's first needed (-1): not KO'd
    private static bool IsDown(Player player, DuoMember member) =>
        DuoSave.IsDuo(player) && DuoSave.PartnerMaxHp[player] >= 0 && DuoTagIn.IsKnockedOut(player, member);

    /// <summary>A character is KO'd (<see cref="DuoTagIn"/>): Gunvolt loses all his EP, Copen all his Kudos.</summary>
    public static void OnKnockedOut(Player player, DuoMember member)
    {
        var state = Get(player);
        if (member == DuoMember.Gunvolt)
        {
            state.Ep = 0;
        }
        else
        {
            state.Kudos = 0;
            state.KudosHits = 0;
            state.GunvoltKudos = 0;
            state.GunvoltKudosHits = 0;
        }
        NotifyChanged(player);
    }

    // ── EP ───────────────────────────────────────────────────────────────────

    public static bool IsOverheated(Player player) => player.Creature.HasPower<OverheatPower>();

    /// <summary>Whether playing an "EP <paramref name="cost"/>:" card now would Overheat afterwards.</summary>
    public static bool WillOverheat(Player player, int cost)
    {
        cost = EffectiveEpCost(player, cost);
        return cost > 0 && (!DuoSave.IsDuo(player) || Get(player).Ep < cost);
    }

    /// <summary>An EP cost after Infinite Surge (0) and Septimal Surge (halved, rounded up).</summary>
    public static int EffectiveEpCost(Player player, int cost)
    {
        if (cost <= 0 || player.Creature.HasPower<InfiniteSurgePower>()
            || player.Creature.HasPower<FatefulReincarnationPower>()) return 0;
        if (player.Creature.HasPower<SeptimalSurgePower>()) return (cost + 1) / 2;
        return cost;
    }

    /// <summary>
    /// "EP All:" cards. Returns the EP the card works with (all current EP; <see cref="BaseMaxEp"/> for other characters)
    /// and the Overheat turns to apply after it. What's actually spent goes through <see cref="EffectiveEpCost"/>.
    /// </summary>
    public static (int Value, int OverheatTurns) PayAllEp(Player player)
    {
        if (!DuoSave.IsDuo(player))
        {
            var cost = EffectiveEpCost(player, BaseMaxEp);
            return (BaseMaxEp, cost <= 0 ? 0 : Math.Max(1, (cost + EpPerTurn - 1) / EpPerTurn));
        }
        var state = Get(player);
        var value = state.Ep;
        state.Ep = Math.Max(0, state.Ep - EffectiveEpCost(player, value));
        NotifyChanged(player);
        return (value, 0);
    }

    /// <summary>
    /// Pays an EP cost. Returns how many Overheat turns to apply after the card (0 = none, see
    /// <see cref="EnterOverheat"/>, which also settles Septimal Gift EP spent here).
    /// </summary>
    public static int PayEp(Player player, int cost)
    {
        cost = EffectiveEpCost(player, cost);
        if (cost <= 0) return 0;
        if (!DuoSave.IsDuo(player))
        {
            // Septimal Gift: spent when there's enough of it (otherwise the Overheat makes them lose it)
            if (GiftEp(player) >= cost)
            {
                Get(player).GiftSpentPending += cost;
                NotifyChanged(player);
                return 0;
            }
            // Always enough EP, but Overheat for a time proportional to the EP "used"
            return Math.Max(1, (cost + EpPerTurn - 1) / EpPerTurn);
        }

        var state = Get(player);
        var overheat = state.Ep < cost;
        state.Ep = Math.Max(0, state.Ep - cost);
        NotifyChanged(player);
        return overheat ? 1 : 0;
    }

    /// <summary>Once an EP card is resolved: Septimal Gift EP it spent go, then Overheat for <paramref name="turns"/> turns.</summary>
    public static async Task EnterOverheat(PlayerChoiceContext choiceContext, Player player, int turns)
    {
        await SettleGift(player);
        if (turns <= 0 || IsOverheated(player)) return;
        await PowerCmd.Apply<OverheatPower>(choiceContext, player.Creature, turns, player.Creature, null);
        NotifyChanged(player);
    }

    public static async Task GainEp(Player player, int amount)
    {
        if (amount <= 0 || !DuoSave.IsDuo(player) || GunvoltDown(player)) return;
        var state = Get(player);
        var max = MaxEp(player);
        state.Ep = Math.Min(max, state.Ep + amount);
        if (state.Ep >= max && player.Creature.GetPower<OverheatPower>() is { } overheat)
        {
            await PowerCmd.Remove(overheat);
        }
        NotifyChanged(player);
    }

    // ── EP absorbing damage (Gunvolt's Prevasion) ────────────────────────────

    /// <summary>
    /// Raised when EP absorbs a hit (visual listeners only: the afterimages). Raised once the hit is resolved.
    /// </summary>
    public static event Action<Player>? Absorbed;

    /// <summary>
    /// Whether Gunvolt's EP absorbs unblocked attack damage right now: the duo with Gunvolt Tagged-In (or Copen with
    /// Avenger Form), some EP left, not Overheated, and not under Anthem (already invincible).
    /// </summary>
    public static bool CanAbsorb(Player player) =>
        DuoSave.IsDuo(player)
        && (DuoSave.Active(player) == DuoMember.Gunvolt || player.Creature.HasPower<AvengerFormPower>())
        && Get(player).Ep > 0 && !IsOverheated(player) && !player.Creature.HasPower<AnthemPower>();

    /// <summary>EP spent per damage absorbed: <see cref="EpPerAbsorbedDamage"/>, less with Prevasion Chain.</summary>
    public static decimal AbsorbRate(Player player)
    {
        var percent = Math.Min(PrevasionChainPower.MaxPercent, player.Creature.GetPower<PrevasionChainPower>()?.Amount ?? 0);
        return EpPerAbsorbedDamage * (100m - percent) / 100m;
    }

    /// <summary>
    /// <paramref name="damage"/> unblocked damage against <paramref name="ep"/> EP: spends <paramref name="rate"/> EP per
    /// damage (rounded up), up to all of it, and absorbs the damage those EP cover (rounded up).
    /// </summary>
    public static (int Absorbed, int Spent) AbsorbCost(int ep, int damage, decimal rate)
    {
        if (ep <= 0 || damage <= 0) return (0, 0);
        if (rate <= 0m) return (damage, 0);
        var spent = Math.Min(ep, (int)Math.Ceiling(damage * rate));
        var absorbed = Math.Min(damage, (int)Math.Ceiling(spent / rate));
        return (absorbed, spent);
    }

    /// <summary>
    /// Real damage (<see cref="Singletons.DuoCombatSingleton.ModifyHpLostAfterOsty"/>): spends the EP (Mistic Noct's
    /// own first, while Copen is Tagged-In), returns the damage absorbed. Overheat and the visual follow in <see cref="AfterAbsorb"/>.
    /// With <paramref name="preview"/> (a damage preview, beta): only how much would be absorbed, nothing spent.
    /// </summary>
    public static int AbsorbDamage(Player player, int damage, bool preview = false)
    {
        var state = Get(player);
        var rate = AbsorbRate(player);
        var total = 0;

        // Mistic Noct: Copen's own EP (any character other than the duo's Gunvolt)
        if (CanAbsorbNoct(player))
        {
            var (absorbed, spent) = AbsorbCost(NoctEp(player), damage, rate);
            if (absorbed > 0 && preview)
            {
                total += absorbed;
                damage -= absorbed;
            }
            else if (absorbed > 0)
            {
                state.NoctSpentPending += spent;
                state.AbsorbPending = true;
                total += absorbed;
                damage -= absorbed;
            }
        }

        // Septimal Gift: another character's EP from an ally's Gunvolt (a duo gets real EP instead)
        if (damage > 0 && CanAbsorbGift(player))
        {
            var (absorbed, spent) = AbsorbCost(GiftEp(player), damage, rate);
            if (absorbed > 0 && preview)
            {
                total += absorbed;
                damage -= absorbed;
            }
            else if (absorbed > 0)
            {
                state.GiftSpentPending += spent;
                state.AbsorbPending = true;
                if (GiftEp(player) <= 0) state.GiftOverheat = true;
                total += absorbed;
                damage -= absorbed;
            }
        }

        if (damage > 0 && CanAbsorb(player))
        {
            var (absorbed, spent) = AbsorbCost(state.Ep, damage, rate);
            if (absorbed > 0 && preview)
            {
                total += absorbed;
            }
            else if (absorbed > 0)
            {
                state.Ep -= spent;
                state.AbsorbPending = true;
                if (state.Ep <= 0) state.AbsorbOverheat = true;
                total += absorbed;
            }
        }

        if (total > 0 && !preview) NotifyChanged(player);
        return total;
    }

    /// <summary>Once the hit is resolved: Mistic Noct's EP go down, Overheat if the absorption emptied EP, and the afterimages.</summary>
    public static async Task AfterAbsorb(Player player)
    {
        var state = Get(player);
        if (!state.AbsorbPending) return;
        state.AbsorbPending = false;
        Absorbed?.Invoke(player);
        if (state.NoctSpentPending > 0 && player.Creature.GetPower<MisticNoctPower>() is { } noct)
        {
            var spent = state.NoctSpentPending;
            state.NoctSpentPending = 0;
            if (spent >= noct.Amount) await PowerCmd.Remove(noct);
            else await PowerCmd.ModifyAmount(new ThrowingPlayerChoiceContext(), noct, -spent, null, null, silent: true);
        }
        state.NoctSpentPending = 0;
        await SettleGift(player);
        if (state.GiftOverheat)
        {
            // Using up the gift Overheats, like Gunvolt's EP (and they lose it)
            state.GiftOverheat = false;
            await EnterOverheat(new ThrowingPlayerChoiceContext(), player, 1);
        }
        if (!state.AbsorbOverheat)
        {
            // IP: Joule (Gunvolt Tagged-In): EP back for each copy, since the absorption didn't Overheat
            if (!IsOverheated(player))
            {
                foreach (var joule in player.Creature.Powers.OfType<IpJoulePower>().Where(j => j.IsActive).ToList())
                {
                    await joule.AfterAbsorbWithoutOverheat(player);
                }
            }
            return;
        }
        state.AbsorbOverheat = false;
        await EnterOverheat(new ThrowingPlayerChoiceContext(), player, 1);
    }

    /// <summary>
    /// Mistic Noct's EP left (<see cref="MisticNoctPower"/>, minus what the hit being resolved already spent): Copen's own,
    /// or another character's.
    /// </summary>
    public static int NoctEp(Player player) =>
        Math.Max(0, (player.Creature.GetPower<MisticNoctPower>()?.Amount ?? 0) - Get(player).NoctSpentPending);

    /// <summary>Septimal Gift's EP left (minus what the hit or card being resolved already spent).</summary>
    public static int GiftEp(Player player) =>
        Math.Max(0, (player.Creature.GetPower<SeptimalGiftPower>()?.Amount ?? 0) - Get(player).GiftSpentPending);

    /// <summary>Whether Septimal Gift's EP absorb unblocked attack damage right now (after Mistic Noct's).</summary>
    public static bool CanAbsorbGift(Player player) =>
        GiftEp(player) > 0 && !IsOverheated(player) && !player.Creature.HasPower<AnthemPower>();

    /// <summary>A character's own EP (other than the duo's Gunvolt's): Mistic Noct's and Septimal Gift's.</summary>
    public static int OwnEp(Player player) => NoctEp(player) + GiftEp(player);

    /// <summary>Takes the Septimal Gift EP spent off its power (removed once empty).</summary>
    private static async Task SettleGift(Player player)
    {
        var state = Get(player);
        var spent = state.GiftSpentPending;
        if (spent <= 0) return;
        state.GiftSpentPending = 0;
        if (player.Creature.GetPower<SeptimalGiftPower>() is not { } gift) return;
        if (spent >= gift.Amount) await PowerCmd.Remove(gift);
        else await PowerCmd.ModifyAmount(new ThrowingPlayerChoiceContext(), gift, -spent, null, null, silent: true);
        NotifyChanged(player);
    }

    /// <summary>
    /// Whether Mistic Noct's EP absorb unblocked attack damage right now: any character but the duo's Gunvolt, some left,
    /// and not under Anthem (already invincible). They're spent before Gunvolt's.
    /// </summary>
    public static bool CanAbsorbNoct(Player player) =>
        (!DuoSave.IsDuo(player) || DuoSave.Active(player) == DuoMember.Copen)
        && NoctEp(player) > 0 && !player.Creature.HasPower<AnthemPower>();

    /// <summary>
    /// The EP the enemies' attack intents will spend if they all hit this turn, after Block (for the EP gauges): the
    /// character's own (Mistic Noct's, then Septimal Gift's), then Gunvolt's. Each is all of it when it would run out.
    /// </summary>
    public static (int Noct, int Ep) ForecastAbsorbed(Player player)
    {
        var noctStart = (CanAbsorbNoct(player) ? NoctEp(player) : 0) + (CanAbsorbGift(player) ? GiftEp(player) : 0);
        var epStart = CanAbsorb(player) ? Get(player).Ep : 0;
        if ((noctStart <= 0 && epStart <= 0) || player.Creature.CombatState is not { } combat) return (0, 0);
        var noct = noctStart;
        var ep = epStart;
        var rate = AbsorbRate(player);
        var block = player.Creature.Block;
        foreach (var enemy in combat.Enemies)
        {
            if (!enemy.IsAlive || enemy.Monster is not { } monster) continue;
            foreach (var intent in monster.NextMove.Intents.OfType<AttackIntent>())
            {
                if (intent.DamageCalc == null) continue;
                var damage = intent.GetSingleDamage(combat.Allies, enemy);
                for (var hit = 0; hit < Math.Max(1, intent.Repeats); hit++)
                {
                    var unblocked = Math.Max(0, damage - block);
                    block = Math.Max(0, block - damage);
                    var (absorbed, spent) = AbsorbCost(noct, unblocked, rate);
                    noct -= spent;
                    unblocked -= absorbed;
                    ep -= AbsorbCost(ep, unblocked, rate).Spent;
                    if (noct <= 0 && ep <= 0) return (noctStart, epStart);
                }
            }
        }
        return (noctStart - noct, epStart - ep);
    }

    /// <summary>Start of the player's turn: +20 EP for the duo, other characters' Overheat counts down.</summary>
    public static async Task OnTurnStart(Player player, int roundNumber)
    {
        if (DuoSave.IsDuo(player))
        {
            // QUILL Signet: faster while Overheated
            var quill = IsOverheated(player) ? player.Creature.GetPower<QuillSignetPower>()?.Amount ?? 0 : 0;
            if (roundNumber > 1) await GainEp(player, EpPerTurn * (1 + quill));
            return;
        }
        if (player.Creature.GetPower<OverheatPower>() is { } overheat)
        {
            await PowerCmd.Decrement(overheat);
            NotifyChanged(player);
        }
    }

    // ── Kudos ────────────────────────────────────────────────────────────────

    /// <summary>Whether Gunvolt is Tagged-In and gathering Kudos for Copen (Sprinting Through Darkness).</summary>
    public static bool GunvoltGathers(Player player) =>
        DuoSave.IsDuo(player) && DuoSave.Active(player) == DuoMember.Gunvolt
        && player.Creature.HasPower<SprintingThroughDarknessPower>();

    /// <param name="credit">What earned them, for the credit notification (a card or power name).</param>
    public static void GainKudos(Player player, int amount, string credit)
    {
        if (amount <= 0 || CopenDown(player)) return;
        var state = Get(player);
        var gathers = GunvoltGathers(player);
        // Gunvolt can't gain Kudos on his own
        if (!gathers && DuoSave.IsDuo(player) && DuoSave.Active(player) != DuoMember.Copen) return;

        KudosEarned?.Invoke(player, credit, amount, gathers);
        // IP: Asimov, while Copen is Tagged-In (always for other characters)
        // (every copy is its own instance)
        var asimovs = player.Creature.Powers.OfType<IpAsimovPower>().ToList();
        if (asimovs.FirstOrDefault() is { } asimov
            && (!DuoSave.IsDuo(player) || DuoSave.Active(player) == DuoMember.Copen))
        {
            var bonus = IpAsimovPower.KudosBonus * asimovs.Count;
            amount += bonus;
            KudosEarned?.Invoke(player, asimov.Title.GetFormattedText(), bonus, gathers);
        }
        if (gathers)
        {
            state.GunvoltKudos = Math.Min(state.MaxKudos, state.GunvoltKudos + amount);
        }
        else
        {
            state.Kudos = Math.Min(state.MaxKudos, state.Kudos + amount);
        }
        NotifyChanged(player);
    }

    /// <summary>An unblocked attack hit: the 3rd one loses all Kudos (Gunvolt's own while he gathers them).</summary>
    public static void TakeKudosHit(Player player)
    {
        // Infinite Surge and Dogvolt protect Copen's Kudos
        if (player.Creature.HasPower<InfiniteSurgePower>() || player.Creature.HasPower<DogvoltPower>()) return;
        var state = Get(player);
        if (GunvoltGathers(player))
        {
            state.GunvoltKudosHits++;
            if (state.GunvoltKudosHits >= KudosHitsAllowed)
            {
                if (state.GunvoltKudos > 0) KudosLost?.Invoke(player, true);
                state.GunvoltKudos = 0;
                state.GunvoltKudosHits = 0;
            }
        }
        else
        {
            state.KudosHits++;
            if (state.KudosHits >= KudosHitsAllowed)
            {
                if (state.Kudos > 0) KudosLost?.Invoke(player, false);
                state.Kudos = 0;
                state.KudosHits = 0;
            }
        }
        NotifyChanged(player);
    }

    /// <summary>Copen Tags-In with Sprinting Through Darkness: Gunvolt gives him his Kudos, and his hit count resets.</summary>
    public static void GiveGunvoltKudos(Player player)
    {
        var state = Get(player);
        if (CopenDown(player) || (state.GunvoltKudos <= 0 && state.GunvoltKudosHits == 0)) return;
        if (state.GunvoltKudos > 0) KudosEarned?.Invoke(player, "Gunvolt", state.GunvoltKudos, false);
        state.Kudos = Math.Min(state.MaxKudos, state.Kudos + state.GunvoltKudos);
        state.GunvoltKudos = 0;
        state.GunvoltKudosHits = 0;
        NotifyChanged(player);
    }

    /// <summary>
    /// Kudos for Copen whoever is Tagged-In (IP: Quinn, when Gunvolt Tags-In). Other characters: their own Kudos.
    /// </summary>
    public static void GainKudosForCopen(Player player, int amount, string credit)
    {
        if (amount <= 0 || CopenDown(player)) return;
        var state = Get(player);
        KudosEarned?.Invoke(player, credit, amount, false);
        state.Kudos = Math.Min(state.MaxKudos, state.Kudos + amount);
        NotifyChanged(player);
    }

    /// <summary>Copen's Kudos are doubled (Avenger Form).</summary>
    public static void DoubleKudos(Player player, string credit)
    {
        var state = Get(player);
        var gained = Math.Min(state.MaxKudos, state.Kudos * 2) - state.Kudos;
        if (gained <= 0) return;
        GainKudosForCopen(player, gained, credit);
    }

    /// <summary>EX Skills: every Kudos is consumed.</summary>
    public static void SpendAllKudos(Player player)
    {
        var state = Get(player);
        if (state.Kudos == 0) return;
        state.Kudos = 0;
        NotifyChanged(player);
    }

    /// <summary>Spends <paramref name="amount"/> Kudos (Gatling Blitz).</summary>
    public static void SpendKudos(Player player, int amount)
    {
        var state = Get(player);
        if (amount <= 0 || state.Kudos == 0) return;
        state.Kudos = Math.Max(0, state.Kudos - amount);
        NotifyChanged(player);
    }

    public static bool HasKudos(Player player, int requirement) => Get(player).Kudos >= requirement;

    /// <summary>
    /// Whether a character other than the duo has access to Kudos this combat: gifted some, or holding a card that
    /// uses them (<see cref="GvcCard.UsesKudos"/>).
    /// </summary>
    public static bool HasKudosAccess(Player player) =>
        !DuoSave.IsDuo(player)
        && (Get(player).KudosGifted
            || (player.PlayerCombatState?.AllCards.Any(c => c is GvcCard { UsesKudos: true }) ?? false));

    /// <summary>
    /// Copen's Kudos once a card Tagging-In <paramref name="tagsIn"/> has resolved its Tag-In (Gunvolt's gathered
    /// Kudos join them when Copen Tags-In).
    /// </summary>
    public static int KudosAfterTagIn(Player player, DuoMember? tagsIn)
    {
        var state = Get(player);
        var joining = tagsIn == DuoMember.Copen && GunvoltGathers(player) ? state.GunvoltKudos : 0;
        return Math.Min(state.MaxKudos, state.Kudos + joining);
    }
}

/// <summary>Relics that give EP or Kudos at the start of each combat (Indigo Duo, Indigo Destiny).</summary>
public interface IGvcCombatStartBonus
{
    /// <summary>Starting EP, as a % of Gunvolt's max EP.</summary>
    int StartingEpPercent { get; }
    int StartingKudos { get; }
}
