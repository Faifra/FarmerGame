using UnityEngine;

public class HexagonalHotbarLayoutScript : MonoBehaviour
{
    [Header("Slots")]
    [SerializeField] private RectTransform[] slots;

    [Header("Layout")]
    [SerializeField] private int slotsOnTopRow = 5;
    [SerializeField] private float horizontalSpacing = 75f;
    [SerializeField] private float verticalSpacing = 90f;

    [Header("Slot Size")]
    [SerializeField] private float slotWidth = 100f;
    [SerializeField] private float slotHeight = 86f;

    private void Start()
    {
        ArrangeSlots();
    }

    private void OnValidate()
    {
        ArrangeSlots();
    }

    public void ArrangeSlots()
    {
        if (slots == null || slots.Length == 0)
            return;

        int topCount = Mathf.Clamp(slotsOnTopRow, 1, slots.Length);
        int bottomCount = slots.Length - topCount;

        float topWidth = (topCount - 1) * horizontalSpacing;
        float bottomWidth = (bottomCount - 1) * horizontalSpacing;

        for (int i = 0; i < slots.Length; i++)
        {
            RectTransform slot = slots[i];

            if (slot == null)
                continue;

            slot.sizeDelta = new Vector2(slotWidth, slotHeight);

            bool isTopRow = i < topCount;

            int indexInRow = isTopRow ? i : i - topCount;
            int rowCount = isTopRow ? topCount : bottomCount;

            float rowWidth = (rowCount - 1) * horizontalSpacing;

            float x = -rowWidth * 0.5f + indexInRow * horizontalSpacing;

            float y = isTopRow ? verticalSpacing * 0.5f : -verticalSpacing * 0.5f;

            slot.anchoredPosition = new Vector2(x, y);
        }
    }
}