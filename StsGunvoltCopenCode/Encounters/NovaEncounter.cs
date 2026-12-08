using MegaCrit.Sts2.Core.Models;
using StsGunvoltCopen.StsGunvoltCopenCode.Monsters;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Encounters;

/// <summary>Nova, the multiplayer superboss.</summary>
public sealed class NovaEncounter : SuperbossEncounter
{
    public override string MusicName => "nova";

    public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<Nova>()];

    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
        [(ModelDb.Monster<Nova>().ToMutable(), null)];
}
