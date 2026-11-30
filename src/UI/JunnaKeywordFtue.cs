using Godot;
using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.UI;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens.CardSelection;
using MegaCrit.Sts2.Core.Nodes.Screens.ScreenContext;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.TestSupport;
using ShoujoKagekiJunna.Combat;
using ShoujoKagekiJunna.Models;

namespace ShoujoKagekiJunna.UI;

/// <summary>Native-styled contextual FTUE modal for Junna's core keywords (Flying Arrow and Knowledge).</summary>
public partial class JunnaKeywordFtue : Control, IScreenContext
{
    public const string ArrowFtueId = "junna_arrow_ftue";
    public const string KnowledgeFtueId = "junna_knowledge_ftue";

    private const string PopupTexturePath = "res://images/ftue/ftue_popup.png";
    private const string PopupMaterialPath = "res://shaders/ftue_popup.tres";
    private const string ConfirmButtonScenePath = "res://scenes/ftue/ftue_confirm_button.tscn";
    private const string PointerArrowTexturePath = "res://images/ftue/ftue_pointer_arrow.png";
    private const string HeaderFontPath = "res://themes/kreon_bold_glyph_space_two.tres";
    private const string BodyRegularFontPath = "res://themes/kreon_regular_glyph_space_one.tres";
    private const string BodyBoldFontPath = "res://themes/kreon_bold_glyph_space_one.tres";

    private static readonly Vector2 PopupSize = new(640, 284);
    private static readonly Vector2 ArrowTextureSize = new(244, 204);
    private const float ArrowScale = 0.82f;
    private const float EdgeMargin = 36f;

    private string _ftueId = "";
    private string _titleKey = "";
    private string _descriptionKey = "";
    private CanvasItem? _highlightNode;
    private Control? _pointerTarget;
    private int _defaultZIndex;
    private bool _defaultZAsRelative;
    private bool _highlightApplied;

    private TextureRect _popup = null!;
    private MegaLabel _header = null!;
    private MegaRichTextLabel _description = null!;
    private NButton _confirmButton = null!;
    private TextureRect _arrow = null!;
    private Rect2 _lastTargetRect;

    public Control DefaultFocusedControl => this;

    public static JunnaKeywordFtue? Create(string ftueId, string titleKey, string descriptionKey,
        CanvasItem? highlightNode, Control? pointerTarget)
    {
        if (TestMode.IsOn) return null;
        return new JunnaKeywordFtue
        {
            Name = ftueId == ArrowFtueId ? "JunnaArrowFtue" : "JunnaKnowledgeFtue",
            _ftueId = ftueId,
            _titleKey = titleKey,
            _descriptionKey = descriptionKey,
            _highlightNode = highlightNode,
            _pointerTarget = pointerTarget ?? highlightNode as Control
        };
    }

    public override void _EnterTree()
    {
        FocusMode = FocusModeEnum.All;
        FocusNeighborBottom = GetPath();
        FocusNeighborTop = GetPath();
        FocusNeighborLeft = GetPath();
        FocusNeighborRight = GetPath();
        NHotkeyManager.Instance?.AddBlockingScreen(this);
        if (!string.IsNullOrEmpty(_ftueId))
            SaveManager.Instance.MarkFtueAsComplete(_ftueId);
    }

    public override void _ExitTree()
    {
        RestoreHighlight();
        NHotkeyManager.Instance?.RemoveBlockingScreen(this);
    }

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;

        _popup = new TextureRect
        {
            Name = "FtuePopup",
            Size = PopupSize,
            CustomMinimumSize = PopupSize,
            Texture = ResourceLoader.Load<Texture2D>(PopupTexturePath),
            Material = ResourceLoader.Load<Material>(PopupMaterialPath),
            ExpandMode = TextureRect.ExpandModeEnum.FitWidthProportional,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            ZIndex = 2
        };
        AddChild(_popup);

