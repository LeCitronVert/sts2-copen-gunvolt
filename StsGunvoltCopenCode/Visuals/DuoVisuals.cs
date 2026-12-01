using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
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
/// <item>EP as a segmented bar right under the buffs/debuffs list (it moves down as rows of powers are added): blue,
/// then yellow, then red as it dries up; red while Overheated.</item>
/// <item>Both gauges show an info hover tip with their current values.</item>
/// <item>The partner's head and HP under the health bar ("KO" when knocked out), the Tagged-In one's head next to the
/// health bar.</item>
/// <item>Anthem: a rainbow aura (<see cref="AnthemAuraFx"/>).</item>
/// <item>Lola floats by the duo, facing the enemies, only while Copen is Tagged-In; she turns into her idol form while
/// Copen's Anthem plays. (Lumen has no combat sprite, so she isn't shown.)</item>
/// <item>EP absorbing a hit: two see-through afterimages of Gunvolt split to his left and right, then merge back. The
/// EP the enemies' attack intents would absorb pulses red at the end of the EP bar (like Damage Debt on HP).</item>
/// </list>
/// Each gauge is brighter for the character it belongs to (Kudos: Copen, EP: Gunvolt).
/// Visual state only: nothing here touches the game state. Positions are first guesses (to tune in game).
/// </summary>
public static class DuoVisuals
{
    private static readonly string CopenFrames = Path.Join(MainFile.ResPath, "scenes", "copen_frames.tres");
    private static readonly string GunvoltFrames = Path.Join(MainFile.ResPath, "scenes", "gunvolt_frames.tres");

    private static string Image(params string[] parts) => GvcUi.Image(parts);

    private static readonly Color EpFull = new("3ec8ff");
    private static readonly Color EpMid = new("ffd84a");
    private static readonly Color EpLow = new("ff4a4a");
    private static readonly Color Empty = new(0.1f, 0.1f, 0.15f, 0.8f);
    private static readonly Color KudosFull = new("ff8ad1");
    private static readonly Color ForecastColor = new("ff1a1a");
    private static readonly Color AfterimageTint = new(0.55f, 0.85f, 1f);
    private const float AfterimageSpread = 70f;

    /// <summary>Damage Debt's pulse: fades the forecast in and out over the EP fill.</summary>
    private static ShaderMaterial? _forecastPulse;
    private static ShaderMaterial ForecastPulse => _forecastPulse ??= new ShaderMaterial
    {
        Shader = new Shader
        {
            Code = """
                shader_type canvas_item;
                uniform float period = 1.8;
                void fragment() {
                    float pulse = 0.5 - 0.5 * cos(TIME * TAU / period);
                    COLOR.a *= pulse;
                }
                """,
        },
    };

    private const float InactiveAlpha = 0.5f;
    private const float EpBarHeight = 16f;
    private const float EpGap = 6f;

    public static void Attach(NCreature node)
    {
        var creature = node.Entity;
        if (creature.Player is not { } player || creature != player.Creature || !DuoSave.IsDuo(player)) return;

        var visuals = node.Visuals;
        var bounds = visuals.Bounds.GetRect();
        var hud = new Node2D { Name = "GvcDuoHud", ZIndex = 5 };
        visuals.AddChild(hud);

        AnthemAuraFx.Attach(node);

        var stateDisplay = node.GetNodeOrNull<NCreatureStateDisplay>("%HealthBar");
        var ui = new DuoHud(player, creature, visuals, hud, bounds, stateDisplay);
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

        void OnAbsorbed(Player changed)
        {
            if (changed == player && GodotObject.IsInstanceValid(hud)) PlayAfterimages(visuals);
        }

        EpKudos.Changed += OnChanged;
        EpKudos.Absorbed += OnAbsorbed;
        DuoTagIn.Swapped += OnSwapped;
        CombatManager.Instance.StateTracker.CombatStateChanged += OnCombatStateChanged;
        hud.TreeExiting += () =>
        {
            EpKudos.Changed -= OnChanged;
            EpKudos.Absorbed -= OnAbsorbed;
            DuoTagIn.Swapped -= OnSwapped;
            CombatManager.Instance.StateTracker.CombatStateChanged -= OnCombatStateChanged;
            ui.Dispose();
        };
    }

