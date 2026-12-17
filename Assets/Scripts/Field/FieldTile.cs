using UnityEngine;

public class FieldTile : MonoBehaviour
{
    [Header("View")]
    [SerializeField] private MeshRenderer meshRenderer;
    [SerializeField] private Color highlightColor;

    [SerializeField] private Material holoMaterial;

    private bool holo = false;

    [Header("Effet key")]
    [SerializeField] private string effect_Red = "Field_Red";
    [SerializeField] private string effect_Blue = "Field_Blue";

    [Header("Coordinate")]
    [SerializeField]private Vector2Int coordinate;
    public Stone PutedStone {get; private set; } = null;

    [Header("フレームの発光")]
    [SerializeField, Min(0f)]
    private float frameIntensity = 3f;

    private Material originalMaterial;
    private Material tileMaterial;
    private Color defaultColor;

    private void Start()
    {
        EnsureTileMaterial();
    }

    private bool EnsureTileMaterial()
    {
        if (meshRenderer == null)
            meshRenderer = GetComponent<MeshRenderer>();

        if (meshRenderer == null)
            return false;

        // 既に生成されている場合は再利用
        if (tileMaterial != null)
            return true;

        // 元の共有Materialを保持
        originalMaterial = meshRenderer.sharedMaterial;

        if (originalMaterial == null)
            return false;

        // タイル専用Materialを1回だけ生成
        tileMaterial = new Material(originalMaterial);

        defaultColor = tileMaterial.GetColor("_Base_Color");

        meshRenderer.sharedMaterial = tileMaterial;

        return true;
    }

    private void OnDestroy()
    {
        if (tileMaterial == null)
            return;

        // Rendererに破棄済みの参照を残さない
        if (meshRenderer != null)
        {
            Material current = meshRenderer.sharedMaterial;

            if (current == tileMaterial ||
                (holo && current == holoMaterial))
            {
                meshRenderer.sharedMaterial = originalMaterial;
            }
        }

        // 自分で生成したMaterialだけを破棄
        Destroy(tileMaterial);

        tileMaterial = null;
    }

    private void Update()
    {
        if (holo || meshRenderer == null || tileMaterial == null)
        {
            return;
        }

        Color color = defaultColor;

        if (PutedStone != null && PutedStone.Owner != null)
        {
            if (PutedStone.IsTransitioning)
            {
                color = Color.Lerp(PutedStone.Owner.TeamColor, defaultColor, PutedStone.CurrentProg);
            }
        }

        tileMaterial.SetColor("_Base_Color", color);
    }

    public bool PutStone(Stone stone, string effectColor = null)
    {
        const int MATCH_COUNT = 3;
        if (PutedStone != null)
        {
            return false;
        }
        PutedStone = stone;

        SEManager.Instance.PlaySE("Koma_1", PutedStone.transform.position);
        SEManager.Instance.PlaySE("Koma_2", PutedStone.transform.position);
        SEManager.Instance.PlaySE("Koma_3", PutedStone.transform.position);

        var position = this.transform.position + new Vector3(0, (this.transform.localScale.y * 0.5f), 0);
        PutedStone.transform.position = position;

        if(effectColor == "Red")
        {
            EffectManager.Instance.PlayEffect(effect_Red, position);
        }
        else if(effectColor == "Blue")
        {
            EffectManager.Instance.PlayEffect(effect_Blue, position);
        }

        FieldManager.Instance.AddStoneCount();

        MatchCount count = FieldManager.Instance.CheckMatch(this.coordinate);

        FieldCamera.Instance?.CameraShake(0.1f, 0.2f);

        if (count.lineDir_x1_y0 >= MATCH_COUNT)
        {
            MatchStorage.Instance.AddMatchData(count.lineDir_x1_y0, this.coordinate, new Vector2Int(1, 0), PutedStone.Owner);
        }
        if(count.lineDir_x0_y1 >= MATCH_COUNT)
        {
            MatchStorage.Instance.AddMatchData(count.lineDir_x0_y1, this.coordinate, new Vector2Int(0, 1), PutedStone.Owner);
        }
        if(count.lineDir_x1_y1 >= MATCH_COUNT)
        {
            MatchStorage.Instance.AddMatchData(count.lineDir_x1_y1, this.coordinate, new Vector2Int(1, 1), PutedStone.Owner);
        }
        if(count.lineDir_x1_yn1 >= MATCH_COUNT)
        {
            MatchStorage.Instance.AddMatchData(count.lineDir_x1_yn1, this.coordinate, new Vector2Int(1, -1), PutedStone.Owner);
        }


        return true;
    }

    public bool CanPutStone()
    {
        return PutedStone == null;
    }

    public void SetCoodinate(float x, float y)
    {
        coordinate = new Vector2Int((int)x, (int)y);
    }
    public Vector2Int GetCoordinate()
    {
        return coordinate;
    }

    public void ShowColor()
    {
        if(PutedStone != null)
        {
            PutedStone.RevealColor(PutedStone.Owner.TeamColor);
        }
    }

    public void LightUpTile()
    {
        if (holo || !EnsureTileMaterial())
            return;

        Color color = highlightColor;

        if (PutedStone != null &&
            PutedStone.Owner != null &&
            PutedStone.IsTransitioning)
        {
            color = Color.Lerp(PutedStone.Owner.TeamColor, highlightColor, PutedStone.CurrentProg);
        }

        tileMaterial.SetColor("_Base_Color", color);
    }

    public void ResetTileColor()
    {
        if (holo || !EnsureTileMaterial())
            return;

        tileMaterial.SetColor("_Base_Color", defaultColor);
    }

    public void RemoveStone()
    {
        if (PutedStone != null)
        {
            FieldManager.Instance.SubtractStoneCount();

            EffectManager.Instance.PlayEffect("WarunokoSpawn", PutedStone.transform.position);

            SEManager.Instance.PlaySE("Remove_1", PutedStone.transform.position);
            SEManager.Instance.PlaySE("Remove_2", PutedStone.transform.position);

            Destroy(PutedStone.gameObject);
            PutedStone = null;
        }
    }

    public void SetHolo(bool active)
    {
        if (holo == active ||
            (active && holoMaterial == null) ||
            !EnsureTileMaterial())
        {
            return;
        }

        holo = active;

        // 既存のMaterialを切り替える
        meshRenderer.sharedMaterial = active ? holoMaterial : tileMaterial;

        // ホログラム終了時に通常色へ戻す
        if (!active)
        {
            ResetTileColor();
        }
    }

    public void SetFrameColor(Color color)
    {
        // ホログラム中は通常用の枠色を保持
        if (holo || !EnsureTileMaterial())
            return;

        Color hdrCol = new Color(color.r * frameIntensity, color.g * frameIntensity, color.b * frameIntensity);

        tileMaterial.SetColor("_Frame_Color", hdrCol);
    }
}