        _header = new MegaLabel
        {
            Name = "Header",
            VerticalAlignment = VerticalAlignment.Center,
            MaxFontSize = 26,
            MinFontSize = 16
        };
        _header.SetAnchorsPreset(LayoutPreset.TopWide);
        _header.OffsetLeft = 86;
        _header.OffsetTop = 22;
        _header.OffsetRight = -36;
        _header.OffsetBottom = 78;
        _header.AddThemeFontOverride("font", ResourceLoader.Load<Font>(HeaderFontPath));
        _header.AddThemeFontSizeOverride("font_size", 26);
        _header.AddThemeColorOverride("font_color", new Color(0.937255f, 0.784314f, 0.317647f, 1f));
        _header.AddThemeColorOverride("font_shadow_color", new Color(0f, 0f, 0f, 0.12549f));
        _header.AddThemeColorOverride("font_outline_color", new Color(0.22f, 0.192793f, 0.1034f, 1f));
        _header.AddThemeConstantOverride("shadow_offset_x", 5);
        _header.AddThemeConstantOverride("shadow_offset_y", 4);
        _header.AddThemeConstantOverride("outline_size", 12);
        _popup.AddChild(_header);
        _header.SetTextAutoSize(new LocString("ftues", _titleKey).GetFormattedText());

        var descriptionContainer = new MarginContainer
        {
            Name = "DescriptionContainer",
            MouseFilter = MouseFilterEnum.Ignore
        };
        descriptionContainer.SetAnchorsPreset(LayoutPreset.FullRect);
        descriptionContainer.OffsetLeft = 42;
        descriptionContainer.OffsetTop = 78;
        descriptionContainer.OffsetRight = -40;
        descriptionContainer.OffsetBottom = -66;
        descriptionContainer.AddThemeConstantOverride("margin_top", 6);
        _popup.AddChild(descriptionContainer);

        _description = new MegaRichTextLabel
        {
            Name = "Description",
            UniqueNameInOwner = true,
            ClipContents = false,
            BbcodeEnabled = true,
            ScrollActive = false,
            MaxFontSize = 22,
            MinFontSize = 14,
            MouseFilter = MouseFilterEnum.Ignore
        };
        _description.AddThemeFontOverride("normal_font", ResourceLoader.Load<Font>(BodyRegularFontPath));
        _description.AddThemeFontOverride("bold_font", ResourceLoader.Load<Font>(BodyBoldFontPath));
        _description.AddThemeFontSizeOverride("normal_font_size", 22);
        _description.AddThemeFontSizeOverride("bold_font_size", 22);
        _description.AddThemeFontSizeOverride("bold_italics_font_size", 22);
        _description.AddThemeFontSizeOverride("italics_font_size", 22);
        _description.AddThemeFontSizeOverride("mono_font_size", 22);
        _description.AddThemeColorOverride("default_color", new Color(1f, 0.964706f, 0.886275f, 1f));
        _description.AddThemeColorOverride("font_shadow_color", new Color(0f, 0f, 0f, 0.25098f));
        _description.AddThemeConstantOverride("line_separation", 2);
        _description.AddThemeConstantOverride("shadow_offset_x", 3);
        _description.AddThemeConstantOverride("shadow_offset_y", 2);
        _description.Text = new LocString("ftues", _descriptionKey).GetFormattedText();
        descriptionContainer.AddChild(_description);

        var confirmScene = ResourceLoader.Load<PackedScene>(ConfirmButtonScenePath);
        _confirmButton = confirmScene.Instantiate<NButton>();
        _confirmButton.Name = "FtueConfirmButton";
        _confirmButton.UniqueNameInOwner = true;
        _confirmButton.SetAnchorsPreset(LayoutPreset.CenterBottom);
        _confirmButton.OffsetLeft = -137.5f;
        _confirmButton.OffsetTop = -67f;
        _confirmButton.OffsetRight = 137.5f;
        _confirmButton.OffsetBottom = 8f;
        _confirmButton.Connect(NClickableControl.SignalName.Released, Callable.From<NButton>(OnConfirmPressed));
        _popup.AddChild(_confirmButton);

        _arrow = new TextureRect
        {
            Name = "Arrow",
            Size = ArrowTextureSize,
            Scale = Vector2.One * ArrowScale,
            Texture = ResourceLoader.Load<Texture2D>(PointerArrowTexturePath),
            MouseFilter = MouseFilterEnum.Ignore,
            ZIndex = 2
        };
        AddChild(_arrow);

