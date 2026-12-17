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
            Attach(__instance);
            return;
        }
        __instance.Visuals.Connect(
            Node.SignalName.Ready,
            Callable.From(() => Attach(__instance)),
            (uint)GodotObject.ConnectFlags.OneShot);
    }

    private static void Attach(NCreature node)
    {
        DuoVisuals.Attach(node);
        NoctEpVisuals.Attach(node);
        DragonSaviourStep.Attach(node);
        OtherKudosVisuals.Attach(node);
        PowerFxController.Attach(node);
    }
}

/// <summary>The duo's HUD hides and fades with the vanilla health bar (event scenes, deaths, game over).</summary>
[HarmonyPatch]
public static class DuoUiVisibilityPatch
{
#if STS2_BETA
    [HarmonyPostfix, HarmonyPatch(typeof(NCreature), "SetIsInteractableInternal")]
    public static void Toggle(NCreature __instance, bool on, bool changeVisibilityImmediately)
    {
        // Otherwise the game animates the health bar itself: the patches below follow it
        if (changeVisibilityImmediately) DuoVisuals.SetUiShown(__instance, on);
    }

    /// <summary>An event scene turning into a fight (superboss, Punch Off...): the health bar was hidden until now.</summary>
    [HarmonyPostfix, HarmonyPatch(typeof(NCreature), nameof(NCreature.AnimateInStateDisplayForCombatStart))]
    public static void CombatStart(NCreature __instance) => DuoVisuals.SetUiShown(__instance, true);

    // On the health bar rather than the creature: deaths and revives animate it directly
    [HarmonyPostfix, HarmonyPatch(typeof(NCreatureStateDisplay), nameof(NCreatureStateDisplay.AnimateOutSimple))]
    public static void Disable(NCreatureStateDisplay __instance) => Fade(__instance, 0f);

    [HarmonyPostfix, HarmonyPatch(typeof(NCreatureStateDisplay), nameof(NCreatureStateDisplay.AnimateInSimple))]
    public static void Enable(NCreatureStateDisplay __instance) => Fade(__instance, 1f);

    private static void Fade(NCreatureStateDisplay display, float alpha)
    {
        Node? node = display;
        while (node != null && node is not NCreature) node = node.GetParent();
        if (node is NCreature creature) DuoVisuals.FadeUi(creature, alpha);
    }
#else
    [HarmonyPostfix, HarmonyPatch(typeof(NCreature), nameof(NCreature.ToggleIsInteractable))]
    public static void Toggle(NCreature __instance, bool on) => DuoVisuals.SetUiShown(__instance, on);

    [HarmonyPostfix, HarmonyPatch(typeof(NCreature), nameof(NCreature.AnimDisableUi))]
    public static void Disable(NCreature __instance) => DuoVisuals.FadeUi(__instance, 0f);

    [HarmonyPostfix, HarmonyPatch(typeof(NCreature), nameof(NCreature.AnimEnableUi))]
    public static void Enable(NCreature __instance) => DuoVisuals.FadeUi(__instance, 1f);
#endif
}

