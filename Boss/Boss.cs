using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;
using TMPro;

[System.Serializable]
[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(Collider))]
public class Boss : MonoBehaviour, IDamageable
{
    public delegate void OnBossDied(GameObject bossObject);
    public static event OnBossDied onBossDied;

    [System.Serializable]
    public class BossUIData
    {
        public Image hpFill;
        public TMP_Text hpText;
        public GameObject castUIContainer;
        public TMP_Text castNameText;
        public Image castFill;
        public GameObject hpUIContainer; 
    }

    [System.Serializable]
    public class SummonTimedObjectParams
    {
        [Tooltip("要生成的限时物体列表。")]
        public List<GameObject> prefabs;
        [Tooltip("每个限时物体的生成位置。")]
        public List<Transform> spawnPoints;
        [Tooltip("限时物体存在的持续时间。")]
        public float duration = 10f;
        [Tooltip("如果限时物体在持续时间结束后仍存在，Boss受到的惩罚伤害。")]
        public float failureDamage = 1000f;
        [Tooltip("Boss施加惩罚伤害的范围。")]
        public float damageRange = 50f;
    }

    public class SummonPrefabParams
    {
        [Tooltip("要生成的预制体。")]
        public GameObject prefabToSummon;
        [Tooltip("预制体的生成位置。")]
        public Transform summonPoint;
    }

    [System.Serializable]
    public class SummonMultipleObjectsParams
    {
        [Tooltip("要在技能施放时激活的物体列表。")]
        public List<GameObject> objectsToActivate;
        [Tooltip("这些物体存在的持续时间。如果为0或负数，则物体永久存在。")]
        public float duration = 10f;
    }

    [System.Serializable]
    public class AppearTimedObjectParams
    {
        [Tooltip("要在一段时间后出现的物体。")]
        public GameObject targetObject;
        [Tooltip("物体从隐藏到出现所需的时间。")]
        public float duration = 3f;
    }

    [System.Serializable]
    public class ProjectileAttackParams
    {
        [Tooltip("要发射的投射物预制体。")]
        public GameObject projectilePrefab;
        [Tooltip("发射投射物的位置。")]
        public Transform firePoint;
        [Tooltip("每波弹幕的子弹数量。")]
        public int bulletsPerVolley = 6;
        [Tooltip("总共发射弹幕的波次。")]
        public int volleysPerAttack = 3;
        [Tooltip("两波发射之间的间隔时间。")]
        public float fireRate = 0.5f;
        [Tooltip("每波弹幕的总角度。")]
        public float totalFanAngle = 30f;
        [Tooltip("每次发射后顺时针转动的角度。")]
        public float volleyTurnAngle = 45f;
        [Tooltip("投射物的初始飞行速度。")]
        public float projectileSpeed = 20f;
    }

    [System.Serializable]
    public class BarrageAttackParams
    {
        [Tooltip("Boss移动到的地点列表，将随机选择。")]
        public List<Transform> movementPoints;
        [Tooltip("弹幕攻击的目标物体。")]
        public Transform barrageTarget;
        [Tooltip("此技能期间的移动速度。")]
        public float movementSpeedOverride = 10f;
        [Tooltip("到达地点后，发射前的停顿时间。")]
        public float shotDelay = 0.5f;
        [Tooltip("要发射的投射物预制体。")]
        public GameObject projectilePrefab;
        [Tooltip("发射投射物的位置。")]
        public Transform firePoint;
        [Tooltip("投射物的初始飞行速度。")]
        public float projectileSpeed = 20f;
        [Tooltip("每次发射的投射物数量。")]
        public int numberOfProjectiles = 8;
        [Tooltip("弹幕扇形总角度。")]
        public float totalBarrageAngle = 120f;
        [Tooltip("Boss转向目标的速度 (度/秒)。")]
        public float barrageTurnSpeed = 90f;
    }

    [Header("Boss基础属性")]
    public float maxHP = 5000f;
    public float moveSpeed = 4f;

    public Transform playerTarget;

    [Header("UI设置")]
    [SerializeField] private BossUIData uiSettings;
    [Tooltip("玩家在此距离内，Boss血量UI才会显示")]
    public float uiActivationRange = 25f; 

    [Header("近战攻击参数")]
    public float meleeDamage = 50f;
    public float meleeAttackCooldown = 2f;
    public float _lastMeleeAttackTime;
    public float meleeAttackRange = 3f;

