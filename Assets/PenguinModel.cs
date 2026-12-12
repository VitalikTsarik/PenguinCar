using UnityEngine;

public sealed class PenguinModel : MonoBehaviour
{
    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    static readonly Color32[] CrewColors =
    {
        new(51, 174, 218, 255),
        new(237, 94, 86, 255),
        new(245, 196, 70, 255),
        new(99, 194, 131, 255)
    };

    [SerializeField] Renderer scarf;

    public void SetCrewSlot(int slot)
    {
        var properties = new MaterialPropertyBlock();
        scarf.GetPropertyBlock(properties);
        properties.SetColor(BaseColor, CrewColors[slot]);
        scarf.SetPropertyBlock(properties);
    }
}
