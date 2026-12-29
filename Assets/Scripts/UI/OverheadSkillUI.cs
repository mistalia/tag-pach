using UnityEngine;
using UnityEngine.UI;

// Uses the same screen-space canvas as the skill HUD. No changes to skill or stun logic.
[DefaultExecutionOrder(200)]
public sealed class OverheadSkillUI : MonoBehaviour
{
    [System.Serializable]
    private class Team
    {
        public Player player;
        public RectTransform originalGauge;
        public Texture2D gaugeFrame;
        public Texture2D playerReady;
        public Texture2D deviceReady;

        private SearchSkill search;
        private PlayerStateForcePlace forcePlace;
        private RawImage frame;
        private Image fill;
        private bool originalActive;
        private Popup playerPopup;
        private Popup devicePopup;

        public void Build(RectTransform root, Sprite capsule)
        {
            search = player.GetComponent<SearchSkill>();
            playerPopup = new Popup(root, playerReady);
            devicePopup = new Popup(root, deviceReady);
            if (!gaugeFrame || !originalGauge) return;

            originalActive = originalGauge.gameObject.activeSelf;
            frame = Picture(root, gaugeFrame, new Vector2(126, 10));
            fill = Create<Image>(frame.rectTransform, "Stun fill");
            fill.sprite = capsule;
            fill.type = Image.Type.Sliced;
            fill.rectTransform.anchorMin = fill.rectTransform.anchorMax = new Vector2(0, 0.5f);
            fill.rectTransform.pivot = new Vector2(0, 0.5f);
            fill.rectTransform.anchoredPosition = Vector2.right;
        }

        public void Refresh(OverheadSkillUI hud, bool playing, float dt)
        {
            if (forcePlace == null && player.TryGetRuntimeState("forcePlace", out var state))
                forcePlace = state as PlayerStateForcePlace;

            bool visible = playing && player.isActiveAndEnabled;
            Vector3 head = originalGauge ? originalGauge.position : player.transform.position + Vector3.up * 2;
            bool onScreen = hud.Project(head, out Vector2 position) && visible;
            float ratio = player.StunThreshold > 0 ? Mathf.Clamp01(player.CurrentStunValue / player.StunThreshold) : 0;
            bool showGauge = frame && onScreen && ratio > 0;
            if (frame)
            {
                frame.enabled = fill.enabled = showGauge;
                if (showGauge)
                {
                    frame.rectTransform.anchoredPosition = position;
                    fill.rectTransform.sizeDelta = new Vector2(124 * ratio, 8);
                    fill.color = ratio < 1f / 3 ? Low : ratio < 2f / 3 ? Medium : High;
                }
            }

            playerPopup.Tick(forcePlace != null && forcePlace.RemainingCooldown > 0,
                visible && forcePlace != null && forcePlace.CanUse(player), dt, hud.displaySeconds);
            playerPopup.Draw(onScreen, position + Vector2.up * (showGauge ? 21 : 10));

            LABPDevice device = player.GetLABPDevice();
            bool hasDevice = visible && device && device.isActiveAndEnabled;
            devicePopup.Tick(search && search.RemainingCooldown > 0,
                hasDevice && search && search.CanUse(), dt, hud.displaySeconds);
            Vector2 devicePosition = default;
            bool drawDevice = hasDevice && hud.Project(device.transform.position + Vector3.up, out devicePosition);
            devicePosition.y += 10;
            // Keep the two labels distinct when the device follows directly behind its player.
            if (drawDevice && onScreen && (showGauge || playerPopup.Visible) &&
                Mathf.Abs(devicePosition.x - position.x) < 116)
            {
                float top = position.y + (playerPopup.Visible ? (showGauge ? 38 : 27) : 6);
                if (devicePosition.y > position.y - 22 && devicePosition.y < top + 17)
                    devicePosition.y = top + 17;
            }
            devicePopup.Draw(drawDevice, devicePosition);
        }

        public void Disable()
        {
            if (frame && originalGauge) originalGauge.gameObject.SetActive(originalActive);
        }

        public void Enable()
        {
            if (frame && originalGauge) originalGauge.gameObject.SetActive(false);
        }
    }

