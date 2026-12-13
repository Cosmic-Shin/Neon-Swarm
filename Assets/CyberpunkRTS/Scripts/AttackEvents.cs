using UnityEngine;

public class AttackEvents : MonoBehaviour
{
    public event System.Action OnFire;
    static readonly int AttackId = Animator.StringToHash("Attack");
    Animator anim;

    void Awake() { anim = GetComponent<Animator>(); }

    public void PlayAttack()
    {
        if (anim && anim.runtimeAnimatorController) anim.SetTrigger(AttackId);
        else OnFire?.Invoke();
    }

    public void Fire() { OnFire?.Invoke(); }
}
