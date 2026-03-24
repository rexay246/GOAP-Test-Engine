using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UIElements;

public interface IDamageable
{
    void TakeDamage(float amount);
}

[RequireComponent (typeof(NavMeshAgent))]
[RequireComponent (typeof(AnimationController))]
public class GoapAgent : MonoBehaviour
{
    protected NavMeshAgent navMeshAgent;
    protected AnimationController animations;
    Rigidbody rb;

    AgentGoal lastGoal;
    public AgentGoal currentGoal;
    public ActionPlan actionPlan;
    public AgentAction currentAction;

    public Dictionary<string, AgentBelief> beliefs;
    public HashSet<AgentAction> actions;
    public HashSet<AgentGoal> goals;

    public bool alive = true;

    IGoapPlanner goapPlanner;

    protected virtual void Awake()
    {
        navMeshAgent = GetComponent<NavMeshAgent>();
        animations = GetComponent<AnimationController>();
        rb = GetComponent<Rigidbody>();
        rb.freezeRotation = true;

        goapPlanner = new GoapPlanner();
    }

    protected virtual void Start()
    {
        SetupTimers();
        SetupBeliefs();
        SetupActions();
        SetupGoals();
    }

    protected virtual void SetupTimers() { }

    protected virtual void SetupBeliefs() { }

    protected virtual void SetupActions() { }

    protected virtual void SetupGoals() { }

    protected virtual void Update()
    {
        animations.SetSpeed(navMeshAgent.velocity.magnitude);
        if (!alive) return;

        if (currentAction == null)
        {
            Debug.Log("Calculating any potential new plan");
            CalculatePlan();

            if (actionPlan != null && actionPlan.Actions.Count > 0)
            {
                navMeshAgent.ResetPath();

                currentGoal = actionPlan.AgentGoal;
                Debug.Log($"Goal: {currentGoal.Name} with {actionPlan.Actions.Count} actions in plan");
                currentAction = actionPlan.Actions.Pop();
                Debug.Log($"Popped action: {currentAction.Name}");
                if (currentAction.Preconditions.All(b => b.Evaluate()))
                {
                    currentAction.Start();
                }
                else
                {
                    Debug.Log("Preconditions not met, clearing current action and goal");
                    currentAction = null;
                    currentGoal = null;
                }
            }
        }

        if (actionPlan != null && currentAction != null)
        {
            currentAction.Update(Time.deltaTime);

            if (currentAction.Complete)
            {
                Debug.Log($"{currentAction.Name} complete");
                currentAction.Stop();
                currentAction = null;

                if (actionPlan.Actions.Count == 0)
                {
                    Debug.Log("Plan Complete");
                    lastGoal = currentGoal;
                    currentGoal = null;
                }
            }
        }

        void CalculatePlan()
        {
            var priorityLevel = currentGoal?.Priority ?? 0;
            HashSet<AgentGoal> goalsToCheck = goals;
            if (currentGoal != null)
            {
                Debug.Log("Current Goal exists, checking goals with higher priority");
                goalsToCheck = new HashSet<AgentGoal>(goals.Where(g => g.Priority > priorityLevel));
            }

            var potentialPlan = goapPlanner.Plan(this, goalsToCheck, lastGoal);
            if (potentialPlan != null)
            {
                actionPlan = potentialPlan;
            }
        }
    }

    protected virtual void Die()
    {
        alive = false;

        currentAction = null;
        currentGoal = null;

        if (navMeshAgent != null)
        {
            navMeshAgent.isStopped = true;
            navMeshAgent.enabled = false;
        }

        if (TryGetComponent<Rigidbody>(out var rb))
        {
            rb.isKinematic = true;
            rb.linearVelocity = Vector3.zero;
        }

        animations.Die();

        Debug.Log($"{gameObject.name} has died.");

        StartCoroutine(ShrinkAndDestroy(animations.GetAnimationLength(animations.dieClip)));
    }

    protected virtual void Hit()
    {
        currentAction = null;
        currentGoal = null;
        animations.GetHit();
    }

    private IEnumerator ShrinkAndDestroy(float duration)
    {
        Vector3 initialScale = transform.localScale;
        float elapsedTime = 0;

        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            transform.localScale = Vector3.Lerp(initialScale, Vector3.zero, elapsedTime / duration);

            yield return null;
        }
        Destroy(gameObject);
    }
}
