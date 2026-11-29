using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using StsGunvoltCopen.StsGunvoltCopenCode.Duo;
using StsGunvoltCopen.StsGunvoltCopenCode.Powers;

namespace StsGunvoltCopen.StsGunvoltCopenCode.Visuals;

/// <summary>Attaches <see cref="DuoVisuals"/> to every creature node once its visuals are ready.</summary>
[HarmonyPatch(typeof(NCreature), nameof(NCreature._Ready))]
public static class DuoVisualsPatch
{
    [HarmonyPostfix]
    public static void Postfix(NCreature __instance)
    {
        if (NCombatRoom.Instance == null || __instance.Entity == null || __instance.Visuals == null) return;

        // NCreature._Ready adds its visuals with a deferred call, so they aren't ready yet at this point
        if (__instance.Visuals.IsNodeReady())
        {
            DuoVisuals.Attach(__instance);
            return;
        }
        __instance.Visuals.Connect(
            Node.SignalName.Ready,
            Callable.From(() => DuoVisuals.Attach(__instance)),
            (uint)GodotObject.ConnectFlags.OneShot);
    }
}

/// <summary>
/// The duo's combat visuals, on the player creature:
/// <list type="bullet">
/// <item>The sprite shows whoever is Tagged-In (Copen's or Gunvolt's animations, swapped on Tag-In with a flash).</item>
/// <item>Kudos above the head, with 3 squares below for the hits left before they're lost (2 = yellow, 1 = red).</item>
/// <item>EP as a curved gauge under the feet: blue, then yellow, then red as it dries up; red while Overheated.</item>
/// <item>The partner's head and HP under the health bar ("KO" when knocked out), the Tagged-In one's head next to the
/// health bar.</item>
/// <item>Lola floats by the duo; she turns into her idol form while Copen's Anthem plays. Lumen appears behind
/// Gunvolt while his plays.</item>
/// </list>
/// Each gauge is brighter for the character it belongs to (Kudos: Copen, EP: Gunvolt).
/// Visual state only: nothing here touches the game state. Positions are first guesses (to tune in game).
/// </summary>
public static class DuoVisuals
{
    private static readonly string CopenFrames = Path.Join(MainFile.ResPath, "scenes", "copen_frames.tres");
    private static readonly string GunvoltFrames = Path.Join(MainFile.ResPath, "scenes", "gunvolt_frames.tres");

    private static string Image(params string[] parts) => Path.Join([MainFile.ResPath, "images", .. parts]);

    private static readonly Color EpFull = new("3ec8ff");
    private static readonly Color EpMid = new("ffd84a");
    private static readonly Color EpLow = new("ff4a4a");
    private static readonly Color Empty = new(0.1f, 0.1f, 0.15f, 0.7f);
    private static readonly Color KudosFull = new("ff8ad1");

    private const float InactiveAlpha = 0.45f;
    private const int EpArcPoints = 32;

    public static void Attach(NCreature node)
    {
        var creature = node.Entity;
        if (creature.Player is not { } player || creature != player.Creature || !DuoSave.IsDuo(player)) return;

        var visuals = node.Visuals;
        var bounds = visuals.Bounds.GetRect();
        var hud = new Node2D { Name = "GvcDuoHud", ZIndex = 5 };
        visuals.AddChild(hud);

        var ui = new DuoHud(player, creature, visuals, hud, bounds);
        ui.Refresh(swapped: false);

        void OnChanged(Player changed)
        {
            if (changed == player && GodotObject.IsInstanceValid(hud)) ui.Refresh(swapped: false);
        }

        void OnSwapped(Player changed)
        {
            if (changed != player || !GodotObject.IsInstanceValid(hud)) return;
            ui.Refresh(swapped: true);
            if (!creature.HasPower<AnthemPower>()) AnthemMusic.Stop();
        }

        void OnCombatStateChanged(CombatState _)
        {
            if (GodotObject.IsInstanceValid(hud)) ui.Refresh(swapped: false);
        }

        EpKudos.Changed += OnChanged;
        DuoTagIn.Swapped += OnSwapped;
        CombatManager.Instance.StateTracker.CombatStateChanged += OnCombatStateChanged;
        hud.TreeExiting += () =>
        {
            EpKudos.Changed -= OnChanged;
            DuoTagIn.Swapped -= OnSwapped;
            CombatManager.Instance.StateTracker.CombatStateChanged -= OnCombatStateChanged;
        };
    }

    /// <summary>The nodes of one duo's HUD.</summary>
    private sealed class DuoHud
    {
        private readonly Player _player;
        private readonly Creature _creature;
        private readonly NCreatureVisuals _visuals;

        private readonly Node2D _kudosRoot;
        private readonly Label _kudosLabel;
        private readonly ColorRect[] _kudosSquares = new ColorRect[EpKudos.KudosHitsAllowed];

