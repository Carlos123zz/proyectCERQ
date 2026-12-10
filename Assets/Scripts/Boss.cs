using UnityEngine;

using System.Collections;

using System.Collections.Generic;

public enum BossState { Idle, Chasing, Attacking, Stun, Damaged, Dead }

public class Boss : MonoBehaviour

{

    [Header("Aparición de enemigos por vida")]

    [SerializeField] private GameObject enemyPrefab;

    [SerializeField] private Transform[] spawnPoints;

    [SerializeField] private int enemiesPerPhase = 2;

    [SerializeField] private float spawnAnimDuration = 0.35f;

    [SerializeField] private string spawnSoundName;

    [SerializeField] private float minEnemySpacing = 2.0f;

    [SerializeField]

    private BossData bossData;

    [SerializeField]

    private Animator characterAnimator;

    private BossState currentState;

    public BossState CurrentState => currentState;

    private AgentFollow agentFollow;

    private Transform player;

    private PlayerCollision playerCollision;

    private Health health;

    private HashSet<int> usedSpawnIndices = new HashSet<int>();

    private void Awake()

    {

        agentFollow = GetComponent<AgentFollow>();

        health = GetComponent<Health>();

        health.SetMaxHealth(bossData.maxHealth);

        currentState = BossState.Idle;

    }

    private void Start()

    {

        health.Initialize();

        SoundManager.instance.Play(bossData.appearSound);

    }

    public void SetTarget(Transform target)

    {

        if (player != null) return;

        player = target;

        agentFollow.SetTarget(target);

        currentState = BossState.Chasing;

        playerCollision = player.GetComponent<PlayerCollision>();

    }

    public void RemoveTarget()

    {

        StopAllCoroutines();

        player = null;

        agentFollow.Stop();

        agentFollow.SetTarget(null);

        currentState = BossState.Idle;

        characterAnimator.CrossFade("Idle", 0.1f);

    }

    private void Update()

    {

        if (currentState == BossState.Chasing)

        {

            CheckPlayerDistance();

        }

        if (currentState == BossState.Attacking)

        {

            transform.LookAt(new Vector3(player.position.x, transform.position.y, transform.position.z));

        }

    }

    public bool IsPlayerInRange(float range)

    {

        return Vector3.Distance(transform.position, player.position) <= range;

    }

    private void CheckPlayerDistance()

    {

        if (IsPlayerInRange(bossData.attackRange))

        {

            agentFollow.Stop();

            currentState = BossState.Attacking;

            StartCoroutine(Attack());

        }

    }

    private IEnumerator Attack()

    {

        SoundManager.instance.Play(bossData.attackSound);

        characterAnimator.CrossFade("Attack", 0.1f);

        yield return new WaitForSeconds(bossData.attackTime);

        if (IsPlayerInRange(bossData.damageRange))

        {

            PoolManager.Instance.GetObject(bossData.attackParticle, transform.position);

            playerCollision.TryHitPlayer();

        }

        yield return characterAnimator.WaitForCurrentAnimation();

        if (bossData.CanBeStunned)

        {

            StartCoroutine(Stun());

        }

        else

        {

            SetChase();

        }

    }

    private IEnumerator Stun()

    {

        PoolManager.Instance.GetObject(bossData.stunParticles, transform.position);

        SoundManager.instance.Play(bossData.stunSound);

        currentState = BossState.Stun;

        characterAnimator.CrossFade("Stun", 0.1f);

        yield return new WaitForSeconds(bossData.stunTime);

        SetChase();

    }

    public void OnDamage()

    {

        StopAllCoroutines();

        StartCoroutine(Damaged());

    }

    private IEnumerator Damaged()

    {

        PoolManager.Instance.GetObject(bossData.hitParticles, transform.position);

        SoundManager.instance.Play(bossData.damageSound);

        currentState = BossState.Damaged;

        characterAnimator.CrossFade("Hit", 0.1f);

        yield return characterAnimator.WaitForCurrentAnimation();

        SetChase();

    }

    private void SetChase()

    {

        currentState = BossState.Chasing;

        agentFollow.SetTarget(player);

    }

    public void Die()

    {

        PoolManager.Instance.GetObject(bossData.deathParticles, transform.position);

        StopAllCoroutines();

        currentState = BossState.Dead;

        characterAnimator.CrossFade("Die", 0.1f);

        SoundManager.instance.Play(bossData.deathSound);

    }

    public void SpawnPhaseEnemies()

    {

        if (!string.IsNullOrEmpty(spawnSoundName) && SoundManager.instance != null)

        {

            SoundManager.instance.Play(spawnSoundName);

        }

        if (enemyPrefab == null || spawnPoints == null || spawnPoints.Length == 0)

            return;

        int spawnedCount = 0;

        int safetyAttempts = 0;

        int maxAttempts = spawnPoints.Length * 4;

        while (spawnedCount < enemiesPerPhase && safetyAttempts < maxAttempts)

        {

            safetyAttempts++;

            if (usedSpawnIndices.Count >= spawnPoints.Length)

            {

                usedSpawnIndices.Clear();

            }

            int index = Random.Range(0, spawnPoints.Length);

            if (usedSpawnIndices.Contains(index) || spawnPoints[index] == null)

                continue;

            Vector3 candidatePos = spawnPoints[index].position;

            if (IsPositionOccupied(candidatePos, minEnemySpacing))

                continue;

            usedSpawnIndices.Add(index);

            GameObject enemy = Instantiate(enemyPrefab, candidatePos, spawnPoints[index].rotation);

            var agent = enemy.GetComponent<UnityEngine.AI.NavMeshAgent>();

            if (agent != null)

            {

                agent.Warp(candidatePos);

            }

            StartCoroutine(AnimateEnemySpawn(enemy.transform, spawnAnimDuration));

            spawnedCount++;

        }

    }

    private bool IsPositionOccupied(Vector3 position, float radius)

    {

        Collider[] hits = Physics.OverlapSphere(position, radius);

        for (int i = 0; i < hits.Length; i++)

        {

            if (hits[i].CompareTag("Boss"))

                continue;

            if (hits[i].CompareTag("Enemy"))

            {

                return true;

            }

        }

        return false;

    }

    private IEnumerator AnimateEnemySpawn(Transform enemyTransform, float duration)

    {

        if (enemyTransform == null) yield break;

        Vector3 targetScale = enemyTransform.localScale;

        enemyTransform.localScale = Vector3.zero;

        float time = 0f;

        while (time < duration && enemyTransform != null)

        {

            time += Time.deltaTime;

            float t = Mathf.Clamp01(time / duration);

            float eased = Mathf.SmoothStep(0f, 1f, t);

            enemyTransform.localScale = Vector3.LerpUnclamped(Vector3.zero, targetScale, eased);

            yield return null;

        }

        if (enemyTransform != null)

        {

            enemyTransform.localScale = targetScale;

        }

    }

}
 