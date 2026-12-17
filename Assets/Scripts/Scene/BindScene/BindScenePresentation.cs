using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using System.Collections.Generic;

public sealed class BindScenePresentation : MonoBehaviour
{
    [Serializable]
    private sealed class TeamArt
    {
        public Texture2D backgroundTag;
        public Texture2D playerTag;
        public Texture2D activityBar;
        public Texture2D ready;
        public Texture2D checkmark;
        public Texture2D characterIcon;
        public Texture2D deviceIcon;

        [Header("Animators")]
        public Animator playerAnimator;
        public Animator deviceAnimator;
    }

    private sealed class Icon
    {
        public RectTransform root;
        public RectTransform frameRoot;
        public RectTransform tag;
        public readonly RectTransform[] arrows = new RectTransform[2];
        public int arrowIndex;
        public GameObject readyBadge;
        public RawImage from;
        public RawImage to;
        public Material outgoing;
        public Material reveal;
        public float changedAt = float.NegativeInfinity;
    }

    private sealed class TeamView
    {
        public readonly RectTransform[] tags = new RectTransform[2];
        public readonly Icon[] icons = new Icon[2];
        public TMP_Text activityLabel;
        public readonly RawImage[] dots = new RawImage[3];
        public RectTransform root;
        public CanvasGroup iconsGroup;
        public CanvasGroup controls;
        public CanvasGroup activity;
        public RawImage contactGlow;
        public Material tagMaterial;
        public RawImage ready;
        public TMP_Text conflict;
        public float dotHeight;
        public float activityUntil = float.NegativeInfinity;
        public float readyAt = float.PositiveInfinity;
    }

    private const float IdleSeconds = 2.5f;
    private const float SwitchSeconds = 0.26f;
    private const float PortraitTravel = 0.24f;
    private const float IconOffset = 178f;
    private const float IconSize = 152f;
    private const float ArrowOffset = 105f;
    private const float ArrowTravel = 8f;
    private static readonly Vector2 TagPosition = new Vector2(-44, 57);
    private static readonly Color OutlineColor = new Color32(35, 35, 35, 255);
    private static readonly Vector2 DesignSize = new Vector2(1920, 1080);

    [SerializeField] private Canvas originalCanvas;
    [SerializeField] private Camera characterCamera;
    [SerializeField] private TMP_FontAsset font;
    [SerializeField] private Shader iconShader;
    [SerializeField] private Texture2D background;
    [SerializeField] private Texture2D gradation;
    [SerializeField] private Texture2D decoration;
    [SerializeField] private Texture2D frame;
    [SerializeField] private Texture2D arrowLeft;
    [SerializeField] private Texture2D arrowRight;
    [SerializeField] private TeamArt[] art;
    [SerializeField, Min(0)] private float iconAreaLift;

    private readonly TeamView[] teams = new TeamView[ControllerSessionManager.TeamCount];
    private ControllerSessionManager session;
    private RectTransform stage;
    private RectTransform backgroundLayout;
    private Canvas canvas;
    private Canvas backgroundCanvas;
    private Rect originalViewport;
    private bool originalCanvasEnabled;
    private bool twoControllers;
    private int previousTargetFrameRate;
    private bool cappedFrameRate;
    private Texture2D disc;
    private Texture2D glow;
    private Material blueFrame;

    // この画面が実行時に生成したMaterialとTexture2Dだけを所有する
    private readonly List<UnityEngine.Object> ownedResources
        = new List<UnityEngine.Object>();

    private GameObject canvasObject;
    private GameObject backdrop;
    private bool hasSavedView;

    private T Own<T>(T item) where T : UnityEngine.Object
    {
        ownedResources.Add(item);
        return item;
    }


    private void Start()
    {
        session = ControllerSessionManager.Instance;

        if (session == null)
            return;

        twoControllers =
            session.BindingMode == ControllerBindingMode.TwoControllers;

        previousTargetFrameRate = Application.targetFrameRate;

        cappedFrameRate = QualitySettings.vSyncCount == 0 &&
            (previousTargetFrameRate <= 0 ||
             previousTargetFrameRate > 60);

        if (cappedFrameRate)
            Application.targetFrameRate = 60;

        try
        {
            Build(false);

            session.ControllerRegistered += OnRegistered;
            session.RegistrationCleared += ResetViews;
            session.ControllerRoleChanged += OnRoleChanged;
            session.TeamStatusChanged += OnStatusChanged;

            InputSystem.onActionChange += ObserveInput;

            ResetViews();
        }
        catch
        {
            ReleasePresentation(false);
            throw;
        }
    }

