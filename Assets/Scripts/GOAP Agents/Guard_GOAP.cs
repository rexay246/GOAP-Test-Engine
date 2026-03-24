using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

public class Guard_GOAP : GoapAgent, IDamageable
{
    [Header("Sensors")]
    [SerializeField] Sensor chaseSensor;
    [SerializeField] Sensor attackSensor;

    [Header("Known Locations")]
    [SerializeField] Transform Hospital;
    [SerializeField] FoodStorage foodStorage;

    [Header("Stats")]
    public float health = 100;
    public float stamina = 100;

    protected CountdownTimer statsTimer;

    [Header("Text")]
    public TextMeshPro healthText;
    public TextMeshPro staminaText;
    public TextMeshPro goalText;

    protected override void SetupTimers()
    {
        statsTimer = new CountdownTimer(2f);
        statsTimer.OnTimerStop += () =>
        {
            UpdateStats();
            statsTimer.Start();
        };
        statsTimer.Start();
    }

    protected override void SetupBeliefs()
    {
        if (Hospital == null)
        Hospital = WorldData.Instance.hospital;
        if (foodStorage == null)
        foodStorage = WorldData.Instance.foodStorage;

        beliefs = new Dictionary<string, AgentBelief>();
        BeliefFactory factory = new BeliefFactory(this, beliefs);

        factory.AddBelief("Nothing", () => false);

        factory.AddBelief("AgentIdle", () => !navMeshAgent.hasPath);
        factory.AddBelief("AgentMoving", () => navMeshAgent.hasPath);
        factory.AddBelief("AgentHealthLow", () => health < 30);
        factory.AddBelief("AgentIsHealthy", () => health >= 50);
        factory.AddBelief("AgentStaminaLow", () => stamina < 10);
        factory.AddBelief("AgentIsRested", () => stamina >= 70);

        factory.AddLocationBelief("AgentAtHospital", 3f, Hospital);
        factory.AddLocationBelief("AgentAtFoodStop", 3f, foodStorage.transform.position);
        factory.AddBelief("EnoughFood", () => { return foodStorage.getCurrentFoodCount() > 0; });

        factory.AddSensorBelief("PlayerInChaseRange", chaseSensor);
        factory.AddSensorBelief("PlayerInAttackRange", attackSensor);
        factory.AddBelief("AttackingPlayer", () => false);

        factory.AddBelief("CivillianInDanger", () => {
            return FindObjectsByType<Civillian_GOAP>(FindObjectsSortMode.None)
                .Any(c => c != null && (c.health < 70 || (c.GetComponent<Sensor>()?.Target ?? false)));
        });

        factory.AddLocationBelief("CivillianDangerLocation", 100f, () => {
            var threatenedCiv = FindObjectsByType<Civillian_GOAP>(FindObjectsSortMode.None)
                .Where(c => c != null && c.alive && (c.health < 70 || (c.GetComponent<Sensor>()?.Target ?? false)))
                .OrderBy(c => Vector3.Distance(transform.position, c.transform.position))
                .FirstOrDefault();

            return threatenedCiv != null ? threatenedCiv.transform.position : Vector3.zero;
        });

        factory.AddBelief("CivillianSecured", () => false);
    }

    protected override void SetupActions()
    {
        actions = new HashSet<AgentAction>();

        actions.Add(new AgentAction.Builder("Relax")
            .WithStrategy(new IdleStrategy(1))
            .AddEffect(beliefs["Nothing"])
            .Build());

        actions.Add(new AgentAction.Builder("Wander Around")
            .WithStrategy(new WanderStrategy(navMeshAgent, 10))
            .AddPreconditions(beliefs["AgentIsRested"])
            .AddEffect(beliefs["AgentMoving"])
            .Build());

        actions.Add(new AgentAction.Builder("MoveToHospital")
            .WithStrategy(new MoveStrategy(navMeshAgent, () => Hospital.position))
            .AddEffect(beliefs["AgentAtHospital"])
            .Build());

        actions.Add(new AgentAction.Builder("Recover")
            .WithStrategy(new IdleStrategy(5))
            .AddPreconditions(beliefs["AgentAtHospital"])
            .AddEffect(beliefs["AgentIsHealthy"])
            .Build());

        actions.Add(new AgentAction.Builder("MoveToEatingPosition")
            .WithStrategy(new MoveStrategy(navMeshAgent, () => foodStorage.transform.position))
            .AddEffect(beliefs["AgentAtFoodStop"])
            .Build());

        actions.Add(new AgentAction.Builder("Eat")
            .WithStrategy(new IdleStrategy(5))
            .AddPreconditions(beliefs["AgentAtFoodStop"])
            .AddPreconditions(beliefs["EnoughFood"])
            .AddEffect(beliefs["AgentIsRested"])
            .Build());

        actions.Add(new AgentAction.Builder("ChasePlayer")
            .WithStrategy(new MoveStrategy(navMeshAgent, () => beliefs["PlayerInChaseRange"].Location))
            .AddPreconditions(beliefs["PlayerInChaseRange"])
            .AddEffect(beliefs["PlayerInAttackRange"])
            .Build());

        actions.Add(new AgentAction.Builder("AttackPlayer")
            .WithStrategy(new AttackStrategy(animations, () => beliefs["PlayerInAttackRange"].Target, 20))
            .AddPreconditions(beliefs["PlayerInAttackRange"])
            .AddEffect(beliefs["AttackingPlayer"])
            .Build());

        actions.Add(new AgentAction.Builder("ProtectCivillian")
            .WithStrategy(new MoveStrategy(navMeshAgent, () => beliefs["CivillianDangerLocation"].Location))
            .AddPreconditions(beliefs["CivillianInDanger"])
            .AddEffect(beliefs["CivillianSecured"])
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
            .WithPriority(3)
            .WithDesiredEffect(beliefs["AgentIsRested"])
            .Build());

        goals.Add(new AgentGoal.Builder("SeekAndDestroy")
            .WithPriority(5)
            .WithDesiredEffect(beliefs["AttackingPlayer"])
            .Build());

        goals.Add(new AgentGoal.Builder("Rescue")
            .WithPriority(4)
            .WithDesiredEffect(beliefs["CivillianSecured"])
            .Build());
    }

    void UpdateStats()
    {
        if (currentAction != null && currentAction.Name == "Relax")
        {
            health += 5;
            stamina += 5;
        }

        health += InRangeOf(Hospital.position, 3f) ? 20 : 0;

        if (InRangeOf(foodStorage.transform.position, 3f))
        {
            stamina += 10;
            foodStorage.eatFood();
        }
        else
        {
            stamina -= 5;
            if (stamina < 0)
            {
                TakeDamage(5);
            }
        }

        stamina = Mathf.Clamp(stamina, 0, 100);
        health = Mathf.Clamp(health, 0, 100);
    }

    bool InRangeOf(Vector3 pos, float range) => Vector3.Distance(transform.position, pos) < range;

    void OnEnable() => chaseSensor.OnTargetChanged += HandleTargetChanged;
    void OnDisable() => chaseSensor.OnTargetChanged -= HandleTargetChanged;

    void HandleTargetChanged()
    {
        Debug.Log("Target changed, clearing current action and goal");
        currentAction = null;
        currentGoal = null;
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
