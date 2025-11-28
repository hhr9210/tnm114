using UnityEngine;

public class RangedAttackTask : Node
{
    private Boss boss;
    private Transform playerTarget;

    public RangedAttackTask(Boss boss, Transform playerTarget)
    {
        this.boss = boss;
        this.playerTarget = playerTarget;
    }

    public override NodeStatus Execute()
    {
        if (playerTarget == null)
        {
            return NodeStatus.Failure;
        }

        float distanceToPlayer = Vector3.Distance(boss.transform.position, playerTarget.position);
        if (distanceToPlayer > boss.meleeAttackRange && distanceToPlayer <= boss.rangedAttackRange)
        {
            boss.PerformSkill_SingleProjectileAttack(); // 实际执行远程攻击
            return NodeStatus.Success; // 攻击成功，返回成功状态
        }

        return NodeStatus.Failure;
    }
}