    private sealed class Popup
    {
        private readonly RawImage image;
        private bool pending;
        private float remaining;
        public bool Visible => remaining > 0 && image.texture;

        public Popup(RectTransform root, Texture2D texture)
        {
            image = Picture(root, texture, new Vector2(114, 32));
        }

        public void Tick(bool cooling, bool usable, float dt, float duration)
        {
            // A ready skill at match start is not a cooldown completion.
            if (cooling) pending = true;
            if (cooling || !usable)
            {
                remaining = 0;
                return;
            }
            remaining = pending ? duration : Mathf.Max(0, remaining - dt);
            pending = false;
        }

        public void Draw(bool onScreen, Vector2 position)
        {
            image.enabled = onScreen && Visible;
            if (!image.enabled) return;
            image.rectTransform.anchoredPosition = position;
            image.color = new Color(1, 1, 1, Mathf.Clamp01(remaining / 0.35f));
        }
    }

    private static readonly Color32 Low = new Color32(0xe2, 0xe2, 0x39, 255);
    private static readonly Color32 Medium = new Color32(0xe0, 0x94, 0x3b, 255);
    private static readonly Color32 High = new Color32(0xaf, 0x57, 0x15, 255);

    [SerializeField] private Camera fieldCamera;
    [SerializeField, Min(0.35f)] private float displaySeconds = 1.6f;
    [SerializeField] private Team[] teams;
    private Canvas canvas;
    private RectTransform root;
    private Sprite capsule;

    private void Awake()
    {
        canvas = GetComponent<Canvas>();
        root = new GameObject("Overhead skills", typeof(RectTransform)).GetComponent<RectTransform>();
        root.gameObject.layer = gameObject.layer;
        root.SetParent(transform, false);
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        root.sizeDelta = Vector2.zero;
        capsule = CreateCapsule();
        foreach (Team team in teams) team.Build(root, capsule);
    }

    private void OnEnable()
    {
        root.gameObject.SetActive(true);
        foreach (Team team in teams) team.Enable();
    }

    private void LateUpdate()
    {
        TurnManager turn = TurnManager.Instance;
        bool playing = turn && turn.GetCurrentStateType() == TurnStateType.Playing;
        if (playing && turn.IsBattlePaused()) return;
        foreach (Team team in teams) team.Refresh(this, playing, Time.deltaTime);
    }

    private bool Project(Vector3 world, out Vector2 position)
    {
        Vector3 screen = fieldCamera.WorldToScreenPoint(world);
        position = default;
        return screen.z > 0 && fieldCamera.pixelRect.Contains(screen) &&
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : fieldCamera, out position);
    }

    private static T Create<T>(Transform parent, string label) where T : Graphic
    {
        var obj = new GameObject(label, typeof(RectTransform), typeof(CanvasRenderer));
        obj.layer = parent.gameObject.layer;
        obj.transform.SetParent(parent, false);
        T graphic = obj.AddComponent<T>();
        graphic.raycastTarget = false;
        graphic.enabled = false;
        return graphic;
    }

    private static RawImage Picture(Transform parent, Texture2D texture, Vector2 size)
    {
        RawImage image = Create<RawImage>(parent, texture ? texture.name : "Missing overhead texture");
        image.texture = texture;
        image.rectTransform.sizeDelta = size;
        return image;
    }

    private static Sprite CreateCapsule()
    {
        // Nine-slice keeps the ends round at any fill width.
        var texture = new Texture2D(10, 10, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < 10; y++)
        for (int x = 0; x < 10; x++)
        {
            float distance = new Vector2(Mathf.Max(0, Mathf.Abs(x - 4.5f) - 1), y - 4.5f).magnitude;
            texture.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(4.5f - distance)));
        }
        texture.Apply(false, true);
        return Sprite.Create(texture, new Rect(0, 0, 10, 10), Vector2.one * 0.5f,
            100, 0, SpriteMeshType.FullRect, new Vector4(4, 4, 4, 4));
    }

    private void OnDisable()
    {
        if (root) root.gameObject.SetActive(false);
        foreach (Team team in teams) team.Disable();
    }

    private void OnDestroy()
    {
        if (root) Destroy(root.gameObject);
        if (capsule)
        {
            Destroy(capsule.texture);
            Destroy(capsule);
        }
    }
}
