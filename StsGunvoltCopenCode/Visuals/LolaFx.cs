using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.TestSupport;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

/// <summary>
/// Lola in card animations. <see cref="Acquire"/> gives the Lola who acts:
/// <list type="bullet">
/// <item>the one already floating by the character (the duo's HUD Lola, or a singing Lola): she's hidden there and her
/// stand-in starts at her place, changing form with a flash if needed;</item>
/// <item>otherwise (other characters, Gunvolt Tagged-In) a Lola is summoned by the character, appearing like the
/// Valkyrs do.</item>
/// </list>
/// <see cref="Release"/> sends her back to her place (or off, with a teleport, if she was summoned). Uses nest: while
/// Optic Barrier keeps her in front of Copen, other animations use that same Lola and she goes back there after them.
/// Visual only: nothing here touches the game state.
/// </summary>
public static class LolaFx
{
    /// <summary>The names of the Lolas that float by a character (HUD and singing Lolas), per form.</summary>
    public static readonly IReadOnlyDictionary<LolaForm, string> ResidentNames = new Dictionary<LolaForm, string>
    {
        [LolaForm.Normal] = "GvcLola",
        [LolaForm.Idol] = "GvcLolaIdol",
        [LolaForm.Darkness] = "GvcLolaDarkness",
    };

    /// <summary>Her scale in the HUD, per form (to find the creature's own scale from hers).</summary>
    private static readonly Dictionary<LolaForm, float> ResidentScales = new()
    {
        [LolaForm.Normal] = 3f,
        [LolaForm.Idol] = 2.5f,
        [LolaForm.Darkness] = 2.2f,
    };

    private static readonly Dictionary<Creature, LolaActor> Active = new();

    private static Control? Container => NCombatRoom.Instance?.CombatVfxContainer;

    /// <summary>Lola, ready to act for <paramref name="owner"/> in <paramref name="form"/>; null without combat nodes.</summary>
    public static LolaActor? Acquire(Creature owner, LolaForm form)
    {
        if (TestMode.IsOn || Container is not { } container) return null;
        try
        {
            if (Active.TryGetValue(owner, out var current) && current.IsValid)
            {
                current.Uses++;
                current.Leaving = false;
                current.StopMoving();
                current.SetForm(form, flash: true);
                return current;
            }
            Active.Remove(owner);
            if (NCombatRoom.Instance?.GetCreatureNode(owner) is not { } node) return null;

            LolaActor actor;
            if (FindResident(node.Visuals) is var (resident, residentForm))
            {
                var size = Math.Abs(resident.GetGlobalTransform().Scale.X) / ResidentScales[residentForm];
                actor = new LolaActor(container, residentForm, ((Node2D)resident).GlobalPosition, size)
                {
                    Resident = resident,
                    ResidentForm = residentForm,
                };
                resident.Modulate = resident.Modulate with { A = 0f };
                actor.SetForm(form, flash: true);
            }
            else
            {
                actor = new LolaActor(container, form, SummonSpot(node), Math.Abs(node.Visuals.GetGlobalTransform().Scale.X));
                actor.Teleport(appearing: true);
            }
            actor.Uses = 1;
            actor.BaseForm = form;
            Active[owner] = actor;
            return actor;
        }
        catch (Exception e)
        {
            MainFile.Logger.Error($"Lola visuals failed: {e}");
            return null;
        }
    }

    /// <summary>
    /// Done with her: back to <see cref="LolaActor.RestPosition"/> if something else still uses her, else home (her
    /// place by the character, where her usual self shows again) or off with a teleport if she was summoned.
    /// </summary>
    public static void Release(Creature owner, LolaActor? actor)
    {
        if (actor == null) return;
        try
        {
            if (!actor.IsValid)
            {
                Forget(owner, actor);
                return;
            }
            actor.Uses = Math.Max(0, actor.Uses - 1);
            actor.Face(true);
            if (actor.Uses > 0)
            {
                actor.SetForm(actor.BaseForm, flash: true);
                actor.Glide(actor.RestPosition, 0.3f);
                return;
            }

            actor.Leaving = true;
            actor.RestPosition = actor.HomePosition;
            actor.Glide(actor.HomePosition, 0.35f, then: () =>
            {
                // Picked up again on the way back
                if (!actor.Leaving) return;
                if (actor.Resident is { } resident)
                {
                    actor.SetForm(actor.ResidentForm, flash: true);
                    var tween = actor.Holder.CreateTween();
                    tween.TweenInterval(0.25f);
                    tween.TweenCallback(Callable.From(() =>
                    {
                        if (!actor.Leaving) return;
                        if (GodotObject.IsInstanceValid(resident)) resident.Modulate = resident.Modulate with { A = 1f };
                        Forget(owner, actor);
                        actor.Free();
                    }));
                }
                else
                {
                    actor.Teleport(appearing: false, then: () =>
                    {
                        if (!actor.Leaving) return;
                        Forget(owner, actor);
                        actor.Free();
                    });
                }
            });
        }
        catch (Exception e)
        {
            MainFile.Logger.Error($"Lola visuals failed: {e}");
        }
    }

    /// <summary>
    /// A Lola started floating by <paramref name="owner"/> (a song's Lola, the HUD's changing form) while another is
    /// already out acting for them (Optic Barrier, an animation): rather than showing both, the one acting takes the new
    /// one's place and form, and goes back there when done. True if she did (the new one is hidden meanwhile).
    /// </summary>
    public static bool SyncResident(Creature owner, Node visuals)
    {
        try
        {
            if (!Active.TryGetValue(owner, out var actor) || !actor.IsValid) return false;
            if (FindResident(visuals) is not var (resident, form) || resident == actor.Resident) return false;
            if (actor.Resident is { } old && GodotObject.IsInstanceValid(old)) old.Modulate = old.Modulate with { A = 1f };
            resident.Modulate = resident.Modulate with { A = 0f };
            actor.Resident = resident;
            actor.ResidentForm = form;
            if (resident is Node2D node) actor.HomePosition = node.GlobalPosition;
            return true;
        }
        catch (Exception e)
        {
            MainFile.Logger.Error($"Lola visuals failed: {e}");
            return false;
        }
    }

    private static void Forget(Creature owner, LolaActor actor)
    {
        if (Active.TryGetValue(owner, out var current) && current == actor) Active.Remove(owner);
        if (actor.Resident is { } resident && GodotObject.IsInstanceValid(resident))
            resident.Modulate = resident.Modulate with { A = 1f };
    }

    /// <summary>The Lola floating by the character right now (shown, not already acting), if any.</summary>
    private static (CanvasItem, LolaForm)? FindResident(Node visuals)
    {
        foreach (var (form, name) in ResidentNames)
        {
            if (visuals.FindChild(name, recursive: true, owned: false) is CanvasItem item
                && item.IsVisibleInTree() && item.Modulate.A > 0.5f)
            {
                return (item, form);
            }
        }
        return null;
    }

    /// <summary>Where a summoned Lola floats: behind the character, up (where the duo's Lola is).</summary>
    public static Vector2 SummonSpot(NCreature node)
    {
        var bounds = node.Visuals.Bounds.GetRect();
        return node.Visuals.ToGlobal(new Vector2(bounds.Position.X - 30f, bounds.Position.Y + 40f));
    }
}
