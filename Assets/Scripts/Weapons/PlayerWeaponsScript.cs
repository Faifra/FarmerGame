using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

/// <summary>
/// Manages weapon selection, hotbars, attacks, and trap placement.
/// </summary>
public class PlayerWeaponsScript : MonoBehaviour
{
    public enum WeaponOwnership
    {
        Owned,
        NotOwned
    }

    [Header("Starting Weapon Ownership")]
    [SerializeField] private WeaponOwnership[] weaponOwnership;

    // Weapons available to the player at startup.
    [Header("Weapons")]
    [SerializeField] private GameObject[] weapons;

    // Number of slots available in each hotbar.
    private const int PrimaryHotbarSize = 9;
    private const int TrapHotbarSize = 5;

    // Stores regular weapons and traps separately.
    private GameObject[] primaryHotbar = new GameObject[PrimaryHotbarSize];
    private GameObject[] trapHotbar = new GameObject[TrapHotbarSize];

    [Header("Primary Hotbar Order")]
    [SerializeField] private GameObject[] primaryWeaponOrder = new GameObject[9];

    // Input actions for combat, hotbar switching, and slot selection.
    private InputAction attackAction;
    private InputAction weaponScrollAction;
    private InputAction placeTrapAction;
    private InputAction toggleHotbarAction;
    private InputAction reloadAction;
    private InputAction[] selectActions = new InputAction[PrimaryHotbarSize];

    // Tracks the selected slot and currently active hotbar.
    private int currentSlot = -1;
    private int activeHotbar = 0;

    // Prevents weapon input while a menu is open.
    private bool menuOpen = false;

    // Trap prefabs used when placing purchased traps.
    [Header("Trap Prefabs")]
    [SerializeField] private GameObject launchTrapPrefab;
    [SerializeField] private GameObject pullTrapPrefab;
    [SerializeField] private GameObject beehiveTrapPrefab;
    [SerializeField] private GameObject magnifyingGlassTrapPrefab;
    [SerializeField] private GameObject sprinklerTrapPrefab;

    // References to the trap placement system and trap weapon objects.
    private TrapPlacementScript trapPlacement;

    private GameObject launchTrapWeapon;
    private GameObject pullTrapWeapon;
    private GameObject beehiveTrapWeapon;
    private GameObject magnifyingGlassTrapWeapon;
    private GameObject sprinklerTrapWeapon;

    // Tracks the number of each trap available to place.
    private int launchTrapCount = 0;
    private int pullTrapCount = 0;
    private int beehiveTrapCount = 0;
    private int magnifyingGlassTrapCount = 0;
    private int sprinklerTrapCount = 0;

    private GrappleControllerScript grappleController;

    // Returns the hotbar currently selected by the player.
    private GameObject[] ActiveHotbar => activeHotbar == 0 ? primaryHotbar : trapHotbar;

