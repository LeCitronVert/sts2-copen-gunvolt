using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Multiplayer.Game;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Duo;

/// <summary>
/// Character lines the game looks up as <c>characters/&lt;CharacterId&gt;.&lt;suffix&gt;</c> (Aroma of Chaos' principle,
/// Sunken Treasury's gold monologue, the multiplayer end-turn ping) are spoken by whoever is Tagged-In: the key gets
/// <c>.copen</c> or <c>.gunvolt</c> appended. If that entry is missing, the shared line is used.
/// </summary>
public static class DuoDialogue
{
    private const string Table = "characters";

    /// <summary>The Tagged-In character's version of <paramref name="key"/> for a duo player, else the key itself.</summary>
    public static string Redirect(string key, Player? player)
    {
        if (!DuoSave.IsDuo(player)) return key;
        var suffix = DuoSave.Active(player!) == DuoMember.Gunvolt ? ".gunvolt" : ".copen";
        var redirected = key + suffix;
        return LocString.Exists(Table, redirected) ? redirected : key;
    }

    public static string RedirectForEvent(string key, EventModel? evt) => Redirect(key, evt?.Owner);

    private static readonly MethodInfo RedirectForEventMethod =
        AccessTools.Method(typeof(DuoDialogue), nameof(RedirectForEvent));

    /// <summary>
    /// In an event's async method, right after <c>Owner.Character.Id.Entry + "<paramref name="keySuffix"/>"</c> is
    /// built, runs the key through <see cref="RedirectForEvent"/> with the event (the state machine's <c>&lt;&gt;4__this</c>).
    /// </summary>
    private static IEnumerable<CodeInstruction> RedirectEventKey(IEnumerable<CodeInstruction> instructions,
        MethodBase original, string keySuffix)
    {
        var thisField = AccessTools.Field(original.DeclaringType, "<>4__this");
        var codes = instructions.ToList();
        var patched = false;
        for (var i = 0; i < codes.Count; i++)
        {
            if (!codes[i].Is(OpCodes.Ldstr, keySuffix)) continue;
            // The concat that follows the suffix
            var concat = codes.FindIndex(i, c => c.opcode == OpCodes.Call && c.operand is MethodInfo
            {
                Name: nameof(string.Concat), DeclaringType.FullName: "System.String",
            });
            if (concat < 0) break;
            codes.InsertRange(concat + 1,
            [
                new CodeInstruction(OpCodes.Ldarg_0),
                new CodeInstruction(OpCodes.Ldfld, thisField),
                new CodeInstruction(OpCodes.Call, RedirectForEventMethod),
            ]);
            patched = true;
            break;
        }

        if (!patched) MainFile.Logger.Warn($"DuoDialogue: couldn't find '{keySuffix}' in {original.DeclaringType?.Name}");
        return codes;
    }

    /// <summary>Aroma of Chaos → Maintain Control: the core principle.</summary>
    [HarmonyPatch]
    public static class AromaPrinciplePatch
    {
        public static MethodBase TargetMethod() =>
            AccessTools.AsyncMoveNext(AccessTools.Method(typeof(AromaOfChaos), "MaintainControl"));

        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions,
            MethodBase original) => RedirectEventKey(instructions, original, ".aromaPrinciple");
    }

    /// <summary>Sunken Treasury → second chest: the gold monologue.</summary>
    [HarmonyPatch]
    public static class GoldMonologuePatch
    {
        public static MethodBase TargetMethod() =>
            AccessTools.AsyncMoveNext(AccessTools.Method(typeof(SunkenTreasury), "SecondChest"));

        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions,
            MethodBase original) => RedirectEventKey(instructions, original, ".goldMonologue");
    }

    /// <summary>Multiplayer end-turn ping: the speech bubble over the pinging player (<c>banter.alive/dead.endTurnPing</c>).</summary>
    [HarmonyPatch(typeof(FlavorSynchronizer), "CreateEndTurnPingDialogueIfNecessary")]
    public static class EndTurnPingPatch
    {
        private static readonly ConstructorInfo LocStringCtor =
            AccessTools.Constructor(typeof(LocString), [typeof(string), typeof(string)]);

        private static readonly MethodInfo RedirectMethod = AccessTools.Method(typeof(DuoDialogue), nameof(Redirect));

        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var patched = false;
            foreach (var code in instructions)
            {
                if (!patched && code.Is(OpCodes.Newobj, LocStringCtor))
                {
                    // Stack: table, key → table, Redirect(key, player)
                    yield return new CodeInstruction(OpCodes.Ldarg_1);
                    yield return new CodeInstruction(OpCodes.Call, RedirectMethod);
                    patched = true;
                }

                yield return code;
            }

            if (!patched) MainFile.Logger.Warn("DuoDialogue: couldn't find the end-turn ping LocString");
        }
    }
}
