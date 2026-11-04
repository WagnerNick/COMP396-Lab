using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

public class TileObject : MonoBehaviour
{
    private const float TileSpan = 10f;
    private const float HalfSpan = TileSpan * 0.5f;
    private const float QuarterSpan = TileSpan * 0.25f;
    private const float VolumeCenterY = 0.5f;
    private const float VolumeHeight = 2f;

    [SerializeField] private Renderer target;
    [SerializeField] private Material domainMaterial;
    [SerializeField] private TextMesh countLabel;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    private Tile tile;
    private MaterialPropertyBlock block;

    private readonly List<NavMeshModifierVolume> navVolumes = new List<NavMeshModifierVolume>();
    private TileType appliedNavType = TileType.Template;
    private int notWalkableArea = 1;

    private void Awake()
    {
        if (target == null) target = GetComponentInChildren<Renderer>();
        if (countLabel == null) countLabel = GetComponentInChildren<TextMesh>();

        block = new MaterialPropertyBlock();

        int area = NavMesh.GetAreaFromName("Not Walkable");
        if (area >= 0) notWalkableArea = area;
    }

    public void Bind(Tile boundTile) => tile = boundTile;

    public void ShowDomain(int remaining, int total, Color fullColor, Color almostColor)
    {
        if (target == null) return;
        if (domainMaterial != null) target.sharedMaterial = domainMaterial;

        ClearNavBlockers();

        float ratio = total <= 0 ? 0f : (float)remaining / total;
        Tint(Color.Lerp(almostColor, fullColor, ratio));

        if (countLabel != null) countLabel.text = remaining.ToString();
    }

    public void ShowCollapsed(Material material)
    {
        if (target == null) return;

        ClearTint();
        if (material != null) target.sharedMaterial = material;
        if (countLabel != null) countLabel.text = string.Empty;

        ApplyNavBlockers(tile.currentType);
    }

    public void ShowContradiction(Color color)
    {
        if (target == null) return;

        if (domainMaterial != null) target.sharedMaterial = domainMaterial;

        ClearNavBlockers();

        Tint(color);

        if (countLabel != null) countLabel.text = "X";
    }

    private void ApplyNavBlockers(TileType type)
    {
        if (type == appliedNavType) return;
        appliedNavType = type;

        string[] tokens = type.ToString().Split('_');

        if (!tokens[0].Contains("Water"))
        {
            SetNavBoxes();
            return;
        }

        // Plain water tile.
        if (tokens.Length == 1)
        {
            SetNavBoxes(Box(0f, 0f, TileSpan, TileSpan));
            return;
        }

        switch (tokens[1])
        {
            case "H":
            case "V":
                {
                    Vector2 side = $"{tokens[1]}_{tokens[2]}" switch
                    {
                        "H_AB" => Vector2.down,
                        "H_BA" => Vector2.up,
                        "V_AB" => Vector2.right,
                        "V_BA" => Vector2.left,
                        _ => Vector2.zero,
                    };
                    if (side == Vector2.zero) { SetNavBoxes(); return; }

                    SetNavBoxes(Box(
                        side.x * QuarterSpan, side.y * QuarterSpan,
                        side.x != 0f ? HalfSpan : TileSpan,
                        side.y != 0f ? HalfSpan : TileSpan));
                    break;
                }

            case "C":
                {
                    Vector2 corner = tokens[2] switch
                    {
                        "NW" => new Vector2(-1f, 1f),
                        "NE" => new Vector2(1f, 1f),
                        "SE" => new Vector2(1f, -1f),
                        "SW" => new Vector2(-1f, -1f),
                        _ => Vector2.zero,
                    };
                    if (corner == Vector2.zero) { SetNavBoxes(); return; }

                    if (tokens[3] == "BA")
                    {
                        SetNavBoxes(Box(corner.x * QuarterSpan, corner.y * QuarterSpan, HalfSpan, HalfSpan));
                    }
                    else
                    {
                        SetNavBoxes(
                            Box(0f, -corner.y * QuarterSpan, TileSpan, HalfSpan),
                            Box(-corner.x * QuarterSpan, corner.y * QuarterSpan, HalfSpan, HalfSpan));
                    }
                    break;
                }

            default:
                SetNavBoxes();
                break;
        }
    }

    private void ClearNavBlockers()
    {
        if (appliedNavType == TileType.Template) return;
        appliedNavType = TileType.Template;
        SetNavBoxes();
    }

    private static (Vector3 center, Vector3 size) Box(float centerX, float centerZ, float sizeX, float sizeZ)
    {
        return (new Vector3(centerX, VolumeCenterY, centerZ), new Vector3(sizeX, VolumeHeight, sizeZ));
    }

    private void SetNavBoxes(params (Vector3 center, Vector3 size)[] boxes)
    {
        for (int i = 0; i < boxes.Length; i++)
        {
            NavMeshModifierVolume volume = GetNavVolume(i);
            volume.center = boxes[i].center;
            volume.size = boxes[i].size;
            volume.area = notWalkableArea;
            volume.gameObject.SetActive(true);
        }

        for (int i = boxes.Length; i < navVolumes.Count; i++)
        {
            navVolumes[i].gameObject.SetActive(false);
        }
    }

    private NavMeshModifierVolume GetNavVolume(int index)
    {
        while (navVolumes.Count <= index)
        {
            var child = new GameObject($"NavBlocker_{navVolumes.Count}");
            child.layer = gameObject.layer;
            child.transform.SetParent(transform, false);
            navVolumes.Add(child.AddComponent<NavMeshModifierVolume>());
        }
        return navVolumes[index];
    }

    private void Tint(Color color)
    {
        if (target == null) return;

        target.GetPropertyBlock(block);
        block.SetColor(BaseColorId, color);
        block.SetColor(ColorId, color);
        target.SetPropertyBlock(block);
    }

    private void ClearTint()
    {
        if (target == null) return;

        block.Clear();
        target.SetPropertyBlock(block);
    }
}