    // Initializes input actions, sorts weapons into slots, and selects the first usable weapon.
    private void Start()
    {
        attackAction = InputSystem.actions.FindAction("Attack");
        weaponScrollAction = InputSystem.actions.FindAction("WeaponScroll");
        placeTrapAction = InputSystem.actions.FindAction("PlaceTrap");
        toggleHotbarAction = InputSystem.actions.FindAction("Hotbar Toggle");
        reloadAction = InputSystem.actions.FindAction("Reload");

        for (int i = 0; i < PrimaryHotbarSize; i++)
        {
            selectActions[i] = InputSystem.actions.FindAction("Select " + (i + 1));
        }

        trapPlacement = GetComponent<TrapPlacementScript>();
        grappleController = GetComponent<GrappleControllerScript>();

        if (weapons != null)
        {
            for (int i = 0; i < weapons.Length; i++)
            {
                GameObject weapon = weapons[i];

                if (weapon == null)
                    continue;

                RangedWeaponScript rangedWeapon = weapon.GetComponent<RangedWeaponScript>();

                if (rangedWeapon != null)
                    rangedWeapon.SetReloadManager(this);

                weapon.SetActive(false);

                TrapBaseScript trap = weapon.GetComponent<TrapBaseScript>();

                if (trap is LaunchTrapScript)
                    launchTrapWeapon = weapon;
                else if (trap is PullTrapScript)
                    pullTrapWeapon = weapon;
                else if (trap is BeehiveTrapScript)
                    beehiveTrapWeapon = weapon;
                else if (trap is MagnifyingGlassTrapScript)
                    magnifyingGlassTrapWeapon = weapon;
                else if (trap is SprinklerTrapScript)
                    sprinklerTrapWeapon = weapon;
            }
        }

        trapHotbar[0] = launchTrapWeapon;
        trapHotbar[1] = pullTrapWeapon;
        trapHotbar[2] = beehiveTrapWeapon;
        trapHotbar[3] = sprinklerTrapWeapon;
        trapHotbar[4] = magnifyingGlassTrapWeapon;

        RebuildPrimaryHotbar();
    }

    // Processes weapon input while gameplay is active and trap placement is inactive.
    private void Update()
    {
        if (menuOpen)
            return;

        if (trapPlacement != null && trapPlacement.IsPlacingTrap())
            return;

        if (toggleHotbarAction != null && toggleHotbarAction.WasPressedThisFrame())
        {
            ToggleHotbar();
        }

        for (int i = 0; i < selectActions.Length; i++)
        {
            if (selectActions[i] != null && selectActions[i].WasPressedThisFrame())
            {
                if (activeHotbar == 0)
                    SelectPrimaryDisplaySlot(i);
                else
                    SelectSlot(i);
            }
        }

        float scroll = weaponScrollAction != null ? weaponScrollAction.ReadValue<float>() : 0f;

        if (scroll > 0f)
        {
            CycleWeapons(1);
        }
        else if (scroll < 0f)
        {
            CycleWeapons(-1);
        }

        if (reloadAction != null && reloadAction.WasPressedThisFrame())
        {
            ReloadCurrentWeapon();
        }

        if (attackAction != null && attackAction.WasPressedThisFrame())
        {
            Attack();
        }

        if (attackAction != null && attackAction.IsPressed())
        {
            HoldAttack();
        }

        if (attackAction != null && attackAction.WasReleasedThisFrame())
        {
            StopAttack();
        }

        if (placeTrapAction != null && placeTrapAction.WasPressedThisFrame())
        {
            PlaceTrap();
        }
    }

    // Selects a weapon using its current displayed position.
    private void SelectPrimaryDisplaySlot(int displaySlot)
    {
        int currentDisplayPosition = 0;

        for (int i = 0; i < primaryHotbar.Length; i++)
        {
            if (primaryHotbar[i] == null)
                continue;

            if (currentDisplayPosition == displaySlot)
            {
                SelectSlot(i);
                return;
            }

            currentDisplayPosition++;
        }
    }

    // Reloads the currently selected ranged weapon.
    private void ReloadCurrentWeapon()
    {
        if (currentSlot < 0)
            return;

        GameObject weapon = ActiveHotbar[currentSlot];

        if (weapon == null)
            return;

        RangedWeaponScript rangedWeapon = weapon.GetComponent<RangedWeaponScript>();

        if (rangedWeapon != null)
            rangedWeapon.Reload();
    }

    // Enables or disables weapon input when menus open or close.
    public void SetMenuOpen(bool open)
    {
        menuOpen = open;
    }

    public int GetTrapCount(int slot)
    {
        if (slot < 0 || slot >= TrapHotbarSize)
            return 0;

        switch (slot)
        {
            case 0:
                return launchTrapCount;

            case 1:
                return pullTrapCount;

            case 2:
                return beehiveTrapCount;

            case 3:
                return sprinklerTrapCount;

            case 4:
                return magnifyingGlassTrapCount;

            default:
                return 0;
        }
    }

