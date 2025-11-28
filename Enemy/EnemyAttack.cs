using UnityEngine;
using System.Collections;
using System.Collections.Generic;


public class EnemyAttack : MonoBehaviour
{
    [Header("攻击模式选择")]
    public bool useAttack1 = true;
    public bool useAttack2 = false; 
    public bool useAttack3 = false; 

    [Header("攻击模式 1 (锥形)")]
    public float attackDamage = 10f; 
    public float attackRate = 1f; 
    public float attackRange = 1.5f; 
    [Tooltip("锥形攻击的夹角")]
    public float attackConeAngle = 120f; 
    [Tooltip("攻击前摇时间，攻击视觉效果会先显示为黄色。")]
    public float preAttackDelay = 0.2f; 
    [Tooltip("伤害判定持续时间，在此期间视觉效果会变为红色。")]
    public float damageDuration = 0.1f; 

    [Header("攻击模式 2 (长条形)")]
    public float attack2Damage = 20f; 
    public float attack2Rate = 0.5f; 
    [Tooltip("长方体攻击盒的尺寸。X和Y是宽度和高度，Z是长度。")]
    public Vector3 attack2BoxSize = new Vector3(1f, 1f, 3f); 
    [Tooltip("长条形攻击盒相对于敌人中心的垂直偏移量。")]
    public float attack2VerticalOffset = 0.5f; 
    public float preAttack2Delay = 0.5f;
    public float damage2Duration = 0.2f;

    [Header("攻击模式 3 (圆形范围)")]
    public float attack3Damage = 15f;
    public float attack3Rate = 0.8f;
    public float attack3Range = 2.5f; 
    public float preAttack3Delay = 0.3f;
    public float damage3Duration = 0.15f;

    [Header("视觉效果预制件")]
    public GameObject attackConeEffectPrefab; 
    public GameObject attackBoxEffectPrefab; 

    [Tooltip("调试模式下，攻击范围克隆体额外保留的时间。设置为0则立即销毁。")]
    public float debugDuration = 5f;

    private float _nextAttackTime;
    private float _nextAttack2Time;
    private float _nextAttack3Time;
    private Animator animator;
    private GameObject target; 
    
    private bool _isAttacking = false;

    private ConeEffectVisualizer currentConeEffect;
    private BoxEffectVisualizer currentBoxEffect;

    private EnemyMovement enemyMovement;

    void Awake()
    {
        animator = GetComponent<Animator>();
        enemyMovement = GetComponent<EnemyMovement>();

    }

    public void HandleAttacking(GameObject targetToAttack)
    {
        // 如果敌人正在攻击，直接返回，避免新的攻击判断
        if (_isAttacking)
        {
            return;
        }

        target = targetToAttack;
        if (target == null) return;

        float distanceToTarget = Vector3.Distance(transform.position, target.transform.position);

        // 优先3: 圆形
        if (useAttack3 && distanceToTarget <= attack3Range)
        {
            HandleAttack3();
            return;
        }

        // 优先1: 锥形
        else if (useAttack1 && distanceToTarget <= attackRange)
        {
            HandleAttack1();
            return;
        }
        
        // 优先2: 长条形
        else if (useAttack2 && distanceToTarget <= attack2BoxSize.z)
        {
            HandleAttack2();
            return;
        }
    }

    private void HandleAttack1()
    {
        if (Time.time < _nextAttackTime) return;

        // 锁定攻击状态
        _isAttacking = true;
        if (enemyMovement != null) enemyMovement.StopMovement();

        if (animator != null)
        {
            animator.SetTrigger("Attack1"); 
            StartCoroutine(AttackVisualEffect());
        }
        else
        {
            DealConeDamage();
            if (enemyMovement != null) enemyMovement.ResumeMovement();
            _isAttacking = false; // 如果没有动画，立即解锁
        }
        _nextAttackTime = Time.time + 1f / attackRate;
    }

    private void HandleAttack2()
    {
        if (Time.time < _nextAttack2Time) return;

        // 锁定攻击状态
        _isAttacking = true;
        if (enemyMovement != null) enemyMovement.StopMovement();

        if (animator != null)
        {
            Debug.Log("HandleAttack2 Called!"); 
            animator.SetTrigger("Attack2");
            StartCoroutine(AttackVisualEffect2());
        }
        else
        {
            Vector3 damageBoxCenter = transform.position + transform.forward * attack2BoxSize.z / 2 + new Vector3(0, attack2VerticalOffset, 0);
            DealRectangleDamage(damageBoxCenter);
            if (enemyMovement != null) enemyMovement.ResumeMovement();
            _isAttacking = false; 
        }
        _nextAttack2Time = Time.time + 1f / attack2Rate;
    }

