using BaseLib.Abstracts;
using BaseLib.Utils;
using StsGunvoltCopen.StsGunvoltCopenCode.Character;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Potions;

[Pool(typeof(CopenGunvoltPotionPool))]
public abstract class StsGunvoltCopenPotion : CustomPotionModel;