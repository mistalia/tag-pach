using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using UnityEngine.Video;

[RequireComponent(typeof(Canvas))]
public sealed class BattleCuePresentation : MonoBehaviour
{
    [SerializeField] private Texture2D orangeTurn;
    [SerializeField] private Texture2D blueTurn;
    [SerializeField] private Texture2D orangeTurnLabel;
    [SerializeField] private Texture2D blueTurnLabel;
    [SerializeField] private VideoClip readyGo;
    [SerializeField] private Shader compositeShader;

    private const float SlideIn = 0.24f;
    private const float Hold = 0.36f;
    private const float SlideOut = 0.26f;
    private const float PrepareTimeout = 2f;
    // First visible lettering frames in ReadyGo.mp4.
    private const int ReadyFrame = 3;
    private const int GoFrame = 73;

    private RectTransform canvasRect;
    private RawImage banner;
    private RawImage bannerLabel;
    private RawImage lines;
    private RawImage lettering;
    private VideoPlayer video;
    private RenderTexture frames;
    private Material linesMaterial;
    private Material letteringMaterial;
    private int lastTurn;
    private float bannerStarted;
    private bool videoFailed;
    public bool StartCueCompleted { get; private set; }

    private void Awake()
    {
        canvasRect = (RectTransform)transform;
        banner = CreateImage("Turn Change Band", true);
        bannerLabel = CreateImage("Turn Change Label", true);
        if (readyGo == null || compositeShader == null)
            return;

        lines = CreateImage("Ready Go - Concentration Lines");
        lettering = CreateImage("Ready Go - Lettering");
        linesMaterial = CreateMaterial(0f, BlendMode.OneMinusSrcColor);
        letteringMaterial = CreateMaterial(1f, BlendMode.OneMinusSrcAlpha);
        lines.material = linesMaterial;
        lettering.material = letteringMaterial;

        video = gameObject.AddComponent<VideoPlayer>();
        video.playOnAwake = false;
        video.audioOutputMode = VideoAudioOutputMode.None;
        video.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
        video.renderMode = VideoRenderMode.RenderTexture;
        video.waitForFirstFrame = true;
        video.clip = readyGo;
        video.errorReceived += OnVideoError;
        video.loopPointReached += OnVideoFinished;
    }

    private void LateUpdate()
    {
        TurnManager turn = TurnManager.Instance;
        if (turn == null || !turn.IsBattleStarted() || turn.GetCurrentStateType() == TurnStateType.BattleStart ||
            turn.GetCurrentStateType() == TurnStateType.Result)
        {
            lastTurn = 0;
            banner.enabled = bannerLabel.enabled = false;
            return;
        }

        int number = turn.GetTurnCount();
        if (number != lastTurn)
        {
            lastTurn = number;
            Player attacker = turn.GetAttackPlayer();
            if (number > 1 && attacker != null)
            {
                Color color = attacker.TeamColor;
                bool orange = color.r > color.b;
                banner.texture = orange ? orangeTurn : blueTurn;
                bannerLabel.texture = orange ? orangeTurnLabel : blueTurnLabel;
                banner.color = Color.white;
                bannerStarted = Time.unscaledTime;
                banner.enabled = banner.texture != null;
                bannerLabel.enabled = banner.enabled && bannerLabel.texture != null;
            }
            else
            {
                banner.enabled = bannerLabel.enabled = false;
            }
        }

        if (!banner.enabled)
            return;

        float elapsed = Time.unscaledTime - bannerStarted;
        float width = canvasRect.rect.width;
        if (elapsed < SlideIn)
        {
            float t = 1f - elapsed / SlideIn;
            bannerLabel.rectTransform.anchoredPosition = banner.rectTransform.anchoredPosition = new Vector2(-width * t * t * t, 0f);
        }
        else if (elapsed < SlideIn + Hold)
        {
            bannerLabel.rectTransform.anchoredPosition = banner.rectTransform.anchoredPosition = Vector2.zero;
        }
        else
        {
            float t = Mathf.Clamp01((elapsed - SlideIn - Hold) / SlideOut);
            banner.rectTransform.anchoredPosition = Vector2.zero;
            banner.color = new Color(1f, 1f, 1f, 1f - Mathf.SmoothStep(0f, 1f, t));
            bannerLabel.rectTransform.anchoredPosition = new Vector2(width * t * t * t, 0f);
            if (t >= 1f)
                banner.enabled = bannerLabel.enabled = false;
        }

        bannerLabel.rectTransform.sizeDelta = banner.rectTransform.sizeDelta = new Vector2(0f, canvasRect.rect.height * (190f / 1080f));
    }

