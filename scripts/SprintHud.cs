using Godot;

/// <summary>
/// Sprint stamina HUD for THE SILENT SURFACE.
/// Attach to a CanvasLayer or Control node that is a child of the Player.
/// Assign PlayerRef at startup (done by Player.tscn or Player._Ready).
/// </summary>
[GlobalClass]
public partial class SprintHud : CanvasLayer
{
    [Export] public NodePath PlayerPath { get; set; }

    private PlayerController _player;
    private ProgressBar      _bar;
    private Label            _label;
    private PanelContainer   _container;

    private const float ShowThreshold = 0.995f; // hide when stamina is effectively full

    public override void _Ready()
    {
        _player = GetNodeOrNull<PlayerController>(PlayerPath);

        // Build the HUD programmatically so no external .tscn dependency
        _container = new PanelContainer();
        _container.Name = "SprintContainer";
        _container.MouseFilter = Control.MouseFilterEnum.Ignore;
        _container.SetAnchorsPreset(Control.LayoutPreset.BottomLeft);
        _container.Position = new Vector2(16, -60);
        _container.CustomMinimumSize = new Vector2(180, 36);

        // Dark translucent background
        var style = new StyleBoxFlat();
        style.BgColor = new Color(0.05f, 0.05f, 0.05f, 0.72f);
        style.SetCornerRadiusAll(2);
        style.ContentMarginLeft   = 8;
        style.ContentMarginRight  = 8;
        style.ContentMarginTop    = 4;
        style.ContentMarginBottom = 4;
        _container.AddThemeStyleboxOverride("panel", style);

        var vbox = new VBoxContainer();
        vbox.MouseFilter = Control.MouseFilterEnum.Ignore;
        _container.AddChild(vbox);

        _label = new Label();
        _label.Text = "SPRINT";
        _label.HorizontalAlignment = HorizontalAlignment.Center;
        _label.AddThemeColorOverride("font_color", new Color(0.75f, 0.75f, 0.75f));
        _label.AddThemeFontSizeOverride("font_size", 10);
        _label.MouseFilter = Control.MouseFilterEnum.Ignore;
        vbox.AddChild(_label);

        _bar = new ProgressBar();
        _bar.MinValue = 0;
        _bar.MaxValue = 100;
        _bar.Value    = 100;
        _bar.ShowPercentage = false;
        _bar.CustomMinimumSize = new Vector2(164, 10);
        _bar.MouseFilter = Control.MouseFilterEnum.Ignore;

        // Style the bar
        var barBg = new StyleBoxFlat();
        barBg.BgColor = new Color(0.15f, 0.15f, 0.15f, 1f);
        _bar.AddThemeStyleboxOverride("background", barBg);

        var barFill = new StyleBoxFlat();
        barFill.BgColor = new Color(0.72f, 0.72f, 0.72f, 1f);
        _bar.AddThemeStyleboxOverride("fill", barFill);

        vbox.AddChild(_bar);
        AddChild(_container);

        _container.Hide();
    }

    public override void _Process(double delta)
    {
        if (_player == null)
        {
            _player = GetNodeOrNull<PlayerController>(PlayerPath);
            return;
        }

        float ratio = _player.Stamina / _player.MaxStamina;
        bool  full  = ratio >= ShowThreshold && !_player.IsSprinting;
        _container.Visible = !full;

        if (!full)
        {
            _bar.Value = ratio * 100.0;

            // Red warning at low stamina
            var barFill = new StyleBoxFlat();
            barFill.BgColor = ratio < 0.25f
                ? new Color(0.65f, 0.12f, 0.10f, 1f)
                : new Color(0.72f, 0.72f, 0.72f, 1f);
            _bar.AddThemeStyleboxOverride("fill", barFill);
        }
    }
}