    [Header("常规远程攻击")]
    public float rangedAttackRange = 15f;
    public GameObject regularRangedProjectilePrefab;
    public Transform regularRangedFirePoint;
    public float regularRangedProjectileSpeed = 20f;
    public float _lastRangedAttackTime;
    public float rangedAttackCooldown = 2f;
    public bool _isPerformingSkill = false;

    private float _currentHP;
    public float currentHP { get { return _currentHP; } protected set { _currentHP = value; } }
    public NavMeshAgent NavMeshAgent { get; private set; }
    private Vector3 _initialPosition;
    private float _initialMoveSpeed;

    [Header("技能参数配置")]
    [Header("定时出现物体技能的参数")]
    public AppearTimedObjectParams appearTimedObjectParams;
    [Header("限时召唤技能的参数")]
    public SummonTimedObjectParams summonTimedObjectParams;
    [Header("召唤单一预制体技能的参数")]
    public SummonPrefabParams summonPrefabParams;
    [Header("多物体召唤技能的参数")]
    public SummonMultipleObjectsParams summonMultipleObjectsParams;
    [Header("投射物攻击技能的参数")]
    public ProjectileAttackParams projectileAttackParams;
    [Header("弹幕攻击技能的参数")]
    public BarrageAttackParams barrageAttackParams;

    private Coroutine skillCoroutine;

    void Awake()
    {
        NavMeshAgent = GetComponent<NavMeshAgent>();
        _initialPosition = transform.position;
        _initialMoveSpeed = moveSpeed;

        if (NavMeshAgent != null)
        {
            NavMeshAgent.speed = moveSpeed;
            NavMeshAgent.stoppingDistance = meleeAttackRange * 0.9f;
        }

        currentHP = maxHP;

        // 初始化时隐藏UI容器
        if (uiSettings.castUIContainer != null)
        {
            uiSettings.castUIContainer.SetActive(false);
        }
        if (uiSettings.hpUIContainer != null)
        {
            uiSettings.hpUIContainer.SetActive(false);
        }

        GameObject playerObject = GameObject.FindWithTag("Player");
        if (playerObject != null)
        {
            playerTarget = playerObject.transform;
        }
        else
        {
            Debug.LogError("没有找到带有 'Player' 标签的物体！请确保你的玩家物体有此标签。");
        }
    }

    void Update()
    {
        // 只有当玩家目标存在时才执行UI逻辑和Boss行为
        if (playerTarget == null) return;
        
        // 实时检测玩家距离以控制血量UI显示
        CheckPlayerDistanceForUI();

        if (_isPerformingSkill || currentHP <= 0)
        {
            return;
        }

        if (Input.GetKeyDown(KeyCode.L))
        {
            TakeDamage(maxHP * 0.025f);
        }
    }
    
    //检查玩家距离以控制UI
    private void CheckPlayerDistanceForUI()
    {
        if (uiSettings.hpUIContainer == null) return;
        
        float distanceToPlayer = Vector3.Distance(transform.position, playerTarget.position);

        if (distanceToPlayer <= uiActivationRange)
        {
            if (!uiSettings.hpUIContainer.activeSelf)
            {
                uiSettings.hpUIContainer.SetActive(true);
            }
        }
        else
        {
            if (uiSettings.hpUIContainer.activeSelf)
            {
                uiSettings.hpUIContainer.SetActive(false);
            }
        }
    }

    public void PerformMeleeAttack()
    {
        if (Time.time < _lastMeleeAttackTime + meleeAttackCooldown)
        {
            return;
        }

        _lastMeleeAttackTime = Time.time;

        Debug.Log("Boss执行近战攻击!");

        Collider[] hitColliders = Physics.OverlapSphere(transform.position, meleeAttackRange);
        foreach (var hitCollider in hitColliders)
        {
            IDamageable damageableObject = hitCollider.GetComponent<IDamageable>();
            if (damageableObject != null && hitCollider.CompareTag("Player"))
            {
                damageableObject.TakeDamage(meleeDamage);
                Debug.Log($"Boss对玩家造成了 {meleeDamage} 点近战伤害。");
            }
        }
    }

    public void ResetBossState()
    {
        currentHP = maxHP;
        gameObject.SetActive(true);

        if (NavMeshAgent != null)
        {
            NavMeshAgent.enabled = false;
            transform.position = _initialPosition;
            NavMeshAgent.enabled = true;
            NavMeshAgent.isStopped = true;
        }

        if (uiSettings.castUIContainer != null)
        {
            uiSettings.castUIContainer.SetActive(false);
        }
        if (uiSettings.hpUIContainer != null)
        {
            uiSettings.hpUIContainer.SetActive(false);
        }

        if (skillCoroutine != null)
        {
            StopCoroutine(skillCoroutine);
        }

        Debug.Log("Boss状态已重置，准备开始新的回合。");
    }

