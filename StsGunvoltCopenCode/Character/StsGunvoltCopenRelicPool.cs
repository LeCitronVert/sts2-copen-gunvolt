using BaseLib.Abstracts;
using StsGunvoltCopen.StsGunvoltCopenCode.Extensions;
using Godot;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Character;

public class StsGunvoltCopenRelicPool : CustomRelicPoolModel
{
    public override Color LabOutlineColor => StsGunvoltCopen.Color;

    public override string BigEnergyIconPath => "charui/big_energy.png".ImagePath();
    public override string TextEnergyIconPath => "charui/text_energy.png".ImagePath();
}