        private readonly Node2D _epRoot;
        private readonly Line2D _epFill;
        private readonly Label _epLabel;
        private readonly Vector2[] _epArc;

        private readonly TextureRect _activeHead;
        private readonly TextureRect _partnerHead;
        private readonly Label _partnerHp;

        private readonly Sprite2D _lola;
        private readonly AnimatedSprite2D _lolaIdol;
        private readonly Sprite2D _lumen;

        private DuoMember _shown;

        public DuoHud(Player player, Creature creature, NCreatureVisuals visuals, Node2D hud, Rect2 bounds)
        {
            _player = player;
            _creature = creature;
            _visuals = visuals;
            _shown = DuoMember.Copen; // The scene starts on Copen's sprite

            var centerX = bounds.Position.X + bounds.Size.X / 2f;
            var top = bounds.Position.Y;
            var bottom = bounds.End.Y;

            // Kudos, above the head
            _kudosRoot = new Node2D { Position = new Vector2(centerX, top - 44f) };
            hud.AddChild(_kudosRoot);
            _kudosLabel = MakeLabel(22, KudosFull);
            _kudosLabel.Position = new Vector2(-80f, -16f);
            _kudosLabel.Size = new Vector2(160f, 28f);
            _kudosLabel.HorizontalAlignment = HorizontalAlignment.Center;
            _kudosRoot.AddChild(_kudosLabel);
            for (var i = 0; i < _kudosSquares.Length; i++)
            {
                _kudosSquares[i] = new ColorRect { Size = new Vector2(12f, 12f), Position = new Vector2(-24f + i * 17f, 14f) };
                _kudosRoot.AddChild(_kudosSquares[i]);
            }

            // EP, a curved gauge under the feet
            _epRoot = new Node2D { Position = new Vector2(centerX, bottom + 4f) };
            hud.AddChild(_epRoot);
            _epArc = MakeArc(bounds.Size.X * 0.55f, 22f);
            _epRoot.AddChild(new Line2D { Points = _epArc, Width = 8f, DefaultColor = Empty, BeginCapMode = Line2D.LineCapMode.Round, EndCapMode = Line2D.LineCapMode.Round });
            _epFill = new Line2D { Width = 6f, BeginCapMode = Line2D.LineCapMode.Round, EndCapMode = Line2D.LineCapMode.Round };
            _epRoot.AddChild(_epFill);
            _epLabel = MakeLabel(18, EpFull);
            _epLabel.Position = _epArc[^1] + new Vector2(8f, -14f);
            _epRoot.AddChild(_epLabel);

            // Heads and the partner's HP, around the health bar
            _activeHead = MakeHead(new Vector2(bounds.Position.X - 40f, bottom + 14f));
            hud.AddChild(_activeHead);
            _partnerHead = MakeHead(new Vector2(bounds.Position.X - 40f, bottom + 50f));
            hud.AddChild(_partnerHead);
            _partnerHp = MakeLabel(20, Colors.White);
            _partnerHp.Position = new Vector2(bounds.Position.X - 4f, bottom + 52f);
            hud.AddChild(_partnerHp);

            // Lola and Lumen
            _lola = new Sprite2D
            {
                Texture = ResourceLoader.Load<Texture2D>(Image("sprites", "lola_idle.png")),
                TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
                Scale = new Vector2(3f, 3f),
                Position = new Vector2(bounds.Position.X - 30f, top + 40f),
            };
            hud.AddChild(_lola);
            var bob = _lola.CreateTween().SetLoops();
            bob.TweenProperty(_lola, "position:y", _lola.Position.Y - 8f, 0.7f).SetTrans(Tween.TransitionType.Sine);
            bob.TweenProperty(_lola, "position:y", _lola.Position.Y, 0.7f).SetTrans(Tween.TransitionType.Sine);

            _lolaIdol = new AnimatedSprite2D
            {
                SpriteFrames = MakeStripFrames(Image("sprites", "lola_idol_idle.png"), 34, 62, 5, 8f),
                TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
                Scale = new Vector2(2.5f, 2.5f),
                Position = new Vector2(bounds.Position.X - 50f, top + 70f),
                Visible = false,
            };
            hud.AddChild(_lolaIdol);
            _lolaIdol.Play("idle");

            _lumen = new Sprite2D
            {
                Texture = ResourceLoader.Load<Texture2D>(Image("portraits", "lumen_portrait.png")),
                Position = new Vector2(centerX - 40f, top + 40f),
                Scale = new Vector2(0.28f, 0.28f),
                Modulate = new Color(1f, 1f, 1f, 0.6f),
                ZIndex = -10,
                Visible = false,
            };
            hud.AddChild(_lumen);
        }

