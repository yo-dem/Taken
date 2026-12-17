using Godot;
using Taken.Cat;

namespace Taken.Viewer;

/// <summary>
/// Sliders for the kitten's face, on the right of the viewer: every change rebuilds the head at once
/// and is saved to cat_face.json. Tab hides or shows the panel.
/// </summary>
public partial class FacePanel : PanelContainer
{
    private readonly PaperCat _cat;
    private readonly System.Collections.Generic.List<(HSlider Slider, Face.Setting Setting)> _sliders = [];
    private bool _loading;

    public FacePanel(PaperCat cat) => _cat = cat;

    public FacePanel() : this(null!) { }

    public override void _Ready()
    {
        AnchorLeft = 1f;
        AnchorRight = 1f;
        AnchorTop = 0f;
        AnchorBottom = 1f;
        OffsetLeft = -330f;
        OffsetRight = -10f;
        OffsetTop = 10f;
        OffsetBottom = -50f;
        SelfModulate = new Color(1f, 1f, 1f, 0.85f);

        var scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        AddChild(scroll);
        var list = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        scroll.AddChild(list);

        list.AddChild(Text("Viso del gattino  (Tab nasconde, H testa/intero)", 14));
        foreach (var setting in Face.Settings)
        {
            var label = Text("", 13);
            var slider = new HSlider
            {
                MinValue = setting.Min,
                MaxValue = setting.Max,
                Step = 0.01,
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
                FocusMode = FocusModeEnum.None,
            };
            slider.ValueChanged += value =>
            {
                label.Text = $"{setting.Label}: {value:0.00}";
                if (_loading) return;
                _cat.Face[setting.Key] = (float)value;
                _cat.RebuildHead();
                _cat.Face.Save();
            };
            list.AddChild(label);
            list.AddChild(slider);
            _sliders.Add((slider, setting));
        }

        var reset = new Button { Text = "Valori iniziali", FocusMode = FocusModeEnum.None };
        reset.Pressed += () =>
        {
            _cat.Face.Reset();
            _cat.RebuildHead();
            _cat.Face.Save();
            Refresh();
        };
        list.AddChild(reset);
        list.AddChild(Text("Salvato da solo in cat_face.json", 12));
        Refresh();
    }

    private void Refresh()
    {
        _loading = true;
        foreach (var (slider, setting) in _sliders)
        {
            slider.Value = _cat.Face[setting.Key];
            slider.EmitSignal(Godot.Range.SignalName.ValueChanged, slider.Value);
        }
        _loading = false;
    }

    private static Label Text(string text, int size)
    {
        var label = new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        label.AddThemeFontSizeOverride("font_size", size);
        return label;
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Tab })
            Visible = !Visible;
    }
}
