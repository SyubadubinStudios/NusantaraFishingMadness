using System.Numerics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using NusantaraFishing.Core;

namespace NusantaraFishing.Client;

/// <summary>
/// Touch-first layout for phones and tablets: a full-width 3D view, a slide-in panel for the
/// menu pages, a virtual stick for sailing and walking, and hold-to-reel action buttons.
/// </summary>
public sealed partial class GameView
{
    private const double StickRadius = 70;
    private Vector2 touchMove;
    private bool touchReel;
    private IPointer? stickPointer;
    private Border? stickKnob;
    private Border? sidePanel;
    private Button? touchCast;

    private void BuildTouchLayout(Grid root, Control header, Control footer, Grid body, Border side, Grid viewArea,
        Border titleCard, Border hintCard, Border statusCard)
    {
        FontFamily = FontFamily.Default;
        // Header and footer give their height to the 3D view; credits remain on the loading and Tentang pages.
        root.RowDefinitions = new RowDefinitions("0,52,*,0");
        header.IsVisible = footer.IsVisible = false;
        body.Margin = new Thickness(8, 0, 8, 8);
        // The panel column collapses with the panel, so the 3D view uses the full width.
        body.ColumnDefinitions = new ColumnDefinitions("*,Auto");
        sidePanel = side;
        side.Width = 340;
        side.IsVisible = false;
        hintCard.IsVisible = false;
        titleCard.Width = double.NaN;
        titleCard.MaxWidth = 360;
        titleCard.Margin = new Thickness(10);
        location.FontSize = 20;
        statusCard.Margin = new Thickness(10);
        statusCard.Width = 260;
        statusCard.VerticalAlignment = VerticalAlignment.Top;

        var panelToggle = TouchButton("☰", 54, () => SetSidePanel(sidePanel?.IsVisible != true));
        panelToggle.HorizontalAlignment = HorizontalAlignment.Right;
        panelToggle.VerticalAlignment = VerticalAlignment.Top;
        panelToggle.Margin = new Thickness(0, 10, 280, 0);
        viewArea.Children.Add(panelToggle);

        viewArea.Children.Add(BuildStick());

        var actions = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("Auto,Auto,Auto"),
            RowDefinitions = new RowDefinitions("Auto,Auto,Auto"),
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(16)
        };
        void Place(Control control, int row, int column) { Grid.SetRow(control, row); Grid.SetColumn(control, column); actions.Children.Add(control); }
        Place(TouchButton("＋", 48, () => world?.AdjustCamera(Vector2.Zero, -4)), 0, 2);
        Place(TouchButton("－", 48, () => world?.AdjustCamera(Vector2.Zero, 4)), 1, 2);
        Place(TouchLabelButton("Kemampuan", () => vm.Execute("ability")), 0, 0);
        Place(TouchLabelButton("Lompat", () => vm.Execute("jump")), 0, 1);
        Place(TouchLabelButton("Naik / turun", () => vm.Execute("board")), 1, 0);
        touchCast = TouchLabelButton("Lempar kail  ↗", () => { }, true);
        touchCast.Width = 220; touchCast.Height = 76; touchCast.FontSize = 18;
        // Pressing casts when idle and reels while a fish is fighting; releasing stops reeling.
        touchCast.AddHandler(PointerPressedEvent, (_, e) =>
        {
            if (vm.Game.Phase == FishingPhase.Fighting) touchReel = true;
            else if (!vm.Game.Busy) vm.CastCommand.Execute(null);
            e.Handled = true;
        }, global::Avalonia.Interactivity.RoutingStrategies.Tunnel);
        touchCast.AddHandler(PointerReleasedEvent, (_, _) => touchReel = false, global::Avalonia.Interactivity.RoutingStrategies.Tunnel);
        touchCast.PointerCaptureLost += (_, _) => touchReel = false;
        Grid.SetColumnSpan(touchCast, 2);
        Place(touchCast, 2, 0);
        viewArea.Children.Add(actions);
    }

    private Control BuildStick()
    {
        stickKnob = new Border
        {
            Width = 64, Height = 64, CornerRadius = new CornerRadius(32),
            Background = Brush.Parse("#D0F1BB70"),
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            IsHitTestVisible = false
        };
        var pad = new Border
        {
            Width = StickRadius * 2 + 20, Height = StickRadius * 2 + 20, CornerRadius = new CornerRadius(StickRadius + 10),
            Background = Brush.Parse("#55102E3B"), BorderBrush = Brush.Parse("#80F4E3B4"), BorderThickness = new Thickness(2),
            HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(24), Child = stickKnob
        };
        void Track(PointerEventArgs e)
        {
            var point = e.GetPosition(pad) - new Point(pad.Bounds.Width / 2, pad.Bounds.Height / 2);
            var vector = new Vector2((float)(point.X / StickRadius), (float)(point.Y / StickRadius));
            if (vector.LengthSquared() > 1) vector = Vector2.Normalize(vector);
            touchMove = vector.Length() < .15f ? Vector2.Zero : vector;
            stickKnob.RenderTransform = new TranslateTransform(vector.X * StickRadius, vector.Y * StickRadius);
        }
        pad.PointerPressed += (_, e) => { stickPointer = e.Pointer; e.Pointer.Capture(pad); Track(e); e.Handled = true; };
        pad.PointerMoved += (_, e) => { if (e.Pointer == stickPointer) { Track(e); e.Handled = true; } };
        pad.PointerReleased += (_, e) => { if (e.Pointer == stickPointer) { ReleaseStick(); e.Handled = true; } };
        pad.PointerCaptureLost += (_, e) => { if (e.Pointer == stickPointer) ReleaseStick(); };
        return pad;
    }

    private void ReleaseStick()
    {
        stickPointer = null; touchMove = Vector2.Zero;
        if (stickKnob is not null) stickKnob.RenderTransform = null;
    }

    /// <summary>Immersive full screen: the system bars only appear on an edge swipe.</summary>
    private void EnterImmersiveMode()
    {
        if (TopLevel.GetTopLevel(this)?.InsetsManager is not { } insets) return;
        insets.DisplayEdgeToEdgePreference = true;
        insets.IsSystemBarVisible = false;
    }

    private void ReleaseTouchInput() { ReleaseStick(); touchReel = false; }

    private void SetSidePanel(bool visible)
    {
        if (sidePanel is not null) sidePanel.IsVisible = visible;
    }

    /// <summary>Opening a menu page on mobile slides the panel in; the expedition page keeps the view clear.</summary>
    private void OnMobilePageShown(string name) => SetSidePanel(name != "Ekspedisi");

    private void RefreshTouchControls()
    {
        if (touchCast is null) return;
        var game = vm.Game;
        touchCast.IsEnabled = game.Phase != FishingPhase.Waiting;
        touchCast.Content = Localization.T(game.Phase == FishingPhase.Fighting ? "Tahan untuk tarik" : game.Phase == FishingPhase.Waiting ? "Menunggu sambaran…" : "Lempar kail  ↗");
    }

    private static Button TouchButton(string glyph, double size, Action action)
    {
        var button = new Button
        {
            Content = glyph, Width = size, Height = size, FontSize = size * .42, Margin = new Thickness(5),
            CornerRadius = new CornerRadius(size / 2), Background = Brush.Parse("#D9102E3B"), Foreground = Brushes.White,
            HorizontalContentAlignment = HorizontalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center
        };
        button.Click += (_, _) => action();
        return button;
    }

    private static Button TouchLabelButton(string text, Action action, bool primary = false)
    {
        var button = Button(text, action, primary);
        button.MinWidth = 104; button.Height = 56; button.Margin = new Thickness(5);
        button.VerticalContentAlignment = VerticalAlignment.Center;
        if (!primary) button.Background = Brush.Parse("#D9193D49");
        return button;
    }
}
