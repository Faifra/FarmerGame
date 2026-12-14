using UnityEngine;

[CreateAssetMenu(fileName = "New Power-Up", menuName = "Scriptable Objects/PowerUpSO")]
public class PowerUpSO : ScriptableObject
{
    public string powerupname;
    public Sprite icon;
    public PowerUpType type;
    public float pickupRangeIncrease = 3f;
}

public enum PowerUpType
{
    SuperMegaJump,
    BluePill,
    XtremeSpeed,
    FibreMagnet
}
