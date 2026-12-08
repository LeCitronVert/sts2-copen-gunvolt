using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using StsGunvoltCopen.StsGunvoltCopenCode.Powers;
using StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Duo;

/// <summary>Powers that stay on the creature through Tag-In, whatever their type (system powers).</summary>
public interface IDuoSharedPower;

/// <summary>
/// Tag-In: the player creature switches to the other character.
/// <list type="bullet">
/// <item>HP and max HP swap with the partner's (<see cref="DuoSave.PartnerHp"/>).</item>
/// <item>Each member's own named buffs (<see cref="IsMemberBuff"/>: Blaster Master, Memoria of He, Fateful Reincarnation...)
/// swap too: the outgoing character's are taken off as they are (same instances, same amounts) and the incoming
/// character's come back. Anthem is lost on Tag out.</item>
/// <item>Block, debuffs, normal buffs (Strength, Dexterity, Thorns..., any other mod's powers, like the Shion mod's Act 4
/// Rings and Super Form) and <see cref="IDuoSharedPower"/>s stay: they're shared.</item>
/// </list>
/// KO: when the Tagged-In character would die, they're knocked out (<see cref="DuoKoFx"/>), then Anthem may revive them (10% per Talk with them since its last proc), else the partner
/// Tags-In immediately if alive, else the run ends. Out of combat (events) there's no Anthem roll and no KO animation:
/// the partner just Tags-In, and the KO'd one stays at 0 HP until the next combat ends.
/// </summary>
public static class DuoTagIn
{
    public const decimal AnthemChancePerTalk = 0.1m;

    /// <summary>Seconds of silence between the KO and Anthem's song.</summary>
    private const float AnthemSilence = 2f;

    /// <summary>Raised after every Tag-In, for visuals.</summary>
    public static event Action<Player>? Swapped;

    /// <summary>Raised when Anthem revives someone (visuals and music).</summary>
    public static event Action<Player, DuoMember>? AnthemStarted;

    public enum DeathOutcome
    {
        None,
        Anthem,
        PartnerTagsIn,
    }

    public static bool IsKnockedOut(Player player, DuoMember member)
    {
        var (hp, _) = DuoSave.GetHp(player, member);
        return hp <= 0;
    }

    /// <summary>
    /// Whether a "Tags-In <paramref name="member"/>" card can be played (always true for other characters): not while
    /// they're KO'd, nor Gunvolt while Dogvolt or Pupvolt keeps him out.
    /// </summary>
    public static bool CanTagIn(Player player, DuoMember member) =>
        !DuoSave.IsDuo(player)
        || (!IsKnockedOut(player, member) && !(member == DuoMember.Gunvolt && GunvoltLockedOut(player)));

    /// <summary>Dogvolt / Pupvolt: Gunvolt can't Tag-In.</summary>
    public static bool GunvoltLockedOut(Player player) => player.Creature.Powers.Any(p => p is IBlocksGunvoltTagIn);

    public static async Task TagIn(PlayerChoiceContext choiceContext, Player player, DuoMember member)
    {
        if (!DuoSave.IsDuo(player) || DuoSave.Active(player) == member || !CanTagIn(player, member)) return;
        Swap(player);
        await Cmd.CustomScaledWait(0.05f, 0.15f);
        await AfterTagIn(choiceContext, player);
    }

    /// <summary>Effects of whoever just Tagged-In (by a card or after a KO).</summary>
    private static async Task AfterTagIn(PlayerChoiceContext choiceContext, Player player)
    {
        // Indigo Duet: whoever Tags-In gains Strength and Dexterity
        if (player.Creature.GetPower<IndigoDuetPower>() is { } duet) await duet.OnTagIn(choiceContext);
        // IP: Quinn: Gunvolt Tags-In
        if (DuoSave.Active(player) == DuoMember.Gunvolt)
        {
            foreach (var quinn in player.Creature.Powers.OfType<IpQuinnPower>().ToList()) await quinn.OnGunvoltTaggedIn();
        }
    }