    /// <summary>The nodes of one duo's HUD.</summary>
    private sealed class DuoHud
    {
        private readonly Player _player;
        private readonly Creature _creature;
        private readonly NCreatureVisuals _visuals;

        private readonly Control _kudosRoot;
        private readonly Label _kudosLabel;
        private readonly ColorRect[] _kudosSquares = new ColorRect[EpKudos.KudosHitsAllowed];

        private readonly Control? _powerContainer;
        private readonly Control _epRoot;
        private readonly ColorRect _epFill;
        private readonly ColorRect _epForecast;
        private readonly Label _epLabel;

        private readonly TextureRect _activeHead;
        private readonly TextureRect _partnerHead;
        private readonly Label _partnerHp;

        private readonly Sprite2D _lola;
        private readonly AnimatedSprite2D _lolaIdol;
        private readonly AnimatedSprite2D _lolaDarkness;

        private DuoMember _shown;

        public DuoHud(Player player, Creature creature, NCreatureVisuals visuals, Node2D hud, Rect2 bounds,
            NCreatureStateDisplay? stateDisplay)
        {
            _player = player;
            _creature = creature;
            _visuals = visuals;
            _shown = DuoMember.Copen; // The scene starts on Copen's sprite

            var centerX = bounds.Position.X + bounds.Size.X / 2f;
            var top = bounds.Position.Y;
            var bottom = bounds.End.Y;

            // Kudos, above the head
            _kudosRoot = new Control
            {
                Position = new Vector2(centerX - 80f, top - 60f),
                Size = new Vector2(160f, 46f),
                MouseFilter = Control.MouseFilterEnum.Stop,
            };
            hud.AddChild(_kudosRoot);
            _kudosLabel = GvcUi.MakeLabel(22, KudosFull);
            _kudosLabel.Size = new Vector2(160f, 28f);
            _kudosLabel.HorizontalAlignment = HorizontalAlignment.Center;
            _kudosRoot.AddChild(_kudosLabel);
            for (var i = 0; i < _kudosSquares.Length; i++)
            {
                _kudosSquares[i] = GvcUi.Rect(Empty, new Vector2(56f + i * 17f, 30f), new Vector2(12f, 12f));
                _kudosRoot.AddChild(_kudosSquares[i]);
            }
            HookHoverTip(_kudosRoot, KudosTip);

            // EP, a bar under the powers list (falls back to under the feet if the state display isn't found)
            _powerContainer = stateDisplay?.GetNodeOrNull<Control>("%PowerContainer");
            var width = Math.Max(120f, bounds.Size.X);
            _epRoot = new Control
            {
                Name = "GvcEpGauge",
                Size = new Vector2(width, EpBarHeight),
                MouseFilter = Control.MouseFilterEnum.Stop,
            };
            _epRoot.AddChild(GvcUi.Rect(Colors.Black, new Vector2(-2f, -2f), _epRoot.Size + new Vector2(4f, 4f)));
            _epRoot.AddChild(GvcUi.Rect(Empty, Vector2.Zero, _epRoot.Size));
            _epFill = GvcUi.Rect(EpFull, Vector2.Zero, _epRoot.Size);
            _epRoot.AddChild(_epFill);
            _epForecast = GvcUi.Rect(ForecastColor, Vector2.Zero, new Vector2(0f, EpBarHeight));
            _epForecast.Material = ForecastPulse;
            _epForecast.Visible = false;
            _epRoot.AddChild(_epForecast);
            // One tick every 20 EP (a turn's worth)
            for (var i = 1; i < EpKudos.MaxEp / EpKudos.EpPerTurn; i++)
            {
                _epRoot.AddChild(GvcUi.Rect(new Color(0, 0, 0, 0.7f),
                    new Vector2(width * i * EpKudos.EpPerTurn / EpKudos.MaxEp - 1f, 0f), new Vector2(2f, EpBarHeight)));
            }
            _epLabel = GvcUi.MakeLabel(17, Colors.White, GvcUi.BoldFont());
            _epLabel.Size = _epRoot.Size;
            _epLabel.Position = new Vector2(0f, -1f);
            _epLabel.HorizontalAlignment = HorizontalAlignment.Center;
            _epLabel.VerticalAlignment = VerticalAlignment.Center;
            _epRoot.AddChild(_epLabel);
            HookHoverTip(_epRoot, EpTip);

            if (stateDisplay != null && _powerContainer != null)
            {
                stateDisplay.AddChild(_epRoot);
                _powerContainer.ChildEnteredTree += OnPowersChanged;
                _powerContainer.ChildExitingTree += OnPowersChanged;
                _powerContainer.ItemRectChanged += LayoutEpDeferred;
                LayoutEpDeferred();
            }
            else
            {
                _epRoot.Position = new Vector2(centerX - width / 2f, bottom + 20f);
                hud.AddChild(_epRoot);
            }

            // Heads and the partner's HP, around the health bar
            _activeHead = MakeHead(new Vector2(bounds.Position.X - 40f, bottom + 14f));
            hud.AddChild(_activeHead);
            _partnerHead = MakeHead(new Vector2(bounds.Position.X - 40f, bottom + 50f));
            hud.AddChild(_partnerHead);
            _partnerHp = GvcUi.MakeLabel(20, Colors.White);
            _partnerHp.Position = new Vector2(bounds.Position.X - 4f, bottom + 52f);
            hud.AddChild(_partnerHp);

            // Lola (faces left in her sprites: flipped to face the enemies) and Lumen
            _lola = new Sprite2D
            {
                Texture = GvcUi.LoadTexture(Image("sprites", "lola_idle.png")),
                TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
                FlipH = true,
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
                FlipH = true,
                Scale = new Vector2(2.5f, 2.5f),
                Position = new Vector2(bounds.Position.X - 50f, top + 70f),
                Visible = false,
            };
            hud.AddChild(_lolaIdol);
            _lolaIdol.Play("idle");

            // Darkness Trigger: Lola's dark form, in place of her other ones
            _lolaDarkness = new AnimatedSprite2D
            {
                SpriteFrames = MakeStripFrames(Image("sprites", "lola_darkness_idle.png"), 65, 76, 6, 8f),
                TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
                FlipH = true,
                Scale = new Vector2(2.2f, 2.2f),
                Position = new Vector2(bounds.Position.X - 60f, top + 60f),
                Visible = false,
            };
            hud.AddChild(_lolaDarkness);
            _lolaDarkness.Play("idle");
        }

