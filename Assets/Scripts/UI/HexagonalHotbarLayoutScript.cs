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
        ArrangeSlots(-1);
    }

    public void ArrangeSlots(int occupiedMask)
    {
        if (slots == null || slots.Length == 0)
            return;

        int activeCount = 0;

        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i] != null && (occupiedMask == -1 || (occupiedMask & (1 << i)) != 0))
            {
                activeCount++;
            }
        }

        int topCount = Mathf.Min(slotsOnTopRow, activeCount);
        int positionIndex = 0;

        for (int i = 0; i < slots.Length; i++)
        {
            RectTransform slot = slots[i];

            if (slot == null || (occupiedMask != -1 && (occupiedMask & (1 << i)) == 0))
                continue;

            bool isTopRow = positionIndex < topCount;

            int indexInRow = isTopRow ? positionIndex : positionIndex - topCount;

            int bottomCapacity = slots.Length - slotsOnTopRow;

            float rowWidth;
            float x;
            float y;

            if (isTopRow)
            {
                rowWidth = (topCount - 1) * horizontalSpacing;
                x = -rowWidth * 0.5f + indexInRow * horizontalSpacing;
                y = verticalSpacing * 0.5f;
            }
            else
            {
                rowWidth = (bottomCapacity - 1) * horizontalSpacing;
                x = -rowWidth * 0.5f + indexInRow * horizontalSpacing;
                y = -verticalSpacing * 0.5f;
            }

            slot.sizeDelta = new Vector2(slotWidth, slotHeight);
            slot.anchoredPosition = new Vector2(x, y);

            positionIndex++;
        }
    }
}
