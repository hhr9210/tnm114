using UnityEngine;
using System.Collections;
using UnityEngine.AI;

public class EnemyRush : MonoBehaviour
{
    public float chargeRange = 10f;
    public float chargeSpeed = 15f;
    public float chargeDamage = 20f;
    public float chargeCooldown = 3f;
    public float postChargePauseTime = 3f;

    public float initialChargeDuration = 1.0f;
    public float postHitChargeDuration = 0.5f;

    public float chargeWarningTime = 1f;

    private Enemy _enemy;
    private EnemyMovement _enemyMovement;
    private NavMeshAgent _navMeshAgent;
    private GameObject _player;
    private Animator _animator;

    private bool _isCharging = false;
    private bool _isCoolingDown = false;
    public bool IsCoolingDown => _isCoolingDown;
    private bool _hasDamagedPlayer = false;

    void Awake()
    {
        _enemy = GetComponentInParent<Enemy>();
        _enemyMovement = GetComponentInParent<EnemyMovement>();
        _navMeshAgent = GetComponentInParent<NavMeshAgent>();
        _animator = GetComponentInParent<Animator>();

        if (_enemy == null || _enemyMovement == null || _navMeshAgent == null || _animator == null)
        {
            Debug.LogError("EnemyRush 脚本需要 Enemy, EnemyMovement, NavMeshAgent, 和 Animator 脚本。", this);
            enabled = false;
        }
    }

    public void HandleCharging(GameObject target)
    {
        if (_isCoolingDown || _isCharging)
        {
            return;
        }

        _player = target;
        StartCoroutine(ChargeSequence());
    }

    private IEnumerator ChargeSequence()
    {
        _enemyMovement.StopMovement();
        _enemyMovement.RotateTowards(_player.transform.position);

        _animator.SetTrigger("ChargeWarning");
        
        yield break; 
    }

    public void StartRushAttack()
    {
        if (_isCharging) return; 
        
        _isCharging = true;
        _hasDamagedPlayer = false;

        if (_player != null)
        {
            _enemyMovement.RotateTowards(_player.transform.position);
        }

        Vector3 chargeDirection = (_player.transform.position - transform.position).normalized;
        _navMeshAgent.updateRotation = false; 
        _navMeshAgent.isStopped = false;
        _navMeshAgent.velocity = chargeDirection * chargeSpeed;
        
        _animator.SetTrigger("ChargeRush");

        StartCoroutine(ChargeDuration());
    }

    private IEnumerator ChargeDuration()
    {
        yield return new WaitForSeconds(initialChargeDuration);

        if (_hasDamagedPlayer)
        {
            yield return new WaitForSeconds(postHitChargeDuration);
        }

        StopCharge();
    }

    private void StopCharge()
    {
        _isCharging = false;
        _navMeshAgent.isStopped = true;
        _navMeshAgent.velocity = Vector3.zero;
        _navMeshAgent.updateRotation = true; 

        _enemyMovement.canMove = false; 

        _animator.SetTrigger("StopCharge");

        StartCoroutine(PostChargePause());
    }

    private IEnumerator PostChargePause()
    {
        yield return new WaitForSeconds(postChargePauseTime);
        StartCooldown();
    }

    private void StartCooldown()
    {
        _isCoolingDown = true;
        Invoke(nameof(EndCooldown), chargeCooldown);
    }

    private void EndCooldown()
    {
        _isCoolingDown = false;
        _enemyMovement.canMove = true; 
    }

    void OnCollisionEnter(Collision collision)
    {
        if (_isCharging && !_hasDamagedPlayer && collision.gameObject == _player)
        {
            IDamageable damageable = _player.GetComponent<IDamageable>();
            if (damageable != null)
            {
                damageable.TakeDamage(chargeDamage);
                _hasDamagedPlayer = true;
                
                _navMeshAgent.velocity = Vector3.zero;
                _navMeshAgent.isStopped = true;

                StopCharge();
            }
        }
    }
}