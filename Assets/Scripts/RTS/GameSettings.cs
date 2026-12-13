using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.PostProcessing;
using UnityEngine.UI;

public static class GameSettings
{
    public static float Master = Get("master", 1f), Music = Get("music", 0.6f), Effects = Get("effects", 0.8f), CameraSpeed = Get("camSpeed", 1f);
    public static bool Shake = Get("shake", 1f) > 0.5f, Rain = Get("rain", 1f) > 0.5f, DamageNumbers = Get("dmgNumbers", 0f) > 0.5f;
    public static int Quality = (int)Get("quality", -1f);
    public static float BloomLevel = Get("bloom", 1f);
    public static bool PostFX = Get("postfx", 1f) > 0.5f;
    public static float NeonColours = Get("neon", 1f);
    public static bool ReduceFlashing = Get("calm", 0f) > 0.5f;
    public static int FogColor = (int)Get("fog", 1f);
    public static readonly (string name, Color color)[] FogColors =
    {
        ("VOID", new Color(0.02f, 0.01f, 0.05f)),
        ("PURPLE", new Color(0.2f, 0.07f, 0.34f)),
        ("PINK", new Color(0.38f, 0.05f, 0.25f)),
        ("TEAL", new Color(0.02f, 0.2f, 0.24f)),
        ("SMOKE", new Color(0.2f, 0.22f, 0.27f)),
    };
    public static Color Fog => FogColors[Mathf.Clamp(FogColor, 0, FogColors.Length - 1)].color;
    public static float FlashScale => ReduceFlashing ? 0.3f : 1f;
    public static bool ColorBlind = Get("cvd", 0f) > 0.5f;

    public static bool EdgeScroll = Get("edge", 1f) > 0.5f, InvertZoom = Get("invZoom", 0f) > 0.5f, ConfirmSell = Get("confirmSell", 1f) > 0.5f, ShowFps = Get("fps", 0f) > 0.5f;
    public static float ZoomSpeed = Get("zoom", 1f);
    public static readonly string[] HealthBarModes = { "ALWAYS", "DAMAGED", "SELECTED" };
    public static int HealthBars = (int)Get("hpBars", 1);
    public static readonly (string name, int fps)[] FrameLimits = { ("VSYNC", -1), ("30", 30), ("60", 60), ("120", 120), ("144", 144), ("UNLIMITED", 0) };
    public static int FrameLimit = (int)Get("frameLimit", 0);
    public static readonly int[] AutoSaveOptions = { 0, 2, 5, 10 };
    public static int AutoSave = (int)Get("autosave", 2);
    public static int AutoSaveMinutes => AutoSaveOptions[Mathf.Clamp(AutoSave, 0, AutoSaveOptions.Length - 1)];

    public static void ApplyFrameRate()
    {
        int fps = FrameLimits[Mathf.Clamp(FrameLimit, 0, FrameLimits.Length - 1)].fps;
        QualitySettings.vSyncCount = fps < 0 ? 1 : 0;
        Application.targetFrameRate = fps > 0 ? fps : -1;
    }
    static readonly Color[] NormalTeams = (Color[])TeamMember.TeamColors.Clone();
    static readonly Color[] SafeTeams =
    {
        new(0.34f, 0.71f, 0.91f), new(0.84f, 0.37f, 0f), new(0.94f, 0.89f, 0.26f), new(0.95f, 0.95f, 0.95f),
        new(0f, 0.62f, 0.45f), new(0.6f, 0.35f, 0.15f), new(0.8f, 0.47f, 0.65f), new(0.1f, 0.3f, 0.85f),
    };

    public static void ApplyTeamColors()
    {
        var src = ColorBlind ? SafeTeams : NormalTeams;
        for (int i = 0; i < TeamMember.TeamColors.Length && i < src.Length; i++) TeamMember.TeamColors[i] = src[i];
    }
    public static event System.Action Changed;

    static float Get(string key, float fallback) => PlayerPrefs.GetFloat("settings." + key, fallback);
    static void Set(string key, float v) => PlayerPrefs.SetFloat("settings." + key, v);