        ApplyHighlight();
        UpdatePlacement();
        Resized += UpdatePlacement;
        Callable.From(UpdatePlacement).CallDeferred();
    }

    public override void _Process(double delta)
    {
        if (_pointerTarget == null || !IsInstanceValid(_pointerTarget) || !_pointerTarget.IsVisibleInTree()) return;
        var current = ResolveTargetRect(_pointerTarget);
        if (current.Position.DistanceTo(_lastTargetRect.Position) > 8f
            || current.Size.DistanceTo(_lastTargetRect.Size) > 8f)
            UpdatePlacement();
    }

    private void ApplyHighlight()
    {
        if (_highlightApplied || _highlightNode == null || !IsInstanceValid(_highlightNode)) return;
        _defaultZIndex = _highlightNode.ZIndex;
        _defaultZAsRelative = _highlightNode.ZAsRelative;
        // Ancestors like CombatSceneContainer use negative ZIndex (-10); use absolute Z=1 to rise above ModalContainer Backstop (Z=0).
        _highlightNode.ZAsRelative = false;
        _highlightNode.ZIndex = 1;
        _highlightApplied = true;
    }

    private void RestoreHighlight()
    {
        if (!_highlightApplied) return;
        _highlightApplied = false;
        if (_highlightNode != null && IsInstanceValid(_highlightNode))
        {
            _highlightNode.ZAsRelative = _defaultZAsRelative;
            _highlightNode.ZIndex = _defaultZIndex;
        }
    }

    private void UpdatePlacement()
    {
        if (!IsInsideTree() || !IsInstanceValid(_popup)) return;
        var viewport = GetViewportRect().Size;
        if (viewport.X <= 0 || viewport.Y <= 0) return;

        if (_pointerTarget == null || !IsInstanceValid(_pointerTarget) || !_pointerTarget.IsVisibleInTree())
        {
            _popup.Position = (viewport - PopupSize) * 0.5f;
            _arrow.Visible = false;
            return;
        }

        var targetRect = ResolveTargetRect(_pointerTarget);
        _lastTargetRect = targetRect;
        var targetCenter = targetRect.GetCenter();
        var maxPos = new Vector2(
            Math.Max(EdgeMargin, viewport.X - PopupSize.X - EdgeMargin),
            Math.Max(EdgeMargin, viewport.Y - PopupSize.Y - 88f));
        var minPos = new Vector2(EdgeMargin, EdgeMargin + 36f);

        var arrowSize = ArrowTextureSize * ArrowScale;
        const float arrowPad = 12f;
        const float sideGap = 170f;
        const float vertGap = 140f;

        Vector2[] belowCandidates =
        [
            new(targetCenter.X - PopupSize.X * 0.5f - 140f, targetRect.End.Y + vertGap),
            new(targetCenter.X - PopupSize.X * 0.5f + 140f, targetRect.End.Y + vertGap)
        ];
        Vector2[] sideCandidates =
        [
            new(targetRect.End.X + sideGap, targetCenter.Y - PopupSize.Y * 0.25f),
            new(targetRect.Position.X - PopupSize.X - sideGap, targetCenter.Y - PopupSize.Y * 0.25f)
        ];
        Vector2[] aboveCandidates =
        [
            new(targetCenter.X - PopupSize.X * 0.5f - 140f, targetRect.Position.Y - PopupSize.Y - vertGap),
            new(targetCenter.X - PopupSize.X * 0.5f + 140f, targetRect.Position.Y - PopupSize.Y - vertGap)
        ];
        Vector2[] cornerFallbacks =
        [
            new(viewport.X - PopupSize.X - 96f, viewport.Y - PopupSize.Y - 72f),
            new(96f, viewport.Y - PopupSize.Y - 72f)
        ];

        Vector2[] candidates = targetCenter.Y < viewport.Y * 0.35f
            ? [..belowCandidates, ..sideCandidates, ..cornerFallbacks]
            : targetCenter.Y > viewport.Y * 0.72f
                ? [..aboveCandidates, ..sideCandidates, ..cornerFallbacks]
                : [..sideCandidates, ..belowCandidates, ..aboveCandidates, ..cornerFallbacks];

        var protectedRect = targetRect.Grow(28f);
        var bestPos = (viewport - PopupSize) * 0.5f;
        float bestScore = float.PositiveInfinity;
        var screenCenter = viewport * 0.5f;
        for (int i = 0; i < candidates.Length; i++)
        {
            var clamped = candidates[i].Clamp(minPos, maxPos);
            var rect = new Rect2(clamped, PopupSize);
            var overlap = rect.Intersection(protectedRect);
            float overlapArea = overlap.Size.X * overlap.Size.Y;
            float clampPenalty = clamped.DistanceTo(candidates[i]) * 2f;
            float centerBias = rect.GetCenter().DistanceTo(screenCenter) * 0.10f;
            float orderBias = i * 16f;
            float score = overlapArea * 60f + clampPenalty + centerBias + orderBias;
            if (score < bestScore)
            {
                bestScore = score;
                bestPos = clamped;
            }
        }

        _popup.Position = bestPos;
        var popupRect = new Rect2(bestPos, PopupSize);
        var popupCenter = popupRect.GetCenter();

        // Native ftue_pointer_arrow.png points down-left by default:
        // flip_h mirrors horizontally (points right), flip_v mirrors vertically (points up).
        bool targetIsRight = targetCenter.X >= popupCenter.X;
        bool targetIsAbove = targetCenter.Y <= popupCenter.Y;
        _arrow.FlipH = targetIsRight;
        _arrow.FlipV = targetIsAbove;

        // Place the exact arrowhead tip right outside the target edge facing the popup.
        bool mostlySideBySide = Math.Abs(targetCenter.X - popupCenter.X) > Math.Abs(targetCenter.Y - popupCenter.Y) * 0.85f;
        Vector2 desiredTip;
        if (mostlySideBySide)
        {
            float tipX = targetIsRight ? targetRect.Position.X - arrowPad : targetRect.End.X + arrowPad;
            float tipY = targetIsAbove
                ? Mathf.Lerp(targetRect.Position.Y, targetCenter.Y, 0.4f)
                : Mathf.Lerp(targetCenter.Y, targetRect.End.Y, 0.4f);
            desiredTip = new Vector2(tipX, tipY);
        }
        else
        {
            float tipX = targetIsRight
                ? Mathf.Lerp(targetRect.Position.X, targetCenter.X, 0.5f)
                : Mathf.Lerp(targetCenter.X, targetRect.End.X, 0.5f);
            float tipY = targetIsAbove ? targetRect.End.Y + arrowPad : targetRect.Position.Y - arrowPad;
            desiredTip = new Vector2(tipX, tipY);
        }

        // Exact tip UV inside ftue_pointer_arrow.png under current flip flags.
        var tipOffset = new Vector2(
            targetIsRight ? arrowSize.X * 0.92f : arrowSize.X * 0.08f,
            targetIsAbove ? arrowSize.Y * 0.08f : arrowSize.Y * 0.92f);
        var arrowPos = (desiredTip - tipOffset).Clamp(
            new Vector2(8f, 8f),
            (viewport - arrowSize - new Vector2(8f, 8f)).Max(new Vector2(8f, 8f)));

        _arrow.Position = arrowPos;
        _arrow.Visible = true;
    }

    private Rect2 ResolveTargetRect(Control target)
    {
        Control boundsNode = target;
        if (target is NCardHolder { CardNode: { } cardNode } && IsInstanceValid(cardNode))
        {
            var frame = cardNode.GetNodeOrNull<Control>("%Frame");
            if (frame != null && IsInstanceValid(frame) && frame.Size.X > 1f && frame.Size.Y > 1f)
                boundsNode = frame;
        }
        return ToLocalRect(boundsNode);
    }

    private Rect2 ToLocalRect(Control node)
    {
        var inv = GetGlobalTransformWithCanvas().AffineInverse();
        var xf = node.GetGlobalTransformWithCanvas();
        var p0 = inv * (xf * Vector2.Zero);
        var p1 = inv * (xf * new Vector2(node.Size.X, 0));
        var p2 = inv * (xf * node.Size);
        var p3 = inv * (xf * new Vector2(0, node.Size.Y));
        float minX = Math.Min(Math.Min(p0.X, p1.X), Math.Min(p2.X, p3.X));
        float maxX = Math.Max(Math.Max(p0.X, p1.X), Math.Max(p2.X, p3.X));
        float minY = Math.Min(Math.Min(p0.Y, p1.Y), Math.Min(p2.Y, p3.Y));
        float maxY = Math.Max(Math.Max(p0.Y, p1.Y), Math.Max(p2.Y, p3.Y));
        return new Rect2(minX, minY, maxX - minX, maxY - minY);
    }

    private void OnConfirmPressed(NButton _) => CloseFtue();

    public void CloseFtue()
    {
        RestoreHighlight();
        if (NModalContainer.Instance?.OpenModal == this)
            NModalContainer.Instance.Clear();
        this.QueueFreeSafely();
    }
}