        public void Dispose()
        {
            if (_powerContainer == null || !GodotObject.IsInstanceValid(_powerContainer)) return;
            _powerContainer.ChildEnteredTree -= OnPowersChanged;
            _powerContainer.ChildExitingTree -= OnPowersChanged;
            _powerContainer.ItemRectChanged -= LayoutEpDeferred;
        }

        private void OnPowersChanged(Node _) => LayoutEpDeferred();

        private void LayoutEpDeferred() => Callable.From(LayoutEp).CallDeferred();

        /// <summary>Puts the EP bar right under the last row of powers.</summary>
        private void LayoutEp()
        {
            if (_powerContainer == null || !GodotObject.IsInstanceValid(_powerContainer) || !GodotObject.IsInstanceValid(_epRoot)) return;
            var rowsBottom = 0f;
            foreach (var child in _powerContainer.GetChildren())
            {
                if (child is not Control power || power.IsQueuedForDeletion() || !power.Visible) continue;
                rowsBottom = Math.Max(rowsBottom, power.Position.Y + power.Size.Y);
            }
            var width = Math.Max(120f, _powerContainer.Size.X - 25f); // The container is 25 px wider than the creature
            _epRoot.Size = new Vector2(width, EpBarHeight);
            _epRoot.GlobalPosition = _powerContainer.GlobalPosition + new Vector2(0f, rowsBottom + EpGap);
            Refresh(swapped: false);
        }