    private void OnDestroy() => ReleasePresentation(false);

    private void ReleasePresentation(bool immediate)
    {
        // イベント登録解除
        Canvas.preWillRenderCanvases -= FitToView;
        InputSystem.onActionChange -= ObserveInput;

        if (session != null)
        {
            session.ControllerRegistered -= OnRegistered;
            session.RegistrationCleared -= ResetViews;
            session.ControllerRoleChanged -= OnRoleChanged;
            session.TeamStatusChanged -= OnStatusChanged;
        }

        session = null;

        // フレームレートを復元
        if (cappedFrameRate && Application.targetFrameRate == 60)
            Application.targetFrameRate = previousTargetFrameRate;

        cappedFrameRate = false;

        // レイアウト更新を停止
        stage = null;
        backgroundLayout = null;

        // 元のCanvas・Cameraの状態を復元
        if (hasSavedView)
        {
            hasSavedView = false;

            if (originalCanvas != null)
                originalCanvas.enabled = originalCanvasEnabled;

            if (characterCamera != null)
                characterCamera.rect = originalViewport;
        }

        // 生成したUIを破棄
        ReleaseObject(canvasObject, immediate);
        ReleaseObject(backdrop, immediate);

        canvasObject = null;
        backdrop = null;
        canvas = null;
        backgroundCanvas = null;

        // 所有しているMaterialとTextureを解放
        foreach (var item in ownedResources)
            ReleaseObject(item, immediate);

        ownedResources.Clear();

        // 残っている参照をクリア
        Array.Clear(teams, 0, teams.Length);

        blueFrame = null;
        disc = null;
        glow = null;
    }

    private static void ReleaseObject(UnityEngine.Object item, bool immediate)
    {
        if (item == null)
            return;

#if UNITY_EDITOR
        if (immediate)
        {
            DestroyImmediate(item);
            return;
        }
#endif

        Destroy(item);
    }

#if UNITY_EDITOR
    internal Camera PreviewCamera => characterCamera;
    internal float IconAreaLift => iconAreaLift;

    internal void OpenLayoutPreview()
    {
        if (canvas != null)
            return;

        if (hasSavedView)
            ReleasePresentation(true);

        twoControllers = false;

        try
        {
            Build(true);

            for (int index = 0; index < teams.Length; index++)
            {
                ApplyPortrait(
                    index, 0, null, ControllerRole.Operation);

                ApplyPortrait(
                    index, 1, null, ControllerRole.Placement);

                teams[index].conflict.enabled = false;
            }

            LayoutPreview(iconAreaLift);
        }
        catch
        {
            ReleasePresentation(true);
            throw;
        }
    }

    internal void LayoutPreview(float lift)
    {
        if (stage == null)
            return;

        Layout(0);
        for (int i = 0; i < teams.Length; i++)
            teams[i].root.anchoredPosition = TeamPosition(i, lift);
    }

    internal void CloseLayoutPreview() => ReleasePresentation(true);
#endif

    private static Vector2 TeamPosition(int index, float lift) =>
        new Vector2(index == 0 ? -480 : 480, -355 + lift);

    private void Build(bool sceneViewPreview)
    {
        originalCanvasEnabled = originalCanvas.enabled;
        originalViewport = characterCamera.rect;

        hasSavedView = true;

        originalCanvas.enabled = false;

        disc = CreateDisc(false);
        glow = CreateDisc(true);

        blueFrame = Own(new Material(iconShader));
        blueFrame.SetFloat("_BlueFrame", 1);

        canvasObject = new GameObject("Character select UI", typeof(RectTransform), typeof(Canvas));
        canvasObject.hideFlags = HideFlags.DontSave;
        canvasObject.layer = 5;
        canvasObject.transform.SetParent(transform, false);
        canvas = canvasObject.GetComponent<Canvas>();
        canvas.sortingOrder = originalCanvas.sortingOrder;
        canvas.renderMode = sceneViewPreview ? RenderMode.ScreenSpaceCamera : RenderMode.ScreenSpaceOverlay;
        if (sceneViewPreview)
        {
            canvas.worldCamera = characterCamera;
            canvas.planeDistance = characterCamera.nearClipPlane + 0.15f;
            canvas.sortingOrder = originalCanvas.sortingOrder + 1;
        }
        RectTransform canvasRect = (RectTransform)canvas.transform;
        stage = Rect(canvasRect, "1920 × 1080 layout", Vector2.zero, DesignSize);
        stage.gameObject.AddComponent<RectMask2D>();

        BuildBackground();

        for (int i = 0; i < teams.Length; i++)
            BuildTeam(i);

        Picture(stage, "White foreground decoration", decoration,
            Vector2.zero, new Vector2(1860, 1021));
        Canvas.preWillRenderCanvases += FitToView;
    }

