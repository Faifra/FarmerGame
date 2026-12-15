using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Handles waves by holding a list of all waves as scriptable objects, and a list of all spawners. 
/// Divides all enemies in current wave into spawners to evenly distribute enemies across the map.
/// more todo:
/// - buttons to skip wave cooldown (start next wave immediately)
/// - text to display what enemies are spawning in current wave, and enemies remaining in current wave.
/// </summary>

public class WaveManager : MonoBehaviour
{
    [SerializeField] private List<WaveSO> waves; //list of all waves, they are scriptable objects
    [SerializeField] private List<SpawnEnemy> spawners; //list of spawners scattered throughout the map. 
    [SerializeField] private float waveInterval = 120f;
    [SerializeField] private float waveTimer = 0f;

    [SerializeField] private float prepPhaseTime = 30f;
    [SerializeField] private float prepTimer = 0f;
    [SerializeField] private bool isPrepPhase = false;
    [SerializeField] private bool changePhase = false;

    [Header("Enemy Health Scaling")]
    [SerializeField] private int healthIncreasePerWave = 10;

    [Header("Extra Health Layers")]
    [SerializeField] private int wavesPerExtraLayer = 8;
    [SerializeField] private int healthPerExtraLayer = 70;

    [Header("Infinite Mode Wave Settings")]
    [SerializeField] private float additionalEnemies = 5f;
    [SerializeField] private float waveScaleFactor = 1.05f;
    [SerializeField] private List<GameObject> availableEnemies;

    private List<WaveEnemy> infiniteWaveEnemies = new();

    public bool IsPrepPhase
    {
        get => isPrepPhase;
    }

    public bool ChangePhase
    {
        set => changePhase = value;
    }

    [Header("References")]
    [SerializeField] private GameManagerScript gameManager;

    private HashSet<EnemyType> firstEncounters = new(); //hashset has "unique" values so it can keep track of each unique type.
    //each time a unique enemy is added they become a "boss":

    private Dictionary<EnemyType, int> enemyWaveAppearances = new(); //tracks how many waves each enemy type has appeared in.
    public int CurrentWave => currentWaveIndex;
    public int EnemiesRemaining => enemiesRemaining;

    public float WaveTimeRemaining => Mathf.Max(0f, waveInterval - waveTimer);
    public float PrepTimeRemaining => Mathf.Max(0f, prepPhaseTime - prepTimer);

    private int currentWaveIndex; //current wave
    private int enemiesRemaining; //enemies remaining of current wave

    private void Start()
    {   
        StartWave(); //start first wave immediately, should change to prep timer instantly instead, so player can mentally prepare for a bit before game starts
    }

    private void Update()
    {
        if (isPrepPhase && changePhase) //if is prep phase     
        {
            StartWave();
            changePhase = false;
            isPrepPhase = false;
        }

        if (isPrepPhase) //if is prep phase     
        {
            waveTimer = 0f; //reset wave timer so it doesnt continue during prep phase

            prepTimer += Time.deltaTime; //start prep timer

            if (prepTimer >= prepPhaseTime) //once prep timer reaches prep phase time:
            {
                isPrepPhase = false; //prep phase is over
                prepTimer = 0f; //reset prep timer

                StartWave();
            }
        }
        else //when prep phase = false, we're in "wave phase" or something :P
        {
            prepTimer = 0f; //we already reset prep timer, but doing it again for safety measures i suppose

            waveTimer += Time.deltaTime; //start wave timer

            if (waveTimer >= waveInterval) //when wave timer reaches wave interval: 
            {
                isPrepPhase = true; //start prep phase
                waveTimer = 0f; //reset wave timer to prevent it from continuing to count during prep phase.
            }
        }

        if (currentWaveIndex >= waves.Count && enemiesRemaining <= 0 && !gameManager.infiniteMode)
        {
            AskPlayerToContinuePlaying();
            //Cursor.lockState = CursorLockMode.None;
            //Cursor.visible = true;
            //GameManagerScript.LoadScene("Main");
            //SceneManager.GetActiveScene();
        }
    }