    public static void Save()
    {
        Set("master", Master); Set("music", Music); Set("effects", Effects); Set("camSpeed", CameraSpeed);
        Set("shake", Shake ? 1f : 0f); Set("quality", Quality);
        Set("rain", Rain ? 1f : 0f); Set("dmgNumbers", DamageNumbers ? 1f : 0f);
        Set("bloom", BloomLevel); Set("postfx", PostFX ? 1f : 0f); Set("neon", NeonColours); Set("calm", ReduceFlashing ? 1f : 0f); Set("fog", FogColor); Set("cvd", ColorBlind ? 1f : 0f);
        Set("edge", EdgeScroll ? 1f : 0f); Set("invZoom", InvertZoom ? 1f : 0f); Set("confirmSell", ConfirmSell ? 1f : 0f); Set("fps", ShowFps ? 1f : 0f);
        Set("zoom", ZoomSpeed); Set("hpBars", HealthBars); Set("frameLimit", FrameLimit); Set("autosave", AutoSave);
        PlayerPrefs.Save();
        Apply();
    }

    public static void Apply()
    {
        AudioListener.volume = Master;
        if (Quality >= 0 && Quality < QualitySettings.names.Length && QualitySettings.GetQualityLevel() != Quality) QualitySettings.SetQualityLevel(Quality, true);
        ApplyFrameRate();
        ApplyPostFX();
        ApplyTeamColors();
        Changed?.Invoke();
    }

    [RuntimeInitializeOnLoadMethod]
    static void HookScenes()
    {
        if (Screen.fullScreen) SetFullscreen(true);
        ApplyTeamColors();
        ApplyFrameRate();
        var counter = new GameObject("FpsCounter");
        Object.DontDestroyOnLoad(counter);
        counter.AddComponent<FpsCounter>();
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += (s, m) => ApplyPostFX();
    }

    public static void SetFullscreen(bool on)
    {
        var d = Screen.mainWindowDisplayInfo;
        if (on) Screen.SetResolution(d.width, d.height, FullScreenMode.FullScreenWindow);
        else Screen.SetResolution(d.width * 3 / 4, d.height * 3 / 4, FullScreenMode.Windowed);
    }

    public static void ApplyPostFX()
    {
        foreach (var layer in Object.FindObjectsByType<PostProcessLayer>(FindObjectsSortMode.None)) layer.enabled = PostFX;
        foreach (var vol in Object.FindObjectsByType<PostProcessVolume>(FindObjectsSortMode.None))
        {
            if (vol.sharedProfile == null) continue;
            if (vol.sharedProfile.TryGetSettings(out Bloom baseBloom) && vol.profile.TryGetSettings(out Bloom bloom))
            {
                bloom.active = BloomLevel > 0.01f;
                bloom.intensity.value = baseBloom.intensity.value * BloomLevel;
            }
            if (vol.sharedProfile.TryGetSettings(out ColorGrading baseGrade) && vol.profile.TryGetSettings(out ColorGrading grade))
            {
                float dim = 1f - NeonColours;
                grade.saturation.value = baseGrade.saturation.value - dim * 100f;
                grade.postExposure.value = baseGrade.postExposure.value - dim * 0.6f;
            }
        }
    }
}

