using UnityEngine;

public class GuardAnimations : AnimationController
{
    protected override void SetLocomotionClip()
    {
        locomotionClip = Animator.StringToHash("Locomotion");
    }

    protected override void SetAttackClip()
    {
        attackClip = Animator.StringToHash("Cactus_Attack01");
    }

    protected override void SetSpeedHash()
    {
        speedHash = Animator.StringToHash("Speed");
    }

    protected override void SetDieHash()
    {
        dieClip = Animator.StringToHash("Cactus_Die");
    }

    protected override void SetHitHash()
    {
        hitClip = Animator.StringToHash("Cactus_GetHit");
    }

    protected override void setTauntHash()
    {
        hitClip = Animator.StringToHash("Cactus_Victory");
    }
}
