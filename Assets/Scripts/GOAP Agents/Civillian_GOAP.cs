using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Assertions.Must;

public class Civillian_GOAP : GoapAgent, IDamageable
{
    [Header("Sensors")]
    [SerializeField] Sensor chaseSensor;
    [SerializeField] Sensor guardSensor;

    [Header("Known Locations")]
    [SerializeField] Transform hospital;
    [SerializeField] FoodStorage foodStorage;
    [SerializeField] Transform fieldOfFood;

    [Header("Stats")]
    public float health = 100;
    public float stamina = 100;
    public float walkSpeed = 2;
    public float runSpeed = 4;

    protected CountdownTimer statsTimer;
    bool pickedUpFood = false;

    [Header("Text")]
    public TextMeshPro healthText;
    public TextMeshPro staminaText;
    public TextMeshPro goalText;

    protected override void SetupTimers()
    {
        statsTimer = new CountdownTimer(0.5f);
        statsTimer.OnTimerStop += () =>
        {
            UpdateStats();
            statsTimer.Start();
        };
        statsTimer.Start();
    }

    protected override void SetupBeliefs()
    {
        if (hospital == null)
            hospital = WorldData.Instance.hospital;
        if (foodStorage == null)
            foodStorage = WorldData.Instance.foodStorage;
        if (fieldOfFood == null)
            fieldOfFood = WorldData.Instance.fieldOfFood;

        beliefs = new Dictionary<string, AgentBelief>();
        BeliefFactory factory = new BeliefFactory(this, beliefs);

        factory.AddBelief("Nothing", () => false);

        factory.AddBelief("AgentIdle", () => !navMeshAgent.hasPath);
        factory.AddBelief("AgentMoving", () => navMeshAgent.hasPath);
        factory.AddBelief("AgentHealthLow", () => health < 30);
        factory.AddBelief("AgentIsHealthy", () => health >= 80);
        factory.AddBelief("AgentStaminaLow", () => stamina < 10);
        factory.AddBelief("AgentIsRested", () => stamina >= 60);

        factory.AddBelief("AgentIsSafe", () => !chaseSensor.Target);
        factory.AddLocationBelief("AgentAtHospital", 3f, hospital);

        factory.AddBelief("StorageNeedsFood", () => foodStorage.isFull());
        factory.AddBelief("HasCollectedFood", () => pickedUpFood);
        factory.AddBelief("NeedsFood", () => !pickedUpFood);

        factory.AddLocationBelief("AgentAtField", 3f, fieldOfFood);
        factory.AddLocationBelief("AgentAtStorage", 3f, foodStorage.transform.position);

        factory.AddBelief("FoodStored", () => false);

        factory.AddSensorBelief("AgentInChaseRange", chaseSensor);
        factory.AddSensorBelief("AgentNearGuard", guardSensor);

        factory.AddBelief("AgentEscaped", () => !chaseSensor.Target || guardSensor.Target);
    }

    protected override void SetupActions()
    {
        actions = new HashSet<AgentAction>();

        actions.Add(new AgentAction.Builder("Relax")
            .WithStrategy(new IdleStrategy(1))
            .AddPreconditions(beliefs["AgentIsSafe"])
            .AddEffect(beliefs["Nothing"])
            .AddEffect(beliefs["AgentIsHealthy"])
            .WithCost(2)
            .Build());

        actions.Add(new AgentAction.Builder("Wander Around")
            .WithStrategy(new WanderStrategy(navMeshAgent, 10))
            .AddPreconditions(beliefs["AgentIsRested"])
            .AddEffect(beliefs["AgentMoving"])
            .Build());

        actions.Add(new AgentAction.Builder("MoveToHospital")
            .WithStrategy(new MoveStrategy(navMeshAgent, () => hospital.position))
            .AddPreconditions(beliefs["AgentIsSafe"])
            .AddEffect(beliefs["AgentAtHospital"])            
            .Build());

        actions.Add(new AgentAction.Builder("Recover")
            .WithStrategy(new IdleStrategy(5))
            .AddPreconditions(beliefs["AgentAtHospital"])
            .AddEffect(beliefs["AgentIsHealthy"])
            .Build());

        actions.Add(new AgentAction.Builder("Rest")
            .WithStrategy(new IdleStrategy(5))
            .AddEffect(beliefs["AgentIsRested"])
            .Build());

        actions.Add(new AgentAction.Builder("RunAway")
            .WithStrategy(new RunAwayStrategy(navMeshAgent,
                () => beliefs["AgentInChaseRange"].Location,
                10,
                30))
            .AddPreconditions(beliefs["AgentInChaseRange"])
            .AddPreconditions(beliefs["AgentIsRested"])
            .AddEffect(beliefs["AgentIsSafe"])
            .WithCost(2)
            .Build());

        actions.Add(new AgentAction.Builder("GetHelp")
            .WithStrategy(new HideStrategy(navMeshAgent,
                () => beliefs["AgentNearGuard"].Location,
                () => beliefs["AgentInChaseRange"].Location,
                10f))
            .AddPreconditions(beliefs["AgentNearGuard"])
            .AddPreconditions(beliefs["AgentInChaseRange"])
            .AddPreconditions(beliefs["AgentIsRested"])
            .AddEffect(beliefs["AgentIsSafe"])
            .Build());

        actions.Add(new AgentAction.Builder("MoveToFields")
            .WithStrategy(new MoveStrategy(navMeshAgent, () => fieldOfFood.position))
            .AddPreconditions(beliefs["NeedsFood"])
            .AddPreconditions(beliefs["StorageNeedsFood"])
            .AddEffect(beliefs["AgentAtField"])
            .Build());

        actions.Add(new AgentAction.Builder("HarvestFood")
            .WithStrategy(new IdleStrategy(2))
            .AddPreconditions(beliefs["AgentAtField"])
            .AddEffect(beliefs["HasCollectedFood"])
            .Build());

        actions.Add(new AgentAction.Builder("MoveToStorage")
            .WithStrategy(new MoveStrategy(navMeshAgent, () => foodStorage.transform.position))
            .AddPreconditions(beliefs["HasCollectedFood"])
            .AddEffect(beliefs["AgentAtStorage"])
            .Build());

        actions.Add(new AgentAction.Builder("StoreFood")
            .WithStrategy(new IdleStrategy(1))
            .AddPreconditions(beliefs["AgentAtStorage"])
            .AddPreconditions(beliefs["HasCollectedFood"])
            .AddEffect(beliefs["FoodStored"])
            .Build());
    }

