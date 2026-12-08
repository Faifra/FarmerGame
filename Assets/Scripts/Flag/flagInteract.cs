using UnityEngine;

public class flagInteract : MonoBehaviour, IInteractableScript
{
    public string InteractionPrompt => isPrepPhase ? 
        objectInteractMessage
        : "You have to finish the current wave before you can start the next one!";
    [SerializeField] string objectInteractMessage;

    [SerializeField] GameObject waveManagerGO;

    [SerializeField] private bool isTutorial;

    private bool isPrepPhase;

    void Update()
    {
        if(isTutorial)
            isPrepPhase = waveManagerGO.GetComponent<TutorialWaveManager>().IsPrepPhase;
        else
            isPrepPhase = waveManagerGO.GetComponent<WaveManager>().IsPrepPhase;
    }

    void ChangePhase()
    {
        if (isPrepPhase)
        {
            if(isTutorial)
                waveManagerGO.GetComponent<TutorialWaveManager>().ChangePhase = true;
            else
                waveManagerGO.GetComponent<WaveManager>().ChangePhase = true;
        }
    }

    public void Interact()
    {
        ChangePhase();
    }
}