    public void RotateTowards(Vector3 position)
    {
        Vector3 direction = (position - transform.position).normalized;
        direction.y = 0;
        if (direction != Vector3.zero)
        {
            Quaternion rot = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(transform.rotation, rot, Time.deltaTime * moveSpeed * 2f);
        }
    }

    public void TakeDamage(float damage)
    {
        if (currentHP <= 0) return;

        currentHP = Mathf.Max(0, currentHP - damage);
        UpdateUI();

        if (currentHP <= 0)
        {
            Die();
        }
    }
    
    /// <summary>
    /// 处理Boss死亡的逻辑
    /// </summary>
    private void Die()
    {
        Debug.Log("Boss已被击败!");

        // 1. 停止所有协程，确保没有正在进行的技能
        StopAllCoroutines();

        // 2. 禁用 NavMeshAgent 和 Collider
        if (NavMeshAgent != null)
        {
            NavMeshAgent.isStopped = true;
            NavMeshAgent.enabled = false;
        }
        Collider bossCollider = GetComponent<Collider>();
        if (bossCollider != null)
        {
            bossCollider.enabled = false;
        }
        
        if (uiSettings.hpUIContainer != null)
        {
            uiSettings.hpUIContainer.SetActive(false);
            Destroy(uiSettings.hpUIContainer.gameObject);
        }
        if (uiSettings.castUIContainer != null)
        {
            uiSettings.castUIContainer.SetActive(false);
            Destroy(uiSettings.castUIContainer.gameObject);
        }

        // 触发死亡事件，通知其他脚本
        onBossDied?.Invoke(this.gameObject);
        Destroy(gameObject, 1.5f);
    }

    public IEnumerator StartCasting(float castTime, string skillName)
    {
        if (uiSettings.castUIContainer != null)
        {
            uiSettings.castUIContainer.SetActive(true);
            if (uiSettings.castNameText != null)
            {
                uiSettings.castNameText.text = skillName;
            }
        }

        float timer = 0f;
        while (timer < castTime)
        {
            timer += Time.deltaTime;
            if (uiSettings.castFill != null)
            {
                uiSettings.castFill.fillAmount = timer / castTime;
            }
            yield return null;
        }

        if (uiSettings.castUIContainer != null)
        {
            uiSettings.castUIContainer.SetActive(false);
        }
    }

    public void PerformSkill_AppearTimedObject()
    {
        if (appearTimedObjectParams.targetObject != null)
        {
            appearTimedObjectParams.targetObject.SetActive(false);
            Debug.Log($"Boss施放技能：“定时出现物体”，物体 {appearTimedObjectParams.targetObject.name} 暂时消失。");
            _isPerformingSkill = true; 
            StartCoroutine(TimedObjectAppearance());
        }
        else
        {
            Debug.LogWarning("“定时出现物体”技能的目标为空，无法执行。");
        }
    }

    private IEnumerator TimedObjectAppearance()
    {
        yield return new WaitForSeconds(appearTimedObjectParams.duration);

        if (appearTimedObjectParams.targetObject != null)
        {
            appearTimedObjectParams.targetObject.SetActive(true);
            Debug.Log($"物体 {appearTimedObjectParams.targetObject.name} 重新出现了！");
        }
        _isPerformingSkill = false;
    }

 public void PerformSkill_SummonTimedObject()
    {
        if (summonTimedObjectParams.prefabs != null && summonTimedObjectParams.prefabs.Count > 0 &&
            summonTimedObjectParams.spawnPoints != null && summonTimedObjectParams.spawnPoints.Count > 0)
        {
            if (summonTimedObjectParams.prefabs.Count != summonTimedObjectParams.spawnPoints.Count)
            {
                Debug.LogWarning("限时召唤技能：预制体列表和生成点列表长度不匹配，无法执行。");
                return;
            }

            Debug.Log($"开始施放技能：“限时召唤”，将处理 {summonTimedObjectParams.prefabs.Count} 个物体。");
            _isPerformingSkill = true; 

            skillCoroutine = StartCoroutine(HandleTimedSkill());
        }
        else
        {
            Debug.LogWarning("限时召唤技能：预制体或生成点列表为空，无法执行召唤技能。");
            _isPerformingSkill = false;
        }
    }