    private void BuildBackground()
    {
        // The scene camera draws the background behind the models in the same pass.
        backdrop = new GameObject("Background canvas", typeof(RectTransform), typeof(Canvas));
        backdrop.hideFlags = HideFlags.DontSave;
        backdrop.layer = 5;
        backdrop.transform.SetParent(transform, false);
        backgroundCanvas = backdrop.GetComponent<Canvas>();
        backgroundCanvas.renderMode = RenderMode.ScreenSpaceCamera;
        backgroundCanvas.worldCamera = characterCamera;
        backgroundCanvas.planeDistance = 12;
        backgroundLayout = Rect(backdrop.transform, "Background layout", Vector2.zero, DesignSize);
        backgroundLayout.gameObject.AddComponent<RectMask2D>();

        Picture(backgroundLayout, "Team colors", background, Vector2.zero, DesignSize);
        for (int i = 0; i < teams.Length; i++)
        {
            teams[i] = new TeamView();
            for (int tile = 0; tile < 2; tile++)
                teams[i].tags[tile] = Picture(backgroundLayout, "Scrolling team tag", art[i].backgroundTag,
                    Vector2.zero, new Vector2(118, 1524)).rectTransform;
        }

        Picture(backgroundLayout, "Background gradient", gradation, Vector2.zero, DesignSize);
    }

