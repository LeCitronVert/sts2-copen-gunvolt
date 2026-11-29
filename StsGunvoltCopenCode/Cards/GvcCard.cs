using BaseLib.Abstracts;
using BaseLib.Extensions;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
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
/// upgrades this one instead), Gunvolt's skill cut-in when played, and consumes every Tag.</item>
/// </list>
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
    public override string CustomPortraitPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".BigCardImagePath();
    public override string PortraitPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".CardImagePath();
    public override string BetaPortraitPath => $"beta/{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".CardImagePath();

    // ── Mechanics ────────────────────────────────────────────────────────────

    /// <summary>The character this card Tags-In, if any.</summary>
    public virtual DuoMember? TagsIn => null;

    public virtual bool IsOversurge => false;

    /// <summary>
    /// Whose skill cut-in plays with this card, if any: Gunvolt's for Oversurge cards, Copen's for ApeX cards.
    /// Cards can opt out (Flashfield, Bullit Dash).
    /// </summary>
    public virtual DuoMember? CutinMember =>
        IsOversurge ? DuoMember.Gunvolt
        : CanonicalVars.Any(v => v.Name == ApexVar) ? DuoMember.Copen
        : null;

    /// <summary>Plays the cut-in whatever the cut-in setting (test cards).</summary>
    public virtual bool ForceCutin => false;

    /// <summary>The cut-in's skill name, from cards.json "(ID).skillName" (defaults to the card's name).</summary>
    protected virtual string? CutinSkillName => null;

    public int EpCost => DynamicVars.TryGetValue(EpVar, out var ep) ? ep.IntValue : 0;

    public int ApexRequirement => DynamicVars.TryGetValue(ApexVar, out var apex) ? apex.IntValue : 0;

    /// <summary>Keywords of the card itself; the mechanic keywords above are added automatically.</summary>
    protected virtual IEnumerable<CardKeyword> CardKeywords => [];

    public sealed override IEnumerable<CardKeyword> CanonicalKeywords
    {
        get
        {
            var keywords = CardKeywords.ToList();
            if (IsOversurge) keywords.Add(GvcKeywords.Oversurge);
            if (TagsIn != null) keywords.Add(GvcKeywords.TagIn);
            if (CanonicalVars.Any(v => v.Name == EpVar)) keywords.Add(GvcKeywords.Ep);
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
            if (CanonicalVars.Any(v => v.Name == EpVar)) tips.Add(HoverTipFactory.FromPower<OverheatPower>());
            return tips;
        }
    }

    public override int MaxUpgradeLevel => IsOversurge ? MaxOversurgeLevel : 1;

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
            if (EpCost > 0 && EpKudos.IsOverheated(Owner)) return false;
            if (ApexRequirement > 0 && !EpKudos.HasKudos(Owner, ApexRequirement)) return false;
            return true;
        }
    }

    protected sealed override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay play)
    {
        if (TagsIn is { } member) await DuoTagIn.TagIn(choiceContext, Owner, member);

        var overheatTurns = EpKudos.PayEp(Owner, EpCost);

        if (CutinMember is { } cutin) await CutinOverlay.PlaySkill(this, cutin, CutinSkillName ?? TitleLocString.GetFormattedText(), ForceCutin);

        await OnPlayEffect(choiceContext, play);

        await EpKudos.EnterOverheat(choiceContext, Owner, overheatTurns);
    }

    protected abstract Task OnPlayEffect(PlayerChoiceContext choiceContext, CardPlay play);

    // ── Oversurge: one copy per deck ─────────────────────────────────────────

    public override bool ShouldAddToDeck(CardModel card)
    {
        if (!IsOversurge || card == this || card.Id != Id || card.Owner != Owner) return true;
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
