using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

public static partial class SkillFx
{
    // ── Nova's Mind Melder: he steals every player's cards, then scatters them ──

    private const int HeistCardsPerPlayer = 5;
    private static readonly Vector2 HeistCardSize = new(64f, 90f);

    /// <summary>Scale of the real cards he steals (a full card is <see cref="NCard.defaultSize"/>).</summary>
    private const float HeistCardScale = 0.3f;

    /// <summary>
    /// After Mind Melder: each player's actual cards (the top of their draw pile, the ones about to be shared, then
    /// their discard pile and hand) fly out of them to Nova, gather around him in a psychic swirl, then burst out in
    /// every direction and off the screen. A player with no cards at all gives card backs in their colour instead.
    /// Visual only: the cards stay where they are.
    /// </summary>
    public static async Task NovaCardHeist(Creature nova, IReadOnlyList<Creature> players)
    {
        if (Container is not { } container || CenterOf(nova) is not { } novaAt) return;
        var rng = new Random(players.Count * 31 + 5);
        var cards = new List<Node2D>();
        var delay = 0f;
        foreach (var player in players)
        {
            if (CenterOf(player) is not { } from) continue;
            var color = player.Player?.Character.NameColor ?? new Color("b45cff");
            var stolen = player.Player is { } owner ? HeistCards(owner) : [];
            for (var i = 0; i < HeistCardsPerPlayer; i++)
            {
                var card = i < stolen.Count && MakeStolenCard(stolen[i]) is { } real ? real : MakeCardBack(color);
                container.AddChild(card);
                card.GlobalPosition = from + new Vector2((float)rng.NextDouble() * 40f - 20f, (float)rng.NextDouble() * 40f - 20f);
                card.Scale = Vector2.One * 0.2f;
                card.Rotation = (float)rng.NextDouble() * 0.6f - 0.3f;
                cards.Add(card);

                // Pulled out of the player, then dragged in an arc to Nova
                var slot = cards.Count;
                var orbit = novaAt + Vector2.FromAngle(slot * 2.39996f) * (70f + slot % 3 * 25f);
                var lift = from.Lerp(orbit, 0.5f) + new Vector2(0f, -220f - (float)rng.NextDouble() * 80f);
                var tween = card.CreateTween();
                tween.TweenInterval(delay);
                tween.TweenProperty(card, "scale", Vector2.One, 0.15f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
                tween.TweenMethod(Callable.From<float>(t =>
                {
                    if (!GodotObject.IsInstanceValid(card)) return;
                    var a = from.Lerp(lift, t);
                    var b = lift.Lerp(orbit, t);
                    card.GlobalPosition = a.Lerp(b, t);
                    card.Rotation += 0.25f;
                }), 0f, 1f, 0.5f).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
                delay += 0.04f;
            }
        }
        if (cards.Count == 0) return;
        ModSfx.Play(ModSfx.Electricity);
        await Cmd.CustomScaledWait(0.5f, delay + 0.75f);

        // The swirl: they circle him for a moment
        foreach (var card in cards)
        {
            if (!GodotObject.IsInstanceValid(card)) continue;
            var start = (card.GlobalPosition - novaAt).Angle();
            var radius = (card.GlobalPosition - novaAt).Length();
            card.CreateTween().TweenMethod(Callable.From<float>(angle =>
            {
                if (!GodotObject.IsInstanceValid(card)) return;
                card.GlobalPosition = novaAt + Vector2.FromAngle(angle) * radius;
                card.Rotation = angle + Mathf.Pi / 2f;
            }), start, start + Mathf.Tau, 0.6f);
        }
        await Cmd.CustomScaledWait(0.3f, 0.6f);

        // Then he scatters them
        if (Spawn("electric_burst", novaAt, 20f, loop: false, 0.8f) is { } burst) burst.Modulate = new Color("d79bff");
        var screen = new Vector2(ScreenWidth, ScreenHeight);
        foreach (var card in cards)
        {
            if (!GodotObject.IsInstanceValid(card)) continue;
            var direction = Vector2.FromAngle((float)rng.NextDouble() * Mathf.Tau);
            var target = card.GlobalPosition + direction * screen.Length();
            var tween = card.CreateTween().SetParallel();
            tween.TweenProperty(card, "global_position", target, 0.7f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
            tween.TweenProperty(card, "rotation", card.Rotation + ((float)rng.NextDouble() * 2f - 1f) * Mathf.Tau * 2f, 0.7f);
            tween.TweenProperty(card, "modulate:a", 0f, 0.7f).SetDelay(0.2f);
            tween.Chain().TweenCallback(Callable.From(() => FreeHeistCard(card)));
        }
        await Cmd.CustomScaledWait(0.3f, 0.6f);
    }

    /// <summary>Up to <see cref="HeistCardsPerPlayer"/> of the player's cards: draw pile from the top, then discard pile, then hand.</summary>
    private static List<CardModel> HeistCards(Player player) =>
        new[] { PileType.Draw, PileType.Discard, PileType.Hand }
            .SelectMany(pile => pile.GetPile(player).Cards)
            .Take(HeistCardsPerPlayer)
            .ToList();

    /// <summary>The card itself, small, centred on a holder the heist tweens move around.</summary>
    private static Node2D? MakeStolenCard(CardModel model)
    {
        if (NCard.Create(model) is not { } card) return null;
        var holder = new Node2D { ZIndex = 10 };
        holder.AddChild(card);
        card.Position = Vector2.Zero;
        card.Scale = Vector2.One * HeistCardScale;
        card.UpdateVisuals(PileType.Deck, CardPreviewMode.Normal);
        return holder;
    }

    /// <summary>Frees a heist card, handing a real card node back to the game's pool.</summary>
    private static void FreeHeistCard(Node2D holder)
    {
        if (!GodotObject.IsInstanceValid(holder)) return;
        foreach (var card in holder.GetChildren().OfType<NCard>().ToList()) card.QueueFreeSafely();
        holder.QueueFree();
    }

    /// <summary>A card back: a dark rounded card in the player's colour, with a light frame and a diamond in the middle.</summary>
    private static Node2D MakeCardBack(Color color)
    {
        var half = HeistCardSize / 2f;
        var holder = new Node2D { ZIndex = 10 };
        var corners = RoundedRect(half, 8f);
        holder.AddChild(new Polygon2D { Polygon = corners, Color = new Color(color.Darkened(0.55f), 1f) });
        holder.AddChild(new Line2D { Points = corners, Closed = true, Width = 4f, DefaultColor = color.Lightened(0.35f) });
        holder.AddChild(new Polygon2D
        {
            Polygon = [new Vector2(0, -half.Y * 0.45f), new Vector2(half.X * 0.4f, 0), new Vector2(0, half.Y * 0.45f), new Vector2(-half.X * 0.4f, 0)],
            Color = new Color(color.Lightened(0.2f), 0.85f),
        });
        return holder;
    }

    private static Vector2[] RoundedRect(Vector2 half, float radius)
    {
        var points = new List<Vector2>();
        var centers = new[]
        {
            new Vector2(half.X - radius, -half.Y + radius), new Vector2(half.X - radius, half.Y - radius),
            new Vector2(-half.X + radius, half.Y - radius), new Vector2(-half.X + radius, -half.Y + radius),
        };
        for (var c = 0; c < 4; c++)
        {
            for (var i = 0; i <= 4; i++)
            {
                var angle = -Mathf.Pi / 2f + (c + i / 4f) * Mathf.Pi / 2f;
                points.Add(centers[c] + Vector2.FromAngle(angle) * radius);
            }
        }
        return points.ToArray();
    }
}