    private void BuildTeam(int index)
    {
        TeamView view = teams[index];
        TeamArt assets = art[index];
        Color accent = index == 0 ? new Color(1, 0.56f, 0.10f) : new Color(0.20f, 0.79f, 1);
        RectTransform team = Rect(stage, index == 0 ? "Orange team" : "Blue team",
            TeamPosition(index, iconAreaLift), Vector2.zero);
        view.root = team;
        view.controls = Rect(team, "Selection controls", Vector2.zero, Vector2.zero).gameObject.AddComponent<CanvasGroup>();
        RectTransform controls = (RectTransform)view.controls.transform;

        view.activity = Picture(controls, "Operation bar", assets.activityBar,
            new Vector2(0, 116), new Vector2(299, 44)).gameObject.AddComponent<CanvasGroup>();
        view.activity.gameObject.SetActive(false); // Hide the activity banner and its dots during selection.
        RectTransform activity = (RectTransform)view.activity.transform;
        int firstPlayer = twoControllers ? index + 1 : index * 2 + 1;
        TMP_Text label = Label(activity, "Player activity", $"{firstPlayer}Pが操作中", 19);
        view.activityLabel = label;
        label.ForceMeshUpdate();
        Bounds glyphs = label.textBounds;
        float dotSize = glyphs.size.y * 0.5f;
        view.dotHeight = dotSize;
        float dotStep = dotSize + 3;
        float dotWidth = dotSize + 2 * dotStep;
        const float textGap = 6;
        float textOffset = (dotWidth + textGap) * 0.5f;
        label.rectTransform.anchoredPosition = new Vector2(textOffset - glyphs.center.x, -glyphs.center.y);
        float dotStart = -(glyphs.size.x + dotWidth + textGap) * 0.5f + dotSize * 0.5f;
        for (int i = 0; i < view.dots.Length; i++)
            view.dots[i] = Picture(activity, "Wave dot", disc,
                new Vector2(dotStart + i * dotStep, 0), Vector2.one * dotSize);

        view.iconsGroup = Rect(team, "Player icons", Vector2.zero, Vector2.zero).gameObject.AddComponent<CanvasGroup>();
        RectTransform icons = (RectTransform)view.iconsGroup.transform;
        const int tagPadding = 12;
        var tagSize = new Vector2(assets.playerTag.width, assets.playerTag.height);
        view.tagMaterial = Own(new Material(iconShader));
        view.tagMaterial.SetFloat("_Tag", 1);
        view.tagMaterial.SetColor("_GlowColor", accent);
        view.tagMaterial.SetColor("_OutlineColor", OutlineColor);
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1 : 1;
            RectTransform root = Rect(icons, "Player icon", new Vector2(side * IconOffset, 0), Vector2.one * IconSize);
            RectTransform frameRoot = Rect(root, "Icon surround", Vector2.zero, Vector2.one * IconSize);
            Color halo = accent;
            Picture(frameRoot, "Frame glow", glow, Vector2.zero, Vector2.one * 212, halo);
            Picture(frameRoot, "Dark outline", disc, Vector2.zero, Vector2.one * 155, OutlineColor);
            RawImage rim = Picture(frameRoot, "Frame", frame, Vector2.zero, Vector2.one * IconSize);
            if (index == 1)
                rim.material = blueFrame;

            var icon = new Icon
            {
                root = root,
                frameRoot = frameRoot,
                outgoing = Own(new Material(iconShader)),
                reveal = Own(new Material(iconShader))
            };
            icon.outgoing.SetFloat("_Portrait", 1);
            icon.reveal.SetFloat("_Portrait", 1);
            icon.from = Picture(root, "Previous portrait", null, Vector2.zero, new Vector2(122, 123));
            icon.to = Picture(root, "Current portrait", null, Vector2.zero, new Vector2(122, 123));
            icon.from.material = icon.outgoing;
            icon.to.material = icon.reveal;

            RawImage tag = Picture(root, "Player tag", assets.playerTag, TagPosition,
                tagSize + Vector2.one * (2 * tagPadding));
            tag.uvRect = new Rect(-tagPadding / tagSize.x, -tagPadding / tagSize.y,
                1 + 2 * tagPadding / tagSize.x, 1 + 2 * tagPadding / tagSize.y);
            tag.material = view.tagMaterial;
            TMP_Text player = Label(tag.rectTransform, "Player number", $"{firstPlayer + (twoControllers ? 0 : i)}P", 22);
            player.ForceMeshUpdate();
            player.rectTransform.anchoredPosition = -(Vector2)player.textBounds.center;
            icon.tag = tag.rectTransform;
            if (!twoControllers)
            {
                for (int direction = 0; direction < 2; direction++)
                {
                    bool left = direction == 0;
                    RawImage arrow = Picture(root, left ? "Left arrow" : "Right arrow",
                        left ? arrowLeft : arrowRight, new Vector2(left ? -ArrowOffset : ArrowOffset, 0),
                        new Vector2(30, 52));
                    Shadow(arrow);
                    icon.arrows[direction] = arrow.rectTransform;
                }

                RawImage badge = Picture(root, "Ready badge", disc, new Vector2(51, -51),
                    Vector2.one * 62, new Color(0.055f, 0.065f, 0.095f, 0.95f));
                Shadow(badge);
                Picture(badge.rectTransform, "Player ready checkmark", assets.checkmark,
                    new Vector2(3, 2), new Vector2(67, 48));
                icon.readyBadge = badge.gameObject;
                icon.readyBadge.SetActive(false);
            }
            view.icons[i] = icon;
        }