    private void HandleAttack3()
    {
        if (Time.time < _nextAttack3Time) return;

        // 锁定攻击状态
        _isAttacking = true;
        if (enemyMovement != null) enemyMovement.StopMovement();

        if (animator != null)
        {
            Debug.Log("HandleAttack3 Called!"); 
            animator.SetTrigger("Attack3");
            StartCoroutine(AttackVisualEffect3());
        }
        else
        {
            DealCircleDamage();
            if (enemyMovement != null) enemyMovement.ResumeMovement();
            _isAttacking = false; // 如果没有动画，立即解锁
        }
        _nextAttack3Time = Time.time + 1f / attack3Rate;
    }

    // 锥形
    private IEnumerator AttackVisualEffect()
    {
        if (attackConeEffectPrefab != null)
        {
            GameObject effectInstance = Instantiate(attackConeEffectPrefab, transform.position, transform.rotation, transform);
            currentConeEffect = effectInstance.GetComponent<ConeEffectVisualizer>();
            if (currentConeEffect != null)
            {
                currentConeEffect.SetupCone(attackRange, attackConeAngle); 
                currentConeEffect.SetColor(Color.yellow);
                currentConeEffect.SetActive(true);
            }
        }
        yield return new WaitForSeconds(preAttackDelay);
        if (currentConeEffect != null) currentConeEffect.SetColor(Color.red);
        DealConeDamage();
        yield return new WaitForSeconds(damageDuration);
        if (enemyMovement != null) enemyMovement.ResumeMovement();
        if (debugDuration > 0) yield return new WaitForSeconds(debugDuration);
        if (currentConeEffect != null && currentConeEffect.gameObject != null) Destroy(currentConeEffect.gameObject);

        _isAttacking = false;
    }
    
    // 长条形
    private IEnumerator AttackVisualEffect2()
    {
        Vector3 damageBoxCenter = transform.position + transform.forward * attack2BoxSize.z / 2 + new Vector3(0, attack2VerticalOffset, 0);
        Vector3 visualBoxCenter = transform.position + transform.forward * attack2BoxSize.z / 2;

        if (attackBoxEffectPrefab != null)
        {
            GameObject effectInstance = Instantiate(attackBoxEffectPrefab, visualBoxCenter, transform.rotation);
            currentBoxEffect = effectInstance.GetComponent<BoxEffectVisualizer>();
            if (currentBoxEffect != null)
            {
                currentBoxEffect.SetupBox(attack2BoxSize);
                currentBoxEffect.SetColor(Color.yellow);
                currentBoxEffect.SetActive(true);
            }
        }
        yield return new WaitForSeconds(preAttack2Delay);
        if (currentBoxEffect != null) currentBoxEffect.SetColor(Color.red);
        DealRectangleDamage(damageBoxCenter);
        yield return new WaitForSeconds(damage2Duration);
        if (enemyMovement != null) enemyMovement.ResumeMovement();
        if (debugDuration > 0) yield return new WaitForSeconds(debugDuration);
        if (currentBoxEffect != null && currentBoxEffect.gameObject != null) Destroy(currentBoxEffect.gameObject);

        _isAttacking = false;
    }

    private IEnumerator AttackVisualEffect3()
    {
        if (attackConeEffectPrefab != null)
        {
            GameObject effectInstance = Instantiate(attackConeEffectPrefab, transform.position, transform.rotation);
            currentConeEffect = effectInstance.GetComponent<ConeEffectVisualizer>();
            if (currentConeEffect != null)
            {
                currentConeEffect.SetupCircle(attack3Range); 
                currentConeEffect.SetColor(Color.yellow);
                currentConeEffect.SetActive(true);
            }
        }
        yield return new WaitForSeconds(preAttack3Delay);
        if (currentConeEffect != null) currentConeEffect.SetColor(Color.red);
        DealCircleDamage();
        yield return new WaitForSeconds(damage3Duration);
        if (enemyMovement != null) enemyMovement.ResumeMovement();
        if (debugDuration > 0) yield return new WaitForSeconds(debugDuration);
        if (currentConeEffect != null && currentConeEffect.gameObject != null) Destroy(currentConeEffect.gameObject);

        _isAttacking = false;
    }