    /// <summary>
    /// Gives a buff to the Tagged-out partner (Septimal Shield): the duo swaps silently, the buff is applied, and they
    /// swap back, so the buff waits with the partner like their other buffs. Nothing happens if the partner is KO'd.
    /// </summary>
    public static async Task ApplyToPartner<T>(PlayerChoiceContext choiceContext, Player player, decimal amount,
        CardModel? cardSource) where T : PowerModel
    {
        if (!DuoSave.IsDuo(player) || IsKnockedOut(player, DuoSave.Active(player).Other())) return;
        Swap(player, silent: true);
        try
        {
            await PowerCmd.Apply<T>(choiceContext, player.Creature, amount, player.Creature, cardSource);
        }
        finally
        {
            Swap(player, silent: true);
        }
    }

    /// <summary>
    /// Fateful Reincarnation's end: the Tagged-In character is KO'd on the spot (0 HP, no KO animation, no Anthem) and
    /// the partner Tags-In.
    /// </summary>
    public static void KnockOutActive(Player player)
    {
        if (!DuoSave.IsDuo(player) || IsKnockedOut(player, DuoSave.Active(player).Other())) return;
        player.Creature.SetCurrentHpInternal(0);
        EpKudos.OnKnockedOut(player, DuoSave.Active(player));
        Swap(player);
    }

    /// <summary>
    /// Buffs kept per member: this mod's named buffs (Blaster Master, member Songs, Anthem...), except
    /// <see cref="IDuoSharedPower"/>s (shared Songs, Image Pulses, which already know their member, temporary Strength...).
    /// Normal buffs (the game's, other mods' like the Shion mod's Act 4 powers) are shared.
    /// </summary>
    public static bool IsMemberBuff(PowerModel power) =>
        power.Type == PowerType.Buff && power is StsGunvoltCopenPower && power is not IDuoSharedPower;

    /// <summary>The swap itself. Synchronous on purpose: nothing can run in the middle of it.</summary>
    /// <param name="silent">A back-and-forth swap (<see cref="ApplyToPartner{T}"/>): no Kudos hand-over, no visuals.</param>
    private static void Swap(Player player, bool silent = false)
    {
        DuoSave.EnsureInitialized(player);
        var creature = player.Creature;
        var state = EpKudos.Get(player);
        state.Swapping = true;
        try
        {
            var outgoing = creature.Powers
                .Where(IsMemberBuff)
                .ToList();
            foreach (var power in outgoing) power.RemoveInternal();
            // Anthem only lasts until its character is Tagged out
            outgoing.RemoveAll(p => p is AnthemPower);

            var incoming = state.PartnerBuffs.ToList();
            state.PartnerBuffs.Clear();
            state.PartnerBuffs.AddRange(outgoing);

            var (outHp, outMax) = (creature.CurrentHp, creature.MaxHp);
            creature.SetMaxHpInternal(DuoSave.PartnerMaxHp[player]);
            creature.SetCurrentHpInternal(DuoSave.PartnerHp[player]);
            DuoSave.PartnerHp[player] = outHp;
            DuoSave.PartnerMaxHp[player] = outMax;
            DuoSave.GunvoltActive[player] = !DuoSave.GunvoltActive[player];

            foreach (var power in incoming)
            {
                if (power.Amount != 0) power.ApplyInternal(creature, power.Amount, silent: true);
            }
        }
        finally
        {
            state.Swapping = false;
        }

        if (silent) return;

        // Sprinting Through Darkness: Gunvolt hands his Kudos to Copen
        if (DuoSave.Active(player) == DuoMember.Copen && creature.HasPower<SprintingThroughDarknessPower>())
        {
            EpKudos.GiveGunvoltKudos(player);
        }

        Swapped?.Invoke(player);
        EpKudos.NotifyChanged(player);
    }

    // ── KO ───────────────────────────────────────────────────────────────────