    // Increases the number of launch traps the player has.
    public void AddLaunchTrap()
    {
        if (launchTrapWeapon == null || launchTrapPrefab == null)
            return;

        launchTrapCount++;
    }

    // Increases the number of pull traps the player has.
    public void AddPullTrap()
    {
        if (pullTrapWeapon == null || pullTrapPrefab == null)
            return;

        pullTrapCount++;
    }

    // Increases the number of beehive traps the player has.
    public void AddBeehiveTrap()
    {
        if (beehiveTrapWeapon == null || beehiveTrapPrefab == null)
            return;

        beehiveTrapCount++;
    }

    // Increases the number of sprinkler traps the player has.
    public void AddSprinklerTrap()
    {
        if (sprinklerTrapWeapon == null || sprinklerTrapPrefab == null)
            return;

        sprinklerTrapCount++;
    }

    // Increases the number of magnifying glass traps the player has.
    public void AddMagnifyingGlassTrap()
    {
        if (magnifyingGlassTrapWeapon == null || magnifyingGlassTrapPrefab == null)
            return;

        magnifyingGlassTrapCount++;
    }

    // Switches between the primary and trap hotbars.
    private void ToggleHotbar()
    {
        activeHotbar = 1 - activeHotbar;
        SelectFirstAvailableSlot();
    }

    // Selects the first usable slot or clears the selection if none are available.
    private void SelectFirstAvailableSlot()
    {
        GameObject[] hotbar = ActiveHotbar;

        for (int i = 0; i < hotbar.Length; i++)
        {
            if (CanUseSlot(i))
            {
                SelectSlot(i);
                return;
            }
        }

        currentSlot = -1;
        DeactivateAllWeapons();
    }

    // Activates the selected weapon and deactivates all others.
    private void SelectSlot(int slot)
    {
        if (!CanUseSlot(slot))
            return;

        GameObject[] oldHotbar = ActiveHotbar;
        GameObject currentWeapon = null;

        if (currentSlot >= 0 && currentSlot < oldHotbar.Length)
            currentWeapon = oldHotbar[currentSlot];

        GameObject newWeapon = oldHotbar[slot];

        if (currentWeapon != newWeapon && currentWeapon != null && currentWeapon.GetComponent<GrapplingWeaponScript>() != null && grappleController != null)
        {
            grappleController.OnWeaponSwitch();
        }

        currentSlot = slot;

        DeactivateAllWeapons();

        if (newWeapon != null)
            newWeapon.SetActive(true);
    }

    // Checks whether a slot contains a weapon or a trap with remaining inventory.
    private bool CanUseSlot(int slot)
    {
        GameObject[] hotbar = ActiveHotbar;

        if (slot < 0 || slot >= hotbar.Length)
            return false;

        GameObject weapon = hotbar[slot];

        if (weapon == null)
            return false;

        TrapBaseScript trap = weapon.GetComponent<TrapBaseScript>();

        if (trap is LaunchTrapScript)
            return launchTrapCount > 0;

        if (trap is PullTrapScript)
            return pullTrapCount > 0;

        if (trap is BeehiveTrapScript)
            return beehiveTrapCount > 0;

        if (trap is MagnifyingGlassTrapScript)
            return magnifyingGlassTrapCount > 0;

        if (trap is SprinklerTrapScript)
            return sprinklerTrapCount > 0;

        return true;
    }

    // Cycles through the hotbar until a usable slot is found.
    private void CycleWeapons(int direction)
    {
        GameObject[] hotbar = ActiveHotbar;

        if (currentSlot == -1)
        {
            SelectFirstAvailableSlot();
            return;
        }

        for (int i = 1; i <= hotbar.Length; i++)
        {
            int nextSlot = (currentSlot + direction * i + hotbar.Length * 2) % hotbar.Length;

            if (CanUseSlot(nextSlot))
            {
                SelectSlot(nextSlot);
                return;
            }
        }
    }

