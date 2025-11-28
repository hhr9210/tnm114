using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.AI;

[RequireComponent(typeof(Collider))]
public class Enemy : MonoBehaviour, IDamageable
{
    [System.Serializable]
    public class EnemyUIData
    {
        public GameObject hpBarPrefab;
        public float hpBarHeight = 2f;
        public bool alwaysFaceCamera = true;
        [Space]
        public string displayName = "Enemy";
        public Color nameColor = Color.white;
        public TMP_FontAsset defaultFontAsset;
        [Space]
        public Color hpTextColor = Color.white;
    }

    // 定义敌人状态
    private enum EnemyState { Patrol, Chase, Attack, RangedAttack, Rush, SelfDestruct }

    [Header("基础属性")]
    public float maxHP = 100f;
    [SerializeField] private EnemyUIData uiSettings;

    [Header("行为属性")]
    [Tooltip("敌人开始追击玩家的范围")]
    public float chaseRange = 5f;
    [Tooltip("玩家逃出此范围，敌人将停止追击并恢复巡逻")]
    public float losePlayerRange = 8f;
    public bool isRangedAttacker = false; 
    [Tooltip("玩家进入此范围，远程敌人会停止射击并尝试追近到近战范围")]
    public float meleeChaseRange = 3f;
    [Tooltip("敌人近程和远程攻击状态切换的冷却时间")]
    public float switchCooldown = 1.0f;

    [Header("奖励设置")]
    public int experienceOnDefeat = 50;
    public int goldReward = 10;
    
    [Header("状态/调试 UI")]
    [Tooltip("用于显示当前敌人状态的 TextMeshProUGUI 组件")]
    public TMP_Text statusText;

    private float _currentHP;
    public float currentHP => _currentHP;
    private GameObject _currentAttackTarget;
    private bool _isDead = false; 
    private bool _isPlayerAware = false;
    private float _nextSwitchTime = 0f;

    private NavMeshAgent _navMeshAgent;
    private EnemyMovement _enemyMovement;
    private EnemyAttack _enemyAttack;
    private EnemyShoot _enemyShoot;
    private EnemyExplosion _enemyExplosion;
    private EnemyRush _enemyRush;
    private Animator _animator; 
    private Transform _playerTransform;

    private Transform hpBarTransform;
    private Transform cameraTransform;
    private Image hpFill;
    private TMP_Text hpText;
    private TMP_Text nameText;

    private EnemyState _currentState = EnemyState.Patrol;

    void Awake()
    {
        _currentHP = maxHP;
        _navMeshAgent = GetComponent<NavMeshAgent>();
        _enemyMovement = GetComponent<EnemyMovement>();
        _enemyAttack = GetComponent<EnemyAttack>();
        _enemyShoot = GetComponent<EnemyShoot>();
        _enemyExplosion = GetComponent<EnemyExplosion>();
        _enemyRush = GetComponent<EnemyRush>();
        _animator = GetComponent<Animator>();

        cameraTransform = Camera.main?.transform;
        _playerTransform = GameObject.FindGameObjectWithTag("Player")?.transform;
        SetupEnemyUI();
    }

    void Start()
    {
        _currentState = EnemyState.Patrol;
    }

    void Update()
    {
        //判断状态
        if (_isDead) return;
        
        UpdatePlayerAwareness();

        if (_enemyExplosion != null && _currentHP <= _enemyExplosion.selfDestructHPThreshold)
        {
            if (_currentState != EnemyState.SelfDestruct)
                _currentState = EnemyState.SelfDestruct;
        }
        else if (_isPlayerAware)
        {
            HandlePlayerDetectedState();
        }
        else
        {
            _currentState = EnemyState.Patrol;
        }
        
        //执行状态对应行为
        
        HandleStateActions();
        
        UpdateUI();
    }
    
