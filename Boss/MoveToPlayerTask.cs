using UnityEngine;

public class MoveToPlayerTask : Node
{
    private Boss boss;
    private Transform playerTarget;

    public MoveToPlayerTask(Boss boss, Transform playerTarget)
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

        Debug.Log("MoveToPlayerTask: Following Player...");
        return NodeStatus.Running;
    }
}