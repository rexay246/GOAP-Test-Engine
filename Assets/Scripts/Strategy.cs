using System;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.AI;

public interface IActionStrategy
{
    bool CanPerform { get; }
    bool Complete { get; }
    void Start()
    {

    }

    void Update(float deltaTime)
    {

    }

    void Stop()
    {

    }
}

public class HideStrategy : IActionStrategy
{
    readonly NavMeshAgent agent;
    readonly Func<Vector3> guardLocation;
    readonly Func<Vector3> banditLocation;
    readonly float hideOffset;

    public bool CanPerform => true;
    public bool Complete => agent.remainingDistance <= 2f && !agent.pathPending;

    public HideStrategy(NavMeshAgent agent, Func<Vector3> guardLocation, Func<Vector3> banditLocation, float hideOffset = 2f)
    {
        this.agent = agent;
        this.guardLocation = guardLocation;
        this.banditLocation = banditLocation;
        this.hideOffset = hideOffset;
    }

    public void Start()
    {
        Vector3 guardPos = guardLocation();
        Vector3 enemyPos = banditLocation();

        Vector3 dirFromThreat = (guardPos - enemyPos).normalized;
        Vector3 hidePos = guardPos + dirFromThreat * hideOffset;

        NavMeshHit hit;
        if (NavMesh.SamplePosition(hidePos, out hit, 5f, NavMesh.AllAreas))
        {
            agent.SetDestination(hit.position);
        }
        else
        {
            agent.SetDestination(guardPos);
        }
    }

    public void Stop() => agent.ResetPath();
}

public class AttackStrategy : IActionStrategy
{
    public bool CanPerform => true;
    public bool Complete { get; private set; }

    readonly CountdownTimer timer;
    readonly AnimationController animations;
    readonly Func<GameObject> target;
    readonly float damage;

    public AttackStrategy(AnimationController animations, Func<GameObject> target, float damage = 10f)
    {
        this.animations = animations;
        this.target = target;
        this.damage = damage;

        timer = new CountdownTimer(animations.GetAnimationLength(animations.attackClip));
        var seconds = animations.GetAnimationLength(animations.attackClip);
        Debug.Log($"Seconds: {seconds}");
        timer.OnTimerStart += () => Complete = false;
        timer.OnTimerStop += () => Complete = true;
    }

    public void Start()
    {
        timer.Start();
        animations.Attack();

        if (target() != null)
        {
            if (target().TryGetComponent(out IDamageable damageTarget))
            {
                damageTarget.TakeDamage(damage);
            }
        }
    }

    public void Update(float deltaTime) => timer.Tick(deltaTime);
}

public class MoveStrategy : IActionStrategy
{
    readonly NavMeshAgent agent;
    readonly Func<Vector3> destination;

    public bool CanPerform => !Complete;
    public bool Complete => agent.remainingDistance <= 2f && !agent.pathPending;

    public MoveStrategy(NavMeshAgent agent, Func<Vector3> destination)
    {
        this.agent = agent;
        this.destination = destination;
    }

    public void Start() => agent.SetDestination(destination());
    public void Stop() => agent.ResetPath();
}

public class RunAwayStrategy : IActionStrategy
{
    readonly NavMeshAgent agent;
    readonly Func<Vector3> threatLocation;
    readonly float escapeDistance;
    readonly float deviationAngle;

    public bool CanPerform => !Complete;
    public bool Complete => agent.remainingDistance <= 2f && !agent.pathPending;

    public RunAwayStrategy(NavMeshAgent agent, Func<Vector3> threatLocation, float escapeDistance, float deviationAngle)
    {
        this.agent = agent;
        this.threatLocation = threatLocation;
        this.escapeDistance = escapeDistance;
        this.deviationAngle = deviationAngle;
    }

    public void Start()
    {
        if (threatLocation() == null) return;
        Vector3 directionAway = (agent.transform.position - threatLocation()) .normalized;
        float randomAngle = UnityEngine.Random.Range(-deviationAngle, deviationAngle);
        directionAway = Quaternion.AngleAxis(randomAngle, Vector3.up) * directionAway;
        Vector3 targetDestination = agent.transform.position + directionAway * escapeDistance;
        NavMeshHit hit;
        if (NavMesh.SamplePosition(targetDestination, out hit, escapeDistance, NavMesh.AllAreas))
        {
            agent.SetDestination(hit.position);
        }
        else
        {
            agent.SetDestination(agent.transform.position + (UnityEngine.Random.insideUnitSphere * escapeDistance));
        }
    }

    public void Stop() => agent.ResetPath();
}

public class WanderStrategy : IActionStrategy
{
    readonly NavMeshAgent agent;
    readonly float wanderRadius;

    public bool CanPerform => !Complete;
    public bool Complete => agent.remainingDistance <= 2f && !agent.pathPending;

    public WanderStrategy(NavMeshAgent agent, float wanderRadius)
    {
        this.agent = agent;
        this.wanderRadius = wanderRadius;
    }

    public void Start()
    {
        for (int i = 0; i < 5; i++)
        {
            Vector3 randomDirection = (UnityEngine.Random.insideUnitSphere * wanderRadius).With(y: 0);
            NavMeshHit hit;
            if (NavMesh.SamplePosition(agent.transform.position + randomDirection, out hit, wanderRadius, 1))
            {
                agent.SetDestination(hit.position);
                return;
            }
        }
    }
}

public class IdleStrategy : IActionStrategy
{
    public bool CanPerform => true;
    public bool Complete { get; private set; }
    readonly CountdownTimer timer;

    public IdleStrategy(float duration)
    {
        timer = new CountdownTimer(duration);
        timer.OnTimerStart += () => Complete = false;
        timer.OnTimerStop += () => Complete = true;
    }

    public void Start() => timer.Start();
    public void Update(float deltaTime) => timer.Tick(deltaTime);
}
