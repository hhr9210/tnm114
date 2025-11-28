using UnityEngine;

public class MeleeAttackTask : Node
{
    private Boss boss;
    private Transform playerTarget;

    public MeleeAttackTask(Boss boss, Transform playerTarget)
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
        if (distanceToPlayer <= boss.meleeAttackRange)
        {
            boss.PerformMeleeAttack(); 
            return NodeStatus.Success; 
        }
        
        return NodeStatus.Failure;
    }
}