    public bool HasWeaponInSlot(int slot)
    {
        return slot >= 0 && slot < primaryHotbar.Length && primaryHotbar[slot] != null;
    }

    // Returns the index of the currently selected hotbar slot.
    public int GetCurrentHotbarSlot()
    {
        return currentSlot;
    }

    public bool IsTrapHotbarActive()
    {
        return activeHotbar == 1;
    }

    public int GetActiveHotbarSize()
    {
        return ActiveHotbar.Length;
    }

    public RangedWeaponScript GetCurrentRangedWeapon()
    {
        if (currentSlot < 0)
            return null;

        GameObject[] hotbar = ActiveHotbar;

        if (currentSlot >= hotbar.Length)
            return null;

        GameObject weapon = hotbar[currentSlot];

        if (weapon == null)
            return null;

        return weapon.GetComponent<RangedWeaponScript>();
    }

    // Disables all weapon objects before another weapon is selected.
    private void DeactivateAllWeapons()
    {
        if (weapons == null)
            return;

        foreach (GameObject weapon in weapons)
        {
            if (weapon != null)
                weapon.SetActive(false);
        }
    }

    // Executes the selected weapon's attack.
    private void Attack()
    {
        if (currentSlot < 0)
            return;

        GameObject weapon = ActiveHotbar[currentSlot];

        if (weapon == null)
            return;

        WeaponScript weaponScript = weapon.GetComponent<WeaponScript>();

        if (weaponScript != null)
            weaponScript.Attack();
    }

    // Handles continuous attacks for ranged weapons while the attack input is held.
    private void HoldAttack()
    {
        if (currentSlot < 0)
            return;

        GameObject weapon = ActiveHotbar[currentSlot];

        if (weapon == null)
            return;

        RangedWeaponScript rangedWeapon = weapon.GetComponent<RangedWeaponScript>();

        if (rangedWeapon != null)
            rangedWeapon.HoldAttack();
    }

    // Stops continuous firing when the attack button is released.
    private void StopAttack()
    {
        if (currentSlot < 0)
            return;

        GameObject weapon = ActiveHotbar[currentSlot];

        if (weapon == null)
            return;

        RangedWeaponScript rangedWeapon = weapon.GetComponent<RangedWeaponScript>();

        if (rangedWeapon != null)
            rangedWeapon.StopAttack();

        MeleeWeaponScript meleeWeapon = weapon.GetComponent<MeleeWeaponScript>();

        if (meleeWeapon != null)
        {
            meleeWeapon.ReleaseChargeAttack();
            return;
        }
    }

    // Starts placement using the prefab matching the selected trap type.
    private void PlaceTrap()
    {
        if (trapPlacement == null || currentSlot < 0)
            return;

        GameObject weapon = ActiveHotbar[currentSlot];

        if (weapon == null)
            return;

        TrapBaseScript trap = weapon.GetComponent<TrapBaseScript>();

        if (trap is LaunchTrapScript && launchTrapCount > 0)
        {
            trapPlacement.StartPlacement(launchTrapPrefab);
        }
        else if (trap is PullTrapScript && pullTrapCount > 0)
        {
            trapPlacement.StartPlacement(pullTrapPrefab);
        }
        else if (trap is BeehiveTrapScript && beehiveTrapCount > 0)
        {
            trapPlacement.StartPlacement(beehiveTrapPrefab);
        }
        else if (trap is MagnifyingGlassTrapScript && magnifyingGlassTrapCount > 0)
        {
            trapPlacement.StartPlacement(magnifyingGlassTrapPrefab);
        }
        else if (trap is SprinklerTrapScript && sprinklerTrapCount > 0)
        {
            trapPlacement.StartPlacement(sprinklerTrapPrefab);
        }
    }

