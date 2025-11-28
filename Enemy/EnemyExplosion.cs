using UnityEngine;
using System.Collections;
using UnityEngine.AI;


public class EnemyExplosion : MonoBehaviour
{
    [Header("Explosion Properties")]
    public float selfDestructHPThreshold = 30f; 
    public float selfDestructDamage = 50f; 
    public float selfDestructRange = 4f;
    public float selfDestructTime = 2f; 

    private Enemy _enemy;
    private EnemyMovement _enemyMovement;
    private Animator _animator; 
    private bool _isSelfDestructing = false;

    void Awake()
    {
        _enemy = GetComponentInParent<Enemy>();
        _enemyMovement = GetComponentInParent<EnemyMovement>();
        _animator = GetComponentInParent<Animator>(); 

        if (_enemy == null)
        {
            enabled = false;
        }
    }

    public void StartSelfDestruct()
    {
        if (_isSelfDestructing)
        {
            return;
        }

        _isSelfDestructing = true;

        if (_animator != null)
        {
            _animator.SetTrigger("Boom");
        }

        _enemyMovement?.StopMovement();
        Invoke(nameof(SelfDestruct), selfDestructTime);
    }

    private void SelfDestruct()
    {

        Collider[] colliders = Physics.OverlapSphere(transform.position, selfDestructRange);
        foreach (Collider hit in colliders)
        {
            if (hit.gameObject == gameObject || hit.gameObject.CompareTag("Enemy"))
            {
                continue;
            }

            IDamageable damageable = hit.GetComponent<IDamageable>();
            if (damageable != null)
            {
                damageable.TakeDamage(selfDestructDamage);
            }
        }

        _enemy?.DestroyEnemy();
    }
}