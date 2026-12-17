using BaseLib.Abstracts;
using BaseLib.Utils.NodeFactories;
using Godot;
using MegaCrit.Sts2.Core.Entities.Characters;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using StsGunvoltCopen.StsGunvoltCopenCode.Cards;
using StsGunvoltCopen.StsGunvoltCopenCode.Extensions;
using StsGunvoltCopen.StsGunvoltCopenCode.Relics;
using StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Character;

/// <summary>
/// Copen and Gunvolt, a tag team played as one player.
/// <para>In combat there's a single player creature. It shows whoever is Tagged-In, and Tag-In swaps HP and buffs with
/// the partner kept aside (see <see cref="Duo.DuoTagIn"/>). Block and debuffs stay on the creature, so they're shared.</para>
/// <para><see cref="StartingHp"/> is Copen's: Gunvolt's HP is saved on the player (<see cref="Duo.DuoSave"/>).</para>
/// </summary>
public class CopenGunvolt : PlaceholderCharacterModel
{
    public const string CharacterId = "CopenGunvolt";

    public static readonly Color Color = new("4b0082");

    /// <summary>Starting HP of the partner who doesn't start Tagged-In (Gunvolt).</summary>
    public const int GunvoltStartingHp = 30;

    // The energy counter has no custom art yet: it still borrows the Silent's.
    public override string PlaceholderID => "silent";

    /// <summary>
    /// Both standing at the shop with their combat idle (the sheets have no separate idle loop): Copen in front,
    /// Gunvolt a little behind to his right.
    /// </summary>
    public override string CustomMerchantAnimPath => Path.Join(MainFile.ResPath, "scenes", "copen_gunvolt_merchant.tscn");

    /// <summary>Both standing next to the log with their combat idle, Copen closest to it.</summary>
    public override string CustomRestSiteAnimPath => Path.Join(MainFile.ResPath, "scenes", "copen_gunvolt_rest.tscn");

    public override Color NameColor => Color;
    public override CharacterGender Gender => CharacterGender.Masculine;

    /// <summary>Copen's starting HP.</summary>
    public override int StartingHp => 40;

    public override IEnumerable<CardModel> StartingDeck =>
    [
        ModelDb.Card<CerberusStrike>(),
        ModelDb.Card<CerberusStrike>(),
        ModelDb.Card<RazorStrike>(),
        ModelDb.Card<RazorStrike>(),
        ModelDb.Card<DuoDefend>(),
        ModelDb.Card<DuoDefend>(),
        ModelDb.Card<DuoDefend>(),
        ModelDb.Card<DuoDefend>(),
        ModelDb.Card<Flashfield>(),
        ModelDb.Card<BullitDash>(),
    ];

    public override IReadOnlyList<RelicModel> StartingRelics =>
    [
        ModelDb.Relic<IndigoDuo>(),
    ];

    public override CardPoolModel CardPool => ModelDb.CardPool<CopenGunvoltCardPool>();
    public override RelicPoolModel RelicPool => ModelDb.RelicPool<CopenGunvoltRelicPool>();
    public override PotionPoolModel PotionPool => ModelDb.PotionPool<CopenGunvoltPotionPool>();

    // ── Visuals ──────────────────────────────────────────────────────────────

    /// <summary>
    /// One sprite that swaps between Copen's and Gunvolt's animations on Tag-In (<see cref="Visuals.DuoVisuals"/>).
    /// The scene starts on Copen's.
    /// </summary>
    public override NCreatureVisuals CreateCustomVisuals()
    {
        return NodeFactory<NCreatureVisuals>.CreateFromScene(Path.Join(MainFile.ResPath, "scenes",
            "copen_gunvolt_character.tscn"));
    }

    /// <summary>The combined Copen + Gunvolt cut-in behind the character select screen.</summary>
    public override string CustomCharacterSelectBg =>
        Path.Join(MainFile.ResPath, "scenes", "char_select_bg_copen_gunvolt.tscn");

    public override Control CustomIcon
    {
        get
        {
            var icon = NodeFactory<Control>.CreateFromResource(CustomIconTexturePath);
            icon.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            return icon;
        }
    }

    public override string CustomIconTexturePath => "character_icon_copen_gunvolt.png".CharacterUiPath();
    public override string CustomIconOutlineTexturePath => "character_icon_copen_gunvolt_outline.png".CharacterUiPath();
    public override string CustomCharacterSelectIconPath => "char_select_copen_gunvolt.png".CharacterUiPath();
    public override string CustomCharacterSelectLockedIconPath => "char_select_copen_gunvolt_locked.png".CharacterUiPath();
    public override string CustomMapMarkerPath => "map_marker_copen_gunvolt.png".CharacterUiPath();

    // Character select → run: the duo runs in place under "-STRIKE-" (Visuals/CharacterSelectTransition.cs)
    public override string CustomCharacterSelectTransitionPath => CharacterSelectTransition.MaterialPath;

    // Gunvolt's lightning, then Copen's shots
    public override List<string> GetArchitectAttackVfx() =>
    [
        "vfx/vfx_attack_lightning",
        "vfx/vfx_attack_slash",
        "vfx/vfx_attack_blunt",
        "vfx/vfx_attack_slash",
        "vfx/vfx_attack_blunt",
    ];

    public override Color MapDrawingColor => Color;
    public override Color RemoteTargetingLineColor => Color;
    public override Color RemoteTargetingLineOutline => Color;
    public override Color DialogueColor => Color;
}
