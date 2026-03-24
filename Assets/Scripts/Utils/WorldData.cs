using Unity.VisualScripting;
using UnityEngine;

public class WorldData : MonoBehaviour
{
    public static WorldData Instance;
    [Header("Known Locations")]
    [SerializeField] public Transform hospital;
    [SerializeField] public FoodStorage foodStorage;
    [SerializeField] public Transform fieldOfFood;
    void Awake() => Instance = this;
}
