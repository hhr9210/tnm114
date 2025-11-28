using UnityEngine;
using System.Collections.Generic;

//总行为树
public class BossAI_BT : MonoBehaviour
{
    public enum SkillType
    {
        AppearTimedObject,
        SummonTimedObject,
        SummonPrefab,
        SummonMultipleObjects,
        ProjectileAttack,
        BarrageAttack,
        SingleProjectileAttack
    }

    [System.Serializable]
    public class SkillConfig
    {
        [Tooltip("技能类型，决定要执行哪种逻辑。")]
        public SkillType skillType;
        [Tooltip("技能名称，用于咏唱UI显示。")]
        public string skillName;
        [Tooltip("触发此技能所需的Boss血量百分比 (0.0 - 1.0)。")]
        [Range(0.0f, 1.0f)]
        public float triggerHPPercentage = 0.5f;
        [Tooltip("技能咏唱所需时间。")]
        public float castDuration = 3.0f;

        [HideInInspector]
        public bool hasTriggered = false;
    }

    public Boss boss;
    public SkillConfig[] skillConfigs;

    private Node rootNode;

    void Start()
    {
        if (boss == null)
        {
            Debug.LogError("BossAI_BT: Boss 引用未设置。");
            return;
        }

        if (boss.playerTarget == null)
        {
            Debug.LogError("BossAI_BT: 玩家目标未设置。请确保 Boss 脚本已找到玩家。");
            return;
        }

        SetupBehaviorTree();
    }

    void Update()
    {
        if (rootNode != null)
        {
            rootNode.Execute();
        }
    }

    private void SetupBehaviorTree()
    {
        rootNode = new Selector(new List<Node>
        {
            new Sequence(new List<Node>  
            {
                new SkillCheckTask(boss, skillConfigs),
                new CastSkillTask(boss, skillConfigs)
            }),
            new MeleeAttackTask(boss, boss.playerTarget),
            new RangedAttackTask(boss, boss.playerTarget),
            new MoveToPlayerTask(boss, boss.playerTarget)
        });

        Debug.Log("Boss 行为树已构建完成。");
    }
}