    private void UpdatePlayerAwareness()
    {
        if (_playerTransform == null)
        {
            _isPlayerAware = false;
            _currentAttackTarget = null;
            return;
        }

        float distanceToPlayer = Vector3.Distance(transform.position, _playerTransform.position);

        if (_currentState == EnemyState.Patrol && distanceToPlayer <= chaseRange)
        {
            _isPlayerAware = true;
            _currentAttackTarget = _playerTransform.gameObject;
        }
        else if (_isPlayerAware && distanceToPlayer > losePlayerRange)
        {
            _isPlayerAware = false;
            _currentAttackTarget = null;
        }
    }


#region 状态机实现 
    //切换状态机状态
    private void HandlePlayerDetectedState()
    {
        float distanceToTarget = Vector3.Distance(transform.position, _currentAttackTarget.transform.position);

        // 如果当前状态是攻击或正在冷却，则不进行状态切换
        bool isCurrentlyAttacking = (_currentState == EnemyState.Attack || _currentState == EnemyState.RangedAttack);
        if (!isCurrentlyAttacking && Time.time < _nextSwitchTime)
        {
            return;
        }

        //判断玩家是否在任何一个近战攻击的范围内
        bool inAttackRange = false;
        if (_enemyAttack != null)
        {
            if (_enemyAttack.useAttack1 && distanceToTarget <= _enemyAttack.attackRange)
            {
                inAttackRange = true;
            }
            else if (_enemyAttack.useAttack2 && distanceToTarget <= _enemyAttack.attack2BoxSize.z)
            {
                inAttackRange = true;
            }
            else if (_enemyAttack.useAttack3 && distanceToTarget <= _enemyAttack.attack3Range)
            {
                inAttackRange = true;
            }
        }

        // 优先1: 近战攻击 
        if (inAttackRange)
        {
            if (_currentState != EnemyState.Attack)
            {
                _currentState = EnemyState.Attack;
                _nextSwitchTime = Time.time + switchCooldown;
            }
        }

        // 优先2: 近战追击 (meleeChaseRange)
        else if (distanceToTarget <= meleeChaseRange)
        {
            if (_currentState != EnemyState.Chase)
            {
                _currentState = EnemyState.Chase;
                _nextSwitchTime = Time.time + switchCooldown;
            }
        }
        // 优先3: 远程攻击 - 如果是远程敌人且在远程攻击范围内，才进行远程攻击
        else if (isRangedAttacker && _enemyShoot != null && distanceToTarget <= _enemyShoot.attackRange)
        {
            if (_currentState != EnemyState.RangedAttack)
            {
                _currentState = EnemyState.RangedAttack;
                _nextSwitchTime = Time.time + switchCooldown;
            }
        }
        // 优先4: 远距离追击 - 其他所有情况都进行追击
        else
        {
            if (_currentState != EnemyState.Chase)
            {
                _currentState = EnemyState.Chase;
            }
        }
    }

    //执行具体逻辑
    private void HandleStateActions()
    {
        switch (_currentState)
        {
            case EnemyState.Patrol:
                _navMeshAgent.isStopped = false;
                _enemyMovement?.HandlePatrolling();
                break;
            case EnemyState.Chase:
                _navMeshAgent.isStopped = false;
                // 根据目标距离动态调整 NavMeshAgent 的停止距离
                float distanceToTarget = Vector3.Distance(transform.position, _currentAttackTarget.transform.position);
                if (distanceToTarget <= meleeChaseRange)
                {
                    _navMeshAgent.stoppingDistance = _enemyAttack.attackRange; // 追到近战范围就停
                }
                else
                {
                    _navMeshAgent.stoppingDistance = 0f;
                }
                _enemyMovement?.HandleChasing(_currentAttackTarget.transform.position);
                break;
            case EnemyState.Attack:
                _navMeshAgent.isStopped = true;
                _enemyMovement?.RotateTowards(_currentAttackTarget.transform.position);
                _enemyAttack?.HandleAttacking(_currentAttackTarget);
                break;
            case EnemyState.RangedAttack:
                _navMeshAgent.isStopped = true;
                // 远程攻击时，无需重设 stoppingDistance，因为 NavMeshAgent.isStopped = true
                _enemyMovement?.RotateTowards(_currentAttackTarget.transform.position);
                _enemyShoot?.HandleShooting(_currentAttackTarget);
                break;
            case EnemyState.Rush:
                _enemyRush?.HandleCharging(_currentAttackTarget);
                break;
            case EnemyState.SelfDestruct:
                _enemyExplosion?.StartSelfDestruct();
                break;
        }
    }
#endregion

#region 受伤 死亡 ui设置 奖励
    public void TakeDamage(float damage)
    {
        if (_isDead) return;

        _currentHP = Mathf.Max(0, _currentHP - damage);
        UpdateUI();

        if (DamageTextManager.Instance)
        {
            DamageTextManager.Instance.ShowDamage(this.transform, damage);
        }

        if (_enemyExplosion != null && _currentHP <= _enemyExplosion.selfDestructHPThreshold)
        {
            if (_currentState != EnemyState.SelfDestruct)
                _currentState = EnemyState.SelfDestruct;
        }
        else if (_currentHP <= 0)
            HandleDeath();
        else if (_animator != null && !_isDead)
            _animator.SetTrigger("Hurt");
    }

