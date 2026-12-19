using Godot;
using Taken.Cat;

namespace Taken.Viewer;

/// <summary>
/// Sliders for the kitten's sitting pose, trot, face, body and legs, on the right of the viewer: every change shows at once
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

        list.AddChild(Text("Tab nasconde il pannello, H testa/intero, P pavimento", 12));
        Section(list, "Trotto  (lo mostra mentre trotta)", s => s.Trot);
        list.AddChild(Reset("Valori iniziali del trotto", s => s.Trot));
        Section(list, "Corsa  (la mostra mentre corre)", s => s.Run);
        list.AddChild(Reset("Valori iniziali della corsa", s => s.Run));
        Section(list, "Salto in corsa  (salta finché regoli)", s => s.Leap);
        list.AddChild(Reset("Valori iniziali del salto", s => s.Leap));
        Section(list, "Si lecca  (continua finché regoli)", s => s.Lick);
        list.AddChild(Reset("Valori iniziali della leccata", s => s.Lick));
        Section(list, "Posa seduta", s => s.Pose);
        list.AddChild(Reset("Valori iniziali della posa", s => s.Pose));
        Section(list, "Acciambellato  (lo mostra mentre dorme)", s => s.Curl);
        list.AddChild(Reset("Valori iniziali dell'acciambellato", s => s.Curl));
        Section(list, "Viso", s => !s.Pose && !s.Body && !s.Trot && !s.Lick && !s.Leap && !s.Run && !s.Curl);
        Section(list, "Corpo e zampe  (fine appena lasci il cursore)", s => s.Body);
        list.AddChild(Reset("Valori iniziali di viso e corpo", s => !s.Pose && !s.Trot && !s.Lick && !s.Leap && !s.Run && !s.Curl));
        list.AddChild(Text("Salvato da solo in cat_face.json", 12));
        Refresh();
    }

    /// <summary>Called when a slider of the sitting pose moves, for the viewer to show that pose.</summary>
    public System.Action? PoseEdited;

    /// <summary>A setting of the curled-up pose moved.</summary>
    public System.Action? CurlEdited;

    /// <summary>Called when a slider of the trot moves, for the viewer to make the cat trot.</summary>
    public System.Action? TrotEdited;

    /// <summary>Called when a slider of the run moves, for the viewer to make the cat run.</summary>
    public System.Action? RunEdited;

    /// <summary>Called when a slider of the lick moves, for the viewer to make the cat lick.</summary>
    public System.Action? LickEdited;

    /// <summary>Called when a slider of the leap moves, for the viewer to make the cat run and leap.</summary>
    public System.Action? LeapEdited;

    private void Section(VBoxContainer list, string title, System.Func<Face.Setting, bool> belongs)
    {
        list.AddChild(new HSeparator());
        list.AddChild(Text(title, 15));
        foreach (var setting in Face.Settings)
        {
            if (!belongs(setting)) continue;
            var label = Text("", 13);
            var slider = new HSlider
            {
                MinValue = setting.Min,
                MaxValue = setting.Max,
                Step = 0.01,
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
                FocusMode = FocusModeEnum.None,
                Scrollable = false, // the wheel scrolls the panel, never a slider passing under it
            };
            slider.ValueChanged += value =>
            {
                label.Text = $"{setting.Label}: {value:0.00}";
                if (_loading) return;
                _cat.Face[setting.Key] = (float)value;
                _cat.Face.Save();
                if (setting.Pose) PoseEdited?.Invoke();
                else if (setting.Curl) CurlEdited?.Invoke();
                else if (setting.Trot) TrotEdited?.Invoke(); // the cat reads it every frame
                else if (setting.Run) RunEdited?.Invoke();
                else if (setting.Lick) LickEdited?.Invoke();
                else if (setting.Leap) LeapEdited?.Invoke();
                else if (setting.Body)
                {
                    _cat.RequestBody(preview: true); // coarse, at once, in the background
                    _bodyDue = 0.3f;                 // the fine one when the slider rests
                }
                else _cat.RebuildHead();
            };
            list.AddChild(label);
            list.AddChild(slider);
            _sliders.Add((slider, setting));
        }
    }

    private Button Reset(string text, System.Func<Face.Setting, bool> which)
    {
        var reset = new Button { Text = text, FocusMode = FocusModeEnum.None };
        reset.Pressed += () =>
        {
            _cat.Face.Reset(which);
            var first = System.Array.Find(Face.Settings, s => which(s));
            if (first.Pose) PoseEdited?.Invoke();
            else if (first.Curl) CurlEdited?.Invoke();
            else if (first.Trot) TrotEdited?.Invoke();
            else if (first.Run) RunEdited?.Invoke();
            else if (first.Lick) LickEdited?.Invoke();
            else if (first.Leap) LeapEdited?.Invoke();
            else
            {
                _cat.RebuildHead();
                _cat.RequestBody(preview: false);
            }
            _cat.Face.Save();
            Refresh();
        };
        return reset;
    }

    private float _bodyDue = -1f;

    public override void _Process(double delta)
    {
        if (_bodyDue < 0f) return;
        _bodyDue -= (float)delta;
        if (_bodyDue < 0f) _cat.RequestBody(preview: false);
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
