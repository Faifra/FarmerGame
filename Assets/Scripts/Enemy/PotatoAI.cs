using UnityEngine;

public class PotatoAI : MonoBehaviour
{
    [SerializeField] private int maxFollowers = 4;

    [SerializeField] private int followerCount = 0;

    [SerializeField] private EnemyHealthScript healthScript;

    public bool HasAvailableSlots => followerCount < maxFollowers;
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        if (healthScript.IsDead)
        {
            followerCount = 0;
        }
    }

    public bool TryRecruit()
    {
        if (followerCount >= maxFollowers || healthScript.IsDead)
            return false;

        followerCount++;
        return true;
    }
}