    private IEnumerator HandleTimedSkill()
    {
        float timer = 0f;
    
        List<GameObject> activeObjects = new List<GameObject>();
        for (int i = 0; i < summonTimedObjectParams.prefabs.Count; i++)
        {
            GameObject objectToHandle = summonTimedObjectParams.prefabs[i];
            Transform spawnPoint = summonTimedObjectParams.spawnPoints[i];
    
            if (objectToHandle != null && spawnPoint != null)
            {
                if (objectToHandle.activeInHierarchy == false && objectToHandle.transform.root == objectToHandle.transform)
                {
                    GameObject instance = Instantiate(objectToHandle, spawnPoint.position, Quaternion.identity);
                    instance.SetActive(true);
                    activeObjects.Add(instance);
                    Debug.Log($"生成了限时物体 {objectToHandle.name} 在世界坐标 {spawnPoint.position} 处。");
                }
                else
                {
                    objectToHandle.SetActive(true);
                    objectToHandle.transform.position = spawnPoint.position;
                    activeObjects.Add(objectToHandle);
                    Debug.Log($"激活了已存在物体 {objectToHandle.name} 并移动到世界坐标 {spawnPoint.position} 处。");
                }
            }
        }
    
        while (timer < summonTimedObjectParams.duration)
        {
            timer += Time.deltaTime;
            bool allDestroyed = true;
            foreach (GameObject obj in activeObjects)
            {
                if (obj != null && obj.activeSelf)
                {
                    allDestroyed = false;
                    break;
                }
            }
    
            if (allDestroyed)
            {
                Debug.Log("所有限时物体已被销毁。技能成功！");
                _isPerformingSkill = false;
                yield break;
            }
            
            yield return null;
        }
    
        Debug.Log("限时召唤技能失败! 限时物体仍在场景中。");
        ApplyAoEDamage(summonTimedObjectParams.failureDamage, summonTimedObjectParams.damageRange);
    
        foreach (GameObject obj in activeObjects)
        {
            if (obj != null)
            {
                Destroy(obj);
            }
        }
        
        _isPerformingSkill = false;
    }

    private void ApplyAoEDamage(float damage, float range)
    {
        Debug.Log($"技能失败! Boss在 {range} 范围内造成了 {damage} 点伤害!");
        
        Collider[] hitColliders = Physics.OverlapSphere(transform.position, range);
        foreach (var hitCollider in hitColliders)
        {
            IDamageable damageableObject = hitCollider.GetComponent<IDamageable>();
            if (damageableObject != null && hitCollider.CompareTag("Player"))
            {
                damageableObject.TakeDamage(damage);
                Debug.Log($"Boss对玩家造成了 {damage} 点惩罚伤害。");
            }
        }
    }

    public void PerformSkill_SummonPrefab()
    {
        if (summonPrefabParams.prefabToSummon != null && summonPrefabParams.summonPoint != null)
        {
            Instantiate(summonPrefabParams.prefabToSummon, summonPrefabParams.summonPoint.position, Quaternion.identity);
            Debug.Log($"Boss施放技能：在 {summonPrefabParams.summonPoint.position} 生成了预制体 {summonPrefabParams.prefabToSummon.name}！");
        }
        else
        {
            Debug.LogWarning("召唤单一预制体技能：预制体或生成点为空，无法执行。");
        }
    }

    public void PerformSkill_SummonMultipleObjects()
    {
        if (summonMultipleObjectsParams.objectsToActivate != null && summonMultipleObjectsParams.objectsToActivate.Count > 0)
        {
            Debug.Log($"Boss施放技能：“多物体激活”，开始激活 {summonMultipleObjectsParams.objectsToActivate.Count} 个物体。");
            _isPerformingSkill = true; 

            StartCoroutine(ActivateAndDeactivateObjects());
        }
        else
        {
            Debug.LogWarning("“多物体激活”技能的目标列表为空，无法执行。");
        }
    }

