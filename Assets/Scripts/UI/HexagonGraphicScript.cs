using UnityEngine;
using UnityEngine.UI;

public class HexagonGraphicScript : MaskableGraphic
{
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        float width = rectTransform.rect.width;
        float height = rectTransform.rect.height;

        Vector2[] vertices = {new Vector2(width * 0.25f, height), new Vector2(width * 0.75f, height), new Vector2(width, height * 0.5f), new Vector2(width * 0.75f, 0f), new Vector2(width * 0.25f, 0f), new Vector2(0f, height * 0.5f)};

        for (int i = 0; i < vertices.Length; i++)
        {
            UIVertex vertex = UIVertex.simpleVert;
            vertex.color = color;
            vertex.position = vertices[i];

            vh.AddVert(vertex);
        }

        vh.AddTriangle(0, 1, 2);
        vh.AddTriangle(0, 2, 3);
        vh.AddTriangle(0, 3, 4);
        vh.AddTriangle(0, 4, 5);
    }

    protected override void OnRectTransformDimensionsChange()
    {
        base.OnRectTransformDimensionsChange();
        SetVerticesDirty();
    }
}
