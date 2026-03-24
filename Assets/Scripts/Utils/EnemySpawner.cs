using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class EnemySpawner : MonoBehaviour
{
    [Header("Settings")]
    public GameObject banditPrefab;
    public GameObject civilianPrefab;
    public GameObject guardPrefab;
    public LayerMask groundLayer;
    public TextMeshProUGUI SpawningText; 

    private GameObject prefabToSpawn; // 1. bandits, 2. civilians, 3. guards

    private void Start()
    {
        prefabToSpawn = banditPrefab;
        SpawningText.text = "Bandits";
    }

    void OnClick(InputValue value)
    {
        if (value.isPressed)
        {
            SpawnEnemyAtMouseClick();
        }
    }

    void OnSpawnBandits(InputValue value)
    {
        if (value.isPressed)
        {
            prefabToSpawn = banditPrefab;
            SpawningText.text = "Bandits";
        }
    }

    void OnSpawnCivilians(InputValue value)
    {
        if (value.isPressed)
        {
            prefabToSpawn = civilianPrefab;
            SpawningText.text = "Civilians";
        }
    }

    void OnSpawnGuards(InputValue value)
    {
        if (value.isPressed)
        {
            prefabToSpawn = guardPrefab;
            SpawningText.text = "Guards";
        }
    }

    void SpawnEnemyAtMouseClick()
    {
        Ray ray = Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue());
        Debug.DrawRay(ray.origin, ray.direction * 100f, Color.red);

        RaycastHit hit;
        if (Physics.Raycast(ray, out hit, Mathf.Infinity, groundLayer))
        {
            Instantiate(prefabToSpawn, hit.point, Quaternion.identity);
        }
    }
}