    private IEnumerator ActivateAndDeactivateObjects()
    {
        // 激活所有物体
        foreach (var obj in summonMultipleObjectsParams.objectsToActivate)
        {
            if (obj != null)
            {
                obj.SetActive(true);
                Debug.Log($"   - 激活了物体: {obj.name}");
            }
        }

        // 如果持续时间大于0，则等待并隐藏物体
        if (summonMultipleObjectsParams.duration > 0)
        {
            yield return new WaitForSeconds(summonMultipleObjectsParams.duration);

            Debug.Log($"物体持续时间已到，开始隐藏 {summonMultipleObjectsParams.objectsToActivate.Count} 个物体。");
            foreach (var obj in summonMultipleObjectsParams.objectsToActivate)
            {
                if (obj != null && obj.activeSelf)
                {
                    obj.SetActive(false);
                    Debug.Log($"   - 隐藏了物体: {obj.name}");
                }
            }
        }
        _isPerformingSkill = false;
        Debug.Log("“多物体激活”技能执行完毕。");
    }

    public void PerformSkill_ProjectileAttack()
    {
        Debug.Log("开始执行投射物攻击技能。");

        if (projectileAttackParams.projectilePrefab == null || projectileAttackParams.firePoint == null)
        {
            Debug.LogError("投射物攻击技能失败：未指定“Projectile Prefab”或“Fire Point”！");
            _isPerformingSkill = false;
            return;
        }

        if (NavMeshAgent != null)
        {
            NavMeshAgent.isStopped = true;
        }
        
        _isPerformingSkill = true; 
        
        StartCoroutine(ShootProjectiles());
        Debug.Log("已启动 ShootProjectiles 协程。");
    }

    private IEnumerator ShootProjectiles()
    {
        float angleStep = 0f;
        if (projectileAttackParams.bulletsPerVolley > 1)
        {
            angleStep = projectileAttackParams.totalFanAngle / (projectileAttackParams.bulletsPerVolley - 1);
        }

        for (int i = 0; i < projectileAttackParams.volleysPerAttack; i++)
        {
            float startAngle = -projectileAttackParams.totalFanAngle / 2f;

            for (int j = 0; j < projectileAttackParams.bulletsPerVolley; j++)
            {
                float bulletAngle = startAngle + j * angleStep;
                Vector3 bossForward = transform.forward;
                Quaternion fanRotation = Quaternion.Euler(0, bulletAngle, 0);
                Vector3 fireDirection = fanRotation * bossForward;

                GameObject bullet = Instantiate(
                    projectileAttackParams.projectilePrefab,
                    projectileAttackParams.firePoint.position,
                    Quaternion.LookRotation(fireDirection)
                );
                
                Rigidbody rb = bullet.GetComponent<Rigidbody>();
                if (rb != null)
                {
                    rb.velocity = fireDirection * projectileAttackParams.projectileSpeed;
                }
            }
            
            Debug.Log($"第 {i + 1} 波弹幕发射完成。");

            transform.Rotate(Vector3.up, -projectileAttackParams.volleyTurnAngle);

            yield return new WaitForSeconds(projectileAttackParams.fireRate);
        }
        
        if (NavMeshAgent != null)
        {
            NavMeshAgent.isStopped = false;
        }
        _isPerformingSkill = false;
        Debug.Log("投射物攻击技能完成。");
    }

    public void PerformSkill_BarrageAttack()
    {
        Debug.Log("开始执行弹幕攻击技能。");

        if (barrageAttackParams.movementPoints == null || barrageAttackParams.movementPoints.Count == 0)
        {
            Debug.LogError("弹幕攻击技能失败：未指定移动地点！");
            return;
        }
        if (barrageAttackParams.barrageTarget == null)
        {
            Debug.LogWarning("弹幕攻击技能：未指定弹幕目标，将使用玩家作为目标。");
            barrageAttackParams.barrageTarget = playerTarget;
        }
        if (barrageAttackParams.projectilePrefab == null || barrageAttackParams.firePoint == null)
        {
            Debug.LogError("弹幕攻击技能失败：未指定投射物预制体或发射点！");
            return;
        }
        _isPerformingSkill = true; 
        StartCoroutine(BarrageAttackSequence());
    }