/// <summary>
/// The duo's combat visuals, on the player creature:
/// <list type="bullet">
/// <item>The sprite shows whoever is Tagged-In (Copen's or Gunvolt's animations, swapped on Tag-In with a flash).</item>
/// <item>Kudos above the head, Gunvolt style (<see cref="KudosDisplay"/>): a rolling number, credit notifications
/// for what earned them, 3 squares for the hits left before they're lost (2 = yellow, 1 = red).</item>
/// <item>EP as Gunvolt's arc under the feet (<see cref="EpGauge"/>): cyan, draining from its right end; flashing red
/// and orange while Overheated.</item>
/// <item>Only the Tagged-In one's gauge shows (Kudos: Copen, EP: Gunvolt); the partner's stat is a small "EP N" / "KDO N"
/// number above the arc's right end, like the EP number. EP Copen can absorb damage with get the arc too: his own from
/// Mistic Noct (violet, Gunvolt's still the small number), else Gunvolt's under Avenger Form (no small number then).</item>
/// <item>Both gauges (and the small number) show an info hover tip with their current values.</item>
/// <item>The Image Pulse pile's button at the bottom left (<see cref="ImagePulsePileButton"/>).</item>
/// <item>The Tagged-In one's head next to the health bar. (The partner's HP is on the top bar and, in multiplayer, in
/// the player list: under the health bar it hid the first buffs.)</item>
/// <item>Sprinting Through Darkness: while Gunvolt is Tagged-In and gathers Kudos, his own Kudos display above him,
/// in blue (his gathered Kudos, his hit squares and his credits).</item>
/// <item>Anthem: a rainbow aura (<see cref="AnthemAuraFx"/>).</item>
/// <item>Lola floats by the duo, facing the enemies, only while Copen is Tagged-In; she turns into her idol form while
/// Copen's Anthem plays.</item>
/// <item>Lumen floats behind Gunvolt, wings spread, while she sings for him (his songs, Indigo Duet, his Anthem).</item>
/// <item>Fateful Reincarnation: Gunvolt is berserk, floating a little above the ground.</item>
/// <item>EP absorbing a hit: two see-through afterimages of Gunvolt split to his left and right, then merge back. The
/// EP the enemies' attack intents would absorb pulses red at the end of the EP gauge (like Damage Debt on HP).</item>
/// </list>
/// Visual state only: nothing here touches the game state. Positions are first guesses (to tune in game).
/// </summary>
public static class DuoVisuals
{
    private static readonly string CopenFrames = Path.Join(MainFile.ResPath, "scenes", "copen_frames.tres");
    private static readonly string GunvoltFrames = Path.Join(MainFile.ResPath, "scenes", "gunvolt_frames.tres");

    private static string Image(params string[] parts) => GvcUi.Image(parts);

    private static readonly Color AfterimageTint = new(0.55f, 0.85f, 1f);
    private const float AfterimageSpread = 70f;
    /// <summary>Split (0.15) + hold (0.12) + merge (0.3).</summary>
    private const float AfterimageTime = 0.57f;

    private static readonly Color OverheatOrange = new("ff9a1a");

    public static void Attach(NCreature node)
    {
        var creature = node.Entity;
        if (creature.Player is not { } player || creature != player.Creature || !DuoSave.IsDuo(player)) return;

        var visuals = node.Visuals;
        var bounds = visuals.Bounds.GetRect();
        var hud = new Node2D { Name = "GvcDuoHud", ZIndex = 5 };
        visuals.AddChild(hud);

        AnthemAuraFx.Attach(node);

        var ui = new DuoHud(player, creature, visuals, hud, bounds);
        ui.Refresh(swapped: false);
        // Follows the health bar: hidden where the game hides it (event scenes like the Architect's)
        ui.UiRoot.Visible = node.IsInteractable;
        UiRoots.AddOrUpdate(node, ui.UiRoot);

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

        void OnKudosEarned(Player changed, string credit, int amount, bool gunvoltPool)
        {
            if (changed == player && GodotObject.IsInstanceValid(hud)) ui.AddKudosCredit(credit, amount, gunvoltPool);
        }

        void OnKudosLost(Player changed, bool gunvoltPool)
        {
            if (changed == player && GodotObject.IsInstanceValid(hud)) ui.PlayKudosLoss(gunvoltPool);
        }

        void OnAvengerGranted(Creature granted)
        {
            if (granted == creature && GodotObject.IsInstanceValid(hud)) ui.PlayAvengerCast();
        }

        EpKudos.Changed += OnChanged;
        EpKudos.Absorbed += OnAbsorbed;
        EpKudos.KudosEarned += OnKudosEarned;
        EpKudos.KudosLost += OnKudosLost;
        AvengerFormPower.Granted += OnAvengerGranted;
        DuoTagIn.Swapped += OnSwapped;
        CombatManager.Instance.StateTracker.CombatStateChanged += OnCombatStateChanged;
        hud.TreeExiting += () =>
        {
            EpKudos.Changed -= OnChanged;
            EpKudos.Absorbed -= OnAbsorbed;
            EpKudos.KudosEarned -= OnKudosEarned;
            EpKudos.KudosLost -= OnKudosLost;
            AvengerFormPower.Granted -= OnAvengerGranted;
            DuoTagIn.Swapped -= OnSwapped;
            CombatManager.Instance.StateTracker.CombatStateChanged -= OnCombatStateChanged;
        };
    }

