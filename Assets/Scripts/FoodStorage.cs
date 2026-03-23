using System;
using UnityEngine;

public class FoodStorage : MonoBehaviour
{
    [SerializeField] private float startingFoodCount = 100;
    [SerializeField] private float maxFoodCount = 100;
    [SerializeField] private float currentFood;

    private void Start()
    {
        currentFood = startingFoodCount;
    }

    public void addFood(float addAmount = 1)
    {
        currentFood += addAmount;
        currentFood = Mathf.Clamp(currentFood, 0, maxFoodCount);
    }

    public bool eatFood(float eatAmount = 1)
    {
        if (currentFood < 0) return false;
        currentFood -= 1;
        currentFood = Mathf.Clamp(currentFood, 0, maxFoodCount);
        return true;
    }

    public float getCurrentFoodCount()
    {
        return currentFood;
    }

    public bool isFull()
    {
        return currentFood < maxFoodCount;
    }
}
