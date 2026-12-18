using System;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Болванчик-враг: бежит к позиции камеры игрока (Camera.main)
/// и атакует игрока в ближнем бою.
/// Здоровье: 4 HP (диздок), урон наносит снаряд Искры — 2 ед.
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
public class EnemyDummy : MonoBehaviour
{
    [SerializeField, Tooltip("Скорость движения, м/с")]
    private float speed = 2.5f;

    [SerializeField, Tooltip("Дистанция остановки от игрока, м")]
    private float stoppingDistance = 1.3f;

    [Header("Зрение")]
    [SerializeField, Tooltip("Бежать к игроку только при прямой видимости")]
    private bool requireLineOfSight = true;

    [SerializeField, Tooltip("Высота 'глаз' над опорной точкой моба, м")]
    private float eyeHeight = 1.6f;

    [SerializeField, Tooltip("Дальность зрения, м")]
    private float viewDistance = 30f;

    [SerializeField, Tooltip("Слои, которые заслоняют обзор (стены, колонны)")]
    private LayerMask occlusionMask = ~0; // всё

    [Header("Здоровье")]
    [SerializeField] private int maxHealth = 4;
    [SerializeField] private float healthBarHeight = 2.2f;

    [Header("Ближняя атака")]
    [SerializeField, Min(0.1f)] private float attackRange = 1.3f;
    [SerializeField, Min(0f)] private float windup = 0.7f;
    [SerializeField, Min(0f)] private float attackCooldown = 1.6f;
    [SerializeField, Min(1)] private int attackDamage = 1;

    [Header("Прыжки при движении")]
    [SerializeField, Min(0f)] private float hopHeight;
    [SerializeField, Min(0.1f)] private float hopPeriod = 0.55f;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private Renderer body;
    private Transform hopVisual;
    private Vector3 restVisualPosition;
    private Vector3 restBodyCenter;
    private float hopPhase;
    private AudioSource landingAudio;
    private MaterialPropertyBlock attackTint;
    private MaterialPropertyBlock originalTint;
    private bool preparingAttack;
    private float attackAt;
    private float nextAttackAt;
    private NavMeshAgent agent;
    private int health;
    private HealthBarUI healthBar;