    /// <summary>Each duo creature's HUD node (Kudos, EP, heads, Image Pulse button; not Lola), and other characters' Mistic Noct gauge.</summary>
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<NCreature, Node2D> UiRoots = new();

    /// <summary>Hides and fades <paramref name="root"/> with <paramref name="node"/>'s health bar, like the duo's HUD.</summary>
    public static void RegisterUiRoot(NCreature node, Node2D root) => UiRoots.AddOrUpdate(node, root);

    /// <summary>
    /// The HUD root of a character other than the duo (Mistic Noct / Septimal Gift EP, Kudos), shared by those gauges:
    /// hides and fades with their health bar.
    /// </summary>
    public static Node2D OtherCharacterHud(NCreature node)
    {
        if (node.Visuals.GetNodeOrNull<Node2D>("GvcOtherHud") is { } existing) return existing;
        var root = new Node2D { Name = "GvcOtherHud", ZIndex = 5, Visible = node.IsInteractable };
        node.Visuals.AddChild(root);
        RegisterUiRoot(node, root);
        return root;
    }

    /// <summary>Shows or hides the duo's HUD with the creature's health bar (<see cref="DuoUiVisibilityPatch"/>).</summary>
    public static void SetUiShown(NCreature node, bool shown)
    {
        if (UiRoots.TryGetValue(node, out var root) && GodotObject.IsInstanceValid(root)) root.Visible = shown;
    }

