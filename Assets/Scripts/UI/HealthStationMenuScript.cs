using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.InputSystem;
using System.Collections;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;

public class HealthStationMenuScript : MonoBehaviour
{
    public enum FikaEffect
    {
        None,
        StaminaDepletion,
        StaminaRecovery,
        HealthRegeneration
    }

    [Serializable]
    public class FikaItem
    {
        [Header("Table Preview")]
        public GameObject tableModelPrefab;

        public string itemName;
        [TextArea] public string description;
        public Sprite icon;

        [Min(0)] public int cost;
        [Min(0)] public int healing;

        public FikaEffect effect;

        [Min(0.1f)] public float effectMultiplier = 1f;
        [Min(0f)] public float effectDuration = 20f;
    }

    [Header("Menu")]
    [SerializeField] private GameObject healthStationMenu;
    [SerializeField] private Transform cardContainer;
    [SerializeField] private HealthStationItemCardScript cardPrefab;

    [Header("Items")]
    [SerializeField] private List<FikaItem> items = new List<FikaItem>
    {
        new FikaItem
        {
            itemName = "Kanelbulle",
            description = "A classic cinnamon bun. Restores 20 health.",
            cost = 15,
            healing = 20
        },
        new FikaItem
        {
            itemName = "Chokladboll",
            description = "A chocolate treat. Restores 35 health.",
            cost = 27,
            healing = 35
        },
        new FikaItem
        {
            itemName = "Spettekaka",
            description = "A local dessert. Restores 60 health.",
            cost = 50,
            healing = 60
        },
        new FikaItem
        {
            itemName = "Prinsesstårta",
            description = "A slice of princess cake. Restores 100 health.",
            cost = 95,
            healing = 100
        },
        new FikaItem 
        {
            itemName = "Bryggkaffe",
            description = "Reduces stamina depletion by 50% for 30 seconds.",
            cost = 15,
            effect = FikaEffect.StaminaDepletion,
            effectMultiplier = 0.5f,
            effectDuration = 20f
        },
        new FikaItem 
        {
            itemName = "Varm choklad",
            description = "Doubles stamina recovery for 30 seconds.",
            cost = 10,
            effect = FikaEffect.StaminaRecovery,
            effectMultiplier = 2f,
            effectDuration = 20f
        },
        new FikaItem
        {
            itemName = "Bulle Med Bulle",
            description = "Slowly restores 5 HP per second for 10 seconds.",
            cost = 20,
            effect = FikaEffect.HealthRegeneration,
            effectMultiplier = 2f,
            effectDuration = 10f
        }};