/// <summary>Coordinates first-time trigger checks for Flying Arrow and Knowledge tutorials.</summary>
internal static class JunnaKeywordTutorials
{
    private static bool _waitingForKnowledgeSlot;

    internal static bool NeedsArrowFtue =>
        !TestMode.IsOn && !SaveManager.Instance.SeenFtue(JunnaKeywordFtue.ArrowFtueId);

    internal static bool NeedsKnowledgeFtue =>
        !TestMode.IsOn && !SaveManager.Instance.SeenFtue(JunnaKeywordFtue.KnowledgeFtueId);

    internal static void TryShowArrow(ArrowHud hud, Control arrowFrame)
    {
        if (!NeedsArrowFtue || NModalContainer.Instance is not { OpenModal: null } modal) return;
        if (!GodotObject.IsInstanceValid(hud) || !GodotObject.IsInstanceValid(arrowFrame) || !arrowFrame.IsVisibleInTree())
            return;
        NHoverTipSet.Clear();
        var ftue = JunnaKeywordFtue.Create(
            JunnaKeywordFtue.ArrowFtueId,
            "JUNNA_ARROW_FTUE_TITLE",
            "JUNNA_ARROW_FTUE_DESCRIPTION",
            hud,
            arrowFrame);
        if (ftue != null) modal.Add(ftue);
    }

