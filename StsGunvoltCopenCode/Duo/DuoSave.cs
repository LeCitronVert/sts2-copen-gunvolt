using BaseLib.Utils;
using MegaCrit.Sts2.Core.Entities.Players;
using StsGunvoltCopen.StsGunvoltCopenCode.Character;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Duo;

public enum DuoMember
{
    Copen,
    Gunvolt,
}

public static class DuoMemberExtensions
{
    public static DuoMember Other(this DuoMember member) =>
        member == DuoMember.Copen ? DuoMember.Gunvolt : DuoMember.Copen;
}

/// <summary>
/// Run-long data of the duo, saved on the player (every client keeps the same values).
/// The Tagged-In character's HP is the player creature's own HP; the partner's is kept here.
/// </summary>
public static class DuoSave
{
    /// <summary>Who's Tagged-In. Carries over between combats.</summary>
    public static readonly SavedSpireField<Player, bool> GunvoltActive = new(() => false, "GvcGunvoltActive");

    /// <summary>The partner's (not Tagged-In) current HP. -1 until the run sets it up.</summary>
    public static readonly SavedSpireField<Player, int> PartnerHp = new(() => -1, "GvcPartnerHp");

    /// <summary>The partner's (not Tagged-In) max HP. -1 until the run sets it up.</summary>
    public static readonly SavedSpireField<Player, int> PartnerMaxHp = new(() => -1, "GvcPartnerMaxHp");

    /// <summary>Times "Talk (Gunvolt)" was picked at rest sites: +10 max EP and +10% Anthem chance each (Anthem's part resets on proc).</summary>
    public static readonly SavedSpireField<Player, int> TalkGunvolt = new(() => 0, "GvcTalkGunvolt");

    /// <summary>Times "Talk (Copen)" was picked at rest sites: +50 starting/max Kudos and +10% Anthem chance each (Anthem's part resets on proc).</summary>
    public static readonly SavedSpireField<Player, int> TalkCopen = new(() => 0, "GvcTalkCopen");

    /// <summary>
    /// Talks with Gunvolt already used up by an Anthem proc. Anthem's chance only counts the Talks since then, so it
    /// drops to 0% once it triggers and has to be built back up (the EP bonus keeps every Talk).
    /// </summary>
    public static readonly SavedSpireField<Player, int> AnthemSpentGunvolt = new(() => 0, "GvcAnthemSpentGunvolt");

    /// <summary>Talks with Copen already used up by an Anthem proc (see <see cref="AnthemSpentGunvolt"/>).</summary>
    public static readonly SavedSpireField<Player, int> AnthemSpentCopen = new(() => 0, "GvcAnthemSpentCopen");

    /// <summary>Copen's permanent damage bonus in % (Copen Lv. cards). Saved for any character that gets them.</summary>
    public static readonly SavedSpireField<Player, int> CopenLevelBonus = new(() => 0, "GvcCopenLevelBonus");

    /// <summary>Gunvolt's permanent damage bonus in % (Gunvolt Lv. cards).</summary>
    public static readonly SavedSpireField<Player, int> GunvoltLevelBonus = new(() => 0, "GvcGunvoltLevelBonus");

    /// <summary>
    /// Fights Galvanic Patch still sits out after being used (one copy per deck, so one counter per player). Counts down
    /// at the start of each fight it's left out of.
    /// </summary>
    public static readonly SavedSpireField<Player, int> GalvanicPatchRest = new(() => 0, "GvcGalvanicPatchRest");

    public static int LevelBonus(Player player, DuoMember member) =>
        member == DuoMember.Copen ? CopenLevelBonus[player] : GunvoltLevelBonus[player];

    public static void AddLevelBonus(Player player, DuoMember member, int percent)
    {
        if (member == DuoMember.Copen) CopenLevelBonus[player] += percent;
        else GunvoltLevelBonus[player] += percent;
    }

    public static bool IsDuo(Player? player) => player?.Character is CopenGunvolt;

    /// <summary>
    /// Who's Tagged-In. While <see cref="DuoDamagePreviewPatch"/> forecasts a "Tags-In" card's damage, the member that card
    /// Tags-In (local and read-only: nothing is swapped).
    /// </summary>
    public static DuoMember Active(Player player) =>
        player == _previewPlayer ? _previewMember
        : GunvoltActive[player] ? DuoMember.Gunvolt : DuoMember.Copen;

    [ThreadStatic] private static Player? _previewPlayer;
    [ThreadStatic] private static DuoMember _previewMember;

    /// <summary>Makes <see cref="Active"/> answer <paramref name="member"/> for that player (null player: back to normal).</summary>
    internal static void SetPreviewActive(Player? player, DuoMember member)
    {
        _previewPlayer = player;
        _previewMember = member;
    }

    public static int TalkCount(Player player, DuoMember member) =>
        member == DuoMember.Gunvolt ? TalkGunvolt[player] : TalkCopen[player];

    /// <summary>Talks that count toward this character's Anthem chance (those since its last proc).</summary>
    public static int AnthemTalks(Player player, DuoMember member) =>
        Math.Max(0, TalkCount(player, member)
                    - (member == DuoMember.Gunvolt ? AnthemSpentGunvolt[player] : AnthemSpentCopen[player]));

    /// <summary>Anthem triggered: its chance goes back to 0% until more Talks.</summary>
    public static void SpendAnthem(Player player, DuoMember member)
    {
        if (member == DuoMember.Gunvolt) AnthemSpentGunvolt[player] = TalkGunvolt[player];
        else AnthemSpentCopen[player] = TalkCopen[player];
    }

    /// <summary>Sets up the partner's HP the first time it's needed in a run (Gunvolt starts as the partner).</summary>
    public static void EnsureInitialized(Player player)
    {
        if (!IsDuo(player) || PartnerMaxHp[player] >= 0) return;
        PartnerMaxHp[player] = CopenGunvolt.GunvoltStartingHp;
        PartnerHp[player] = CopenGunvolt.GunvoltStartingHp;
    }

    /// <summary>
    /// HP of either character, wherever it's stored. Read only (safe from visuals): the run sets the partner up
    /// before any combat (<see cref="EnsureInitialized"/>).
    /// </summary>
    public static (int Hp, int MaxHp) GetHp(Player player, DuoMember member)
    {
        return member == Active(player)
            ? (player.Creature.CurrentHp, player.Creature.MaxHp)
            : (PartnerHp[player], PartnerMaxHp[player]);
    }
}
