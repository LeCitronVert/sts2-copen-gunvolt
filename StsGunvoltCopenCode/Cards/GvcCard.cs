using BaseLib.Abstracts;
using BaseLib.Extensions;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using StsGunvoltCopen.StsGunvoltCopenCode.Character;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using StsGunvoltCopen.StsGunvoltCopenCode.Enums;
using StsGunvoltCopen.StsGunvoltCopenCode.Extensions;
using StsGunvoltCopen.StsGunvoltCopenCode.Powers;
using StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Cards;

/// <summary>
/// Base class of Copen and Gunvolt's cards. Handles their shared rules; subclasses write their effect in
/// <see cref="OnPlayEffect"/>.
/// <list type="bullet">
/// <item><see cref="TagsIn"/>: "Tags-In X". Switches to X first (<see cref="DuoTagIn"/>). Unplayable while X is KO'd.
/// Other characters play it normally.</item>
/// <item><see cref="EpCost"/> ("EP X:", from the "EP" dynamic var): unplayable while Overheated, spends EP before the
/// effect and Overheats after it if there wasn't enough (<see cref="EpKudos"/>).</item>
/// <item><see cref="ApexRequirement"/> ("ApeX X:", from the "Apex" dynamic var): unplayable with fewer Kudos.</item>
/// <item><see cref="IsOversurge"/>: upgradable any number of times (named "Name Lv.X"), one copy per deck (another copy
/// upgrades this one instead), Gunvolt's skill cut-in when played, and consumes every Tag (unless it
/// <see cref="AppliesTags"/>).</item>
/// <item><see cref="IsExSkill"/>: Exhausts, consumes every Kudos after its effect, and
/// plays Copen's cut-in when played with Kudos.</item>
/// </list>
/// ApeX cards play Copen's cut-in only at max Kudos or when the hit looks lethal.
/// </summary>
[Pool(typeof(CopenGunvoltCardPool))]
public abstract class GvcCard(int cost, CardType type, CardRarity rarity, TargetType target) :
    CustomCardModel(cost, type, rarity, target)
{
    public const string EpVar = "EP";
    public const string ApexVar = "Apex";

    /// <summary>Highest Oversurge level (the save format stores upgrade levels on 8 bits).</summary>
    public const int MaxOversurgeLevel = 99;

    // ── Image paths ──────────────────────────────────────────────────────────
    /// <summary>File name (no extension) of the card's art in card_portraits/ (defaults to its ID).</summary>
    protected virtual string ImageName => Id.Entry.RemovePrefix().ToLowerInvariant();

    public override string CustomPortraitPath => $"{ImageName}.png".BigCardImagePath();
    public override string PortraitPath => $"{ImageName}.png".CardImagePath();
    public override string BetaPortraitPath => $"beta/{ImageName}.png".CardImagePath();

    // ── Mechanics ────────────────────────────────────────────────────────────

    /// <summary>The character this card Tags-In, if any.</summary>
    public virtual DuoMember? TagsIn => null;

    public virtual bool IsOversurge => false;

    /// <summary>Cards that apply Tags: as Oversurge cards, they don't consume Tags.</summary>
    public virtual bool AppliesTags => false;

    /// <summary>EX Skill: Exhausts, consumes all Kudos. Upgrades once, like a normal card.</summary>
    public virtual bool IsExSkill => false;

    /// <summary>Oversurge cards: any number of upgrades, one copy per deck.</summary>
    public bool IsSingleCopy => IsOversurge;

    /// <summary>False for cards whose upgrade the sheet doesn't give: they can't be upgraded.</summary>
    protected virtual bool HasUpgrade => true;

    /// <summary>
    /// Whose skill cut-in plays with this card, if any: Gunvolt's for Oversurge cards, Copen's for ApeX and EX Skill
    /// cards. Cards can opt out (Flashfield, Bullit Dash).
    /// </summary>
    public virtual DuoMember? CutinMember =>
        IsOversurge ? DuoMember.Gunvolt
        : IsExSkill || CanonicalVars.Any(v => v.Name == ApexVar) ? DuoMember.Copen
        : null;

    /// <summary>
    /// Whether the cut-in plays for this play (after Tag-In and EP payment). Oversurge: always. EX Skill: only when
    /// played with Kudos. ApeX: only at max Kudos, or when the hit looks lethal.
    /// </summary>
    protected virtual bool ShouldPlayCutin(CardPlay play)
    {
        if (IsOversurge) return true;
        var kudos = EpKudos.Get(Owner);
        if (IsExSkill) return kudos.Kudos > 0;
        return kudos.Kudos >= kudos.MaxKudos || LooksLethal(play);
    }

    /// <summary>
    /// Rough guess of whether this card's damage kills a target (base damage + Strength against HP + Block). Only
    /// decides whether a cut-in plays.
    /// </summary>
    protected virtual bool LooksLethal(CardPlay play)
    {
        if (!DynamicVars.TryGetValue("Damage", out var damageVar) || CombatState is not { } combatState) return false;
        var damage = damageVar.BaseValue + (Owner.Creature.GetPower<StrengthPower>()?.Amount ?? 0);
        var targets = TargetType == TargetType.AllEnemies
            ? combatState.HittableEnemies
            : play.Target is { } target ? [target] : [];
        return targets.Any(t => t.CurrentHp + t.Block <= damage);
    }

    /// <summary>The highest ApeX this card shows, for max Kudos (the requirement, or a bonus threshold).</summary>
    public virtual int HighestApex => ApexRequirement;

    /// <summary>
    /// Whether the card needs, spends, gives or protects Kudos: another character holding one gets a Kudos display
    /// (<see cref="Visuals.OtherKudosVisuals"/>).
    /// </summary>
    public virtual bool UsesKudos => ApexRequirement > 0 || IsExSkill;

    /// <summary>Plays the cut-in whatever the cut-in setting (test cards).</summary>
    public virtual bool ForceCutin => false;

    /// <summary>The duo's cut-in shows this art instead of Copen's or Gunvolt's (images/cutins/(Art).png).</summary>
    protected virtual (string Art, Godot.Vector2 Face, Godot.Color Color)? CutinArt => null;

    /// <summary>Seconds the cut-in's final frame stays on before fading out (art cut-ins).</summary>
    protected virtual float CutinFinalHold => 0f;

    /// <summary>The cut-in's skill name, from cards.json "(ID).skillName" (defaults to the card's name).</summary>
    protected virtual string? CutinSkillName => null;

    public int EpCost => DynamicVars.TryGetValue(EpVar, out var ep) ? ep.IntValue : 0;

    /// <summary>"EP All:": spends every EP (<see cref="EpKudos.PayAllEp"/>); the effect reads <see cref="EpSpent"/>.</summary>
    public virtual bool SpendsAllEp => false;

    /// <summary>Whether the card uses EP at all ("EP X:" or "EP All:").</summary>
    public bool UsesEp => SpendsAllEp || CanonicalVars.Any(v => v.Name == EpVar);

    /// <summary>The EP the current play works with ("EP All:" cards).</summary>
    protected int EpSpent { get; private set; }

    /// <summary>The EP an "EP All:" card would work with if played now (previews).</summary>
    protected int EpPreview => !DuoSave.IsDuo(Owner) ? EpKudos.BaseMaxEp : EpKudos.Get(Owner).Ep;

    public int ApexRequirement => DynamicVars.TryGetValue(ApexVar, out var apex) ? apex.IntValue : 0;

    /// <summary>Keywords of the card itself; the mechanic keywords above are added automatically.</summary>
    protected virtual IEnumerable<CardKeyword> CardKeywords => [];

    public sealed override IEnumerable<CardKeyword> CanonicalKeywords
    {
        get
        {
            var keywords = CardKeywords.ToList();
            if (IsOversurge) keywords.Add(GvcKeywords.Oversurge);
            if (IsExSkill)
            {
                keywords.Add(GvcKeywords.ExSkill);
                keywords.Add(CardKeyword.Exhaust);
            }
            if (TagsIn != null) keywords.Add(GvcKeywords.TagIn);
            if (UsesEp) keywords.Add(GvcKeywords.Ep);
            if (CanonicalVars.Any(v => v.Name == ApexVar)) keywords.Add(GvcKeywords.Apex);
            return keywords;
        }
    }

    /// <summary>Extra hover tips of the card itself (Overheat is added to EP cards automatically).</summary>
    protected virtual IEnumerable<IHoverTip> CardHoverTips => [];

    protected sealed override IEnumerable<IHoverTip> ExtraHoverTips
    {
        get
        {
            var tips = CardHoverTips.ToList();
            if (UsesEp) tips.Add(HoverTipFactory.FromPower<OverheatPower>());
            return tips;
        }
    }

    public override int MaxUpgradeLevel => IsSingleCopy ? MaxOversurgeLevel : HasUpgrade ? 1 : 0;

    /// <summary>Oversurge cards show "Name Lv.X" instead of "Name+X" (base = Lv.1).</summary>
    public override string Title => IsOversurge && IsUpgraded
        ? $"{TitleLocString.GetFormattedText()} Lv.{CurrentUpgradeLevel + 1}"
        : base.Title;

    protected override bool IsPlayable
    {
        get
        {
            if (CombatState == null) return true;
            if (TagsIn is { } member && !DuoTagIn.CanTagIn(Owner, member)) return false;
            if ((EpCost > 0 || SpendsAllEp) && EpKudos.IsOverheated(Owner)) return false;
            if (ApexRequirement > 0 && EpKudos.KudosAfterTagIn(Owner, TagsIn) < ApexRequirement) return false;
            return true;
        }
    }

    protected sealed override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay play)
    {
        if (TagsIn is { } member) await DuoTagIn.TagIn(choiceContext, Owner, member);

        // Replays (Shadowstriker, Septimal Burst, Azure Striker...) don't pay EP or show the cut-in again
        var first = play.PlayIndex == 0;
        var overheatTurns = 0;
        if (first)
        {
            await BeforeCutin();
            if (SpendsAllEp) (EpSpent, overheatTurns) = EpKudos.PayAllEp(Owner);
            else overheatTurns = EpKudos.PayEp(Owner, EpCost);

            // Skills without a chant have no cut-in (forced cut-ins still play)
            var chant = CutinOverlay.ChantFor(this);
            if (CutinMember is { } cutin && (ForceCutin || (chant != null && ShouldPlayCutin(play))))
            {
                var skillName = CutinSkillName ?? TitleLocString.GetFormattedText();
                // Each card's cut-in shows once per combat (per name), except a lethal Attack's
                var repeatable = Type == CardType.Attack && LooksLethal(play);
                if (CutinArt is { } art && DuoSave.IsDuo(Owner))
                {
                    await CutinOverlay.PlayArt(art.Art, art.Face, art.Color, skillName, ForceCutin, chant,
                        CutinFinalHold, CutinOverlay.CardKey(this), repeatable, Owner);
                }
                else
                {
                    await CutinOverlay.PlaySkill(this, cutin, skillName, ForceCutin, repeatable);
                }
            }
        }

        await OnPlayEffect(choiceContext, play);

        if (IsExSkill && play.PlayIndex == play.PlayCount - 1) EpKudos.SpendAllKudos(Owner);

        await EpKudos.EnterOverheat(choiceContext, Owner, overheatTurns);
    }

    protected abstract Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play);

    /// <summary>Right before the cut-in (whether it shows or not), once per play: songs that start with it.</summary>
    protected virtual Task BeforeCutin() => Task.CompletedTask;

    // ── Oversurge: one copy per deck ──────────────────────────────

    public override bool ShouldAddToDeck(CardModel card)
    {
        if (!IsSingleCopy || card == this || card.Id != Id || card.Owner != Owner) return true;
        return Pile?.Type != PileType.Deck;
    }

    public override Task AfterAddToDeckPrevented(CardModel card)
    {
        // A pre-upgraded copy gives its levels too
        var levels = 1 + card.CurrentUpgradeLevel;
        for (var i = 0; i < levels && IsUpgradable; i++)
        {
            CardCmd.Upgrade(this);
        }
        return Task.CompletedTask;
    }
}