    /// <summary>Fades the duo's HUD like the health bar (<see cref="DuoUiVisibilityPatch"/>).</summary>
    public static void FadeUi(NCreature node, float alpha)
    {
        if (!UiRoots.TryGetValue(node, out var root) || !GodotObject.IsInstanceValid(root)) return;
        root.CreateTween().TweenProperty(root, "modulate:a", alpha, 0.5).SetDelay(0.5)
            .SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Expo);
    }

    /// <summary>The nodes of one duo's HUD.</summary>
    private sealed class DuoHud
    {
        private readonly Player _player;
        private readonly Creature _creature;
        private readonly NCreatureVisuals _visuals;

        private readonly KudosDisplay _kudos;

        /// <summary>Gunvolt's own Kudos while he gathers them (Sprinting Through Darkness), in blue.</summary>
        private readonly KudosDisplay _gvKudos;

        private readonly EpGauge _ep;

        /// <summary>The partner's stat (EP for Copen, Kudos for Gunvolt), small, above the arc's right end.</summary>
        private readonly Label _partnerStat;

        private readonly TextureRect _activeHead;

        private readonly ImagePulsePileButton _ipPile;

        private readonly Sprite2D _lola;
        private readonly AnimatedSprite2D _lolaIdol;
        private readonly AnimatedSprite2D _lolaDarkness;

        /// <summary>Lumen and her wings, behind Gunvolt (children of the visuals, before the body).</summary>
        private readonly Node2D _lumen;
        private bool _lumenShown;

        /// <summary>Gunvolt behind Copen while he can't Tag-In or helps him: dog (Dogvolt), puppy (Pupvolt), himself (Avenger Form).</summary>
        private readonly AnimatedSprite2D _dogvolt;
        private readonly AnimatedSprite2D _pupvolt;
        private readonly AnimatedSprite2D? _avenger;

        private DuoMember _shown;

        /// <summary>The arc shows Mistic Noct's EP (Copen's own) rather than Gunvolt's.</summary>
        private bool _arcNoct;
        private bool _berserkShown;
        private Tween? _berserkBob;
        private Vector2 _bodyOffset;

        /// <summary>The HUD's UI part (everything but the companions), hidden with the health bar.</summary>
        public Node2D UiRoot { get; }

        public DuoHud(Player player, Creature creature, NCreatureVisuals visuals, Node2D hud, Rect2 bounds)
        {
            _player = player;
            _creature = creature;
            _visuals = visuals;
            _shown = DuoMember.Copen; // The scene starts on Copen's sprite

            var centerX = bounds.Position.X + bounds.Size.X / 2f;
            var top = bounds.Position.Y;
            var bottom = bounds.End.Y;

            UiRoot = new Node2D { Name = "GvcDuoUi" };
            hud.AddChild(UiRoot);

            // Kudos, above the head
            _kudos = new KudosDisplay(new Vector2(centerX - 120f, top - 110f));
            UiRoot.AddChild(_kudos.Root);
            HookHoverTip(_kudos.Root, KudosTip);
            _gvKudos = new KudosDisplay(_kudos.Root.Position, KudosDisplay.GunvoltAccent);
            _gvKudos.Root.Visible = false;
            UiRoot.AddChild(_gvKudos.Root);
            HookHoverTip(_gvKudos.Root, KudosTip);

            // EP, Gunvolt's arc hanging under the feet (its bottom just above the health bar)
            var radii = new Vector2(Math.Max(90f, bounds.Size.X * 0.55f + 20f), 0f);
            radii.Y = radii.X * 0.38f;
            _ep = new EpGauge(new Vector2(centerX, bottom - radii.Y - 4f), radii, EpKudos.MaxEp(_player) / (float)EpKudos.EpPerTurn);
            UiRoot.AddChild(_ep.Root);
            HookHoverTip(_ep.HoverArea, () => _arcNoct ? NoctEpVisuals.Tip(_player) : EpTip());

            _partnerStat = GvcUi.MakeLabel(15, Colors.White, GvcUi.BoldFont(), 5);
            _partnerStat.Size = new Vector2(120f, 20f);
            _partnerStat.Position = _ep.RightLabelPosition;
            _partnerStat.HorizontalAlignment = HorizontalAlignment.Center;
            _partnerStat.MouseFilter = Control.MouseFilterEnum.Stop;
            UiRoot.AddChild(_partnerStat);
            HookHoverTip(_partnerStat, () => DuoSave.Active(_player) == DuoMember.Copen ? EpTip() : KudosTip());

            // The Tagged-In one's head, next to the health bar
            _activeHead = MakeHead(new Vector2(bounds.Position.X - 40f, bottom + 14f));
            UiRoot.AddChild(_activeHead);

            // The Image Pulse pile's button, left of the head (bottom left of the duo)
            _ipPile = new ImagePulsePileButton(player, new Vector2(bounds.Position.X - 92f, bottom + 8f));
            UiRoot.AddChild(_ipPile.Root);

            // Lola (faces left in her sprites: flipped to face the enemies) and Lumen
            _lola = new Sprite2D
            {
                Name = LolaFx.ResidentNames[LolaForm.Normal],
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
                Name = LolaFx.ResidentNames[LolaForm.Idol],
                SpriteFrames = MakeStripFrames(Image("sprites", "lola_idol_idle.png"), 34, 62, 5, 8f),
                TextureFilter = CanvasItem.TextureFilterEnum.Nearest, // Her Idol art already faces right
                Scale = new Vector2(2.5f, 2.5f),
                Position = new Vector2(bounds.Position.X - 50f, top + 70f),
                Visible = false,
            };
            hud.AddChild(_lolaIdol);
            _lolaIdol.Play("idle");

            // Darkness Trigger: Lola's dark form, in place of her other ones (already faces the enemies: not flipped)
            _lolaDarkness = new AnimatedSprite2D
            {
                Name = LolaFx.ResidentNames[LolaForm.Darkness],
                SpriteFrames = MakeStripFrames(Image("sprites", "lola_darkness_idle.png"), 65, 76, 6, 8f),
                TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
                Scale = new Vector2(2.2f, 2.2f),
                Position = new Vector2(bounds.Position.X - 60f, top + 60f),
                Visible = false,
            };
            hud.AddChild(_lolaDarkness);
            _lolaDarkness.Play("idle");

            // Lumen (faces left in her sprites: flipped to face the enemies), behind Gunvolt and up, wings behind her
            _lumen = new Node2D
            {
                Name = "GvcLumen",
                Position = new Vector2(centerX - bounds.Size.X * 0.45f, top + 30f),
                Modulate = new Color(1, 1, 1, 0),
                Visible = false,
            };
            // One frame each, the whole of her bobbing up and down (no animation)
            _lumen.AddChild(new Sprite2D
            {
                Texture = GvcUi.LoadTexture(Image("sprites", "lumen_wings.png")),
                TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
                FlipH = true,
                Scale = new Vector2(2.6f, 2.6f),
                Position = new Vector2(0f, -30f),
                Modulate = new Color(1, 1, 1, 0.7f),
            });
            _lumen.AddChild(new Sprite2D
            {
                Texture = GvcUi.LoadTexture(Image("sprites", "lumen.png")),
                TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
                FlipH = true,
                Scale = new Vector2(2.6f, 2.6f),
            });
            visuals.AddChild(_lumen);
            visuals.MoveChild(_lumen, 0); // Behind the body
            var float_ = _lumen.CreateTween().SetLoops();
            float_.TweenProperty(_lumen, "position:y", _lumen.Position.Y - 10f, 0.9f).SetTrans(Tween.TransitionType.Sine);
            float_.TweenProperty(_lumen, "position:y", _lumen.Position.Y, 0.9f).SetTrans(Tween.TransitionType.Sine);

            // Gunvolt behind Copen (his dog and puppy art faces left: flipped to face the enemies)
            _dogvolt = new AnimatedSprite2D
            {
                Name = "GvcDogvolt",
                SpriteFrames = MakeStripFrames(Image("sprites", "dogvolt_idle.png"), 77, 30, 6, 8f),
                TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
                FlipH = true,
                Scale = new Vector2(2.6f, 2.6f),
                Position = new Vector2(centerX - bounds.Size.X * 0.55f, bottom - 30f * 2.6f * 0.5f),
                Visible = false,
            };
            visuals.AddChild(_dogvolt);
            visuals.MoveChild(_dogvolt, 0);
            _dogvolt.Play("idle");

            _pupvolt = new AnimatedSprite2D
            {
                Name = "GvcPupvolt",
                SpriteFrames = MakeStripFrames(Image("sprites", "pupvolt_idle.png"), 21, 21, 8, 10f),
                TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
                FlipH = true,
                Scale = new Vector2(3f, 3f),
                Position = new Vector2(centerX - bounds.Size.X * 0.45f, top + 40f),
                Visible = false,
            };
            visuals.AddChild(_pupvolt);
            visuals.MoveChild(_pupvolt, 0);
            _pupvolt.Play("idle");
            var hover = _pupvolt.CreateTween().SetLoops();
            hover.TweenProperty(_pupvolt, "position:y", _pupvolt.Position.Y - 12f, 0.6f).SetTrans(Tween.TransitionType.Sine);
            hover.TweenProperty(_pupvolt, "position:y", _pupvolt.Position.Y, 0.6f).SetTrans(Tween.TransitionType.Sine);

            // Avenger Form: Gunvolt himself, a step behind Copen, with the body's own scale
            if (visuals.GetCurrentBody() is AnimatedSprite2D body && ResourceLoader.Exists(GunvoltFrames))
            {
                _avenger = new AnimatedSprite2D
                {
                    Name = "GvcAvengerGunvolt",
                    // Its own copy: the cast animation is set not to loop
                    SpriteFrames = (SpriteFrames)ResourceLoader.Load<SpriteFrames>(GunvoltFrames).Duplicate(),
                    TextureFilter = body.TextureFilter,
                    Centered = body.Centered,
                    Offset = body.Offset,
                    Scale = body.Scale,
                    Position = body.Position + new Vector2(-bounds.Size.X * 0.5f, 0f),
                    Modulate = new Color(0.85f, 0.9f, 1f),
                    Visible = false,
                };
                visuals.AddChild(_avenger);
                visuals.MoveChild(_avenger, 0);
                _avenger.AnimationFinished += () =>
                {
                    if (GodotObject.IsInstanceValid(_avenger) && _avenger.Animation != "idle") _avenger.Play("idle");
                };
                _avenger.Play("idle");
            }
        }

        /// <summary>Avenger Form: Gunvolt casts as he grants Copen an effect.</summary>
        public void PlayAvengerCast()
        {
            if (_avenger == null || !GodotObject.IsInstanceValid(_avenger) || _avenger.SpriteFrames == null) return;
            if (!_avenger.SpriteFrames.HasAnimation("cast")) return;
            _avenger.SpriteFrames.SetAnimationLoop("cast", false);
            _avenger.Play("cast");
        }

        /// <summary>Whether Lumen sings for the Tagged-In Gunvolt.</summary>
        private bool LumenSings(DuoMember active) =>
            active == DuoMember.Gunvolt
            && (_creature.HasPower<BeyondTheBluePower>() || _creature.HasPower<MemoriaOfHePower>()
                || _creature.HasPower<FatefulReincarnationPower>() || _creature.HasPower<IndigoDuetPower>()
                || _creature.HasPower<CychroniclePower>() || _creature.HasPower<AnthemPower>());

        private void SetLumen(bool shown)
        {
            if (shown == _lumenShown || !GodotObject.IsInstanceValid(_lumen)) return;
            _lumenShown = shown;
            if (shown) _lumen.Visible = true;
            var tween = _lumen.CreateTween();
            tween.TweenProperty(_lumen, "modulate:a", shown ? 1f : 0f, 0.4f);
            if (!shown) tween.TweenCallback(Callable.From(() => _lumen.Visible = _lumenShown));
        }

        public void AddKudosCredit(string credit, int amount, bool gunvoltPool)
        {
            if (gunvoltPool && _gvKudos.Root.Visible) _gvKudos.AddCredit(credit, amount, false);
            else _kudos.AddCredit(credit, amount, gunvoltPool);
        }

        public void PlayKudosLoss(bool gunvoltPool)
        {
            if (gunvoltPool && _gvKudos.Root.Visible) _gvKudos.PlayLoss(false);
            _kudos.PlayLoss(gunvoltPool);
        }

        public void Refresh(bool swapped)
        {
            _ipPile.Bind();
            var active = DuoSave.Active(_player);
            var berserk = active == DuoMember.Gunvolt && _creature.HasPower<FatefulReincarnationPower>();
            if (active != _shown || swapped || berserk != _berserkShown) ShowCharacter(active, berserk, flash: swapped || berserk != _berserkShown);

            // Kudos (Gunvolt's own while he gathers them with Sprinting Through Darkness)
            var state = EpKudos.Get(_player);
            var gathering = EpKudos.GunvoltGathers(_player);
            var left = EpKudos.KudosHitsAllowed - (gathering ? state.GunvoltKudosHits : state.KudosHits);
            _kudos.Refresh(state.Kudos, state.MaxKudos, state.GunvoltKudos, gathering, left, 1f);

            // EP: Gunvolt's, or Copen's own from Mistic Noct while he's Tagged-In
            var overheated = EpKudos.IsOverheated(_player);
            var maxEp = EpKudos.MaxEp(_player);
            var (noctForecast, epForecast) = EpKudos.ForecastAbsorbed(_player);
            var noctEp = EpKudos.NoctEp(_player);
            _arcNoct = active == DuoMember.Copen && noctEp > 0;
            if (_arcNoct) _ep.Set(noctEp, Math.Max(maxEp, noctEp), noctForecast, false, noct: true);
            else _ep.Set(state.Ep, maxEp, epForecast, overheated);

            // Only the Tagged-In one's gauge (and EP Copen absorbs damage with); the partner's stat as a small number
            var avengerArc = active == DuoMember.Copen && !_arcNoct && _creature.HasPower<AvengerFormPower>();
            _kudos.Root.Visible = active == DuoMember.Copen;
            _gvKudos.Root.Visible = active == DuoMember.Gunvolt && gathering;
            if (_gvKudos.Root.Visible)
            {
                _gvKudos.Refresh(state.GunvoltKudos, state.MaxKudos, 0, false,
                    EpKudos.KudosHitsAllowed - state.GunvoltKudosHits, 1f);
            }
            _ep.Root.Visible = active == DuoMember.Gunvolt || _arcNoct || avengerArc;
            _partnerStat.Visible = !avengerArc;
            if (active == DuoMember.Copen)
            {
                _partnerStat.Text = overheated ? $"OVERHEAT {state.Ep}" : $"EP {state.Ep}";
                _partnerStat.AddThemeColorOverride("font_color", overheated ? OverheatOrange : Colors.White);
            }
            else
            {
                _partnerStat.Text = gathering ? $"KDO {state.Kudos} +{state.GunvoltKudos}" : $"KDO {state.Kudos}";
                _partnerStat.AddThemeColorOverride("font_color", Colors.White);
            }

            _activeHead.Texture = GvcUi.Head(active);

            // Companion: Lola only with Copen
            var anthem = _creature.HasPower<AnthemPower>();
            var darkness = _creature.HasPower<DarknessTriggerPower>();
            _lolaDarkness.Visible = darkness && active == DuoMember.Copen;
            _lolaIdol.Visible = (anthem || _creature.HasPower<IndigoDuetPower>() || _creature.HasPower<CychroniclePower>())
                                && active == DuoMember.Copen && !darkness;
            _lola.Visible = active == DuoMember.Copen && !_lolaIdol.Visible && !darkness;
            // A Lola out acting (Optic Barrier...) takes the new form's place rather than a second Lola showing
            LolaFx.SyncResident(_creature, _visuals);
            SetLumen(LumenSings(active) && _creature.IsAlive);

            // Gunvolt behind Copen: one form at a time (puppy, dog, then himself)
            var copenIn = active == DuoMember.Copen && _creature.IsAlive;
            _pupvolt.Visible = copenIn && _creature.HasPower<PupvoltPower>();
            _dogvolt.Visible = copenIn && !_pupvolt.Visible && _creature.HasPower<DogvoltPower>();
            if (_avenger != null && GodotObject.IsInstanceValid(_avenger))
            {
                _avenger.Visible = copenIn && !_pupvolt.Visible && !_dogvolt.Visible && _creature.HasPower<AvengerFormPower>();
            }

            SongMusic.Sync(_creature, state.PartnerBuffs.Any(SongMusic.IsSong));
        }

        private IHoverTip EpTip()
        {
            var state = EpKudos.Get(_player);
            var description = new LocString("static_hover_tips", "STSGUNVOLTCOPEN-EP_GAUGE.description");
            description.Add("Ep", state.Ep);
            description.Add("MaxEp", EpKudos.MaxEp(_player));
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

        private void ShowCharacter(DuoMember member, bool berserk, bool flash)
        {
            var wasBerserk = _berserkShown;
            _shown = member;
            _berserkShown = berserk;
            if (_visuals.GetCurrentBody() is not AnimatedSprite2D body) return;
            var path = member == DuoMember.Gunvolt ? GunvoltFrames : CopenFrames;
            if (!ResourceLoader.Exists(path)) return;
            DuoKoFx.Reset(body);

            // Berserk float: up a little, bobbing
            if (wasBerserk)
            {
                _berserkBob?.Kill();
                _berserkBob = null;
                body.Offset = _bodyOffset;
            }
            var frames = ResourceLoader.Load<SpriteFrames>(path);
            if (berserk)
            {
                frames = BerserkFrames(frames);
                _bodyOffset = body.Offset;
                body.Offset = _bodyOffset + new Vector2(0f, -10f);
                _berserkBob = body.CreateTween().SetLoops();
                _berserkBob.TweenProperty(body, "offset:y", _bodyOffset.Y - 14f, 0.8f).SetTrans(Tween.TransitionType.Sine);
                _berserkBob.TweenProperty(body, "offset:y", _bodyOffset.Y - 10f, 0.8f).SetTrans(Tween.TransitionType.Sine);
            }
            body.SpriteFrames = frames;
            // Copen's sprites face left, and so does berserk Gunvolt
            body.FlipH = member == DuoMember.Copen || berserk;
            body.Play("idle");
            if (!flash) return;
            body.Modulate = new Color(3f, 3f, 3f);
            body.CreateTween().TweenProperty(body, "modulate", Colors.White, 0.25f);
        }
    }

    /// <summary>
    /// EP absorbed a hit: two see-through copies of the current frame split to the left and right of the body, then merge
    /// back into it. Also Asimov's fully Blocked hits (Monsters/Asimov.cs).
    /// </summary>
    internal static void PlayAfterimages(NCreatureVisuals visuals)
    {
        if (visuals.GetCurrentBody() is not AnimatedSprite2D body || body.SpriteFrames == null
            || body.GetParent() is not { } parent) return;
        if (!body.SpriteFrames.HasAnimation(body.Animation)) return;
        var texture = body.SpriteFrames.GetFrameTexture(body.Animation, body.Frame);
        if (texture == null) return;

        ModSfx.PlayFor(ModSfx.KudosTickDown, AfterimageTime);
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
    /// <remarks>
    /// Godot fires mouse_exited while a hovered control is leaving the tree: touching the hover tips (the scene tree) from
    /// inside that teardown can crash the engine natively (suspected rest site hang after an event fight). So nothing
    /// happens mid-teardown; a tip still up is removed deferred once the control is gone (Remove only uses it as a key).
    /// </remarks>
    public static void HookHoverTip(Control owner, Func<IHoverTip> tip)
    {
        bool Leaving() => !GodotObject.IsInstanceValid(owner) || !owner.IsInsideTree() || owner.IsQueuedForDeletion();

        owner.MouseEntered += () =>
        {
            if (!Leaving()) NHoverTipSet.CreateAndShow(owner, tip(), HoverTipAlignment.Right);
        };
        owner.MouseExited += () =>
        {
            if (!Leaving()) NHoverTipSet.Remove(owner);
        };
        owner.TreeExiting += () => Callable.From(() => NHoverTipSet.Remove(owner)).CallDeferred();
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

    /// <summary>
    /// Spawned duo visuals (the Shion mod's Act 4 finale, for a duo who isn't in the party) shown as berserk Gunvolt, like
    /// a Tagged-In Gunvolt with Fateful Reincarnation: his berserk frame, floating and bobbing, facing left. Marked with
    /// <see cref="SpawnedBerserkMeta"/> for <see cref="SkillFx.FinalXShredder(NCreatureVisuals, Creature, Func{Task})"/>.
    /// </summary>
    internal static bool MakeSpawnedBerserk(NCreatureVisuals visuals)
    {
        if (!GodotObject.IsInstanceValid(visuals) || visuals.GetCurrentBody() is not AnimatedSprite2D body) return false;
        if (!ResourceLoader.Exists(GunvoltFrames)) return false;
        body.SpriteFrames = BerserkFrames(ResourceLoader.Load<SpriteFrames>(GunvoltFrames));
        body.FlipH = true;
        var offset = body.Offset;
        body.Offset = offset + new Vector2(0f, -10f);
        var bob = body.CreateTween().SetLoops();
        bob.TweenProperty(body, "offset:y", offset.Y - 14f, 0.8f).SetTrans(Tween.TransitionType.Sine);
        bob.TweenProperty(body, "offset:y", offset.Y - 10f, 0.8f).SetTrans(Tween.TransitionType.Sine);
        body.Play("idle");
        visuals.SetMeta(SpawnedBerserkMeta, true);
        return true;
    }

    internal const string SpawnedBerserkMeta = "gvc_finale_berserk";

    private static SpriteFrames? _berserkFrames;

    /// <summary>Every animation of Gunvolt's frames, as his single berserk frame (Fateful Reincarnation).</summary>
    private static SpriteFrames BerserkFrames(SpriteFrames gunvolt)
    {
        if (_berserkFrames != null) return _berserkFrames;
        var frames = new SpriteFrames();
        if (frames.HasAnimation("default")) frames.RemoveAnimation("default");
        var texture = GvcUi.LoadTexture(Image("sprites", "gunvolt_berserk.png"));
        foreach (var name in gunvolt.GetAnimationNames())
        {
            frames.AddAnimation(name);
            frames.SetAnimationLoop(name, gunvolt.GetAnimationLoop(name));
            frames.SetAnimationSpeed(name, gunvolt.GetAnimationSpeed(name));
            var count = Math.Max(1, gunvolt.GetFrameCount(name));
            for (var i = 0; i < count; i++)
            {
                if (texture != null) frames.AddFrame(name, texture);
            }
        }
        return _berserkFrames = frames;
    }

    /// <summary>A looping "idle" animation from a vertical strip of frames.</summary>
    internal static SpriteFrames MakeStripFrames(string path, int width, int height, int count, float fps)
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