        public void Refresh(bool swapped)
        {
            var active = DuoSave.Active(_player);
            if (active != _shown || swapped) ShowCharacter(active, flash: swapped);

            // Kudos
            var state = EpKudos.Get(_player);
            _kudosLabel.Text = $"KUDOS {state.Kudos}";
            var left = EpKudos.KudosHitsAllowed - state.KudosHits;
            var squareColor = left switch { >= 3 => KudosFull, 2 => EpMid, _ => EpLow };
            for (var i = 0; i < _kudosSquares.Length; i++) _kudosSquares[i].Color = i < left ? squareColor : Empty;
            _kudosRoot.Modulate = new Color(1f, 1f, 1f, active == DuoMember.Copen ? 1f : InactiveAlpha);

            // EP
            var overheated = EpKudos.IsOverheated(_player);
            var ratio = Math.Clamp(state.Ep / (float)EpKudos.MaxEp, 0f, 1f);
            var epColor = overheated ? EpLow : ratio > 0.5f ? EpFull : ratio > 0.2f ? EpMid : EpLow;
            var count = Math.Max(2, (int)Math.Round(ratio * (_epArc.Length - 1)) + 1);
            _epFill.Points = ratio > 0f ? _epArc[..count] : [];
            _epFill.DefaultColor = epColor;
            _epLabel.Text = overheated ? $"OVERHEAT {state.Ep}" : $"EP {state.Ep}";
            _epLabel.AddThemeColorOverride("font_color", epColor);
            _epRoot.Modulate = new Color(1f, 1f, 1f, active == DuoMember.Gunvolt ? 1f : InactiveAlpha);

            // Heads and partner HP
            var partner = active.Other();
            _activeHead.Texture = HeadTexture(active);
            _partnerHead.Texture = HeadTexture(partner);
            var (hp, max) = DuoSave.GetHp(_player, partner);
            _partnerHp.Text = hp <= 0 ? "KO" : $"{hp}/{max}";
            _partnerHp.AddThemeColorOverride("font_color", hp <= 0 ? EpLow : Colors.White);
            _partnerHead.Modulate = hp <= 0 ? new Color(0.4f, 0.4f, 0.4f) : Colors.White;

            // Songs
            var anthem = _creature.HasPower<AnthemPower>();
            _lolaIdol.Visible = anthem && active == DuoMember.Copen;
            _lola.Visible = !_lolaIdol.Visible;
            _lumen.Visible = anthem && active == DuoMember.Gunvolt;
        }

        private void ShowCharacter(DuoMember member, bool flash)
        {
            _shown = member;
            if (_visuals.GetCurrentBody() is not AnimatedSprite2D body) return;
            var path = member == DuoMember.Gunvolt ? GunvoltFrames : CopenFrames;
            if (!ResourceLoader.Exists(path)) return;
            body.SpriteFrames = ResourceLoader.Load<SpriteFrames>(path);
            body.FlipH = member == DuoMember.Copen; // Copen's sprites face left
            body.Play("idle");
            if (!flash) return;
            body.Modulate = new Color(3f, 3f, 3f);
            body.CreateTween().TweenProperty(body, "modulate", Colors.White, 0.25f);
        }

        private static Texture2D? HeadTexture(DuoMember member) =>
            ResourceLoader.Load<Texture2D>(Image("ui", member == DuoMember.Gunvolt ? "head_gunvolt.png" : "head_copen.png"));
    }

    private static Label MakeLabel(int size, Color color)
    {
        var label = new Label { MouseFilter = Control.MouseFilterEnum.Ignore };
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", color);
        label.AddThemeColorOverride("font_outline_color", Colors.Black);
        label.AddThemeConstantOverride("outline_size", 6);
        return label;
    }

    private static TextureRect MakeHead(Vector2 position) => new()
    {
        Position = position,
        Size = new Vector2(32f, 32f),
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
        MouseFilter = Control.MouseFilterEnum.Ignore,
    };

    /// <summary>The lower half of an ellipse, left to right (a smile under the feet).</summary>
    private static Vector2[] MakeArc(float radiusX, float radiusY)
    {
        var points = new Vector2[EpArcPoints];
        for (var i = 0; i < EpArcPoints; i++)
        {
            var angle = Mathf.DegToRad(165f - 150f * i / (EpArcPoints - 1));
            points[i] = new Vector2(Mathf.Cos(angle) * radiusX, Mathf.Sin(angle) * radiusY);
        }
        return points;
    }

    /// <summary>A looping "idle" animation from a vertical strip of frames.</summary>
    private static SpriteFrames MakeStripFrames(string path, int width, int height, int count, float fps)
    {
        var frames = new SpriteFrames();
        frames.AddAnimation("idle");
        frames.SetAnimationLoop("idle", true);
        frames.SetAnimationSpeed("idle", fps);
        if (!ResourceLoader.Exists(path)) return frames;
        var atlas = ResourceLoader.Load<Texture2D>(path);
        for (var i = 0; i < count; i++)
        {
            frames.AddFrame("idle", new AtlasTexture { Atlas = atlas, Region = new Rect2(0, i * height, width, height) });
        }
        return frames;
    }
}