    internal static void ScheduleKnowledgeCheck(Control host, Func<Control?> findTarget, float initialDelaySeconds = 0f)
    {
        if (!NeedsKnowledgeFtue || _waitingForKnowledgeSlot) return;
        _waitingForKnowledgeSlot = true;
        TaskHelper.RunSafely(WaitAndShowKnowledgeAsync(host, findTarget, initialDelaySeconds));
    }

    internal static void TryShowKnowledgeInHand(Player player)
    {
        if (!NeedsKnowledgeFtue || !LocalContext.IsMe(player)) return;
        var room = NCombatRoom.Instance;
        if (room == null || !GodotObject.IsInstanceValid(room)) return;
        if (!player.PlayerCombatState!.Hand.Cards.Any(CardCatalog.IsKnowledge)) return;
        ScheduleKnowledgeCheck(room, () => FindKnowledgeHandHolder(room), initialDelaySeconds: 0.4f);
    }

    private static async Task WaitAndShowKnowledgeAsync(Control host, Func<Control?> findTarget, float initialDelaySeconds)
    {
        try
        {
            var tree = host.GetTree();
            if (tree == null) return;

            if (initialDelaySeconds > 0f)
                await WaitSecondsAsync(tree, initialDelaySeconds);
            else
                await WaitFrameAsync(tree);

            // If another modal (e.g., NPowerCardFtue or NMerchantFtue) opened first on the same screen,
            // wait cleanly until it closes so we never collide or drop the Knowledge tutorial.
            for (int attempts = 0; attempts < 600; attempts++)
            {
                if (!NeedsKnowledgeFtue || !GodotObject.IsInstanceValid(host) || !host.IsVisibleInTree())
                    return;

                var modal = NModalContainer.Instance;
                if (modal == null) return;

                if (modal.OpenModal == null)
                {
                    var target = findTarget();
                    if (target == null || !GodotObject.IsInstanceValid(target) || !target.IsVisibleInTree())
                        return;

                    NHoverTipSet.Clear();
                    var ftue = JunnaKeywordFtue.Create(
                        JunnaKeywordFtue.KnowledgeFtueId,
                        "JUNNA_KNOWLEDGE_FTUE_TITLE",
                        "JUNNA_KNOWLEDGE_FTUE_DESCRIPTION",
                        target,
                        target);
                    if (ftue != null) modal.Add(ftue);
                    return;
                }

                await WaitSecondsAsync(tree, 0.1f);
            }
        }
        finally
        {
            _waitingForKnowledgeSlot = false;
        }
    }