    private void DealConeDamage()
    {
        if (target == null) return;
        Collider[] hitColliders = Physics.OverlapSphere(transform.position, attackRange);
        foreach (var hitCollider in hitColliders)
        {
            if (hitCollider.gameObject.CompareTag("Player"))
            {
                Vector3 directionToTarget = (hitCollider.transform.position - transform.position).normalized;
                float angleToTarget = Vector3.Angle(transform.forward, directionToTarget);
                if (angleToTarget < attackConeAngle / 2)
                {
                    IDamageable damageable = hitCollider.GetComponent<IDamageable>();
                    if (damageable != null)
                    {
                        damageable.TakeDamage(attackDamage);
                        Debug.Log($"敌人对 '{hitCollider.name}' 造成了 {attackDamage} 点锥形伤害。");
                    }
                }
            }
        }
    }

    private void DealRectangleDamage(Vector3 centerPosition)
    {
        Collider[] hitColliders = Physics.OverlapBox(centerPosition, attack2BoxSize / 2, transform.rotation);
        foreach (var hitCollider in hitColliders)
        {
            if (hitCollider.gameObject.CompareTag("Player"))
            {
                IDamageable damageable = hitCollider.GetComponent<IDamageable>();
                if (damageable != null)
                {
                    damageable.TakeDamage(attack2Damage);
                    Debug.Log($"敌人对 '{hitCollider.name}' 造成了 {attack2Damage} 点长条形伤害。");
                }
            }
        }
    }

    private void DealCircleDamage()
    {
        if (target == null) return;
        Collider[] hitColliders = Physics.OverlapSphere(transform.position, attack3Range);
        foreach (var hitCollider in hitColliders)
        {
            if (hitCollider.gameObject.CompareTag("Player"))
            {
                IDamageable damageable = hitCollider.GetComponent<IDamageable>();
                if (damageable != null)
                {
                    damageable.TakeDamage(attack3Damage);
                    Debug.Log($"敌人对 '{hitCollider.name}' 造成了 {attack3Damage} 点圆形范围伤害。");
                }
            }
        }
    }

    void OnDrawGizmosSelected()
    {
        if (useAttack1)
        {
            Gizmos.color = Color.red;
            Quaternion coneRotation = Quaternion.LookRotation(transform.forward, Vector3.up);
            DrawCone(transform.position, transform.forward, attackConeAngle, attackRange);
        }
        if (useAttack2)
        {
            Gizmos.color = Color.yellow;
            Vector3 visualBoxCenter = transform.position + transform.forward * attack2BoxSize.z / 2;
            Gizmos.matrix = Matrix4x4.TRS(visualBoxCenter, transform.rotation, Vector3.one);
            Gizmos.DrawWireCube(Vector3.zero, new Vector3(attack2BoxSize.x, 0.01f, attack2BoxSize.z));
            Gizmos.matrix = Matrix4x4.identity;
            
            Gizmos.color = new Color(1, 0, 0, 0.5f);
            Vector3 damageBoxCenter = transform.position + transform.forward * attack2BoxSize.z / 2 + new Vector3(0, attack2VerticalOffset, 0);
            Gizmos.matrix = Matrix4x4.TRS(damageBoxCenter, transform.rotation, Vector3.one);
            Gizmos.DrawWireCube(Vector3.zero, attack2BoxSize);
            Gizmos.matrix = Matrix4x4.identity;
        }
        if (useAttack3)
        {
            Gizmos.color = Color.blue;
            Gizmos.DrawWireSphere(transform.position, attack3Range);
        }
    }

    private void DrawCone(Vector3 origin, Vector3 direction, float angle, float range)
    {
        float angleRad = angle * Mathf.Deg2Rad / 2;
        Vector3 leftDir = Quaternion.Euler(0, -angle / 2, 0) * direction;
        Vector3 rightDir = Quaternion.Euler(0, angle / 2, 0) * direction;

        Gizmos.DrawLine(origin, origin + leftDir * range);
        Gizmos.DrawLine(origin, origin + rightDir * range);

        int segments = 20;
        Vector3 prevPoint = origin + leftDir * range;
        for (int i = 1; i <= segments; i++)
        {
            float currentAngle = -angle / 2 + (angle / segments) * i;
            Vector3 currentDir = Quaternion.Euler(0, currentAngle, 0) * direction;
            Vector3 currentPoint = origin + currentDir * range;
            Gizmos.DrawLine(prevPoint, currentPoint);
            prevPoint = currentPoint;
        }
    }
}