using Godot;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using StsGunvoltCopen.StsGunvoltCopenCode.Cards;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

/// <summary>
/// The full rest site conversations (played by Talk when "Fast mode rest site chats" is off) and how one is picked:
/// first one the player has never seen, conversations whose condition holds before the "no conditions" ones; once all
/// were seen, the one seen the longest ago (same priority order). Seen conversations are saved locally
/// (<see cref="SeenFile"/>), across runs: it's only about what this player has watched.
/// <para>Their lines are in characters.json: "STSGUNVOLTCOPEN-COPEN_GUNVOLT.restChat.(copen|gunvolt).full.(id).M.*"
/// (see <see cref="RestChat"/>).</para>
/// </summary>
public static class RestConversations
{
    private const string SeenFile = "user://StsGunvoltCopen_seen_chats.txt";
    private const float LowHp = 0.3f;

    /// <param name="Showcase">What triggered it (a card in the deck), flashed on screen before the chat starts.</param>
    private sealed record Conversation(string Id, Func<Player, bool>? Condition, Func<Player, CardModel?>? Showcase = null);

    /// <summary>A conversation triggered by having a <typeparamref name="T"/> in the deck: that card is shown first.</summary>
    private static Conversation WithCard<T>(string id) where T : CardModel =>
        new(id, p => FindCard<T>(p) != null, FindCard<T>);

    private static CardModel? FindCard<T>(Player player) where T : CardModel =>
        player.Deck.Cards.FirstOrDefault(c => c is T);

    /// <summary>Per character, in priority order: conditional ones (most specific first), then the unconditional ones.</summary>
    private static readonly Dictionary<DuoMember, Conversation[]> Conversations = new()
    {
        [DuoMember.Copen] =
        [
            new("both_low_hp", p => IsLow(p, DuoMember.Copen) && IsLow(p, DuoMember.Gunvolt)),
            new("copen_low_hp", p => IsLow(p, DuoMember.Copen)),
            WithCard<IpCopenAdeptSlayer>("adept_slayer"),
            new("copen_of_your_world", null),
            new("birthday", null),
        ],
        [DuoMember.Gunvolt] =
        [
            new("both_low_hp", p => IsLow(p, DuoMember.Copen) && IsLow(p, DuoMember.Gunvolt)),
            new("gunvolt_low_hp", p => IsLow(p, DuoMember.Gunvolt)),
            WithCard<IpKirinXx>("kirin_xx"),
            WithCard<IpKirin>("kirin"),
            new("lola_idol", null),
        ],
    };

    private static List<string>? _seen;

    private static bool IsLow(Player player, DuoMember member)
    {
        var (hp, max) = DuoSave.GetHp(player, member);
        return max > 0 && hp < max * LowHp;
    }

    private static string Key(DuoMember member, string id) => $"{member}.{id}".ToLowerInvariant();

    /// <summary>The conversation to play for Talk (<paramref name="member"/>), or null if there's none.</summary>
    public static string? Pick(Player player, DuoMember member)
    {
        if (!Conversations.TryGetValue(member, out var all)) return null;
        var eligible = all.Where(c => c.Condition == null || c.Condition(player)).ToList();
        if (eligible.Count == 0) return null;

        // Conditional ones are already first in the list
        var seen = Seen();
        var unseen = eligible.FirstOrDefault(c => !seen.Contains(Key(member, c.Id)));
        if (unseen != null) return unseen.Id;
        return eligible.OrderBy(c => seen.IndexOf(Key(member, c.Id))).First().Id;
    }

    /// <summary>The deck card that triggered conversation <paramref name="id"/>, to show before it, or null.</summary>
    public static CardModel? Showcase(Player player, DuoMember member, string id)
    {
        if (!Conversations.TryGetValue(member, out var all)) return null;
        try
        {
            return all.FirstOrDefault(c => c.Id == id)?.Showcase?.Invoke(player);
        }
        catch (Exception e)
        {
            MainFile.Logger.Error($"Couldn't find the rest chat's trigger: {e}");
            return null;
        }
    }

    /// <summary>Remembers the conversation as the most recently seen one.</summary>
    public static void MarkSeen(DuoMember member, string id)
    {
        var seen = Seen();
        var key = Key(member, id);
        seen.Remove(key);
        seen.Add(key);
        try
        {
            File.WriteAllText(SeenPath(), string.Join("\n", seen));
        }
        catch (Exception e)
        {
            MainFile.Logger.Error($"Couldn't save the seen rest chats: {e}");
        }
    }

    // System.IO rather than Godot.FileAccess: the game's GodotSharp doesn't have the FileAccess.GetAsText() overload
    // the SDK compiles against (MissingMethodException at JIT time, which the try/catch can't even catch).
    private static string SeenPath() => ProjectSettings.GlobalizePath(SeenFile);

    private static List<string> Seen()
    {
        if (_seen != null) return _seen;
        _seen = [];
        try
        {
            var path = SeenPath();
            if (File.Exists(path))
            {
                _seen.AddRange(File.ReadAllText(path).Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
            }
        }
        catch (Exception e)
        {
            MainFile.Logger.Error($"Couldn't read the seen rest chats: {e}");
        }
        return _seen;
    }
}
