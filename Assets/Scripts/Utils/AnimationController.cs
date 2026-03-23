using UnityEngine;

public abstract class AnimationController : MonoBehaviour
{
    const float k_crossfadeDuration = 0.1f;

    Animator animator;
    CountdownTimer timer;

    float animationLength;

    [HideInInspector] public int locomotionClip = Animator.StringToHash("Locomotion");
    [HideInInspector] public int speedHash = Animator.StringToHash("Speed");
    [HideInInspector] public int attackClip = Animator.StringToHash("Attack");
    [HideInInspector] public int dieClip = Animator.StringToHash("Die");
    [HideInInspector] public int hitClip = Animator.StringToHash("Hit");
    [HideInInspector] public int tauntClip = Animator.StringToHash("Taunt");

    void Awake()
    {
        animator = GetComponentInChildren<Animator>();
        SetLocomotionClip();
        SetAttackClip();
        SetSpeedHash();
        SetDieHash();
    }

    public void SetSpeed(float speed) => animator.SetFloat(speedHash, speed);
    public void Attack() => PlayAnimationUsingTimer(attackClip);
    public void Die() => PlayAnimationUsingTimer(dieClip);
    public void GetHit() => PlayAnimationUsingTimer(hitClip);
    public void Taunt() => PlayAnimationUsingTimer(tauntClip);

    void Update() => timer?.Tick(Time.deltaTime);

    void PlayAnimationUsingTimer(int clipHash)
    {
        timer = new CountdownTimer(GetAnimationLength(clipHash));
        timer.OnTimerStart += () => animator.CrossFade(clipHash, k_crossfadeDuration);
        timer.OnTimerStop += () => animator.CrossFade(locomotionClip, k_crossfadeDuration);
        timer.Start();
    }

    public float GetAnimationLength(int hash)
    {
        if (animationLength > 0) return animationLength;

        foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
        {
            if (Animator.StringToHash(clip.name) == hash)
            {
                animationLength = clip.length;
                return clip.length;
            }
        }

        return -1f;
    }

    protected abstract void SetLocomotionClip();
    protected abstract void SetAttackClip();
    protected abstract void SetSpeedHash();
    protected abstract void SetDieHash();
    protected abstract void SetHitHash();
    protected abstract void setTauntHash();
}