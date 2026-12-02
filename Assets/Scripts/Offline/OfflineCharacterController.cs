//
// Offline-only character foundation for the Shadowgun DeadZone offline prototype.
// This component intentionally has no uLink, NetworkView, RPC, Client, or Server dependency.
// Attach only to a character prefab after its legacy network-driven components are removed
// or disabled in a Unity Editor validation pass.
//
using UnityEngine;
using System.Collections.Generic;

public class OfflineCharacterController : MonoBehaviour
{
    private static readonly List<OfflineCharacterController> ActiveCharacters = new List<OfflineCharacterController>();
    public enum ControlMode { Player, Bot }

    [Header("Control")]
    public ControlMode Mode = ControlMode.Bot;
    public int TeamId = 0;
    public Transform AimOrigin;
    public Transform Muzzle;
    public float MoveSpeed = 4.0f;
    public float TurnSpeed = 540.0f;
    public float Gravity = 20.0f;

    [Header("Combat")]
    public float MaxHealth = 100.0f;
    public float DamagePerShot = 20.0f;
    public float WeaponRange = 80.0f;
    public float FireInterval = 0.25f;
    public int MagazineSize = 30;
    public int ReserveAmmo = 90;

    [Header("Animation (optional legacy Animation component)")]
    public string IdleAnimation = "Idle";
    public string MoveAnimation = "Run";
    public string FireAnimation = "Fire";
    public string ReloadAnimation = "Reload";
    public string DeathAnimation = "Death";

    private CharacterController characterController;
    private NavMeshAgent navAgent;
    private Animation legacyAnimation;
    private Vector3 verticalVelocity;
    private Vector3 moveInput;
    private float nextFireTime;
    private float health;
    private int magazineAmmo;
    private bool isDead;
    private bool isReloading;
    private OfflineCharacterController currentTarget;

    public bool IsDead { get { return isDead; } }
    public float Health { get { return health; } }
    public int MagazineAmmo { get { return magazineAmmo; } }
    public int ReserveAmmoCount { get { return ReserveAmmo; } }
    public OfflineCharacterController Target { get { return currentTarget; } }

    void OnEnable()
    {
        if (!ActiveCharacters.Contains(this))
            ActiveCharacters.Add(this);
    }

    void OnDisable()
    {
        ActiveCharacters.Remove(this);
    }

    void Awake()
    {
        characterController = GetComponent<CharacterController>();
        if (characterController == null)
            characterController = gameObject.AddComponent<CharacterController>();

        navAgent = GetComponent<NavMeshAgent>();
        legacyAnimation = GetComponent<Animation>();

        health = MaxHealth;
        magazineAmmo = MagazineSize;

        if (navAgent != null)
            navAgent.enabled = (Mode == ControlMode.Bot);
    }

    void Update()
    {
        if (isDead)
            return;

        if (Mode == ControlMode.Player)
            UpdatePlayer();
        else
            UpdateBotMovement();

        UpdateAnimation();
    }

    void UpdatePlayer()
    {
        float horizontal = Input.GetAxis("Horizontal");
        float vertical = Input.GetAxis("Vertical");
        Vector3 forward = Camera.main != null ? Camera.main.transform.forward : transform.forward;
        Vector3 right = Camera.main != null ? Camera.main.transform.right : transform.right;
        forward.y = 0.0f;
        right.y = 0.0f;
        forward.Normalize();
        right.Normalize();

        moveInput = forward * vertical + right * horizontal;
        if (moveInput.sqrMagnitude > 1.0f)
            moveInput.Normalize();

        if (moveInput.sqrMagnitude > 0.01f)
        {
            Quaternion wanted = Quaternion.LookRotation(moveInput);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, wanted, TurnSpeed * Time.deltaTime);
        }

        if (Input.GetButtonDown("Fire1"))
            FireAt(GetPlayerAimPoint());

