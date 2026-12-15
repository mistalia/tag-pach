using UnityEngine;

public class LABPState : ScriptableObject
{
    protected LABPDevice owner = null;
    protected Animator animator = null;
    protected Player player = null;
    protected Animator outlineAnimator = null;

    public virtual void EnterState(LABPDevice owner, Player player, Animator animator, Animator outlineAnimator)
    {
        if (!this.owner)
        { this.owner = owner; }
        if (!this.animator) { this.animator = animator; }
        if (!this.player) { this.player = player; }
        if (!this.outlineAnimator) { this.outlineAnimator = outlineAnimator; }
    }
    public virtual void ExitState() { }
    public virtual void UpdateState() { }
    public virtual void FixedUpdateState() { }

}