    public int Health => health;
    public int MaxHealth => maxHealth;
    public event Action Died;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        ApplySettings();
        body = GetComponentInChildren<MeshRenderer>();
        if (body != null)
        {
            restBodyCenter = transform.InverseTransformPoint(body.bounds.center);
            if (hopHeight > 0f && body.transform != transform)
            {
                hopVisual = body.transform;
                restVisualPosition = hopVisual.localPosition;
                landingAudio = GameplaySounds.CreateSlimeSource(gameObject);
            }
            originalTint = new MaterialPropertyBlock();
            attackTint = new MaterialPropertyBlock();
        }
        health = maxHealth;
        healthBar = HealthBarUI.Create(transform, new Vector3(0f, healthBarHeight, 0f), false);
        healthBar.SetHealth(health, maxHealth);
    }

    public void TakeDamage(int amount)
    {
        if (health <= 0)
            return;
        health = Mathf.Max(0, health - amount);
        Debug.Log(name + ": урон " + amount + ", HP " + health + "/" + maxHealth);
        healthBar.SetHealth(health, maxHealth);
        if (health <= 0)
        {
            GameplaySounds.PlaySlimeDeath(transform.position + Vector3.up * 0.5f);
            Died?.Invoke();
            Debug.Log(name + " уничтожен");
            Destroy(gameObject);
        }
        else
        {
            GameplaySounds.PlaySlimeHit(transform.position + Vector3.up * 0.5f);
        }
    }

    private void Update()
    {
        Camera cam = Camera.main;
        if (cam == null || !agent.isOnNavMesh || health <= 0)
            return;

        Vector3 cameraPosition = cam.transform.position;
        bool canSeePlayer = !requireLineOfSight || CanSee(cameraPosition);
        Vector3 target = cameraPosition;
        target.y = transform.position.y;
        cam.TryGetComponent(out PlayerHealth player);
        agent.stoppingDistance = player != null
            ? Mathf.Min(stoppingDistance, attackRange * 0.9f)
            : stoppingDistance;

        // Завершить начатый замах нужно даже при потере видимости.
        if (preparingAttack || canSeePlayer)
            UpdateAttack(player, target);

        agent.isStopped = preparingAttack || !canSeePlayer;
        if (!agent.isStopped)
            agent.SetDestination(target);
    }

    private void UpdateAttack(PlayerHealth player, Vector3 target)
    {
        if (preparingAttack)
        {
            if (Time.time < attackAt && player != null && player.Health > 0)
                return;

            EndWindup();
            nextAttackAt = Time.time + attackCooldown;
            if (CanHit(player, target))
                player.TakeDamage(attackDamage);
            return;
        }

        if (Time.time < nextAttackAt || !CanHit(player, target))
            return;

        preparingAttack = true;
        attackAt = Time.time + windup;
        agent.isStopped = true;
        if (body != null)
        {
            body.GetPropertyBlock(originalTint);
            body.GetPropertyBlock(attackTint);
            Material material = body.sharedMaterial;
            float opacity = material != null && material.HasProperty(BaseColorId)
                ? material.GetColor(BaseColorId).a
                : 1f;
            attackTint.SetColor(BaseColorId, new Color(1f, 0.35f, 0.05f, opacity));
            body.SetPropertyBlock(attackTint);
        }
    }

    private bool CanHit(PlayerHealth player, Vector3 target)
    {
        if (player == null || player.Health <= 0 ||
            (target - transform.position).sqrMagnitude > attackRange * attackRange)
            return false;

        Vector3 origin = hopVisual != null ? transform.TransformPoint(restBodyCenter)
            : body != null ? body.bounds.center : transform.position + Vector3.up;
        Vector3 destination = player.transform.position;
        // A ray misses colliders that contain its origin. Check from both ends
        // so an enemy partly inside a wall still cannot hit through it.
        return !HasAttackObstacle(origin, destination, player.transform)
            && !HasAttackObstacle(destination, origin, player.transform);
    }

    private bool HasAttackObstacle(Vector3 from, Vector3 to, Transform player)
    {
        Vector3 offset = to - from;
        foreach (RaycastHit hit in Physics.RaycastAll(from, offset, offset.magnitude,
                     Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            Transform obstacle = hit.collider.transform;
            if (!obstacle.IsChildOf(transform) && !player.IsChildOf(obstacle))
                return true;
        }
        return false;
    }

    private void EndWindup()
    {
        if (!preparingAttack)
            return;

        preparingAttack = false;
        if (body != null)
            body.SetPropertyBlock(originalTint);
        if (agent.isOnNavMesh)
            agent.isStopped = false;
    }

    private void OnDisable()
    {
        EndWindup();
        if (hopVisual != null)
            hopVisual.localPosition = restVisualPosition;
        hopPhase = 0f;
    }

    /// <summary>
    /// Прямая видимость: луч от "глаз" моба к камере не должен упираться
    /// в геометрию сцены. Попадание в самого игрока (его риг)
    /// помехой не считается — значит, мы его видим.
    /// </summary>
    private bool CanSee(Vector3 target)
    {
        Vector3 eye = transform.position + Vector3.up * eyeHeight;
        Vector3 toTarget = target - eye;

        if (toTarget.magnitude > viewDistance)
            return false;

        Camera cam = Camera.main;
        foreach (RaycastHit hit in Physics.RaycastAll(eye, toTarget.normalized, toTarget.magnitude,
                     occlusionMask, QueryTriggerInteraction.Ignore))
        {
            Transform obstacle = hit.collider.transform;
            if (obstacle.IsChildOf(transform) ||
                (cam != null && obstacle.IsChildOf(cam.transform.root)))
                continue;

            return false;
        }

        return true;
    }

    private void OnValidate()
    {
        if (agent == null)
            agent = GetComponent<NavMeshAgent>();
        ApplySettings();
    }

    private void ApplySettings()
    {
        agent.speed = speed;
        agent.stoppingDistance = stoppingDistance;
    }

    private void LateUpdate()
    {
        UpdateHop();
        Camera cam = Camera.main;
        if (cam != null)
        {
            Transform bar = healthBar.transform;
            bar.rotation = Quaternion.LookRotation(bar.position - cam.transform.position);
        }
    }

    private void UpdateHop()
    {
        if (hopVisual == null)
            return;

        bool moving = agent.isOnNavMesh && !agent.isStopped && agent.velocity.sqrMagnitude > 0.01f;
        const float landingPhase = 0.8f;
        if (moving || hopPhase > 0f)
        {
            float previousPhase = hopPhase;
            hopPhase += Time.deltaTime / hopPeriod;
            if (previousPhase < landingPhase && hopPhase >= landingPhase)
                GameplaySounds.PlaySlimeLanding(landingAudio);

            if (hopPhase >= 1f)
                hopPhase = moving ? Mathf.Repeat(hopPhase, 1f) : 0f;
        }

        // The last part of the cycle is grounded, giving each hop a distinct landing.
        float flight = Mathf.Clamp01(hopPhase / landingPhase);
        float height = 4f * hopHeight * flight * (1f - flight);
        hopVisual.localPosition = restVisualPosition + Vector3.up * height;
    }
}