        if (Input.GetKeyDown(KeyCode.R))
            Reload();
    }

    Vector3 GetPlayerAimPoint()
    {
        Camera cam = Camera.main;
        if (cam == null)
            return transform.position + transform.forward * WeaponRange;

        Ray ray = cam.ScreenPointToRay(new Vector3(Screen.width * 0.5f, Screen.height * 0.5f, 0.0f));
        RaycastHit hit;
        if (Physics.Raycast(ray, out hit, WeaponRange))
            return hit.point;

        return ray.origin + ray.direction * WeaponRange;
    }

    void UpdateBotMovement()
    {
        if (currentTarget == null || currentTarget.IsDead)
            currentTarget = FindNearestEnemy();

        if (currentTarget == null)
        {
            moveInput = Vector3.zero;
            return;
        }

        Vector3 toTarget = currentTarget.transform.position - transform.position;
        toTarget.y = 0.0f;
        float distance = toTarget.magnitude;

        if (toTarget.sqrMagnitude > 0.01f)
        {
            Quaternion wanted = Quaternion.LookRotation(toTarget.normalized);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, wanted, TurnSpeed * Time.deltaTime);
        }

        if (distance > 12.0f)
        {
            moveInput = toTarget.normalized;
            if (navAgent != null && navAgent.enabled)
                navAgent.SetDestination(currentTarget.transform.position);
            else
                MoveWithCharacterController(toTarget.normalized * MoveSpeed);
        }
        else
        {
            if (navAgent != null && navAgent.enabled)
                navAgent.ResetPath();

            moveInput = Vector3.zero;
            if (Time.time >= nextFireTime)
                FireAt(currentTarget.GetAimPosition());
        }
    }

    OfflineCharacterController FindNearestEnemy()
    {
        OfflineCharacterController best = null;
        float bestDistance = float.MaxValue;
        for (int i = 0; i < ActiveCharacters.Count; i++)
        {
            OfflineCharacterController candidate = ActiveCharacters[i];
            if (candidate == null || candidate == this || candidate.isDead || candidate.TeamId == TeamId)
                continue;

            float distance = (candidate.transform.position - transform.position).sqrMagnitude;
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = candidate;
            }
        }
        return best;
    }

    void MoveWithCharacterController(Vector3 direction)
    {
        Vector3 motion = direction * MoveSpeed;
        if (characterController != null && characterController.enabled)
        {
            if (characterController.isGrounded)
                verticalVelocity.y = -1.0f;
            else
                verticalVelocity.y -= Gravity * Time.deltaTime;

            characterController.Move((motion + verticalVelocity) * Time.deltaTime);
        }
    }

    void FixedUpdate()
    {
        if (isDead || Mode != ControlMode.Player)
            return;

        MoveWithCharacterController(moveInput);
    }

    public void SetTarget(OfflineCharacterController target)
    {
        currentTarget = target;
    }

    public void SetMoveInput(Vector3 direction)
    {
        if (Mode != ControlMode.Player || isDead)
            return;

        moveInput = Vector3.ClampMagnitude(direction, 1.0f);
    }

    public Vector3 GetAimPosition()
    {
        if (AimOrigin != null)
            return AimOrigin.position;

        return transform.position + Vector3.up * 1.5f;
    }

    public void FireAt(Vector3 worldPoint)
    {
        if (isDead || isReloading || Time.time < nextFireTime)
            return;

        if (magazineAmmo <= 0)
        {
            Reload();
            return;
        }

        nextFireTime = Time.time + FireInterval;
        magazineAmmo--;

        Vector3 origin = Muzzle != null ? Muzzle.position : GetAimPosition();
        Vector3 direction = (worldPoint - origin).normalized;
        if (direction.sqrMagnitude < 0.001f)
            direction = transform.forward;

        RaycastHit hit;
        if (Physics.Raycast(origin, direction, out hit, WeaponRange))
        {
            OfflineCharacterController victim = hit.collider.GetComponentInParent<OfflineCharacterController>();
            if (victim != null && victim != this)
                victim.ApplyDamage(DamagePerShot, this);
        }

        PlayAnimation(FireAnimation);
    }

    public void Reload()
    {
        if (isDead || isReloading || magazineAmmo >= MagazineSize || ReserveAmmo <= 0)
            return;

        isReloading = true;
        PlayAnimation(ReloadAnimation);
        int needed = MagazineSize - magazineAmmo;
        int loaded = Mathf.Min(needed, ReserveAmmo);
        magazineAmmo += loaded;
        ReserveAmmo -= loaded;
        isReloading = false;
    }

    public void ApplyDamage(float amount, OfflineCharacterController attacker)
    {
        if (isDead || amount <= 0.0f)
            return;
        if (attacker != null && attacker.TeamId == TeamId)
            return;

        health = Mathf.Max(0.0f, health - amount);
        if (health <= 0.0f)
            Die(attacker);
    }

    void Die(OfflineCharacterController killer)
    {
        if (isDead)
            return;

        isDead = true;
        moveInput = Vector3.zero;

        if (navAgent != null && navAgent.enabled)
            navAgent.enabled = false;
        if (characterController != null)
            characterController.enabled = false;

        PlayAnimation(DeathAnimation);
        SendMessage("OnOfflineCharacterDied", killer, SendMessageOptions.DontRequireReceiver);
    }

    public void RespawnAt(Transform spawn)
    {
        if (spawn == null)
            return;

        if (characterController != null)
            characterController.enabled = false;

        transform.position = spawn.position;
        transform.rotation = spawn.rotation;

        if (characterController != null)
            characterController.enabled = true;

        if (navAgent != null)
        {
            navAgent.enabled = (Mode == ControlMode.Bot);
            if (navAgent.enabled)
                navAgent.Warp(spawn.position);
        }

        health = MaxHealth;
        magazineAmmo = MagazineSize;
        isReloading = false;
        isDead = false;
        verticalVelocity = Vector3.zero;
        moveInput = Vector3.zero;
    }

    void UpdateAnimation()
    {
        if (legacyAnimation == null || isDead)
            return;

        bool moving = moveInput.sqrMagnitude > 0.05f;
        string clip = moving ? MoveAnimation : IdleAnimation;
        if (!string.IsNullOrEmpty(clip) && legacyAnimation[clip] != null && !legacyAnimation.IsPlaying(clip))
            legacyAnimation.CrossFade(clip, 0.15f);
    }

    void PlayAnimation(string clip)
    {
        if (legacyAnimation != null && !string.IsNullOrEmpty(clip) && legacyAnimation[clip] != null)
            legacyAnimation.CrossFade(clip, 0.05f);
    }
}
