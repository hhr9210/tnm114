using UnityEngine;
using System.Collections;

public class EnemyShoot : MonoBehaviour
{
    // 定义射击模式枚举
    public enum ShootMode
    {
        SingleShot, // 单发模式
        BurstFire,  // 连发模式
        ScatterShot, // 散弹模式
        RingShot // 圆环模式
    }

    [Header("模式选择")]
    public ShootMode currentShootMode = ShootMode.SingleShot;

    [Header("远程攻击属性 (通用)")]
    public GameObject projectilePrefab;
    public Transform firePoint;
    public float attackRate = 1f;
    public float projectileSpeed = 10f;
    public float attackRange = 15f;

    [Header("连发模式属性")]
    [Tooltip("单次连发中射出的子弹数量。")]
    public int burstCount = 3;
    [Tooltip("连发子弹之间的时间间隔。")]
    public float timeBetweenBursts = 0.1f;

    [Header("散弹模式属性")]
    [Tooltip("单次射击中射出的子弹数量。")]
    public int scatterPellets = 5;
    [Tooltip("散弹的扩散角度。")]
    public float scatterAngle = 30f;

    [Header("圆环模式属性")]
    [Tooltip("圆环射击中...")]
    public int ringPellets = 10;
    
    private float _nextAttackTime;
    private Animator _animator;
    private EnemyMovement enemyMovement;

    void Awake()
    {
        _animator = GetComponent<Animator>();
        enemyMovement = GetComponent<EnemyMovement>();

        if (projectilePrefab == null) Debug.LogError("Projectile prefab is not assigned on EnemyShoot script!", this);
        if (firePoint == null) Debug.LogError("Fire Point Transform is not assigned on EnemyShoot script!", this);
        if (enemyMovement == null) Debug.LogError("EnemyMovement component not found!", this);
    }
    
    public void HandleShooting(GameObject target)
    {
        if (target == null) return;

        if (Time.time >= _nextAttackTime)
        {
            if (_animator != null)
            {
                _animator.SetTrigger("Shoot");
            }

            // 根据选择的模式执行不同的射击逻辑
            switch (currentShootMode)
            {
                case ShootMode.SingleShot:
                    PerformSingleShot(target);
                    if (enemyMovement != null) 
                    {
                        enemyMovement.ResumeMovement();
                    }
                    break;
                case ShootMode.BurstFire:
                    StartCoroutine(PerformBurstFire(target));
                    break;
                case ShootMode.ScatterShot:
                    PerformScatterShot(target);
                    if (enemyMovement != null) 
                    {
                        enemyMovement.ResumeMovement();
                    }
                    break;
                case ShootMode.RingShot:
                    PerformRingShot();
                    if (enemyMovement != null)
                    {
                        enemyMovement.ResumeMovement();
                    }
                    break;
            }

            _nextAttackTime = Time.time + 1f / attackRate;
        }
    }

    // 模式1：单发模式
    private void PerformSingleShot(GameObject target)
    {
        if (projectilePrefab == null || firePoint == null) return;
        
        GameObject projectile = Instantiate(projectilePrefab, firePoint.position, firePoint.rotation);
        
        if (projectile.TryGetComponent(out Rigidbody rb))
        {
            rb.velocity = firePoint.forward * projectileSpeed;
        }
    }

    // 模式2：连发模式
    private IEnumerator PerformBurstFire(GameObject target)
    {
        for (int i = 0; i < burstCount; i++)
        {
            if (projectilePrefab == null || firePoint == null) yield break;
            
            GameObject projectile = Instantiate(projectilePrefab, firePoint.position, firePoint.rotation);
            if (projectile.TryGetComponent(out Rigidbody rb))
            {
                rb.velocity = firePoint.forward * projectileSpeed;
            }
            yield return new WaitForSeconds(timeBetweenBursts);
        }
        
        if (enemyMovement != null) 
        {
            enemyMovement.ResumeMovement();
        }
    }
    
    // 模式3：散弹模式
    private void PerformScatterShot(GameObject target)
    {
        if (projectilePrefab == null || firePoint == null) return;
        
        for (int i = 0; i < scatterPellets; i++)
        {
            float randomAngle = Random.Range(-scatterAngle / 2f, scatterAngle / 2f);
            Quaternion rotation = Quaternion.Euler(0, firePoint.localEulerAngles.y + randomAngle, 0);
            
            GameObject projectile = Instantiate(projectilePrefab, firePoint.position, rotation);
            
            if (projectile.TryGetComponent(out Rigidbody rb))
            {
                rb.velocity = projectile.transform.forward * projectileSpeed;
            }
        }
    }

    // 模式4：圆环模式
    private void PerformRingShot()
    {
        if (projectilePrefab == null || firePoint == null) return;
        
        for (int i = 0; i < ringPellets; i++)
        {
            float angle = 360f / ringPellets * i;
            Quaternion rotation = Quaternion.Euler(0, transform.eulerAngles.y + angle, 0);
            Vector3 direction = rotation * transform.forward;
            
            GameObject projectile = Instantiate(projectilePrefab, firePoint.position, rotation);
            
            if (projectile.TryGetComponent(out Rigidbody rb))
            {
                rb.velocity = direction * projectileSpeed;
            }
        }
    }
    
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}