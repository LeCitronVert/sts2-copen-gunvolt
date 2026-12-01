using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using StsGunvoltCopen.StsGunvoltCopenCode.Cards;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using StsGunvoltCopen.StsGunvoltCopenCode.Enums;
using StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Powers;

/// <summary>Quinn: when Gunvolt Tags-In, Copen gains Kudos and Gunvolt EP (<see cref="DuoTagIn"/>), per copy.</summary>
public class IpQuinnPower : ImagePulsePower
{
    public override DuoMember? Member => DuoMember.Gunvolt;
    public override string SpriteName => "ip_quinn";
    public override bool SpriteFacesLeft => true;
    public override (int Width, int Height, int Frames) SpriteStrip => (26, 59, 1);

    public async Task OnGunvoltTaggedIn()
    {
        if (Owner.Player is not { } player || !IsActive || Cards.Count == 0) return;
        Flash();
        foreach (var card in Cards.OfType<IpQuinn>())
        {
            EpKudos.GainKudosForCopen(player, card.DynamicVars["Kudos"].IntValue, Title.GetFormattedText());
            await EpKudos.GainEp(player, card.DynamicVars["EpGain"].IntValue);
        }
    }
}