public class SettingsPanel : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    public static readonly Color Back = new(0.01f, 0.01f, 0.03f, 0.92f), Box = new(0.02f, 0.03f, 0.07f, 0.95f), Cyan = new(0.44f, 1f, 1f);
    static Font cachedFont;
    static Font font => cachedFont != null ? cachedFont : cachedFont = HoloSkin.Font != null ? HoloSkin.Font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

    public static void Open(Component anyUI)
    {
        var canvas = anyUI.GetComponentInParent<Canvas>().rootCanvas;
        var root = new GameObject("Settings", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        root.SetParent(canvas.transform, false);
        Stretch(root);
        root.GetComponent<Image>().color = Back;
        HoloSkin.Layer(root, HoloSkin.LayerPopup);
        root.gameObject.AddComponent<SettingsPanel>().Build(root);
        IsOpen = true;
    }

    void OnDestroy() => IsOpen = false;

    void Update()
    {
        if (KeyRebinder.Open) return;
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Close();
    }

    void Close() { GameSettings.Save(); Destroy(gameObject); }

    void Build(RectTransform root)
    {
        var box = new GameObject("Box", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        box.SetParent(root, false);
        box.sizeDelta = new Vector2(1240f, 880f);
        HoloSkin.Modal(box);
        HoloSkin.Title(Label(box, "SETTINGS", new Vector2(0f, 395f), 34, TextAnchor.MiddleCenter, 1100f), 1160f);

        var split = new GameObject("Divider", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        split.transform.SetParent(box, false);
        split.rectTransform.anchoredPosition = new Vector2(0f, 10f);
        split.rectTransform.sizeDelta = new Vector2(2f, 650f);
        split.color = new Color(Cyan.r, Cyan.g, Cyan.b, 0.12f);
        split.raycastTarget = false;

        RectTransform Column(float x)
        {
            var c = new GameObject("Column", typeof(RectTransform)).GetComponent<RectTransform>();
            c.SetParent(box, false);
            c.anchoredPosition = new Vector2(x, 0f);
            return c;
        }
        string OnOff(bool on) => on ? "ON" : "OFF";

        var col = Column(-305f);
        float y = Top;
        Section(col, "AUDIO", ref y);
        Slider(col, "Master volume", ref y, 0f, 1f, GameSettings.Master, v => { GameSettings.Master = v; GameSettings.Apply(); }, v => $"{v:P0}");
        Slider(col, "Music", ref y, 0f, 1f, GameSettings.Music, v => { GameSettings.Music = v; GameSettings.Apply(); }, v => $"{v:P0}");
        Slider(col, "Effects", ref y, 0f, 1f, GameSettings.Effects, v => { GameSettings.Effects = v; Sfx.Play(Snd.Laser, 0.8f); }, v => $"{v:P0}");

        Section(col, "DISPLAY", ref y);
        string[] q = QualitySettings.names;
        Text postLabel = null;
        Cycle(col, "Graphics", ref y, () => q[QualitySettings.GetQualityLevel()].ToUpper(), () =>
        {
            GameSettings.Quality = (QualitySettings.GetQualityLevel() + 1) % q.Length;
            GameSettings.PostFX = GameSettings.Quality > 1;
            GameSettings.Apply();
            postLabel.text = OnOff(GameSettings.PostFX);
            HoloSkin.SetOn(postLabel.GetComponentInParent<Button>(), GameSettings.PostFX);
        });
        Cycle(col, "Fullscreen", ref y, () => OnOff(Screen.fullScreen), () => GameSettings.SetFullscreen(!Screen.fullScreen));
        Cycle(col, "Frame rate", ref y, () => GameSettings.FrameLimits[Mathf.Clamp(GameSettings.FrameLimit, 0, GameSettings.FrameLimits.Length - 1)].name, () =>
        {
            GameSettings.FrameLimit = (GameSettings.FrameLimit + 1) % GameSettings.FrameLimits.Length;
            GameSettings.ApplyFrameRate();
        });
        Cycle(col, "Show FPS", ref y, () => OnOff(GameSettings.ShowFps), () => GameSettings.ShowFps = !GameSettings.ShowFps);
        postLabel = Cycle(col, "Post effects", ref y, () => OnOff(GameSettings.PostFX), () => { GameSettings.PostFX = !GameSettings.PostFX; GameSettings.ApplyPostFX(); });
        Slider(col, "Bloom (neon glow)", ref y, 0f, 1.5f, GameSettings.BloomLevel, v => { GameSettings.BloomLevel = v; GameSettings.ApplyPostFX(); }, v => v < 0.01f ? "OFF" : $"{v:P0}");
        Slider(col, "Neon colours", ref y, 0.3f, 1f, GameSettings.NeonColours, v => { GameSettings.NeonColours = v; GameSettings.ApplyPostFX(); }, v => $"{v:P0}");
        Cycle(col, "Rain", ref y, () => OnOff(GameSettings.Rain), () => GameSettings.Rain = !GameSettings.Rain);
        Cycle(col, "Screen shake", ref y, () => OnOff(GameSettings.Shake), () => GameSettings.Shake = !GameSettings.Shake);

        col = Column(305f);
        y = Top;
        Section(col, "CAMERA & CONTROLS", ref y);
        Slider(col, "Camera speed", ref y, 0.5f, 2f, GameSettings.CameraSpeed, v => GameSettings.CameraSpeed = v, v => $"{v:0.0}x");
        Slider(col, "Zoom speed", ref y, 0.5f, 2f, GameSettings.ZoomSpeed, v => GameSettings.ZoomSpeed = v, v => $"{v:0.0}x");
        Cycle(col, "Invert zoom", ref y, () => OnOff(GameSettings.InvertZoom), () => GameSettings.InvertZoom = !GameSettings.InvertZoom);
        Cycle(col, "Edge scrolling", ref y, () => OnOff(GameSettings.EdgeScroll), () => GameSettings.EdgeScroll = !GameSettings.EdgeScroll);
        int[] cursorPx = { 0, 32, 48, 64 };
        string[] cursorNames = { "AUTO", "SMALL", "MEDIUM", "LARGE" };
        int CursorIndex() => Mathf.Max(0, System.Array.IndexOf(cursorPx, PlayerPrefs.GetInt(CursorManager.PrefKey, 0)));
        Cycle(col, "Cursor size", ref y, () => cursorNames[CursorIndex()],
            () => CursorManager.SetSizePreference(cursorPx[(CursorIndex() + 1) % cursorPx.Length]));

        Section(col, "GAMEPLAY", ref y);
        Cycle(col, "Health bars", ref y, () => GameSettings.HealthBarModes[Mathf.Clamp(GameSettings.HealthBars, 0, GameSettings.HealthBarModes.Length - 1)],
            () => GameSettings.HealthBars = (GameSettings.HealthBars + 1) % GameSettings.HealthBarModes.Length);
        Cycle(col, "Damage numbers", ref y, () => OnOff(GameSettings.DamageNumbers), () => GameSettings.DamageNumbers = !GameSettings.DamageNumbers);
        Cycle(col, "Confirm before selling", ref y, () => OnOff(GameSettings.ConfirmSell), () => GameSettings.ConfirmSell = !GameSettings.ConfirmSell);
        Cycle(col, "Autosave (offline)", ref y, () => GameSettings.AutoSaveMinutes == 0 ? "OFF" : $"EVERY {GameSettings.AutoSaveMinutes} MIN",
            () => GameSettings.AutoSave = (GameSettings.AutoSave + 1) % GameSettings.AutoSaveOptions.Length);

        Section(col, "ACCESSIBILITY", ref y);
        Cycle(col, "Reduce flashing", ref y, () => OnOff(GameSettings.ReduceFlashing), () => GameSettings.ReduceFlashing = !GameSettings.ReduceFlashing);
        Cycle(col, "Colourblind teams", ref y, () => OnOff(GameSettings.ColorBlind), () =>
        {
            GameSettings.ColorBlind = !GameSettings.ColorBlind;
            GameSettings.ApplyTeamColors();
            foreach (var h in Health.All)
            {
                if (h == null) continue;
                TeamLook.Apply(h.gameObject, h.team);
                if (h.TryGetComponent(out UnitMarker m)) m.Recolor();
            }
        });
        Cycle(col, "Fog of war colour", ref y, () => GameSettings.FogColors[Mathf.Clamp(GameSettings.FogColor, 0, GameSettings.FogColors.Length - 1)].name,
            () => GameSettings.FogColor = (GameSettings.FogColor + 1) % GameSettings.FogColors.Length);

        var back = Button(box, "BACK", new Vector2(-230f, -385f), new Vector2(210f, 56f));
        back.onClick.AddListener(Close);
        Button(box, "CONTROLS", new Vector2(0f, -385f), new Vector2(210f, 56f)).onClick.AddListener(() => KeyRebinder.Show(root));
        Button(box, "CREDITS", new Vector2(230f, -385f), new Vector2(210f, 56f)).onClick.AddListener(() => ShowCredits(root));
    }

    static void ShowCredits(RectTransform root)
    {
        var cover = new GameObject("Credits", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        cover.SetParent(root, false);
        Stretch(cover);
        cover.GetComponent<Image>().color = new Color(0f, 0f, 0.01f, 0.97f);
        var box = new GameObject("Box", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        box.SetParent(cover, false);
        box.sizeDelta = new Vector2(760f, 1000f);
        HoloSkin.Modal(box);
        HoloSkin.Title(Label(box, "CREDITS", new Vector2(0f, 455f), 34, TextAnchor.MiddleCenter, 700f), 680f);
        Label(box, "MUSIC", new Vector2(0f, 395f), 24, TextAnchor.MiddleCenter, 700f).color = Cyan;
        var lines = new System.Text.StringBuilder();
        foreach (var title in Sfx.Credits)
            lines.Append($"{title} Kevin MacLeod (incompetech.com)\nLicensed under Creative Commons: By Attribution 4.0\nhttps://creativecommons.org/licenses/by/4.0/\n\n");
        var text = Label(box, lines.ToString().TrimEnd(), new Vector2(0f, -20f), 19, TextAnchor.UpperCenter, 700f);
        text.rectTransform.sizeDelta = new Vector2(700f, 760f);
        Button(box, "CLOSE", new Vector2(0f, -450f), new Vector2(300f, 56f)).onClick.AddListener(() => Destroy(cover.gameObject));
    }


    public static Text Label(Transform parent, string text, Vector2 pos, int size, TextAnchor align, float width)
    {
        var t = new GameObject("Label", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        t.transform.SetParent(parent, false);
        t.rectTransform.anchoredPosition = pos;
        t.rectTransform.sizeDelta = new Vector2(width, 44f);
        t.font = font; t.fontSize = size; t.alignment = align; t.color = HoloUI.Text; t.text = text;
        t.raycastTarget = false;
        return t;
    }

    static void Slider(Transform box, string name, ref float y, float min, float max, float value, System.Action<float> set, System.Func<float, string> show)
    {
        RowLabel(box, name, y);
        var readout = Label(box, show(value), new Vector2(ControlRight - 36f, y), 20, TextAnchor.MiddleRight, 72f);
        var s = DefaultControls.CreateSlider(new DefaultControls.Resources()).GetComponent<Slider>();
        s.transform.SetParent(box, false);
        var rt = (RectTransform)s.transform;
        rt.anchoredPosition = new Vector2(ControlLeft + 92f, y);
        rt.sizeDelta = new Vector2(172f, 20f);
        HoloUI.StyleSlider(s);
        foreach (var part in new[] { "Background", "Fill Area" })
        {
            var pr = (RectTransform)s.transform.Find(part);
            pr.anchorMin = new Vector2(0f, 0.5f); pr.anchorMax = new Vector2(1f, 0.5f);
            pr.sizeDelta = new Vector2(pr.sizeDelta.x, 6f);
        }
        s.fillRect.offsetMin = new Vector2(s.fillRect.offsetMin.x, 0f); s.fillRect.offsetMax = new Vector2(s.fillRect.offsetMax.x, 0f);
        s.handleRect.sizeDelta = new Vector2(20f, 0f);
        s.minValue = min; s.maxValue = max; s.value = value;
        s.onValueChanged.AddListener(v => { set(v); readout.text = show(v); });
        y -= RowStep;
    }

    const float RowStep = 46f, Top = 332f, LabelLeft = -275f, ControlLeft = 30f, ControlRight = 275f;

    static void RowLabel(Transform box, string name, float y)
    {
        var t = Label(box, name, new Vector2(LabelLeft + 150f, y), 21, TextAnchor.MiddleLeft, 300f);
        t.color = new Color(0.86f, 0.9f, 1f);
    }

    static void Section(Transform box, string title, ref float y)
    {
        if (y < Top) y -= 10f;
        var t = Label(box, title, new Vector2(0f, y), 17, TextAnchor.MiddleLeft, ControlRight - LabelLeft);
        t.font = HoloSkin.BoldFont != null ? HoloSkin.BoldFont : t.font;
        t.color = Cyan;
        var rule = new GameObject("Rule", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        rule.transform.SetParent(box, false);
        rule.rectTransform.anchoredPosition = new Vector2(0f, y - 17f);
        rule.rectTransform.sizeDelta = new Vector2(ControlRight - LabelLeft, 1f);
        rule.color = new Color(Cyan.r, Cyan.g, Cyan.b, 0.25f);
        rule.raycastTarget = false;
        y -= 44f;
    }

    public static Text Cycle(Transform box, string name, ref float y, System.Func<string> show, System.Action next)
    {
        RowLabel(box, name, y);
        var b = Button(box, show(), new Vector2((ControlLeft + ControlRight) / 2f, y), new Vector2(ControlRight - ControlLeft, 38f));
        HoloSkin.Button(b, HoloUI.ButtonStyle.Small);
        var text = b.GetComponentInChildren<Text>();
        text.fontSize = 19;
        HoloSkin.SetOn(b, text.text == "ON");
        b.onClick.AddListener(() => { next(); text.text = show(); HoloSkin.SetOn(b, text.text == "ON"); });
        y -= RowStep;
        return text;
    }

    public static Button Button(Transform parent, string text, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(text, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchoredPosition = pos; rt.sizeDelta = size;
        var t = Label(go.transform, text, Vector2.zero, 22, TextAnchor.MiddleCenter, size.x);
        t.rectTransform.sizeDelta = size;
        var b = go.GetComponent<Button>();
        HoloSkin.Button(b);
        return b;
    }

    public static void Stretch(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }
}

public class FpsCounter : MonoBehaviour
{
    float smoothed = 1f / 60f;
    GUIStyle style;

    void Update() => smoothed = Mathf.Lerp(smoothed, Time.unscaledDeltaTime, 0.05f);

    void OnGUI()
    {
        if (!GameSettings.ShowFps) return;
        style ??= new GUIStyle(GUI.skin.label) { fontSize = Mathf.Max(14, Screen.height / 60), fontStyle = FontStyle.Bold };
        int fps = Mathf.RoundToInt(1f / Mathf.Max(smoothed, 0.0001f));
        style.normal.textColor = fps >= 55 ? new Color(0.3f, 1f, 0.6f) : fps >= 30 ? new Color(1f, 0.9f, 0.3f) : new Color(1f, 0.35f, 0.4f);
        GUI.Label(new Rect(8f, 4f, 200f, 40f), fps + " FPS", style);
    }
}