    private void StartWave()
    {
        List<WaveEnemy> currentWaveEnemies;

        if (gameManager.infiniteMode)
        {
            GenerateInfiniteWaves();

            currentWaveEnemies = infiniteWaveEnemies;
        }
        else
        {
            if (currentWaveIndex >= waves.Count) return;

            currentWaveEnemies = waves[currentWaveIndex].enemies;
        }

        HashSet<EnemyType> typesInWave = new(); //counts each enemy type only once per wave.

        foreach (WaveEnemy waveEnemy in currentWaveEnemies)
        {
            EnemyHealthScript prefabHealth =
                waveEnemy.enemyPrefab.GetComponent<EnemyHealthScript>();

            if (prefabHealth != null)
                typesInWave.Add(prefabHealth.Type);
        }

        foreach (EnemyType type in typesInWave)
        {
            if (!enemyWaveAppearances.ContainsKey(type))
                enemyWaveAppearances[type] = 0;

            enemyWaveAppearances[type]++;
        }

        int spawnerIndex = 0;

        foreach (WaveEnemy enemy in currentWaveEnemies)
        {
            for (int i = 0; i < enemy.amount; i++)
            {
                SpawnEnemy spawner = spawners[spawnerIndex];

                GameObject spawnedEnemy = spawner.Spawn(enemy.enemyPrefab);

                EnemyHealthScript enemyHealth = spawnedEnemy.GetComponent<EnemyHealthScript>(); //we retrieve enemyhealthscript for each enemy that spawns.
                //we do this because this script uses the EnemyType enum to identify which type of enemy is spawning. 
                //this allows us to track unique encounters, hashset is only able to store one of each unique type, so if a new type is added to hashset
                //we can turn that enemy into a boss, if it already exists nothing will happen.
                Debug.Log($"enemies left of current wave: {currentWaveEnemies.Count}");

                if (enemyHealth != null)
                {
                    EnemyType type = enemyHealth.Type;

                    int appearances = enemyWaveAppearances[type];
                    int healthBonus = appearances * healthIncreasePerWave;

                    enemyHealth.MaxHealth += healthBonus;

                    if (appearances >= wavesPerExtraLayer)
                    {
                        EnemyHealthBarScript healthBar = spawnedEnemy.GetComponent<EnemyHealthBarScript>();

                        if (healthBar != null)
                            healthBar.ShowSecondSlider();
                    }

                    EnemyHealthLevels healthLevels = spawnedEnemy.GetComponent<EnemyHealthLevels>();

                    if (healthLevels != null)
                    {
                        int additionalLayers = appearances / wavesPerExtraLayer;

                        healthLevels.ConfigureHealthLayers(additionalLayers, healthPerExtraLayer);
                    }

                    if (firstEncounters.Add(type)) //try to add the enemy to hashset. if it already exsits it will return false and skip the rest of the code within
                        //this block.
                    {
                        Debug.Log($"Unique enemy appearance: {type}!");
                        CreateBoss(spawnedEnemy);
                    }
                }

                enemiesRemaining++;

                spawnerIndex = (spawnerIndex + 1) % spawners.Count;
            }
        }

        currentWaveIndex++;
    }

    public void EnemyDied()
    {
        if (enemiesRemaining > 0)
        {
            enemiesRemaining--;
            Debug.Log($"total enemies left: {enemiesRemaining}");

            if (enemiesRemaining <= 0) //this works two ways. 
                //if player is behind, prep phase will start once all enemies are dead.
                //if player is "ahead", prep phase will start early. works the same way, prep phase starts regardless when all enemies are dead.
            {
                Debug.Log("starting prep phase");
                isPrepPhase = true;
                waveTimer = 0f;
            }
        }
    }

    public void CreateBoss(GameObject enemy)
    {
        EnemyHealthScript health = enemy.GetComponent<EnemyHealthScript>();

        if (health == null)
            return;

        health.MaxHealth *= (int)health.HealthFactor;
        enemy.transform.localScale *= health.ScaleFactor;
        
        enemy.AddComponent<BossUIHelperScript>();

    }

    public bool TenSecondsLeft()
    {
        return prepTimer + 10 > prepPhaseTime;
    }

    private void AskPlayerToContinuePlaying()
    {
        gameManager.GameFinishedMenu();
    }

    public void InitializeInfiniteMode()
    {
        WaveSO lastWave = waves[waves.Count - 1];

        foreach (WaveEnemy enemy in lastWave.enemies)
        {
            infiniteWaveEnemies.Add(new WaveEnemy
            {
                enemyPrefab = enemy.enemyPrefab,
                amount = enemy.amount
            });
        }
    }

    private void GenerateInfiniteWaves()
    {
        int enemiesToAdd = Mathf.FloorToInt(additionalEnemies);

        for (int i = 0; i < enemiesToAdd; i++)
        {
            int randomIndex = Random.Range(0, availableEnemies.Count);

            GameObject selectedEnemy = availableEnemies[randomIndex];

            int index = infiniteWaveEnemies.FindIndex(enemy => enemy.enemyPrefab == selectedEnemy);

            if (index != -1)
            {
                infiniteWaveEnemies[index].amount++;
            }
            else
            {
                infiniteWaveEnemies.Add(new WaveEnemy
                {
                    enemyPrefab = selectedEnemy,
                    amount = 1
                });
            }
        }

        additionalEnemies *= waveScaleFactor;
        Debug.Log($"additional enemies: {additionalEnemies} is it prep phase?: {isPrepPhase}");
    }

}
