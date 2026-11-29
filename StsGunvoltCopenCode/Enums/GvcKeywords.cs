using BaseLib.Patches.Content;
using MegaCrit.Sts2.Core.Entities.Cards;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Enums;

/// <summary>
/// Copen and Gunvolt's keywords. Most are hover tip only: their text ("Tags-In Copen", "EP 20:", "ApeX 100:"…) is
/// written in the card description because it carries a name or a number.
/// </summary>
public static class GvcKeywords
{
    /// <summary>Switches to the named character upon play (<see cref="Duo.DuoTagIn"/>).</summary>
    [CustomEnum, KeywordProperties(AutoKeywordPosition.None)]
    public static CardKeyword TagIn;

    /// <summary>Upgradable any number of times, one copy per deck (<see cref="Cards.GvcCard.IsOversurge"/>).</summary>
    [CustomEnum, KeywordProperties(AutoKeywordPosition.Before)]
    public static CardKeyword Oversurge;

    /// <summary>Razor damage applies Razor Sliced equal to the unblocked damage (<see cref="Helpers.RazorHelper"/>).</summary>
    [CustomEnum, KeywordProperties(AutoKeywordPosition.None)]
    public static CardKeyword Razor;

    /// <summary>"EP X:" costs Gunvolt's EP (<see cref="Duo.EpKudos"/>).</summary>
    [CustomEnum, KeywordProperties(AutoKeywordPosition.None)]
    public static CardKeyword Ep;

    /// <summary>"ApeX X:" needs X Kudos, which aren't consumed (<see cref="Duo.EpKudos"/>).</summary>
    [CustomEnum, KeywordProperties(AutoKeywordPosition.None)]
    public static CardKeyword Apex;

    // Not used by any card yet: here so the hover tips exist once cards with them are added.
    [CustomEnum, KeywordProperties(AutoKeywordPosition.None)]
    public static CardKeyword Song;

    [CustomEnum, KeywordProperties(AutoKeywordPosition.None)]
    public static CardKeyword ImagePulse;
}