        view.contactGlow = Picture(icons, "Light at contact", glow, Vector2.zero, Vector2.zero,
            Color.Lerp(accent, Color.white, 0.64f));
        view.ready = Picture(team, "Ready banner", assets.ready, Vector2.zero, new Vector2(528, 163));
        Picture(view.ready.rectTransform, "Ready checkmark", assets.checkmark,
            new Vector2(-129, 19), new Vector2(100, 71));
        view.conflict = Label(team, "Role conflict", "役割が重複しています", 23);
        view.conflict.rectTransform.anchoredPosition = new Vector2(0, -103);
        view.conflict.gameObject.SetActive(false);
    }

    private void ObserveInput(object source, InputActionChange change)
    {
        // The existing actions still own all registration, role changes and ready/cancel handling.
        if (twoControllers || change != InputActionChange.ActionPerformed || !(source is InputAction action) ||
            action.actionMap?.name != "ControllerSelection" || action.activeControl == null)
            return;

        bool navigate = action.name == "Navigate";
        if (!navigate && action.name != "Submit" && action.name != "Cancel")
            return;

        float horizontal = navigate ? action.ReadValue<Vector2>().x : 0;
        if (navigate && Mathf.Abs(horizontal) < 0.5f)
            return;

        for (int i = 0; i < teams.Length; i++)
        {
            ControllerTeam team = session.GetTeam(i);
            InputDevice device = action.activeControl.device;
            if (!team.HasBothControllers || (device != team.FirstController.Device && device != team.SecondController.Device))
                continue;

            TeamView view = teams[i];
            view.activityUntil = Time.unscaledTime + IdleSeconds;
            int slot = device == team.FirstController.Device ? 0 : 1;
            view.activityLabel.text = $"{i * 2 + slot + 1}Pが操作中";
            if (navigate)
                view.icons[slot].arrowIndex = horizontal < 0 ? 0 : 1;
            break;
        }
    }

    private void OnRoleChanged(int teamIndex, int controllerNumber, ControllerRole role)
    {
        TeamView view = teams[teamIndex];
        ControllerTeam team = session.GetTeam(teamIndex);
        int slot = team.FirstController?.ControllerNumber == controllerNumber ? 0 : 1;
        Icon icon = view.icons[slot];
        Texture2D next = Portrait(teamIndex, role);
        if (icon.to.texture == next)
            return;

        icon.from.texture = icon.to.texture;
        icon.from.enabled = icon.from.texture != null;
        icon.to.texture = next;
        icon.reveal.SetFloat("_Reveal", 0);
        icon.outgoing.SetFloat("_PortraitOffset", 0);
        icon.changedAt = Time.unscaledTime;
    }

    private void OnRegistered(int teamIndex, RegisteredController controller) => RefreshIcons(teamIndex);

    private void OnStatusChanged(int teamIndex, bool allReady, bool rolesValid, bool canDeploy)
    {
        art[teamIndex].playerAnimator?.SetBool("bReady", canDeploy);
        art[teamIndex].deviceAnimator?.SetBool("bReady", canDeploy);

        TeamView view = teams[teamIndex];
        if (twoControllers && (canDeploy || !float.IsPositiveInfinity(view.readyAt)))
            view.activityUntil = Time.unscaledTime + IdleSeconds;
        if (!twoControllers)
        {
            ControllerTeam team = session.GetTeam(teamIndex);
            SetPlayerReady(view.icons[0], team.FirstControllerSelection?.IsReady == true);
            SetPlayerReady(view.icons[1], team.SecondControllerSelection?.IsReady == true);
            view.conflict.enabled = team.HasBothControllers && !rolesValid;
        }
        else
            view.conflict.enabled = false;
        if (canDeploy && float.IsPositiveInfinity(view.readyAt))
            view.readyAt = Time.unscaledTime;
        else if (!canDeploy)
            view.readyAt = float.PositiveInfinity;
    }

    private void ResetViews()
    {
        for (int i = 0; i < teams.Length; i++)
        {
            TeamView view = teams[i];
            view.activityUntil = float.NegativeInfinity;
            view.readyAt = float.PositiveInfinity;
            RefreshIcons(i);
            ControllerTeam team = session.GetTeam(i);
            if (twoControllers)
            {
                bool ready = team.FirstControllerSelection?.IsReady == true;
                OnStatusChanged(i, ready, true, ready);
            }
            else
            {
                OnStatusChanged(i, team.AreAllReady, team.AreRolesValid, team.CanDeploy);
            }
        }
    }

    private static void SetPlayerReady(Icon icon, bool ready)
    {
        icon.readyBadge.SetActive(ready);
        foreach (RectTransform arrow in icon.arrows)
            arrow.gameObject.SetActive(!ready);
    }

    private void RefreshIcons(int index)
    {
        ControllerTeam team = session.GetTeam(index);
        ApplyPortrait(index, 0, team.FirstControllerSelection, ControllerRole.Operation);
        ApplyPortrait(index, 1, team.SecondControllerSelection, ControllerRole.Placement);
    }

    private void ApplyPortrait(int index, int slot, ControllerRoleSelection selection, ControllerRole fallback)
    {
        Icon icon = teams[index].icons[slot];
        icon.to.texture = Portrait(index, selection?.SelectedRole ?? fallback);
        icon.from.enabled = false;
        icon.reveal.SetFloat("_Reveal", 1);
        icon.reveal.SetFloat("_PortraitOffset", 0);
        icon.changedAt = float.NegativeInfinity;
    }

    private Texture2D Portrait(int index, ControllerRole role) =>
        role == ControllerRole.Operation ? art[index].characterIcon : art[index].deviceIcon;

    private void LateUpdate()
    {
        if (stage == null)
            return;

        Layout(Time.unscaledTime);
    }

    private void Layout(float now)
    {
        FitToView();
        for (int i = 0; i < teams.Length; i++)
            AnimateTeam(teams[i], i, now);
    }

    private void FitToView()
    {
        if (stage == null || canvas == null ||
           backgroundCanvas == null || characterCamera == null) 
        {
            return;
        }

        Rect pixels = canvas.pixelRect;
        if (characterCamera.targetTexture != null)
        {
            RenderTexture target = characterCamera.targetTexture;
            pixels = new Rect(0, 0, target.width, target.height);
        }
        else if (canvas.renderMode == RenderMode.ScreenSpaceCamera)
        {
            // The editor camera Canvas reports the current letterboxed viewport size.
            pixels.width /= characterCamera.rect.width;
            pixels.height /= characterCamera.rect.height;
        }
        float fit = Mathf.Min(pixels.width / DesignSize.x, pixels.height / DesignSize.y);
        if (fit <= 0)
            return;

        Vector2 fraction = new Vector2(DesignSize.x * fit / pixels.width, DesignSize.y * fit / pixels.height);
        Rect viewport = new Rect((Vector2.one - fraction) * 0.5f, fraction);
        if (characterCamera.rect != viewport)
            characterCamera.rect = viewport;

        FitLayout(stage, (RectTransform)canvas.transform);
        FitLayout(backgroundLayout, (RectTransform)backgroundCanvas.transform);
    }

    private static void FitLayout(RectTransform layout, RectTransform canvasRect)
    {
        Rect bounds = canvasRect.rect;
        float fit = Mathf.Min(bounds.width / DesignSize.x, bounds.height / DesignSize.y);
        Vector3 scale = Vector3.one * fit;
        if (fit > 0 && layout.localScale != scale)
            layout.localScale = scale;
    }

    private static void AnimateTeam(TeamView view, int index, float now)
    {
        // Adjacent copies keep the diagonal strip continuous across a loop.
        // Both outer band edges are 609 pixels from center and lean by about 8.25 degrees.
        const float bandAngle = 8.25f;
        const float tagCenter = 775f;
        Quaternion tilt = Quaternion.Euler(0, 0, index == 0 ? -bandAngle : bandAngle);
        Vector2 stripDirection = tilt * Vector3.up;
        float offset = Mathf.Repeat(now * (index == 0 ? 48 : -48), 1524);
        for (int i = 0; i < view.tags.Length; i++)
            view.tags[i].SetLocalPositionAndRotation(
                new Vector2(index == 0 ? -tagCenter : tagCenter, 0) + stripDirection * (offset - i * 1524), tilt);

        float readyTime = now - view.readyAt;
        bool entering = readyTime >= 0;
        float lower = Ease(readyTime / 0.23f);
        view.controls.alpha = 1 - lower;
        ((RectTransform)view.controls.transform).anchoredPosition = Vector2.down * (40 * lower);
        bool active = now < view.activityUntil;
        view.activity.alpha = active || entering ? 1 : 0;
        for (int i = 0; i < view.dots.Length; i++)
        {
            float wave = 0.5f + 0.5f * Mathf.Sin((now * 1.6f - i * 0.16f) * 2 * Mathf.PI);
            RectTransform dot = view.dots[i].rectTransform;
            dot.anchoredPosition = new Vector2(dot.anchoredPosition.x, (wave - 0.5f) * view.dotHeight);
            view.dots[i].color = new Color(1, 1, 1, Mathf.Lerp(0.3f, 1, wave));
        }

        float outward = Ease(readyTime / 0.20f);
        float converge = Ease((readyTime - 0.41f) / 0.17f);
        float disappearance = Ease((readyTime - 0.57f) / 0.18f);
        float readyScale = 1 + 0.18f * outward;
        float spacing = (IconOffset + 35 * outward) * (1 - converge);
        view.iconsGroup.alpha = 1 - disappearance;
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1 : 1;
            Icon icon = view.icons[i];
            float switching = Mathf.Clamp01((now - icon.changedAt) / SwitchSeconds);
            if (!float.IsNegativeInfinity(icon.changedAt))
            {
                // Only the controller that navigated changes its portrait.
                float exit = Ease(switching / 0.42f);
                float reveal = Ease((switching - 0.42f) / 0.58f);
                float travel = icon.arrowIndex == 0 ? PortraitTravel : -PortraitTravel;
                icon.reveal.SetFloat("_RevealFromRight", icon.arrowIndex);
                icon.reveal.SetFloat("_Reveal", reveal);
                icon.reveal.SetFloat("_PortraitOffset", -travel * (1 - reveal));
                icon.from.enabled = exit < 1 && icon.from.texture != null;
                if (icon.from.enabled)
                {
                    icon.outgoing.SetFloat("_PortraitOffset", travel * exit);
                    icon.from.color = new Color(1, 1, 1, 1 - exit);
                }
                if (switching >= 1)
                    icon.changedAt = float.NegativeInfinity;
            }
            icon.root.anchoredPosition = new Vector2(side * spacing, 0);
            icon.root.localScale = Vector3.one * readyScale;
            float frameScale = entering ? 1 : 1 + 0.12f * Pulse(switching);
            icon.frameRoot.localScale = Vector3.one * frameScale;
            icon.tag.localScale = Vector3.one * frameScale;
            icon.tag.anchoredPosition = TagPosition * frameScale;

            for (int direction = 0; direction < icon.arrows.Length; direction++)
            {
                RectTransform arrow = icon.arrows[direction];
                if (arrow == null)
                    continue;
                float pulse = direction == icon.arrowIndex ? Pulse(switching) : 0;
                float x = ArrowOffset + ArrowTravel * pulse;
                arrow.anchoredPosition = new Vector2(direction == 0 ? -x : x, 0);
                arrow.localScale = Vector3.one * (1 + 0.16f * pulse);
            }
        }

        float radius = IconSize * readyScale * 0.5f;
        float overlap = Mathf.Max(0, radius - spacing);
        view.contactGlow.enabled = entering && overlap > 0 && disappearance < 1;
        if (view.contactGlow.enabled)
        {
            view.contactGlow.rectTransform.sizeDelta = new Vector2(2 * overlap + 18,
                2 * Mathf.Sqrt(radius * radius - spacing * spacing));
            Color light = view.contactGlow.color;
            light.a = Mathf.Clamp01(overlap / 25);
            view.contactGlow.color = light;
        }

        view.ready.gameObject.SetActive(readyTime >= 0.57f);
        float expand = Ease((readyTime - 0.57f) / 0.16f);
        float settle = Ease((readyTime - 0.73f) / 0.16f);
        view.ready.rectTransform.localScale = new Vector3(
            Mathf.Lerp(Mathf.Lerp(0.015f, 1.18f, expand), 1, settle),
            Mathf.Lerp(1.10f, 1, settle), 1);
    }

    private static float Ease(float value)
    {
        float t = Mathf.Clamp01(value);
        return t * t * (3 - 2 * t);
    }

    private static float Pulse(float phase) => Mathf.Sin(Mathf.PI * Mathf.Clamp01(phase));

    private TMP_Text Label(RectTransform parent, string name, string text, float size)
    {
        RectTransform rect = Rect(parent, name, Vector2.zero, new Vector2(299, 44));
        var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.font = font;
        label.text = text;
        label.fontSize = size;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        return label;
    }

    private static RectTransform Rect(Transform parent, string name, Vector2 position, Vector2 size)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.gameObject.layer = parent.gameObject.layer;
        rect.SetParent(parent, false);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    private static RawImage Picture(RectTransform parent, string name, Texture texture, Vector2 position,
        Vector2 size, Color? color = null)
    {
        var image = Rect(parent, name, position, size).gameObject.AddComponent<RawImage>();
        image.texture = texture;
        image.color = color ?? Color.white;
        image.raycastTarget = false;
        return image;
    }

    private static void Shadow(Graphic target)
    {
        var shadow = target.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0, 0, 0, 0.82f);
        shadow.effectDistance = new Vector2(3, -4);
    }

    private Texture2D CreateDisc(bool soft)
    {
        const int size = 128;
        var texture = Own(new Texture2D(size, size, TextureFormat.RGBA32, false));
        texture.wrapMode = TextureWrapMode.Clamp;
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float distance = (new Vector2(x + 0.5f, y + 0.5f) / (size * 0.5f) - Vector2.one).magnitude;
            float alpha = soft ? 1 - Ease(distance) : Mathf.Clamp01((1 - distance) * size * 0.5f);
            pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255));
        }

        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return texture;
    }
}
