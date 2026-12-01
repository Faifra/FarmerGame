using UnityEngine;
using UnityEngine.SceneManagement;

public class flagScript : MonoBehaviour
{
    [SerializeField] GameObject flag;
    [SerializeField] bool isPrepPhase = true;
    [SerializeField] float bottomFlag;
    [SerializeField] float topFlag;
    [SerializeField] float flagSpeed;
    [SerializeField] GameObject waveManagerGO;

    [SerializeField] private bool isTutorial = false;


    void Start()
    {
        isTutorial = SceneManager.GetActiveScene().name == "Tutorial";
    }

    // Update is called once per frame
    void Update()
    {
        isPrepPhase = isTutorial ? 
            waveManagerGO.GetComponent<TutorialWaveManager>().IsPrepPhase
            : waveManagerGO.GetComponent<WaveManager>().IsPrepPhase;
        float targetY = isPrepPhase ? bottomFlag : topFlag;

        Vector3 pos = flag.transform.localPosition;

        pos.y = Mathf.MoveTowards(
            pos.y,
            targetY,
            flagSpeed * Time.deltaTime
        );

        flag.transform.localPosition = pos;
    }
}
