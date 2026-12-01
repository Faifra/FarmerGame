using UnityEngine;

public class flagInteract : MonoBehaviour, IInteractableScript
{
    public string InteractionPrompt => isPrepPhase ? 
        objectInteractMessage
        : "You have to finish the current wave before you can start the next one!";
    [SerializeField] string objectInteractMessage;

    [SerializeField] GameObject waveManagerGO;

    private bool isPrepPhase;

    void Update()
    {
        isPrepPhase = waveManagerGO.GetComponent<TutorialWaveManager>().IsPrepPhase;
    }

    void ChangePhase()
    {
        if (isPrepPhase)
        {
            waveManagerGO.GetComponent<TutorialWaveManager>().ChangePhase = true;
        }
    }

    public void Interact()
    {
        ChangePhase();
    }
}