    public bool PrepareStartCue()
    {
        if (video == null)
            return false;

        if (frames == null)
        {
            frames = new RenderTexture((int)readyGo.width, (int)readyGo.height, 0, RenderTextureFormat.ARGB32);
            frames.wrapMode = TextureWrapMode.Clamp;
            frames.Create();
            video.targetTexture = frames;
            lines.texture = frames;
            lettering.texture = frames;
        }

        videoFailed = false;
        StartCueCompleted = false;
        video.Prepare();
        return true;
    }

    public IEnumerator PlayStartCue()
    {
        float deadline = Time.realtimeSinceStartup + PrepareTimeout;
        while (!video.isPrepared && !videoFailed && Time.realtimeSinceStartup < deadline)
            yield return null;

        if (video.isPrepared && !videoFailed)
        {
            video.Play();
            deadline = Time.realtimeSinceStartup + (float)video.length + PrepareTimeout;
            while (!StartCueCompleted && !videoFailed && Time.realtimeSinceStartup < deadline)
            {
                long frame = video.frame;
                lines.enabled = lettering.enabled = frame >= 0;
                AnimateLettering(frame);
                yield return null;
            }
        }

        StopStartCue();
    }

    private void AnimateLettering(long frame)
    {
        bool isGo = frame >= GoFrame;
        float elapsed = frame - (isGo ? GoFrame : ReadyFrame);
        float peak = isGo ? 1.30f : 1.17f;
        float settled = isGo ? 1f : 1.10f;
        float scale = elapsed < 3f
            ? Mathf.SmoothStep(isGo ? 0.64f : 0.92f, peak, elapsed / 3f)
            : Mathf.SmoothStep(peak, settled, (elapsed - 3f) / (isGo ? 5f : 4f));

        RectTransform textRect = lettering.rectTransform;
        textRect.localScale = Vector3.one * scale;
        // Keep GO centered on the point where the concentration lines meet.
        textRect.anchoredPosition = isGo
            ? Vector2.Scale(textRect.rect.size, new Vector2(0.005f, 0.026f)) * (1f - scale)
            : Vector2.zero;
    }

    public void StopStartCue()
    {
        if (video == null)
            return;

        lines.enabled = lettering.enabled = false;
        video.Stop();
    }

    private RawImage CreateImage(string objectName, bool centered = false)
    {
        var image = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage))
            .GetComponent<RawImage>();
        image.rectTransform.SetParent(transform, false);
        image.rectTransform.anchorMin = centered ? new Vector2(0f, 0.5f) : Vector2.zero;
        image.rectTransform.anchorMax = centered ? new Vector2(1f, 0.5f) : Vector2.one;
        image.rectTransform.offsetMin = image.rectTransform.offsetMax = Vector2.zero;
        image.raycastTarget = false;
        image.enabled = false;
        return image;
    }

    private Material CreateMaterial(float textLayer, BlendMode destination)
    {
        var material = new Material(compositeShader);
        material.SetFloat("_TextLayer", textLayer);
        material.SetFloat("_Destination", (float)destination);
        return material;
    }

    private void OnVideoError(VideoPlayer player, string message)
    {
        videoFailed = true;
        Debug.LogWarning("Ready Go: " + message, this);
    }

    private void OnVideoFinished(VideoPlayer player) => StartCueCompleted = true;

    private void OnDestroy()
    {
        if (video != null)
        {
            video.errorReceived -= OnVideoError;
            video.loopPointReached -= OnVideoFinished;
            video.targetTexture = null;
        }

        if (frames != null)
            frames.Release();

        Destroy(frames);
        Destroy(linesMaterial);
        Destroy(letteringMaterial);
    }
}
