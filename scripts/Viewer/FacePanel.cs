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

        _list = list;
        _scroll = scroll;
        list.AddChild(Text("Tab nasconde il pannello, H testa/intero, P pavimento, M naso e bocca, F pelo", 12));
        _group = "trot";
        Section(list, "Trotto  (lo mostra mentre trotta)", s => s.Trot);
        Add(Reset("Valori iniziali del trotto", s => s.Trot));
        _group = "run";
        Section(list, "Corsa  (la mostra mentre corre)", s => s.Run);
        Add(Reset("Valori iniziali della corsa", s => s.Run));
        _group = "leap";
        Section(list, "Salto in corsa  (salta finché regoli)", s => s.Leap);
        Add(Reset("Valori iniziali del salto", s => s.Leap));
        _group = "lick";
        Section(list, "Si lecca  (continua finché regoli)", s => s.Lick);
        Add(Reset("Valori iniziali della leccata", s => s.Lick));
        _group = Sitting;
        Section(list, "Posa seduta", s => s.Pose);
        Add(Reset("Valori iniziali della posa", s => s.Pose));
        _group = Curled;
        Section(list, "Acciambellato  (lo mostra mentre dorme)", s => s.Curl);
        Add(Reset("Valori iniziali dell'acciambellato", s => s.Curl));
        _group = Jumping;
        Section(list, "Salto sui blocchi  (B: salta su, N: scende, sul posto finché regoli)", s => s.Jump);
        Add(Reset("Valori iniziali del salto sui blocchi", s => s.Jump));
        _group = Turning;
        Section(list, "Giravolta  (G: si gira, di corsa prima rallenta; si ripete finché regoli)", s => s.About);
        Add(Reset("Valori iniziali della giravolta", s => s.About));
        _group = Fur;
        Section(list, "Pelo  (F: solo questi; prova, sul ramo prova-pelo)", s => s.Fur);
        Add(Reset("Valori iniziali del pelo", s => s.Fur));
        _group = Muzzle;
        Section(list, "Naso e bocca  (M: solo questi)", s => s.Muzzle);
        Add(Reset("Valori iniziali di naso e bocca", s => s.Muzzle));
        _group = "face";
        Section(list, "Viso", s => !s.Pose && !s.Body && !s.Trot && !s.Lick && !s.Leap && !s.Run && !s.Curl && !s.Jump && !s.About && !s.Fur && !s.Muzzle);
        Section(list, "Corpo e zampe  (fine appena lasci il cursore)", s => s.Body);
        Add(Reset("Valori iniziali di viso e corpo", s => !s.Pose && !s.Trot && !s.Lick && !s.Leap && !s.Run && !s.Curl && !s.Jump && !s.About && !s.Fur));
        _group = "";
        list.AddChild(Text("Salvato da solo in cat_face.json", 12));
        Refresh();
        Only(StartOnly);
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

    /// <summary>A slider of the jump onto a block moved.</summary>
    public System.Action? JumpEdited;

    /// <summary>A slider of the about-turn moved.</summary>
    public System.Action? AboutEdited;

    /// <summary>Called when a slider of the leap moves, for the viewer to make the cat run and leap.</summary>
    public System.Action? LeapEdited;

    /// <summary>The group of the sitting pose's sliders, for <see cref="Only"/>.</summary>
    public const string Sitting = "pose";

    /// <summary>The group of the curled-up pose's sliders, for <see cref="Only"/>.</summary>
    public const string Curled = "curl";
    public const string Fur = "fur";

    /// <summary>The group of the nose and the mouth's shade, for <see cref="Only"/>.</summary>
    public const string Muzzle = "muzzle";

    /// <summary>The group shown alone when the panel opens (null: all).</summary>
    public string? StartOnly;

    /// <summary>The group of the jump onto blocks, for <see cref="Only"/>.</summary>
    public const string Jumping = "jump";

    /// <summary>The group of the about-turn, for <see cref="Only"/>.</summary>
    public const string Turning = "about";

    private VBoxContainer _list = null!;
    private ScrollContainer _scroll = null!;
    private string _group = "";
    private readonly System.Collections.Generic.List<(ColorPickerButton Picker, string Stem)> _pickers = [];
    private readonly System.Collections.Generic.List<(string Group, Control Item)> _items = [];

    /// <summary>Adds a control of the section being built, remembering its group.</summary>
    private void Add(Control item)
    {
        _list.AddChild(item);
        _items.Add((_group, item));
    }

    /// <summary>Shows only the sliders of one group (null: all of them), from the top.</summary>
    public void Only(string? group)
    {
        foreach (var (g, item) in _items) item.Visible = group is null || g == group;
        _scroll.ScrollVertical = 0;
    }

    private void Section(VBoxContainer list, string title, System.Func<Face.Setting, bool> belongs)
    {
        Add(new HSeparator());
        Add(Text(title, 15));
        foreach (var setting in Face.Settings)
        {
            if (!belongs(setting)) continue;
            if (setting.Colour)
            {
                // Three settings (…R, …G, …B), one colour picker.
                if (!setting.Key.EndsWith('R')) continue;
                string stem = setting.Key[..^1];
                var picker = new ColorPickerButton { Text = setting.Label, FocusMode = FocusModeEnum.None, EditAlpha = false, CustomMinimumSize = new Vector2(0f, 26f) };
                picker.ColorChanged += colour =>
                {
                    if (_loading) return;
                    (_cat.Face[stem + "R"], _cat.Face[stem + "G"], _cat.Face[stem + "B"]) = (colour.R, colour.G, colour.B);
                    _cat.Face.Save();
                    if (!setting.Fur) _cat.RebuildHead(); // drawn into the head (the nose)
                };
                Add(Text(setting.Label, 13));
                Add(picker);
                _pickers.Add((picker, stem));
                continue;
            }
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
                else if (setting.Jump) JumpEdited?.Invoke();
                else if (setting.About) AboutEdited?.Invoke();
                else if (setting.Fur) { if (setting.Whisker) _cat.RebuildHead(); } // the rest it reads every frame
                else if (setting.Body)
                {
                    _cat.RequestBody(preview: true); // coarse, at once, in the background
                    _bodyDue = 0.3f;                 // the fine one when the slider rests
                }
                else _cat.RebuildHead();
            };
            Add(label);
            Add(slider);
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
            else if (first.Jump) JumpEdited?.Invoke();
            else if (first.About) AboutEdited?.Invoke();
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
        foreach (var (picker, stem) in _pickers)
            picker.Color = new Color(_cat.Face[stem + "R"], _cat.Face[stem + "G"], _cat.Face[stem + "B"]);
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
