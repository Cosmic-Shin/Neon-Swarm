using UnityEngine;
using UnityEngine.InputSystem;

public class CameraPan : MonoBehaviour
{
    [SerializeField] float speed = 60f;
    [SerializeField] float edgeSize = 12f;
    public static Vector2 EdgeDir { get; private set; }
    [SerializeField] float zoomStep = 4f;
    [SerializeField] float minHeight = 25f;
    [SerializeField] float maxHeight = 70f;
    bool mouseMoved;
    float half;
    Camera cam;

    static CameraPan instance;
    public static bool Frozen;

    void Awake()
    {
        instance = this;
        Frozen = false;
        half = GameMaps.Of(gameObject.scene).Half;
        if (!TryGetComponent(out cam)) cam = Camera.main;
        gameObject.AddComponent<Ambience>();
        gameObject.AddComponent<WorldFX>();
        gameObject.AddComponent<MapDressing>();
    }

    // Keeps the whole screen over the map: the top corners (the widest part of the tilted view) stay inside
    // the west/east edges, the bottom edge above the south edge and the top edge below the north edge.
    // Measures the real view, so it holds for any zoom, map size or aspect ratio.
    Vector3 Clamp(Vector3 p)
    {
        if (cam == null) return p;
        Vector3 old = transform.position;
        transform.position = p;
        Vector3 Ground(float vx, float vy)
        {
            var ray = cam.ViewportPointToRay(new Vector3(vx, vy, 0f));
            return ray.origin + ray.direction * (ray.direction.y < -0.01f ? -ray.origin.y / ray.direction.y : 1000f);
        }
        Vector3 left = Ground(0f, 1f), right = Ground(1f, 1f), bottom = Ground(0.5f, 0f), top = Ground(0.5f, 1f);
        transform.position = old;
        p.x += Fit(left.x, right.x);
        p.z += Fit(bottom.z, top.z);
        return p;
    }

    // shift needed to bring [lo, hi] inside [-half, half]; centred when the view is wider than the map
    float Fit(float lo, float hi) =>
        hi - lo >= 2f * half ? -(lo + hi) * 0.5f : lo < -half ? -half - lo : hi > half ? half - hi : 0f;

    Vector3 Centered(Vector3 p, Vector3 spot)
    {
        if (transform.forward.y > -0.01f) return p;
        Vector3 focus = p + transform.forward * (-p.y / transform.forward.y);
        p += new Vector3(spot.x - focus.x, 0f, spot.z - focus.z);
        return Clamp(p);
    }

    public static void LookAt(Vector3 spot) { if (instance != null) instance.transform.position = instance.Centered(instance.transform.position, spot); }
    public static Vector3 LookingAt
    {
        get
        {
            if (instance == null) return Vector3.zero;
            var t = instance.transform;
            return t.forward.y < -0.01f ? t.position + t.forward * (-t.position.y / t.forward.y) : t.position;
        }
    }

    void Update()
    {
        var kb = Chat.Keys;
        var mouse = Mouse.current;
        if (kb == null || Frozen) return;

        bool letters = !GoodSelectionManager.UnitsSelected && !BuildingPanel.Open;
        Vector2 dir = Vector2.zero;
        if ((letters && Controls.Held(Act.CamUp)) || kb.upArrowKey.isPressed) dir.y += 1f;
        if ((letters && Controls.Held(Act.CamDown)) || kb.downArrowKey.isPressed) dir.y -= 1f;
        if ((letters && Controls.Held(Act.CamRight)) || kb.rightArrowKey.isPressed) dir.x += 1f;
        if ((letters && Controls.Held(Act.CamLeft)) || kb.leftArrowKey.isPressed) dir.x -= 1f;

        Vector3 p = transform.position;
        if (mouse != null)
        {
            if (mouse.delta.ReadValue() != Vector2.zero) mouseMoved = true;
            Vector2 m = mouse.position.ReadValue();
            bool inside = mouseMoved && Application.isFocused && m.x >= 0 && m.y >= 0 && m.x <= Screen.width && m.y <= Screen.height;
            Vector2 edge = Vector2.zero;
            if (inside && GameSettings.EdgeScroll)
            {
                if (m.x < edgeSize) edge.x -= 1f;
                if (m.x > Screen.width - edgeSize) edge.x += 1f;
                if (m.y < edgeSize) edge.y -= 1f;
                if (m.y > Screen.height - edgeSize) edge.y += 1f;
            }
            EdgeDir = edge;
            dir += edge;
            float scroll = mouse.scroll.ReadValue().y;
            bool overUI = UnityEngine.EventSystems.EventSystem.current != null && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();
            if (scroll != 0f && !overUI)
                p.y = Mathf.Clamp(p.y - Mathf.Sign(scroll) * (GameSettings.InvertZoom ? -1f : 1f) * zoomStep * GameSettings.ZoomSpeed, minHeight, maxHeight);
        }

        if (Controls.Down(Act.JumpAlert) && Alerts.LastSpot is Vector3 spot) p = Centered(p, spot);

        dir = Vector2.ClampMagnitude(dir, 1f);
        p += new Vector3(dir.x, 0f, dir.y) * speed * GameSettings.CameraSpeed * Time.unscaledDeltaTime;
        transform.position = Clamp(p);
    }
}
