using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class CastSkillTask : Node
{
    private Boss boss;
    private BossAI_BT.SkillConfig[] skillConfigs;

    public CastSkillTask(Boss boss, BossAI_BT.SkillConfig[] skillConfigs)
    {
        this.boss = boss;
        this.skillConfigs = skillConfigs;
    }

    public override NodeStatus Execute()
    {
        // 1:Is Running?Next Frame
        if (boss._isPerformingSkill)
        {
            return NodeStatus.Running;
        }
        // 2: Check the threshold
        BossAI_BT.SkillConfig skillToCast = null;
        foreach (var skill in skillConfigs)
        {
            if (!skill.hasTriggered && boss.currentHP <= boss.maxHP *
            skill.triggerHPPercentage)
            {
                skillToCast = skill;
                break;
            }
        }
        // 3: If find skill, run
        if (skillToCast != null)
        {
            // Next Frame not repeat
            boss._isPerformingSkill = true;
            (boss as MonoBehaviour).StartCoroutine(CastAndPerformSkill(skillToCast));
            return NodeStatus.Running;
        }
        return NodeStatus.Failure;
    }

    private IEnumerator CastAndPerformSkill(BossAI_BT.SkillConfig skill)
    {
        yield return boss.StartCoroutine(boss.StartCasting(skill.castDuration, skill.skillName));
        switch (skill.skillType)
        {
            case BossAI_BT.SkillType.AppearTimedObject:
                boss.PerformSkill_AppearTimedObject();
                break;
            case BossAI_BT.SkillType.SummonTimedObject:
                boss.PerformSkill_SummonTimedObject();
                break;
            case BossAI_BT.SkillType.SummonPrefab:
                boss.PerformSkill_SummonPrefab();
                break;
            case BossAI_BT.SkillType.SummonMultipleObjects:
                boss.PerformSkill_SummonMultipleObjects();
                break;
            case BossAI_BT.SkillType.ProjectileAttack:
                boss.PerformSkill_ProjectileAttack();
                break;
            case BossAI_BT.SkillType.BarrageAttack:
                boss.PerformSkill_BarrageAttack();
                break;
            case BossAI_BT.SkillType.SingleProjectileAttack:
                boss.PerformSkill_SingleProjectileAttack();
                break;
        }
        
        // 标记技能已触发，避免重复施法
        skill.hasTriggered = true;
        boss._isPerformingSkill = false;
    }
}