using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

/// <summary>
/// Updates the weapon and trap hotbar UI.
/// </summary>
public class HotbarUIScript : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerWeaponsScript playerWeapons;
    [SerializeField] private HexagonalHotbarLayoutScript weaponHotbarLayout;

    [Header("Weapon Hotbar Slots (1 to 9)")]
    [SerializeField] private GameObject[] weaponSlotObjects;
    [SerializeField] private TextMeshProUGUI[] weaponSlotLabels;
    [SerializeField] private Outline[] weaponSlotOutlines;

    [Header("Trap Hotbar Slots (1 to 5)")]
    [SerializeField] private GameObject[] trapSlotObjects;
    [SerializeField] private TextMeshProUGUI[] trapSlotLabels;
    [SerializeField] private Outline[] trapSlotOutlines;

    [Header("Trap Slot Counts (1 to 5)")]
    [SerializeField] private TextMeshProUGUI[] trapSlotCountLabels;

    [Header("Outline Colors")]
    [SerializeField] private Color selectedOutlineColor = new Color(0.898f, 0.722f, 0.361f);
    [SerializeField] private Color unselectedOutlineColor = new Color(0.753f, 0.753f, 0.753f);

    [Header("Hotbar Toggle Hint")]
    [SerializeField] private Image tabHintBackground;
    [SerializeField] private Color normalHintColor = Color.white;
    [SerializeField] private Color pressedHintColor = new Color(0.55f, 0.55f, 0.55f);
    [SerializeField] private float pressedDuration = 0.15f;

    private InputAction toggleHotbarAction;
    private float pressedTimer;
    private int lastWeaponLayoutMask = -1;

    private void Start()
    {
        toggleHotbarAction = InputSystem.actions.FindAction("Hotbar Toggle");

        if (tabHintBackground != null)
            tabHintBackground.color = normalHintColor;
    }

    private void Update()
    {
        RefreshHotbar();
        UpdateSelectedOutline();
        UpdateTabHint();
    }

    private void RefreshHotbar()
    {
        if (playerWeapons == null)
            return;

        bool trapsActive = playerWeapons.IsTrapHotbarActive();

        if (!trapsActive && weaponHotbarLayout != null)
        {
            int occupiedMask = 0;
            int displayPosition = 0;

            for (int i = 0; i < weaponSlotObjects.Length; i++)
            {
                bool occupied = playerWeapons.HasWeaponInSlot(i);

                if (occupied)
                {
                    occupiedMask |= 1 << i;
                    displayPosition++;

                    if (weaponSlotLabels != null &&
                        i < weaponSlotLabels.Length &&
                        weaponSlotLabels[i] != null)
                    {
                        weaponSlotLabels[i].text = displayPosition.ToString();
                    }
                }
            }

            if (occupiedMask != lastWeaponLayoutMask)
            {
                weaponHotbarLayout.ArrangeSlots(occupiedMask);
                lastWeaponLayoutMask = occupiedMask;
            }
        }

        GameObject[] activeObjects = trapsActive ? trapSlotObjects : weaponSlotObjects;
        GameObject[] inactiveObjects = trapsActive ? weaponSlotObjects : trapSlotObjects;

        SetSlotsInactive(inactiveObjects);

        if (activeObjects != null)
        {
            for (int i = 0; i < activeObjects.Length; i++)
            {
                bool isOccupied = trapsActive || playerWeapons.HasWeaponInSlot(i);

                if (activeObjects[i] != null && activeObjects[i].activeSelf != isOccupied)
                    activeObjects[i].SetActive(isOccupied);
            }
        }

        if (trapSlotCountLabels != null)
        {
            for (int i = 0; i < trapSlotCountLabels.Length && i < 5; i++)
            {
                if (trapSlotCountLabels[i] != null)
                {
                    int count = playerWeapons.GetTrapCount(i);

                    trapSlotCountLabels[i].text = count.ToString();
                    trapSlotCountLabels[i].gameObject.SetActive(trapsActive);
                }
            }
        }
    }

    private void SetSlotsInactive(GameObject[] slots)
    {
        if (slots == null)
            return;

        foreach (GameObject slot in slots)
        {
            if (slot != null && slot.activeSelf)
                slot.SetActive(false);
        }
    }

    private void UpdateSelectedOutline()
    {
        if (playerWeapons == null)
            return;

        bool trapsActive = playerWeapons.IsTrapHotbarActive();

        UpdateOutlines(weaponSlotOutlines, !trapsActive);
        UpdateOutlines(trapSlotOutlines, trapsActive);
    }

    private void UpdateOutlines(Outline[] outlines, bool isActiveHotbar)
    {
        if (outlines == null)
            return;

        int selectedSlot = playerWeapons.GetCurrentHotbarSlot();

        for (int i = 0; i < outlines.Length; i++)
        {
            if (outlines[i] == null)
                continue;

            bool isSelected = isActiveHotbar && i == selectedSlot;

            outlines[i].effectColor = isSelected ? selectedOutlineColor : unselectedOutlineColor;

            outlines[i].enabled = isActiveHotbar;
        }
    }

    private void UpdateTabHint()
    {
        if (tabHintBackground == null || toggleHotbarAction == null)
            return;

        if (toggleHotbarAction.WasPressedThisFrame())
        {
            pressedTimer = pressedDuration;
        }

        if (pressedTimer > 0f)
        {
            pressedTimer -= Time.unscaledDeltaTime;
            tabHintBackground.color = pressedHintColor;
        }
        else
        {
            tabHintBackground.color = normalHintColor;
        }
    }
}