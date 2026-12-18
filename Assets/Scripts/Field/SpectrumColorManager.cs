using UnityEngine;

public class SpectrumColorManager : MonoBehaviour
{
    [SerializeField] private Material spectrumMaterial;

    [Header("Spectrum Color Settings")]
    [SerializeField] private float topIntensity = 3.0f;
    [SerializeField,Min(0f)] private float changeDuration = 0.5f;

    private Material runtimeMaterial;
    private Player previousPlayer;

    private Color defaultColor;
    private Color startColor;
    private Color targetColor;

    private float elapsed;
    private bool isChanging;

    private static readonly int TopColorId = Shader.PropertyToID("_TopColor");

    private void Awake()
    {
        if(spectrumMaterial == null)
        {
            enabled = false;
            return;
        }

        runtimeMaterial = new Material(spectrumMaterial);

        defaultColor = runtimeMaterial.GetColor(TopColorId);

        foreach(MeshRenderer meshRenderer in GetComponentsInChildren<MeshRenderer>(true))
        {
            if (meshRenderer.sharedMaterial == spectrumMaterial)
            {
                meshRenderer.material = runtimeMaterial;
            }
        }
    }

    private void Update()
    {
        CheckTurnPlayer();

        if (isChanging)
        {
            UpdateColor();
        }
    }

    private void CheckTurnPlayer()
    {
        TurnManager turnManager = TurnManager.Instance;

        if(turnManager == null)
        {
            return;
        }

        Player currentPlayer = turnManager.GetAttackPlayer();

        if(currentPlayer == previousPlayer)
        {
            return;
        }

        previousPlayer = currentPlayer;

        Color color = currentPlayer != null ? currentPlayer.TeamColor * topIntensity : defaultColor;

        color.a = defaultColor.a;

        ChangeColor(color);
    }

    private void ChangeColor(Color color)
    {
        startColor = runtimeMaterial.GetColor(TopColorId);
        targetColor = color;
        elapsed = 0f;
        isChanging = true;
    }

    private void UpdateColor()
    {
        elapsed += Time.deltaTime;

        float t = changeDuration > 0f ? Mathf.Clamp01(elapsed / changeDuration) : 1f;

        t = Mathf.SmoothStep(0f, 1f, t);

        Color color = Color.Lerp(startColor, targetColor, t);

        runtimeMaterial.SetColor(TopColorId, color);

        if(t >= 1f)
        {
            isChanging = false;
        }
    }

    private void OnDestroy()
    {
        if(runtimeMaterial != null)
        {
            Destroy(runtimeMaterial);
        }
    }
}