    private void HandleDeath()
    {
        if (_isDead) return;
        _isDead = true;

        _enemyMovement?.StopMovement();
        if (_navMeshAgent != null) _navMeshAgent.enabled = false;

        if (_animator != null)
            _animator.SetTrigger("Death");

        Collider col = GetComponent<Collider>();
        if (col != null) col.enabled = false;

        GiveRewards();
        Invoke("DestroyEnemy", 2f);
    }

    public void GiveRewards()
    {
        PlayerEXP playerExp = FindObjectOfType<PlayerEXP>();
        playerExp?.AddExperience(experienceOnDefeat);
    }

    public void DestroyEnemy()
    {
        if (hpBarTransform != null) Destroy(hpBarTransform.gameObject);
        Destroy(gameObject);
    }


    private void SetupEnemyUI()
    {
        hpBarTransform = transform.Find("HPBar(Clone)");
    
        if (hpBarTransform != null)
        {
            Canvas canvas = hpBarTransform.GetComponent<Canvas>();
            if (canvas != null) canvas.worldCamera = Camera.main;
            hpFill = hpBarTransform.Find("Background/Fill")?.GetComponent<Image>();
            hpText = hpBarTransform.Find("HP_Text")?.GetComponent<TMP_Text>();
            nameText = hpBarTransform.Find("Name_Text")?.GetComponent<TMP_Text>();
        
            UpdateUI();
        }


        if (uiSettings.hpBarPrefab == null) return;
        if (hpBarTransform == null)
        {
            hpBarTransform = Instantiate(uiSettings.hpBarPrefab, transform).transform;
            hpBarTransform.localPosition = Vector3.up * uiSettings.hpBarHeight;

            Canvas newCanvas = hpBarTransform.GetComponent<Canvas>();
            if (newCanvas != null) newCanvas.worldCamera = Camera.main;

            hpFill = hpBarTransform.Find("Background/Fill")?.GetComponent<Image>();
            hpText = hpBarTransform.Find("HP_Text")?.GetComponent<TMP_Text>();
            nameText = hpBarTransform.Find("Name_Text")?.GetComponent<TMP_Text>();
                
            if (nameText == null)
            {
                GameObject nameObj = new GameObject("Name_Text");
                nameObj.transform.SetParent(hpBarTransform, false);
                nameObj.transform.localPosition = Vector3.up * 0.4f;
                nameText = nameObj.AddComponent<TextMeshProUGUI>();
                nameText.alignment = TextAlignmentOptions.Center;
            }
                
            nameText.text = uiSettings.displayName;
            nameText.color = uiSettings.nameColor;
        
            if (uiSettings.defaultFontAsset != null)
                nameText.font = uiSettings.defaultFontAsset;
            UpdateUI();
        }
    }


    private void UpdateUI()
    {
        if (hpFill != null) hpFill.fillAmount = _currentHP / maxHP;
        if (hpText != null) hpText.text = $"{Mathf.RoundToInt((_currentHP / maxHP) * 100)}%";
        if (uiSettings.alwaysFaceCamera && cameraTransform != null && hpBarTransform != null)
            hpBarTransform.LookAt(hpBarTransform.position + cameraTransform.forward);

        // 更新状态显示文本
        if (statusText != null)
        {
            statusText.text = $"State: {_currentState.ToString()}";
        }
    }

#endregion
}