    private IEnumerator BarrageAttackSequence()
    {
        if (NavMeshAgent != null)
        {
            _initialMoveSpeed = NavMeshAgent.speed;
            NavMeshAgent.speed = barrageAttackParams.movementSpeedOverride;
            NavMeshAgent.isStopped = false;
            NavMeshAgent.enabled = true;
        }

        Vector3 skillStartPosition = transform.position;

        List<Transform> shuffledPoints = new List<Transform>(barrageAttackParams.movementPoints);
        for (int i = 0; i < shuffledPoints.Count; i++)
        {
            Transform temp = shuffledPoints[i];
            int randomIndex = Random.Range(i, shuffledPoints.Count);
            shuffledPoints[i] = shuffledPoints[randomIndex];
            shuffledPoints[randomIndex] = temp;
        }

        foreach (Transform destination in shuffledPoints)
        {
            Debug.Log($"Boss开始移动到地点: {destination.name}");
            if (NavMeshAgent != null)
            {
                NavMeshAgent.SetDestination(destination.position);
            }

            while (Vector3.Distance(transform.position, destination.position) > NavMeshAgent.stoppingDistance)
            {
                yield return null;
            }
            Debug.Log($"Boss已到达目的地: {destination.name}，准备开始弹幕攻击。");

            if (NavMeshAgent != null)
            {
                NavMeshAgent.isStopped = true;
            }

            if (barrageAttackParams.barrageTarget != null)
            {
                Vector3 directionToTarget = (barrageAttackParams.barrageTarget.position - transform.position).normalized;
                directionToTarget.y = 0;
                
                if (directionToTarget != Vector3.zero)
                {
                    Quaternion targetRotation = Quaternion.LookRotation(directionToTarget);
                    while (Quaternion.Angle(transform.rotation, targetRotation) > 0.1f)
                    {
                        transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, barrageAttackParams.barrageTurnSpeed * Time.deltaTime);
                        yield return null;
                    }
                    transform.rotation = targetRotation;
                    
                    Debug.Log("Boss已水平面向目标，角度：" + transform.rotation.eulerAngles);
                }
            }
            yield return new WaitForSeconds(barrageAttackParams.shotDelay);

            float angleStep = barrageAttackParams.totalBarrageAngle / (barrageAttackParams.numberOfProjectiles - 1);
            float startAngle = -barrageAttackParams.totalBarrageAngle / 2;

            for (int i = 0; i < barrageAttackParams.numberOfProjectiles; i++)
            {
                Quaternion relativeRotation = Quaternion.Euler(0, startAngle + i * angleStep, 0);
                Quaternion finalRotation = transform.rotation * relativeRotation;

                GameObject bullet = Instantiate(barrageAttackParams.projectilePrefab, barrageAttackParams.firePoint.position, finalRotation);
                Rigidbody rb = bullet.GetComponent<Rigidbody>();
                if (rb != null)
                {
                    rb.velocity = bullet.transform.forward * barrageAttackParams.projectileSpeed;
                }
            }
            Debug.Log($"在地点 {destination.name} 发射了一波 {barrageAttackParams.numberOfProjectiles} 个投射物。");

            if (NavMeshAgent != null)
            {
                NavMeshAgent.isStopped = false;
            }
        }

        Debug.Log("所有地点遍历完毕，Boss返回初始位置。");
        if (NavMeshAgent != null)
        {
            NavMeshAgent.SetDestination(skillStartPosition);
            while (Vector3.Distance(transform.position, skillStartPosition) > NavMeshAgent.stoppingDistance)
            {
                yield return null;
            }
        }

        if (NavMeshAgent != null)
        {
            NavMeshAgent.speed = _initialMoveSpeed;
            NavMeshAgent.isStopped = false;
        }
        _isPerformingSkill = false;
        Debug.Log("弹幕攻击技能完成。");
    }

    private void UpdateUI()
    {
        if (uiSettings.hpFill != null)
        {
            uiSettings.hpFill.fillAmount = currentHP / maxHP;
        }
        if (uiSettings.hpText != null)
        {
            uiSettings.hpText.text = $"{Mathf.RoundToInt((currentHP / maxHP) * 100)}%";
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, meleeAttackRange);
        Gizmos.color = Color.blue;
        Gizmos.DrawWireSphere(transform.position, uiActivationRange);
    }
    
    public void PerformSkill_SingleProjectileAttack()
    {
        if (Time.time < _lastRangedAttackTime + rangedAttackCooldown)
        {
            return;
        }
        
        _lastRangedAttackTime = Time.time;
        
        if (regularRangedProjectilePrefab == null || regularRangedFirePoint == null)
        {
            Debug.LogError("单个投射物攻击失败：未指定“Projectile Prefab”或“Fire Point”！");
            return;
        }

        GameObject bullet = Instantiate(
            regularRangedProjectilePrefab,
            regularRangedFirePoint.position,
            Quaternion.LookRotation((playerTarget.position - regularRangedFirePoint.position).normalized)
        );

        Rigidbody rb = bullet.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.velocity = bullet.transform.forward * regularRangedProjectileSpeed;
        }

        Debug.Log("Boss发射了一个投射物，目标是玩家。");
    }
}