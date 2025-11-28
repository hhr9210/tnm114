using UnityEngine;
using System.Collections.Generic;

public class SkillCheckTask : Node
{
    private Boss boss;
    private BossAI_BT.SkillConfig[] skillConfigs;

    public SkillCheckTask(Boss boss, BossAI_BT.SkillConfig[] skillConfigs)
    {
        this.boss = boss;
        this.skillConfigs = skillConfigs;
    }

    public override NodeStatus Execute()
    {
        if (boss._isPerformingSkill)
        {
            return NodeStatus.Failure;
        }

        foreach (var skill in skillConfigs)
        {
            if (!skill.hasTriggered && boss.currentHP <= boss.maxHP * skill.triggerHPPercentage)
            {
                Debug.Log($"BehaviorTree：FindAvailableSkill - {skill.skillName}，HP:{boss.currentHP}/{boss.maxHP}，Condition:{skill.triggerHPPercentage * boss.maxHP}");
                return NodeStatus.Success;
            }
        }
        
        return NodeStatus.Failure;
    }
}