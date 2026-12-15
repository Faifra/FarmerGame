using TMPro;
using UnityEngine;

public class WaveUIScript : MonoBehaviour
{
    [SerializeField] private WaveManager waveManager; //ref to wave manager
    [SerializeField] private TextMeshProUGUI waveText; //current wave
    // [SerializeField] private TextMeshProUGUI phaseText; //current phase

    [SerializeField] private TextMeshProUGUI timerText;
    [SerializeField] private float outlineWidth = 0.2f;

    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {
        //waveText.text = "Wave: " + (waveManager.CurrentWave) + "\nTotal Enemies Remaining: " + waveManager.EnemiesRemaining;
        /*
        if (waveManager.IsPrepPhase)
        {
            phaseText.text = "Current phase: Prep Phase";
        }
        else
        {
            phaseText.text = "Current phase: Wave Phase";
        }*/

        if (waveManager == null)
            return;

        if (waveText != null)
        {
            waveText.text = waveManager.CurrentWave.ToString();

            if (waveManager.IsPrepPhase)
            {
                waveText.color = Color.white;
                waveText.outlineColor = waveManager.PrepTimeRemaining <= 10f ? Color.red : Color.white;
            }
            else
            {
                waveText.color = Color.red;
                waveText.outlineColor = Color.red;
            }
        }

        if (timerText != null)
        {
            timerText.outlineWidth = outlineWidth;

            if (waveManager.IsPrepPhase)
            {
                timerText.text = Mathf.CeilToInt(waveManager.PrepTimeRemaining).ToString();

                timerText.color = Color.white;
                timerText.outlineColor = waveManager.PrepTimeRemaining <= 10f ? Color.red : Color.white;
            }
            else
            {
                timerText.text = Mathf.CeilToInt(waveManager.WaveTimeRemaining).ToString();

                timerText.color = Color.red;
                timerText.outlineColor = Color.red;
            }
        }
    }
}
