using UnityEngine;
using System.Collections;

public class FPSController : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float walkSpeed = 5f;
    [SerializeField] private float runSpeed = 8f;
    [SerializeField] private float jumpForce = 5f;
    [SerializeField] private float gravity = -9.81f;
    
    [Header("Look Settings")]
    [SerializeField] private float mouseSensitivity = 2f;
    [SerializeField] private float minLookAngle = -80f;
    [SerializeField] private float maxLookAngle = 80f;
    
    [Header("Attack Settings")]
    [SerializeField] private float attackDamage = 25f;
    [SerializeField] private float attackCooldown = 0.5f;
    [SerializeField] private float projectileSpeed = 20f;
    [SerializeField] private float projectileLifetime = 2f;
    
    [Header("Projectile Settings")]
    [SerializeField] private GameObject projectilePrefab;
    [SerializeField] private Transform projectileSpawnPoint;
    [SerializeField] private Color projectileColor = Color.blue;
    [SerializeField] private GameObject attackEffect;
    
    [Header("Audio Settings")]
    [SerializeField] private AudioClip attackSound;
    [SerializeField] private AudioClip hitSound;
    
    [Header("Components")]
    [SerializeField] private Transform cameraHolder;
    [SerializeField] private CharacterController controller;
    [SerializeField] private Camera playerCamera;
    
    private Vector3 velocity;
    private float xRotation = 0f;
    private float currentSpeed;
    private bool isGrounded;
    private bool canAttack = true;
    private AudioSource audioSource;

    void Start()
    {
        if (controller == null)
            controller = GetComponent<CharacterController>();
            
        if (playerCamera == null && cameraHolder != null)
            playerCamera = cameraHolder.GetComponent<Camera>();
            
        // Создаем точку спавна снарядов если не назначена
        if (projectileSpawnPoint == null)
        {
            GameObject spawnPoint = new GameObject("ProjectileSpawnPoint");
            spawnPoint.transform.parent = cameraHolder;
            spawnPoint.transform.localPosition = new Vector3(0, 0, 0.5f);
            projectileSpawnPoint = spawnPoint.transform;
        }
        
        // Добавляем AudioSource
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.spatialBlend = 0f; // 2D звук
        }
        
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        HandleLook();
        HandleMovement();
        HandleJump();
        HandleAttack();
    }

    void HandleLook()
    {
        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;
        
        xRotation -= mouseY;
        xRotation = Mathf.Clamp(xRotation, minLookAngle, maxLookAngle);
        
        cameraHolder.localRotation = Quaternion.Euler(xRotation, 0f, 0f);
        transform.Rotate(Vector3.up * mouseX);
    }

    void HandleMovement()
    {
        isGrounded = controller.isGrounded;
        
        if (isGrounded && velocity.y < 0)
        {
            velocity.y = -2f;
        }
        
        float x = Input.GetAxis("Horizontal");
        float z = Input.GetAxis("Vertical");
        
        Vector3 move = transform.right * x + transform.forward * z;
        
        // Бег
        currentSpeed = Input.GetKey(KeyCode.LeftShift) ? runSpeed : walkSpeed;
        
        controller.Move(move * currentSpeed * Time.deltaTime);
        
        // Гравитация
        velocity.y += gravity * Time.deltaTime;
        controller.Move(velocity * Time.deltaTime);
    }

    void HandleJump()
    {
        if (Input.GetButtonDown("Jump") && isGrounded)
        {
            velocity.y = Mathf.Sqrt(jumpForce * -2f * gravity);
        }
    }
    
    void HandleAttack()
    {
        if (Input.GetMouseButtonDown(0) && canAttack) // ЛКМ
        {
            Attack();
        }
    }
    
    void Attack()
    {
        canAttack = false;
        
        // Звук атаки
        if (attackSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(attackSound);
        }
        
        // Эффект атаки (вспышка на оружии)
        if (attackEffect != null && projectileSpawnPoint != null)
        {
            GameObject effect = Instantiate(attackEffect, projectileSpawnPoint.position, projectileSpawnPoint.rotation);
            Destroy(effect, 1f);
        }
        
        // Создаем снаряд
        LaunchProjectile();
        
        // Запускаем перезарядку
        Invoke("ResetAttack", attackCooldown);
    }
    
    void ResetAttack()
    {
        canAttack = true;
    }
    
    void LaunchProjectile()
    {
        Vector3 spawnPosition = projectileSpawnPoint != null ? 
            projectileSpawnPoint.position : cameraHolder.position + cameraHolder.forward * 0.5f;
        
        Quaternion spawnRotation = projectileSpawnPoint != null ? 
            projectileSpawnPoint.rotation : cameraHolder.rotation;
        
        // Создаем куб-снаряд
        GameObject projectile = GameObject.CreatePrimitive(PrimitiveType.Cube);
        projectile.name = "PlayerProjectile";
        projectile.transform.position = spawnPosition;
        projectile.transform.rotation = spawnRotation;
        projectile.transform.localScale = new Vector3(0.2f, 0.2f, 0.2f);
        
        // Удаляем стандартный коллайдер и добавляем свой
        Destroy(projectile.GetComponent<BoxCollider>());
        BoxCollider collider = projectile.AddComponent<BoxCollider>();
        collider.isTrigger = true; // Делаем триггером для лучшего обнаружения
        
        // Настраиваем внешний вид
        Renderer renderer = projectile.GetComponent<Renderer>();
        Material mat = new Material(Shader.Find("Standard"));
        mat.color = projectileColor;
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", projectileColor * 0.5f);
        renderer.material = mat;
        
        // Добавляем свечение
        Light light = projectile.AddComponent<Light>();
        light.color = projectileColor;
        light.intensity = 2f;
        light.range = 3f;
        
        // Добавляем физику
        Rigidbody rb = projectile.AddComponent<Rigidbody>();
        rb.useGravity = false; // Отключаем гравитацию для прямого полета
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous; // Для точного обнаружения
        
        // Запускаем снаряд
        rb.linearVelocity = projectile.transform.forward * projectileSpeed;
        
        // Добавляем скрипт снаряда
        ProjectileScript projScript = projectile.AddComponent<ProjectileScript>();
        projScript.damage = attackDamage;
        projScript.lifetime = projectileLifetime;
        projScript.hitSound = hitSound;
        
        // Уничтожаем через время
        Destroy(projectile, projectileLifetime);
    }
}

