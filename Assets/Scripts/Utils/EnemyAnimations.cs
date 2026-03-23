using UnityEngine;

public class EnemyAnimations : AnimationController
{
    protected override void SetLocomotionClip()
    {
        locomotionClip = Animator.StringToHash("Locomotion");
    }

    protected override void SetAttackClip()
    {
        attackClip = Animator.StringToHash("Attack01");
    }

    protected override void SetSpeedHash()
    {
        speedHash = Animator.StringToHash("Speed");
    }

    protected override void SetDieHash()
    {
        dieClip = Animator.StringToHash("Die");
    }

    protected override void SetHitHash()
    {
        hitClip = Animator.StringToHash("GetHit");
    }

    protected override void setTauntHash()
    {
        tauntClip = Animator.StringToHash("Taunt");
    }
}