    // Consumes one trap after placement and selects the next available slot.
    public void TrapPlacementConfirmed()
    {
        if (activeHotbar != 1 || currentSlot < 0 || currentSlot >= trapHotbar.Length)
            return;

        switch (currentSlot)
        {
            case 0:
                if (launchTrapCount > 0)
                    launchTrapCount--;
                else
                    return;
                break;

            case 1:
                if (pullTrapCount > 0)
                    pullTrapCount--;
                else
                    return;
                break;

            case 2:
                if (beehiveTrapCount > 0)
                    beehiveTrapCount--;
                else
                    return;
                break;

            case 3:
                if (sprinklerTrapCount > 0)
                    sprinklerTrapCount--;
                else
                    return;
                break;

            case 4:
                if (magnifyingGlassTrapCount > 0)
                    magnifyingGlassTrapCount--;
                else
                    return;
                break;
        }

        SelectFirstAvailableSlot();
    }

    public bool CanPurchaseWeapon(int weaponIndex)
    {
        if (weapons == null || weaponOwnership == null || weaponIndex < 0 || weaponIndex >= weapons.Length || weaponIndex >= weaponOwnership.Length)
        {
            return false;
        }

        GameObject weapon = weapons[weaponIndex];

        if (weapon == null)
            return false;

        if (weaponOwnership[weaponIndex] == WeaponOwnership.Owned)
            return false;

        if (primaryWeaponOrder == null ||
            System.Array.IndexOf(primaryWeaponOrder, weapon) == -1)
        {
            return false;
        }

        return true;
    }

    public bool PurchaseWeapon(int weaponIndex)
    {
        if (!CanPurchaseWeapon(weaponIndex))
            return false;

        weaponOwnership[weaponIndex] = WeaponOwnership.Owned;

        RebuildPrimaryHotbar();

        return true;
    }

    private int FindFirstEmptySlot(GameObject[] hotbar)
    {
        for (int i = 0; i < hotbar.Length; i++)
        {
            if (hotbar[i] == null)
                return i;
        }

        return -1;
    }

    public void StartWeaponReload(RangedWeaponScript weapon, float duration)
    {
        if (weapon == null)
            return;

        StartCoroutine(WeaponReloadRoutine(weapon, duration));
    }

    private IEnumerator WeaponReloadRoutine(RangedWeaponScript weapon, float duration)
    {
        yield return new WaitForSeconds(duration);

        if (weapon != null)
            weapon.CompleteReload();
    }

    private bool IsWeaponOwned(GameObject weapon)
    {
        if (weapon == null || weapons == null || weaponOwnership == null)
            return false;

        for (int i = 0; i < weapons.Length && i < weaponOwnership.Length; i++)
        {
            if (weapons[i] == weapon)
                return weaponOwnership[i] == WeaponOwnership.Owned;
        }

        return false;
    }

    private void RebuildPrimaryHotbar()
    {
        GameObject previouslySelected = null;

        if (activeHotbar == 0 && currentSlot >= 0 && currentSlot < primaryHotbar.Length)
        {
            previouslySelected = primaryHotbar[currentSlot];
        }

        for (int i = 0; i < primaryHotbar.Length; i++)
        {
            GameObject weapon = i < primaryWeaponOrder.Length ? primaryWeaponOrder[i] : null;

            primaryHotbar[i] = IsWeaponOwned(weapon) ? weapon : null;
        }

        if (activeHotbar != 0)
            return;

        currentSlot = -1;

        if (previouslySelected != null)
        {
            for (int i = 0; i < primaryHotbar.Length; i++)
            {
                if (primaryHotbar[i] == previouslySelected)
                {
                    currentSlot = i;
                    break;
                }
            }
        }

        DeactivateAllWeapons();

        if (currentSlot >= 0)
            primaryHotbar[currentSlot].SetActive(true);
        else
            SelectFirstAvailableSlot();
    }
}