    private static async Task WaitFrameAsync(SceneTree tree)
    {
        await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
    }

    private static async Task WaitSecondsAsync(SceneTree tree, float seconds)
    {
        var timer = tree.CreateTimer(seconds);
        await tree.ToSignal(timer, SceneTreeTimer.SignalName.Timeout);
    }

    internal static Control? FindKnowledgeHolder(Control? cardRow)
    {
        if (cardRow == null || !GodotObject.IsInstanceValid(cardRow)) return null;
        return cardRow.GetChildren()
            .OfType<NGridCardHolder>()
            .FirstOrDefault(holder => holder.CardModel != null && CardCatalog.IsKnowledge(holder.CardModel));
    }

    internal static Control? FindKnowledgeMerchantSlot(NMerchantInventory inventory)
    {
        if (!GodotObject.IsInstanceValid(inventory)) return null;
        foreach (var slot in inventory.GetAllSlots().OfType<NMerchantCard>())
        {
            if (slot.Entry is not { IsStocked: true }) continue;
            var card = FindFirstCard(slot);
            if (card?.Model != null && CardCatalog.IsKnowledge(card.Model))
                return slot;
        }
        return null;
    }

    private static Control? FindKnowledgeHandHolder(NCombatRoom room)
    {
        if (!GodotObject.IsInstanceValid(room) || !CombatManager.Instance.IsInProgress) return null;
        foreach (var holder in room.Ui.Hand.ActiveHolders)
        {
            if (holder.CardNode is { Visibility: ModelVisibility.Visible, Model: { } card }
                && card.Pile?.Type == PileType.Hand
                && CardCatalog.IsKnowledge(card))
                return holder;
        }
        return null;
    }

    private static NCard? FindFirstCard(Node node)
    {
        foreach (var child in node.GetChildren())
        {
            if (child is NCard card) return card;
            var nested = FindFirstCard(child);
            if (nested != null) return nested;
        }
        return null;
    }
}

[HarmonyPatch(typeof(NCardRewardSelectionScreen), nameof(NCardRewardSelectionScreen.AfterOverlayOpened))]
internal static class KnowledgeRewardFtuePatch
{
    private static void Postfix(NCardRewardSelectionScreen __instance)
    {
        JunnaKeywordTutorials.ScheduleKnowledgeCheck(
            __instance,
            () => JunnaKeywordTutorials.FindKnowledgeHolder(__instance.GetNodeOrNull<Control>("UI/CardRow")),
            initialDelaySeconds: 0.45f);
    }
}

[HarmonyPatch(typeof(NChooseACardSelectionScreen), nameof(NChooseACardSelectionScreen.AfterOverlayOpened))]
internal static class KnowledgeChooseCardFtuePatch
{
    private static void Postfix(NChooseACardSelectionScreen __instance)
    {
        JunnaKeywordTutorials.ScheduleKnowledgeCheck(
            __instance,
            () => JunnaKeywordTutorials.FindKnowledgeHolder(__instance.GetNodeOrNull<Control>("CardRow")),
            initialDelaySeconds: 0.55f);
    }
}

[HarmonyPatch(typeof(NMerchantInventory), nameof(NMerchantInventory.Open))]
internal static class KnowledgeMerchantFtuePatch
{
    private static void Postfix(NMerchantInventory __instance)
    {
        JunnaKeywordTutorials.ScheduleKnowledgeCheck(
            __instance,
            () => JunnaKeywordTutorials.FindKnowledgeMerchantSlot(__instance),
            initialDelaySeconds: 0.25f);
    }
}