    [Header("Cameras")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private Camera stationCamera;

    [Header("Player")]
    [SerializeField] private PlayerResourceScript playerResources;
    [SerializeField] private PlayerLookScript playerLook;
    [SerializeField] private PlayerWeaponsScript playerWeapons;
    [SerializeField] private PlayerMovementScript playerMovement;

    [Header("HUD")]
    [SerializeField] private GameObject hotbarUI;
    [SerializeField] private GameObject ammoTextUI;

    [Header("Purchase UI")]
    [SerializeField] private TextMeshProUGUI totalCostText;
    [SerializeField] private TextMeshProUGUI totalHealingText;
    [SerializeField] private TextMeshProUGUI availableDropsText;
    [SerializeField] private Button purchaseButton;

    [Header("Table Preview")]
    [SerializeField] private Transform tableSpawnPoint;
    [SerializeField] private float spawnRadius = 0.5f;
    [SerializeField] private float spawnHeight = 0.5f;
    [SerializeField] private float fadeOutDuration = 1f;

    [Header("Preview Physics")]
    [SerializeField] private Vector3 tableColliderSize = new Vector3(2f, 0.2f, 1f);
    [SerializeField] private Vector3 tableColliderCenter = new Vector3(0f, -0.1f, 0f);
    [SerializeField] private float previewPhysicsStep = 0.02f;

    private Scene previewScene;
    private PhysicsScene previewPhysicsScene;
    private float physicsAccumulator;

    private readonly List<List<GameObject>> spawnedItems = new List<List<GameObject>>();

    private readonly List<int> selectedQuantities = new List<int>();

    private bool menuOpen;

    public bool IsMenuOpen => menuOpen;

    private InputAction closeMenuAction;

    private void Start()
    {
        if (healthStationMenu != null)
            healthStationMenu.SetActive(false);

        InitializePreviewPhysics();

        BuildItemCards();
        UpdateTotals();

        closeMenuAction = InputSystem.actions.FindAction("CloseMenu");
    }

    private void BuildItemCards()
    {
        if (cardContainer == null || cardPrefab == null)
            return;
       

        foreach (Transform child in cardContainer)
            Destroy(child.gameObject);

        selectedQuantities.Clear();

        for (int i = 0; i < items.Count; i++)
        {
            selectedQuantities.Add(0);

            FikaItem item = items[i];

            HealthStationItemCardScript card = Instantiate(cardPrefab, cardContainer);

            card.Setup(i, item.icon, item.itemName, item.description, OnQuantityChanged);
        }

        while (spawnedItems.Count < items.Count)
            spawnedItems.Add(new List<GameObject>());
    }

    private void OnQuantityChanged(int itemIndex, int quantity)
    {
        if (itemIndex < 0 || itemIndex >= selectedQuantities.Count)
            return;

        selectedQuantities[itemIndex] = quantity;

        UpdatePreviewItems(itemIndex, quantity);
        UpdateTotals();
    }

    private int CalculateTotalCost()
    {
        int total = 0;

        for (int i = 0; i < items.Count; i++)
            total += items[i].cost * selectedQuantities[i];

        return total;
    }

    private int CalculateTotalHealing()
    {
        int total = 0;

        for (int i = 0; i < items.Count; i++)
            total += items[i].healing * selectedQuantities[i];

        return total;
    }

    private int CalculateEffectiveHealing()
    {
        int missingHealth = Mathf.Max(0, GameManagerScript.MaxHP - GameManagerScript.GetHP());

        return Mathf.Min(CalculateTotalHealing(), missingHealth);
    }

    private void UpdateTotals()
    {
        int totalCost = CalculateTotalCost();
        int effectiveHealing = CalculateEffectiveHealing();

        if (totalCostText != null)
            totalCostText.text = "Total Cost: " + totalCost + " Drops";

        if (totalHealingText != null)
            totalHealingText.text = "Health Regained: " + effectiveHealing + " HP";

        if (availableDropsText != null && playerResources != null)
            availableDropsText.text = "Available: " + playerResources.TotalDrops + " Drops";

        if (purchaseButton != null)
        {
            bool hasSelection = totalCost > 0;
            bool canAfford = playerResources != null && playerResources.TotalDrops >= totalCost;

            purchaseButton.interactable = hasSelection && canAfford;
        }
    }

    public void PurchaseSelection()
    {
        if (playerResources == null)
            return;

        int totalCost = CalculateTotalCost();

        if (totalCost <= 0 || !playerResources.SpendDrops(totalCost))
            return;

        int totalHealing = CalculateTotalHealing();

        if (totalHealing > 0)
            GameManagerScript.RestoreHP(totalHealing);

        for (int i = 0; i < items.Count; i++)
        {
            int quantity = selectedQuantities[i];

            if (quantity <= 0)
                continue;

            ApplyItemEffect(items[i], quantity);
        }

        FadeAllPreviewItems();
        BuildItemCards();
        UpdateTotals();
    }

    private void ApplyItemEffect(FikaItem item, int quantity)
    {
        float totalDuration = item.effectDuration * quantity;

        switch (item.effect)
        {
            case FikaEffect.StaminaDepletion:

                if (playerMovement != null)
                {
                    playerMovement.ApplyTemporaryStaminaDepletionMultiplier(item.effectMultiplier, totalDuration);
                }

                break;

            case FikaEffect.StaminaRecovery:

                if (playerMovement != null)
                {
                    playerMovement.ApplyTemporaryStaminaRecoveryMultiplier(item.effectMultiplier, totalDuration);
                }

                break;

            case FikaEffect.HealthRegeneration:

                if (GameManagerScript.instance != null)
                {
                    GameManagerScript.instance.ApplyTemporaryHealthRegeneration(Mathf.RoundToInt(item.effectMultiplier), totalDuration);
                }

                break;
        }
    }

    public void OpenMenu()
    {
        if (menuOpen)
            return;

        menuOpen = true;
        SwitchCamera(true);

        healthStationMenu.SetActive(true);

        if (hotbarUI != null)
            hotbarUI.SetActive(false);

        if (ammoTextUI != null)
            ammoTextUI.SetActive(false);

        if (playerLook != null)
            playerLook.SetMenuOpen(true);

        if (playerWeapons != null)
            playerWeapons.SetMenuOpen(true);

        if (GameManagerScript.instance != null)
            GameManagerScript.instance.SetHealthMenuOpen(true);

        UpdateTotals();

        for (int i = 0; i < selectedQuantities.Count; i++)
        {
            UpdatePreviewItems(i, selectedQuantities[i]);
        }
    }

    private void Update()
    {
        SimulatePreviewPhysics();

        if (!menuOpen)
            return;

        if (closeMenuAction != null && closeMenuAction.WasPressedThisFrame())
        {
            CloseMenu();
        }
    }

    public void CloseMenu()
    {
        if (!menuOpen)
            return;

        menuOpen = false;
        SwitchCamera(false);

        FadeAllPreviewItems();

        for (int i = 0; i < selectedQuantities.Count; i++)
        {
            selectedQuantities[i] = 0;
        }

        BuildItemCards();
        UpdateTotals();

        healthStationMenu.SetActive(false);

        if (hotbarUI != null)
            hotbarUI.SetActive(true);

        if (ammoTextUI != null)
            ammoTextUI.SetActive(true);

        if (playerLook != null)
            playerLook.SetMenuOpen(false);

        if (playerWeapons != null)
            playerWeapons.SetMenuOpen(false);

        if (GameManagerScript.instance != null)
            GameManagerScript.instance.SetHealthMenuOpen(false);
    }

    private void SwitchCamera (bool stationOpen)
    {
        playerCamera.enabled = !stationOpen;
        stationCamera.enabled = stationOpen;
    }

    private void InitializePreviewPhysics()
    {
        CreateSceneParameters parameters = new CreateSceneParameters(LocalPhysicsMode.Physics3D);

        previewScene = SceneManager.CreateScene("HealthStationPreviewPhysics", parameters);

        previewPhysicsScene = previewScene.GetPhysicsScene();

        GameObject tableProxy = new GameObject("PreviewTableCollider");

        tableProxy.transform.SetPositionAndRotation(tableSpawnPoint.position, tableSpawnPoint.rotation);

        BoxCollider tableCollider = tableProxy.AddComponent<BoxCollider>();
        tableCollider.size = tableColliderSize;
        tableCollider.center = tableColliderCenter;

        SceneManager.MoveGameObjectToScene(tableProxy, previewScene);

        GameObject floorProxy = new GameObject("PreviewFloorCollider");

        floorProxy.transform.position = tableSpawnPoint.position - tableSpawnPoint.up * 1.5f;

        BoxCollider floorCollider = floorProxy.AddComponent<BoxCollider>();

        floorCollider.size = new Vector3(20f, 0.2f, 20f);

        SceneManager.MoveGameObjectToScene(floorProxy, previewScene);
    }

    private void SimulatePreviewPhysics()
    {
        if (!previewPhysicsScene.IsValid())
            return;

        physicsAccumulator += Time.unscaledDeltaTime;

        while (physicsAccumulator >= previewPhysicsStep)
        {
            previewPhysicsScene.Simulate(previewPhysicsStep);
            physicsAccumulator -= previewPhysicsStep;
        }
    }

    private void UpdatePreviewItems(int itemIndex, int quantity)
    {
        if (tableSpawnPoint == null)
            return;

        FikaItem item = items[itemIndex];

        if (item.tableModelPrefab == null)
            return;

        List<GameObject> currentItems = spawnedItems[itemIndex];

        while (currentItems.Count < quantity)
        {
            Vector2 offset = UnityEngine.Random.insideUnitCircle * spawnRadius;

            Vector3 position = tableSpawnPoint.position + tableSpawnPoint.right * offset.x + tableSpawnPoint.forward * offset.y + tableSpawnPoint.up * spawnHeight;

            Quaternion rotation = UnityEngine.Random.rotation;

            GameObject spawned = Instantiate(item.tableModelPrefab, position, rotation);

            SceneManager.MoveGameObjectToScene(spawned, previewScene);

            Rigidbody rb = spawned.GetComponent<Rigidbody>();

            if (rb == null)
                rb = spawned.AddComponent<Rigidbody>();

            rb.isKinematic = false;
            rb.useGravity = true;
            rb.interpolation = RigidbodyInterpolation.Interpolate;

            currentItems.Add(spawned);
        }

        while (currentItems.Count > quantity)
        {
            int lastIndex = currentItems.Count - 1;
            GameObject removed = currentItems[lastIndex];

            currentItems.RemoveAt(lastIndex);

            if (removed != null)
                StartCoroutine(FadeAndDestroy(removed));
        }
    }

    private void EnableMaterialTransparency(Material material)
    {
        if (!material.HasProperty("_Surface"))
            return;

        material.SetFloat("_Surface", 1f);

        material.SetFloat("_Blend", 0f);
        material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);

        material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);

