using BaseLib.Abstracts;
using BaseLib.Utils;
using StsGunvoltCopen.StsGunvoltCopenCode.Character;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Potions;

[Pool(typeof(StsGunvoltCopenPotionPool))]
public abstract class StsGunvoltCopenPotion : CustomPotionModel;