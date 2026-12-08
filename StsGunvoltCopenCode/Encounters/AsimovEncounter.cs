using MegaCrit.Sts2.Core.Models;
using StsGunvoltCopen.StsGunvoltCopenCode.Monsters;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Encounters;

/// <summary>Azure Striker Asimov, the singleplayer superboss.</summary>
public sealed class AsimovEncounter : SuperbossEncounter
{
    public override string MusicName => "asimov";

    public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<Asimov>()];

    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
        [(ModelDb.Monster<Asimov>().ToMutable(), null)];
}