// Скрипт для снаряда - должен быть в том же файле или отдельном
public class ProjectileScript : MonoBehaviour
{
    public float damage = 25f;
    public float lifetime = 2f;
    public AudioClip hitSound;
    
    private bool hasHit = false;
    
    void Start()
    {
        // Автоматическое уничтожение через время
        Destroy(gameObject, lifetime);
    }
    
    void OnTriggerEnter(Collider other)
    {
        if (hasHit) return;
        if (other.CompareTag("Player")) return; // Игнорируем столкновения с самим игроком
        
        hasHit = true;
        
        // Наносим урон врагу
        EnemyHealth enemyHealth = other.GetComponent<EnemyHealth>();
        if (enemyHealth != null)
        {
            enemyHealth.TakeDamage(damage);
            Debug.Log($"Нанесено {damage} урона врагу!");
        }
        
        // Звук попадания
        if (hitSound != null)
        {
            AudioSource.PlayClipAtPoint(hitSound, transform.position, 0.5f);
        }
        
        // Визуальный эффект попадания
        StartCoroutine(HitEffect());
        
        // Отключаем физику и коллайдер
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.isKinematic = true;
        }
        
        Collider collider = GetComponent<Collider>();
        if (collider != null) collider.enabled = false;
        
        // Отключаем свечение
        Light light = GetComponent<Light>();
        if (light != null) light.enabled = false;
        
        // Уничтожаем через короткое время
        Destroy(gameObject, 0.2f);
    }
    
    IEnumerator HitEffect()
    {
        // Меняем цвет на красный при попадании
        Renderer renderer = GetComponent<Renderer>();
        if (renderer != null)
        {
            Material mat = renderer.material;
            Color originalColor = mat.color;
            mat.color = Color.red;
            
            // Мигаем
            yield return new WaitForSeconds(0.05f);
            mat.color = originalColor;
            yield return new WaitForSeconds(0.05f);
            mat.color = Color.red;
        }
    }
}