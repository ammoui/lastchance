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

    [Header("Здоровье")]
    [SerializeField] private int maxHealth = 4;
    [SerializeField] private float healthBarHeight = 2.2f;

    [Header("Ближняя атака")]
    [SerializeField, Min(0.1f)] private float attackRange = 1.3f;
    [SerializeField, Min(0f)] private float windup = 0.7f;
    [SerializeField, Min(0f)] private float attackCooldown = 1.6f;
    [SerializeField, Min(1)] private int attackDamage = 1;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private Renderer body;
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
            Died?.Invoke();
            Debug.Log(name + " уничтожен");
            Destroy(gameObject);
        }
    }

    private void Update()
    {
        Camera cam = Camera.main;
        if (cam == null)
            return;

        // Позицию игрока берём с камеры, а не с корня рига:
        // при движении головы риг остаётся на месте.
        Vector3 target = cam.transform.position;
        target.y = transform.position.y; // цель на уровне пола, а не на высоте головы

        if (!agent.isOnNavMesh || health <= 0)
            return;

        cam.TryGetComponent(out PlayerHealth player);
        agent.stoppingDistance = player != null
            ? Mathf.Min(stoppingDistance, attackRange * 0.9f)
            : stoppingDistance;
        UpdateAttack(player, target);
        if (!preparingAttack)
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
            attackTint.SetColor(BaseColorId, new Color(1f, 0.35f, 0.05f));
            body.SetPropertyBlock(attackTint);
        }
    }

    private bool CanHit(PlayerHealth player, Vector3 target)
    {
        if (player == null || player.Health <= 0 ||
            (target - transform.position).sqrMagnitude > attackRange * attackRange)
            return false;

        Vector3 origin = body != null ? body.bounds.center : transform.position + Vector3.up;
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
        Camera cam = Camera.main;
        if (cam != null)
        {
            Transform bar = healthBar.transform;
            bar.rotation = Quaternion.LookRotation(bar.position - cam.transform.position);
        }
    }
}