    protected override void SetupGoals()
    {
        goals = new HashSet<AgentGoal>();

        goals.Add(new AgentGoal.Builder("ChillOut")
            .WithPriority(1)
            .WithDesiredEffect(beliefs["Nothing"])
            .Build());

        goals.Add(new AgentGoal.Builder("Wander")
            .WithPriority(1)
            .WithDesiredEffect(beliefs["AgentMoving"])
            .Build());

        goals.Add(new AgentGoal.Builder("KeepHealthUp")
            .WithPriority(2)
            .WithDesiredEffect(beliefs["AgentIsHealthy"])
            .Build());

        goals.Add(new AgentGoal.Builder("KeepStaminaUp")
            .WithPriority(4)
            .WithDesiredEffect(beliefs["AgentIsRested"])
            .Build());

        goals.Add(new AgentGoal.Builder("StayAlive")
            .WithPriority(3)
            .WithDesiredEffect(beliefs["AgentIsSafe"])
            .Build());

        goals.Add(new AgentGoal.Builder("NotDying")
            .WithPriority(4)
            .WithDesiredEffect(beliefs["AgentIsHealthy"])
            .Build());

        goals.Add(new AgentGoal.Builder("KeepFoodUp")
            .WithPriority(2)
            .WithDesiredEffect(beliefs["FoodStored"])
            .Build());
    }

    void UpdateStats()
    {
        if (currentAction != null && 
            (currentGoal.Name == "StayAlive" || currentGoal.Name == "NotDying") &&
            beliefs["AgentIsRested"].Evaluate())
        {
            stamina -= 20;
            navMeshAgent.speed = runSpeed;
        }
        else
        {
            navMeshAgent.speed = walkSpeed;
        }

        if (InRangeOf(fieldOfFood.position, 3f) && !pickedUpFood)
        {
            pickedUpFood = true;
            Debug.Log("Picked up food from field!");
        }

        if (InRangeOf(foodStorage.transform.position, 3f) && pickedUpFood)
        {
            foodStorage.addFood(5);
            pickedUpFood = false;
            Debug.Log("Stored food in storage!");
        }

        if (currentAction != null && 
            currentAction.Name == "Rest")
            stamina += 20;

        health += InRangeOf(hospital.position, 3f) ? 20 : 0;

        if (currentAction != null && currentAction.Name == "Relax")
        {
            health += 5;
            stamina += 5;
        }

        stamina = Mathf.Clamp(stamina, 0, 100);
        health = Mathf.Clamp(health, 0, 100);
    }

    bool InRangeOf(Vector3 pos, float range) => Vector3.Distance(transform.position, pos) < range;

    void OnEnable()
    {
        chaseSensor.OnTargetChanged += HandleTargetChanged;
        guardSensor.OnTargetChanged += HandleTargetChanged;
        foodStorage.OnStorageFull += HandleStorageFull;
    }
    void OnDisable()
    {
        chaseSensor.OnTargetChanged -= HandleTargetChanged;
        guardSensor.OnTargetChanged -= HandleTargetChanged;
        foodStorage.OnStorageFull -= HandleStorageFull;
    }

    void HandleTargetChanged()
    {
        Debug.Log("Target changed, clearing current action and goal");
        currentAction = null;
        currentGoal = null;
    }

    void HandleStorageFull()
    {
        currentAction = null;
        currentGoal = null;
        pickedUpFood = false;
    }

    protected override void Update()
    {
        statsTimer.Tick(Time.deltaTime);
        base.Update();
    }

    public void TakeDamage(float amount)
    {
        if (health <= 0) return;
        health -= amount;
        health = Mathf.Clamp(health, 0, 100);
        Hit();
        if (health <= 0)
        {
            Die();
        }
    }

    public void LateUpdate()
    {
        healthText.text = health.ToString();
        staminaText.text = stamina.ToString();
        goalText.text = currentGoal != null ? currentGoal.Name : "null";
    }
}
