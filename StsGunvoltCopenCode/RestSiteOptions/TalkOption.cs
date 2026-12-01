using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Localization;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

namespace StsGunvoltCopen.StsGunvoltCopenCode.RestSiteOptions;

/// <summary>
/// Talk (Gunvolt): +10 EP at the start of every fight from now on. Talk (Copen): +50 starting Kudos and +50 max Kudos.
/// Both: +10% chance (stacking) for that character's Anthem to revive them, back to 0% once it triggers. Plays the next rest site chat
/// (<see cref="RestChat"/>), only on the talking player's screen.
/// </summary>
public class TalkOption(Player owner, DuoMember member) : CustomRestSiteOption(owner)
{
    public DuoMember Member { get; } = member;

    public override string OptionId => Member == DuoMember.Gunvolt ? "GVC_TALK_GUNVOLT" : "GVC_TALK_COPEN";

    public override string? CustomIconPath =>
        Path.Join(MainFile.ResPath, "images", "ui", Member == DuoMember.Gunvolt ? "head_gunvolt.png" : "head_copen.png");

    public override LocString Description
    {
        get
        {
            var description = base.Description;
            description.Add("Anthem", (DuoSave.AnthemTalks(Owner, Member) + 1) * 10);
            return description;
        }
    }

    public override Task<bool> OnSelect()
    {
        var talks = DuoSave.TalkCount(Owner, Member);
        if (Member == DuoMember.Gunvolt) DuoSave.TalkGunvolt[Owner] = talks + 1;
        else DuoSave.TalkCopen[Owner] = talks + 1;

        // Cosmetic, local only: never awaited by the game logic
        // A failure here must not fault the option: the rest site would stay open and Talk could be picked again forever
        if (LocalContext.IsMe(Owner))
        {
            try
            {
                RestChat.Play(Owner, Member, talks);
            }
            catch (Exception e)
            {
                MainFile.Logger.Error($"Couldn't play the rest site chat: {e}");
            }
        }
        return Task.FromResult(true);
    }
}
