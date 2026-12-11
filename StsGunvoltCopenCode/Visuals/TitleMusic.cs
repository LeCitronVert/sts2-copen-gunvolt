using BaseLib.Audio;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Audio;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;
using MegaCrit.Sts2.Core.Saves;
using StsGunvoltCopen.StsGunvoltCopenCode.Character;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

/// <summary>
/// Character select: the duo's title theme (audio/title.mp3, looped) plays while Copen &amp; Gunvolt's button is hovered
/// or selected, with the menu music muted meanwhile. It stops (menu music back) when the mouse leaves an unselected
/// duo, another character is picked, the screen is left, or a run starts. Local audio only; does nothing if the file
/// is missing.
/// </summary>
public static class TitleMusic
{
    private static readonly string Title = Path.Join(MainFile.ResPath, "audio", "title.mp3");

    private static AudioStreamPlayer? _player;

    private static bool IsDuo(CharacterModel? character) => character is CopenGunvolt;

    public static void Play()
    {
        if (_player != null && GodotObject.IsInstanceValid(_player) && _player.Playing) return;
        if (!ResourceLoader.Exists(Title)) return;
        StopPlayer();
        _player = ModMusic.Play(Title, global: true);
        if (_player != null) NAudioManager.Instance?.SetBgmVol(0f);
    }

    public static void Stop()
    {
        if (_player == null) return;
        StopPlayer();
        NAudioManager.Instance?.SetBgmVol(SaveManager.Instance.SettingsSave.VolumeBgm);
    }

    private static void StopPlayer()
    {
        if (_player != null && GodotObject.IsInstanceValid(_player))
        {
            _player.Stop();
            _player.GetParent()?.RemoveChild(_player);
            _player.QueueFree();
        }
        _player = null;
    }

    private static bool IsSelected(NCharacterSelectButton button) =>
        Traverse.Create(button).Field<bool>("_isSelected").Value;

    [HarmonyPatch(typeof(NCharacterSelectButton), "OnFocus")]
    public static class FocusPatch
    {
        [HarmonyPostfix]
        public static void Postfix(NCharacterSelectButton __instance)
        {
            if (IsDuo(__instance.Character) && !__instance.IsLocked) Play();
        }
    }

    [HarmonyPatch(typeof(NCharacterSelectButton), "OnUnfocus")]
    public static class UnfocusPatch
    {
        [HarmonyPostfix]
        public static void Postfix(NCharacterSelectButton __instance)
        {
            if (IsDuo(__instance.Character) && !IsSelected(__instance)) Stop();
        }
    }

    /// <summary>Picking the duo keeps it playing; picking anyone else stops it.</summary>
    [HarmonyPatch(typeof(NCharacterSelectScreen), nameof(NCharacterSelectScreen.SelectCharacter))]
    public static class SelectPatch
    {
        [HarmonyPostfix]
        public static void Postfix(NCharacterSelectButton charSelectButton)
        {
            // From the button: beta dropped SelectCharacter's characterModel parameter (on live it's the same model)
            var characterModel = charSelectButton.Character;
            if (IsDuo(characterModel) && !charSelectButton.IsLocked) Play();
            else Stop();
        }
    }

    [HarmonyPatch(typeof(NCharacterSelectScreen), nameof(NCharacterSelectScreen.OnSubmenuClosed))]
    public static class ClosePatch
    {
        [HarmonyPostfix]
        public static void Postfix() => Stop();
    }

    /// <summary>The run's own music takes over (the game stops the menu music right before).</summary>
    [HarmonyPatch(typeof(NCharacterSelectScreen), nameof(NCharacterSelectScreen.BeginRun))]
    public static class BeginRunPatch
    {
        [HarmonyPrefix]
        public static void Prefix() => Stop();
    }
}
