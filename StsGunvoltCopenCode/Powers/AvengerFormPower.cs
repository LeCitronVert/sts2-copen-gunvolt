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

/// <summary>
/// Avenger Form (Copen's buff): Copen can absorb damage with Gunvolt's EP (<see cref="EpKudos.CanAbsorb"/>), and at the end
/// of each of your turns Gunvolt grants him the next effect of the cycle:
/// <list type="number">
/// <item>Double your Kudos and recover <see cref="Ep"/> EP.</item>
/// <item>Gain <see cref="Strength"/> Strength and <see cref="Dexterity"/> Dexterity.</item>
/// <item>Heal each of your Image Pulses by 1 hit and gain <see cref="Block"/> Block.</item>
/// </list>
/// If Copen is KO'd while it's on, every Avenger Form is removed from your deck (<see cref="DuoTagIn.AfterDeathPrevented"/>,
/// <see cref="AfterDeath"/>). Gunvolt stands behind Copen and casts each time (<see cref="DuoVisuals"/>).
/// </summary>
public class AvengerFormPower : StsGunvoltCopenPower
{
    public const int Ep = 20;
    public const int Strength = 1;
    public const int Dexterity = 1;
    public const int Block = 10;

    /// <summary>Gunvolt grants an effect (visual listeners only: his cast animation).</summary>
    public static event Action<Creature>? Granted;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;

    /// <summary>The next effect of the cycle (0, 1, 2).</summary>
    public int Step { get; private set; }

    public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player || !participants.Contains(Owner) || Owner.Player is not { } player) return;
        Flash();
        Granted?.Invoke(Owner);
        await Cmd.CustomScaledWait(0.2f, 0.4f);
        switch (Step)
        {
            case 0:
                EpKudos.DoubleKudos(player, Title.GetFormattedText());
                await EpKudos.GainEp(player, Ep);
                break;
            case 1:
                await PowerCmd.Apply<StrengthPower>(choiceContext, Owner, Strength, Owner, null);
                await PowerCmd.Apply<DexterityPower>(choiceContext, Owner, Dexterity, Owner, null);
                break;
            default:
                foreach (var pulse in Owner.Powers.OfType<ImagePulsePower>().ToList()) pulse.HealHit();
                await CreatureCmd.GainBlock(Owner, Block, ValueProp.Unpowered, null);
                break;
        }
        Step = (Step + 1) % 3;
    }

    /// <summary>Copen (or another character) died for good with it on: Avenger Form leaves the deck.</summary>
#if STS2_BETA
    public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source,
        bool wasRemovalPrevented, float deathAnimLength)
#else
    public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, bool wasRemovalPrevented,
        float deathAnimLength)
#endif
    {
        if (creature != Owner || wasRemovalPrevented || Owner.Player is not { } player) return;
        await RemoveFromDeck(player);
    }

    public static async Task RemoveFromDeck(Player player)
    {
        var copies = player.Deck.Cards.OfType<AvengerForm>().Cast<CardModel>().ToList();
        if (copies.Count > 0) await CardPileCmd.RemoveFromDeck(copies);
    }
}