    /// <summary>
    /// Called from ShouldDie (only on the real kill path, so the Anthem roll is deterministic). Picks what happens and
    /// keeps it for <see cref="AfterDeathPrevented"/>.
    /// </summary>
    public static DeathOutcome DecideOnDeath(Player player)
    {
        var state = EpKudos.Get(player);
        var active = DuoSave.Active(player);
        var outcome = DeathOutcome.None;

        // Out of combat (events…) there's no Anthem roll: the partner just takes over
        var chance = AnthemChancePerTalk * DuoSave.AnthemTalks(player, active);
        // Fateful Reincarnation's end: Gunvolt is simply KO'd
        if (state.ForcedKo)
        {
            state.ForcedKo = false;
            if (!IsKnockedOut(player, active.Other())) outcome = DeathOutcome.PartnerTagsIn;
        }
        // Djinn's Wish: Anthem is guaranteed (whatever the Talks or Muse Zonda)
        else if (CombatManager.Instance.IsInProgress && player.Creature.HasPower<DjinnsWishPower>()
            && !player.Creature.HasPower<AnthemPower>())
        {
            outcome = DeathOutcome.Anthem;
        }
        else if (CombatManager.Instance.IsInProgress && chance > 0m && !player.Creature.HasPower<AnthemPower>() && !player.Creature.HasPower<IpMuseZondaPower>()
            && (decimal)player.RunState.Rng.Niche.NextFloat() < chance)
        {
            outcome = DeathOutcome.Anthem;
            // Spent right away (deterministic on every client): the chance has to be built back up with Talks
            DuoSave.SpendAnthem(player, active);
        }
        // Pupvolt: Gunvolt can't take over, so Copen going down loses the fight
        else if (!IsKnockedOut(player, active.Other())
                 && !(active == DuoMember.Copen && player.Creature.HasPower<PupvoltPower>()))
        {
            outcome = DeathOutcome.PartnerTagsIn;
        }

        state.PendingDeath = outcome;
        return outcome;
    }

    public static async Task AfterDeathPrevented(Player player)
    {
        var state = EpKudos.Get(player);
        var outcome = state.PendingDeath;
        state.PendingDeath = DeathOutcome.None;

        switch (outcome)
        {
            case DeathOutcome.Anthem:
            {
                // The KO plays as if it were the end, then nothing for a moment, then the song
                var member = DuoSave.Active(player);
                // Djinn's Wish is fulfilled
                if (player.Creature.GetPower<DjinnsWishPower>() is { } wish) await PowerCmd.Remove(wish);
                await DuoKoFx.PlayKo(player.Creature);
                await Cmd.Wait(AnthemSilence, ignoreCombatEnd: true);
                AnthemStarted?.Invoke(player, member);
                await CutinOverlay.PlayAnthem(member);
                DuoKoFx.Restore(player.Creature);
                await CreatureCmd.Heal(player.Creature, 1m);
                await PowerCmd.Apply<AnthemPower>(new ThrowingPlayerChoiceContext(), player.Creature,
                    AnthemPower.Turns, player.Creature, null);
                break;
            }
            case DeathOutcome.PartnerTagsIn when !CombatManager.Instance.IsInProgress:
                // Out of combat: same swap, no KO animation. The KO'd one gets back up after the next combat.
                EpKudos.OnKnockedOut(player, DuoSave.Active(player));
                Swap(player);
                break;
            case DeathOutcome.PartnerTagsIn:
            {
                // The KO'd character goes aside with 0 HP
                await DuoKoFx.PlayKo(player.Creature);
                if (DuoSave.Active(player) == DuoMember.Copen) await OnCopenKnockedOut(player);
                // Gunvolt KO'd: no EP; Copen KO'd: no Kudos
                EpKudos.OnKnockedOut(player, DuoSave.Active(player));
                Swap(player);
                await Cmd.CustomScaledWait(0.2f, 0.4f);
                // Indigo Duet, IP: Quinn: a Tag-In after a KO counts too
                await AfterTagIn(new ThrowingPlayerChoiceContext(), player);
                break;
            }
        }
    }

    /// <summary>
    /// Copen is KO'd (Gunvolt takes over): Dogvolt ends, and with Avenger Form on, every Avenger Form leaves the deck.
    /// </summary>
    private static async Task OnCopenKnockedOut(Player player)
    {
        if (player.Creature.GetPower<DogvoltPower>() is { } dogvolt) await PowerCmd.Remove(dogvolt);
        if (player.Creature.HasPower<AvengerFormPower>()) await AvengerFormPower.RemoveFromDeck(player);
    }

    /// <summary>After combat: a KO'd partner gets back up with 1 HP, and buffs kept aside are gone.</summary>
    public static void AfterCombat(Player player)
    {
        if (!DuoSave.IsDuo(player)) return;
        DuoSave.EnsureInitialized(player);
        if (DuoSave.PartnerHp[player] <= 0) DuoSave.PartnerHp[player] = 1;
        EpKudos.Get(player).PartnerBuffs.Clear();
    }
}