        public void Refresh(bool swapped)
        {
            var active = DuoSave.Active(_player);
            if (active != _shown || swapped) ShowCharacter(active, flash: swapped);

            // Kudos
            // Kudos (Gunvolt's own while he gathers them with Sprinting Through Darkness)
            var state = EpKudos.Get(_player);
            var gathering = EpKudos.GunvoltGathers(_player);
            _kudosLabel.Text = gathering ? $"KUDOS {state.Kudos} (+{state.GunvoltKudos})" : $"KUDOS {state.Kudos}";
            var left = EpKudos.KudosHitsAllowed - (gathering ? state.GunvoltKudosHits : state.KudosHits);
            var squareColor = left switch { >= 3 => KudosFull, 2 => EpMid, _ => EpLow };
            for (var i = 0; i < _kudosSquares.Length; i++) _kudosSquares[i].Color = i < left ? squareColor : Empty;
            _kudosRoot.Modulate = new Color(1f, 1f, 1f, active == DuoMember.Copen || gathering ? 1f : InactiveAlpha);

            // EP
            var overheated = EpKudos.IsOverheated(_player);
            var ratio = Math.Clamp(state.Ep / (float)EpKudos.MaxEp, 0f, 1f);
            var epColor = overheated ? EpLow : ratio > 0.5f ? EpFull : ratio > 0.2f ? EpMid : EpLow;
            _epFill.Size = new Vector2(_epRoot.Size.X * ratio, EpBarHeight);
            _epFill.Color = epColor;
            // Forecast: the EP the enemies' attacks would absorb, pulsing at the end of the fill
            var forecast = EpKudos.ForecastAbsorbedEp(_player);
            _epForecast.Visible = forecast > 0;
            if (forecast > 0)
            {
                var forecastWidth = _epRoot.Size.X * Math.Min(forecast, state.Ep) / EpKudos.MaxEp;
                _epForecast.Size = new Vector2(forecastWidth, EpBarHeight);
                _epForecast.Position = new Vector2(_epFill.Size.X - forecastWidth, 0f);
            }
            _epLabel.Text = overheated ? $"OVERHEAT {state.Ep}" : $"EP {state.Ep}/{EpKudos.MaxEp}";
            _epRoot.Modulate = new Color(1f, 1f, 1f, active == DuoMember.Gunvolt ? 1f : InactiveAlpha + 0.2f);

            // Heads and partner HP
            var partner = active.Other();
            _activeHead.Texture = GvcUi.Head(active);
            _partnerHead.Texture = GvcUi.Head(partner);
            var (hp, max) = DuoSave.GetHp(_player, partner);
            _partnerHp.Text = hp <= 0 ? "KO" : $"{hp}/{max}";
            _partnerHp.AddThemeColorOverride("font_color", hp <= 0 ? EpLow : Colors.White);
            _partnerHead.Modulate = hp <= 0 ? new Color(0.4f, 0.4f, 0.4f) : Colors.White;

            // Companion: Lola only with Copen
            var anthem = _creature.HasPower<AnthemPower>();
            var darkness = _creature.HasPower<DarknessTriggerPower>();
            _lolaDarkness.Visible = darkness && active == DuoMember.Copen;
            _lolaIdol.Visible = anthem && active == DuoMember.Copen && !darkness;
            _lola.Visible = active == DuoMember.Copen && !_lolaIdol.Visible && !darkness;

            SongMusic.Sync(_creature, state.PartnerBuffs.Any(SongMusic.IsSong));
        }

        private IHoverTip EpTip()
        {
            var state = EpKudos.Get(_player);
            var description = new LocString("static_hover_tips", "STSGUNVOLTCOPEN-EP_GAUGE.description");
            description.Add("Ep", state.Ep);
            description.Add("MaxEp", EpKudos.MaxEp);
            description.Add("PerTurn", EpKudos.EpPerTurn);
            description.Add("PerDamage", EpKudos.EpPerAbsorbedDamage);
            var text = description.GetFormattedText();
            if (EpKudos.IsOverheated(_player))
            {
                text += "\n" + new LocString("static_hover_tips", "STSGUNVOLTCOPEN-EP_GAUGE.overheated").GetFormattedText();
            }
            return new HoverTip(new LocString("static_hover_tips", "STSGUNVOLTCOPEN-EP_GAUGE.title"), text);
        }

