using BaseLib.Abstracts;
using StsGunvoltCopen.StsGunvoltCopenCode.Extensions;
using Godot;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Character;

public class CopenGunvoltPotionPool : CustomPotionPoolModel
{
    public override Color LabOutlineColor => CopenGunvolt.Color;


    public override string BigEnergyIconPath => "charui/big_energy.png".ImagePath();
    public override string TextEnergyIconPath => "charui/text_energy.png".ImagePath();
}