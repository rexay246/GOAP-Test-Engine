using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

public class Bandit_GOAP : GoapAgent, IDamageable
{
    [Header("Sensors")]
    [SerializeField] Sensor guardDectectorSensor;
    [SerializeField] Sensor attackCivillianSensor;
    [SerializeField] Sensor attackGuardSensor;

    [Header("Stats")]
    public float health = 100;
    public float stamina = 100;
    public float walkSpeed = 2;
    public float runSpeed = 4;

    protected CountdownTimer statsTimer;

    private Civillian_GOAP[] civillians;
    private Civillian_GOAP currentTarget;

    [Header("Text")]
    public TextMeshPro healthText;
    public TextMeshPro staminaText;
    public TextMeshPro goalText;
    protected override void Start()
    {
        base.Start();

        civillians = FindObjectsByType<Civillian_GOAP>(FindObjectsSortMode.None);
        currentTarget = civillians
            .OrderBy(c => Vector3.Distance(transform.position, c.transform.position))
            .FirstOrDefault();
        Debug.Log($"Target is: {currentTarget.name}");
    }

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
        beliefs = new Dictionary<string, AgentBelief>();
        BeliefFactory factory = new BeliefFactory(this, beliefs);

        factory.AddBelief("Nothing", () => false);

        factory.AddBelief("AgentIdle", () => !navMeshAgent.hasPath);
        factory.AddBelief("AgentMoving", () => navMeshAgent.hasPath);
        factory.AddBelief("AgentHealthLow", () => health < 50);
        factory.AddBelief("AgentIsHealthy", () => health >= 80);
        factory.AddBelief("AgentStaminaLow", () => stamina < 10);
        factory.AddBelief("AgentIsRested", () => stamina >= 10);

        factory.AddSensorBelief("AgentDetectedGuard", guardDectectorSensor);
        factory.AddSensorBelief("AgentInCivilianAttackRange", attackCivillianSensor);
        factory.AddSensorBelief("AgentInGuardAttackRange", attackGuardSensor);

        factory.AddBelief("KillCivillian", () => false);
        factory.AddBelief("KillGuard", () => false);

        factory.AddBelief("IsSafe", () => false);

        factory.AddLocationBelief("ClosestCivillianLocation", 100f, () => {
            civillians = FindObjectsByType<Civillian_GOAP>(FindObjectsSortMode.None);
            var closest = civillians
                .Where(c => c != null && c.health > 0)
                .OrderBy(c => Vector3.Distance(transform.position, c.transform.position))
                .FirstOrDefault();
            return closest != null ? closest.transform.position : Vector3.zero;
        });

        factory.AddBelief("CivillianExists", () => FindObjectsByType<Civillian_GOAP>(FindObjectsSortMode.None).Length > 0);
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

        actions.Add(new AgentAction.Builder("Rest")
            .WithStrategy(new IdleStrategy(5))
            .AddEffect(beliefs["AgentIsRested"])
            .AddEffect(beliefs["AgentIsHealthy"])
            .Build());

        actions.Add(new AgentAction.Builder("ChasePlayer")
            .WithStrategy(new MoveStrategy(navMeshAgent, () => beliefs["ClosestCivillianLocation"].Location))
            .AddPreconditions(beliefs["ClosestCivillianLocation"])
            .AddPreconditions(beliefs["AgentIsHealthy"])
            .AddPreconditions(beliefs["CivillianExists"])
            .AddEffect(beliefs["AgentInCivilianAttackRange"])
            .Build());

        actions.Add(new AgentAction.Builder("AttackCivillian")
            .WithStrategy(new AttackStrategy(animations, () => beliefs["AgentInCivilianAttackRange"].Target, 10f))
            .AddPreconditions(beliefs["AgentInCivilianAttackRange"])
            .AddEffect(beliefs["KillCivillian"])
            .Build());

        actions.Add(new AgentAction.Builder("ChaseGuard")
            .WithStrategy(new MoveStrategy(navMeshAgent, () => beliefs["AgentInGuardAttackRange"].Location))
            .AddPreconditions(beliefs["AgentInGuardAttackRange"])
            .AddEffect(beliefs["AgentInGuardAttackRange"])
            .Build());

        actions.Add(new AgentAction.Builder("AttackGuard")
            .WithStrategy(new AttackStrategy(animations, () => beliefs["AgentInGuardAttackRange"].Target, 10f))
            .AddPreconditions(beliefs["AgentInGuardAttackRange"])
            .AddEffect(beliefs["KillGuard"])
            .Build());

        actions.Add(new AgentAction.Builder("FleeGuard")
            .WithStrategy(new RunAwayStrategy(navMeshAgent, () => beliefs["AgentDetectedGuard"].Location, 10f, 30f))
            .AddPreconditions(beliefs["AgentDetectedGuard"])
            .AddPreconditions(beliefs["AgentHealthLow"])
            .AddEffect(beliefs["IsSafe"])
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
            .WithPriority(2)
            .WithDesiredEffect(beliefs["AgentIsRested"])
            .Build());

        goals.Add(new AgentGoal.Builder("SeekAndDestroy")
            .WithPriority(3)
            .WithDesiredEffect(beliefs["KillCivillian"])
            .Build());

        goals.Add(new AgentGoal.Builder("Defend")
            .WithPriority(4)
            .WithDesiredEffect(beliefs["KillGuard"])
            .Build());

        goals.Add(new AgentGoal.Builder("StayAlive")
            .WithPriority(5)
            .WithDesiredEffect(beliefs["IsSafe"])
            .Build());
    }

    void UpdateStats()
    {
        if (currentAction != null &&
            (currentGoal.Name == "StayAlive" || currentGoal.Name == "NotDying")
            && beliefs["AgentIsRested"].Evaluate())
        {
            stamina -= 20;
            navMeshAgent.speed = runSpeed;
        }
        else
        {
            navMeshAgent.speed = walkSpeed;
        }
        if (currentAction != null &&
            currentAction.Name == "Rest")
        {
            health += 10;
            stamina += 20;
        }
        stamina = Mathf.Clamp(stamina, 0, 100);
        health = Mathf.Clamp(health, 0, 100);
    }

    bool InRangeOf(Vector3 pos, float range) => Vector3.Distance(transform.position, pos) < range;

    void OnEnable() => guardDectectorSensor.OnTargetChanged += HandleTargetChanged;
    void OnDisable() => guardDectectorSensor.OnTargetChanged -= HandleTargetChanged;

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
        goalText.text = currentAction != null ? currentAction.Name : "null";
    }
}