        private IHoverTip KudosTip()
        {
            var state = EpKudos.Get(_player);
            var description = new LocString("static_hover_tips", "STSGUNVOLTCOPEN-KUDOS_GAUGE.description");
            description.Add("Kudos", state.Kudos);
            description.Add("MaxKudos", state.MaxKudos);
            description.Add("HitsLeft", EpKudos.KudosHitsAllowed - state.KudosHits);
            description.Add("PerDamage", EpKudos.KudosPerDamage);
            description.Add("PerDebuff", EpKudos.KudosPerDebuff);
            description.Add("PerBuff", EpKudos.KudosPerBuff);
            return new HoverTip(new LocString("static_hover_tips", "STSGUNVOLTCOPEN-KUDOS_GAUGE.title"), description);
        }

        private void ShowCharacter(DuoMember member, bool flash)
        {
            _shown = member;
            if (_visuals.GetCurrentBody() is not AnimatedSprite2D body) return;
            var path = member == DuoMember.Gunvolt ? GunvoltFrames : CopenFrames;
            if (!ResourceLoader.Exists(path)) return;
            DuoKoFx.Reset(body);
            body.SpriteFrames = ResourceLoader.Load<SpriteFrames>(path);
            body.FlipH = member == DuoMember.Copen; // Copen's sprites face left
            body.Play("idle");
            if (!flash) return;
            body.Modulate = new Color(3f, 3f, 3f);
            body.CreateTween().TweenProperty(body, "modulate", Colors.White, 0.25f);
        }
    }

    /// <summary>
    /// EP absorbed a hit: two see-through copies of the current frame split to the left and right of the body, then merge
    /// back into it.
    /// </summary>
    private static void PlayAfterimages(NCreatureVisuals visuals)
    {
        if (visuals.GetCurrentBody() is not AnimatedSprite2D body || body.SpriteFrames == null
            || body.GetParent() is not { } parent) return;
        if (!body.SpriteFrames.HasAnimation(body.Animation)) return;
        var texture = body.SpriteFrames.GetFrameTexture(body.Animation, body.Frame);
        if (texture == null) return;

        foreach (var side in new[] { -1f, 1f })
        {
            var ghost = new Sprite2D
            {
                Texture = texture,
                Centered = body.Centered,
                Offset = body.Offset,
                FlipH = body.FlipH,
                FlipV = body.FlipV,
                TextureFilter = body.TextureFilter,
                Position = body.Position,
                Rotation = body.Rotation,
                Scale = body.Scale,
                Modulate = AfterimageTint with { A = 0f },
            };
            parent.AddChild(ghost);
            parent.MoveChild(ghost, body.GetIndex()); // Behind the body

            var tween = ghost.CreateTween().SetParallel();
            tween.TweenProperty(ghost, "position:x", body.Position.X + side * AfterimageSpread, 0.15f)
                .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
            tween.TweenProperty(ghost, "modulate:a", 0.5f, 0.15f);
            tween.Chain().TweenProperty(ghost, "position:x", body.Position.X, 0.3f).SetDelay(0.12f)
                .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
            tween.TweenProperty(ghost, "modulate:a", 0f, 0.3f).SetDelay(0.12f);
            tween.Chain().TweenCallback(Callable.From(ghost.QueueFree));
        }
    }

    /// <summary>Shows the tip built by <paramref name="tip"/> (current values) while the mouse is over <paramref name="owner"/>.</summary>
    public static void HookHoverTip(Control owner, Func<IHoverTip> tip)
    {
        owner.MouseEntered += () => NHoverTipSet.CreateAndShow(owner, tip(), HoverTipAlignment.Right);
        owner.MouseExited += () => NHoverTipSet.Remove(owner);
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