        material.SetFloat("_ZWrite", 0f);

        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.DisableKeyword("_ALPHATEST_ON");
        material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        material.DisableKeyword("_ALPHAMODULATE_ON");

        material.SetOverrideTag("RenderType", "Transparent");
        material.renderQueue = (int)RenderQueue.Transparent;

        material.SetShaderPassEnabled("ShadowCaster", false);
    }

    private IEnumerator FadeAndDestroy(GameObject item)
    {
        if (item == null)
            yield break;

        Renderer[] renderers = item.GetComponentsInChildren<Renderer>();

        List<Material> materials = new List<Material>();
        List<Color> originalColors = new List<Color>();

        foreach (Renderer renderer in renderers)
        {
            foreach (Material material in renderer.materials)
            {
                if (material == null)
                    continue;

                EnableMaterialTransparency(material);

                if (material.HasProperty("_BaseColor"))
                {
                    materials.Add(material);
                    originalColors.Add(material.GetColor("_BaseColor"));
                }
            }
        }

        float timer = 0f;

        while (timer < fadeOutDuration)
        {
            float alpha = 1f - timer / fadeOutDuration;

            for (int i = 0; i < materials.Count; i++)
            {
                if (materials[i] == null)
                    continue;

                Color color = originalColors[i];
                color.a = originalColors[i].a * alpha;

                materials[i].SetColor("_BaseColor", color);
            }

            timer += Time.unscaledDeltaTime;
            yield return null;
        }

        foreach (Material material in materials)
        {
            if (material != null)
                Destroy(material);
        }

        Destroy(item);
    }

    private void FadeAllPreviewItems()
    {
        foreach (List<GameObject> itemList in spawnedItems)
        {
            foreach (GameObject item in itemList)
            {
                if (item != null)
                    StartCoroutine(FadeAndDestroy(item));
            }

            itemList.Clear();
        }
    }

    private void OnDestroy()
    {
        if (previewScene.IsValid() && previewScene.isLoaded)
        {
            SceneManager.UnloadSceneAsync(previewScene);
        }
    }
}