using UnityEngine;

public class AggressiveEnemy : MonoBehaviour
{
    [Header("Настройки цели")]
    public Transform player; // Цель (игрок)
    public string playerTag = "Player"; // Тег игрока
    
    [Header("Настройки движения")]
    public float moveSpeed = 3f; // Скорость движения
    public float rotationSpeed = 5f; // Скорость поворота
    public float stoppingDistance = 1.5f; // Дистанция остановки
    
    [Header("Настройки атаки")]
    public float attackDamage = 10f; // Урон за атаку
    public float attackRange = 2f; // Дистанция атаки
    public float attackCooldown = 2f; // Перезарядка атаки
    public float attackPushForce = 5f; // Сила отталкивания при атаке
    
    [Header("Визуальные эффекты")]
    public Color normalColor = Color.red; // Обычный цвет куба
    public Color attackColor = Color.white; // Цвет при атаке
    public GameObject attackEffect; // Эффект атаки (опционально)
    
    [Header("Настройки обнаружения")]
    public float detectionRange = 10f; // Дальность обнаружения игрока
    
    // Приватные переменные
    private Renderer cubeRenderer;
    private Material cubeMaterial;
    private Color originalColor;
    private bool canAttack = true;
    private bool isPlayerInRange = false;
    
    void Start()
    {
        // Находим игрока если он не назначен
        if (player == null)
        {
            FindPlayer();
        }
        
        // Получаем рендерер куба
        cubeRenderer = GetComponent<Renderer>();
        if (cubeRenderer != null)
        {
            cubeMaterial = cubeRenderer.material;
            originalColor = cubeMaterial.color;
            cubeMaterial.color = normalColor;
        }
        
        // Если рендерера нет, добавляем его
        if (cubeRenderer == null)
        {
            cubeRenderer = gameObject.AddComponent<MeshRenderer>();
            cubeMaterial = new Material(Shader.Find("Standard"));
            cubeRenderer.material = cubeMaterial;
            cubeMaterial.color = normalColor;
        }
        
        // Добавляем коллайдер если его нет
        if (GetComponent<Collider>() == null)
        {
            gameObject.AddComponent<BoxCollider>();
        }
    }
    
    void Update()
    {
        // Если игрок не назначен, пытаемся найти его
        if (player == null)
        {
            FindPlayer();
            if (player == null) return; // Игрок не найден
        }
        
        // Проверяем дистанцию до игрока
        float distanceToPlayer = Vector3.Distance(transform.position, player.position);
        isPlayerInRange = distanceToPlayer <= detectionRange;
        
        // Если игрок в зоне обнаружения
        if (isPlayerInRange)
        {
            // Всегда поворачиваемся к игроку
            LookAtPlayer();
            
            // Если игрок не в зоне атаки - идем к нему
            if (distanceToPlayer > attackRange)
            {
                MoveToPlayer();
            }
            // Если игрок в зоне атаки - атакуем
            else if (canAttack)
            {
                AttackPlayer();
            }
        }
    }
    
    void FindPlayer()
    {
        GameObject playerObject = GameObject.FindGameObjectWithTag(playerTag);
        if (playerObject != null)
        {
            player = playerObject.transform;
            Debug.Log("Игрок найден: " + player.name);
        }
    }
    
    void LookAtPlayer()
    {
        // Направление к игроку (игнорируем разницу по высоте)
        Vector3 direction = player.position - transform.position;
        direction.y = 0; // Не наклоняем куб вверх/вниз
        
        // Если направление не нулевое - поворачиваемся
        if (direction != Vector3.zero)
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(
                transform.rotation, 
                targetRotation, 
                rotationSpeed * Time.deltaTime
            );
        }
    }
    
    void MoveToPlayer()
    {
        // Двигаемся вперед (куб уже смотрит на игрока)
        transform.position += transform.forward * moveSpeed * Time.deltaTime;
        
        // Простая проверка, чтобы не проваливаться под землю
        RaycastHit hit;
        if (Physics.Raycast(transform.position + Vector3.up * 0.5f, Vector3.down, out hit, 2f))
        {
            // Можно добавить коррекцию высоты если нужно
        }
    }
    
    void AttackPlayer()
    {
        // Начинаем атаку
        canAttack = false;
        
        // Визуальный эффект атаки
        StartCoroutine(AttackVisualEffect());
        
        // Наносим урон игроку
        HeroHealthSystem playerHealth = player.GetComponent<HeroHealthSystem>();
        if (playerHealth != null)
        {
            playerHealth.TakeDamage(attackDamage);
            Debug.Log($"Куб нанес {attackDamage} урона игроку!");
        }
        
        // Эффект атаки (частицы и т.д.)
        if (attackEffect != null)
        {
            Instantiate(attackEffect, transform.position + transform.forward * 1f, Quaternion.identity);
        }
        
        // Легкое отталкивание игрока
        if (player.GetComponent<Rigidbody>() != null)
        {
            Vector3 pushDirection = (player.position - transform.position).normalized;
            player.GetComponent<Rigidbody>().AddForce(pushDirection * attackPushForce, ForceMode.Impulse);
        }
        
        // Перезарядка атаки
        Invoke("ResetAttack", attackCooldown);
    }
    
    System.Collections.IEnumerator AttackVisualEffect()
    {
        // Меняем цвет на время атаки
        if (cubeMaterial != null)
        {
            cubeMaterial.color = attackColor;
            yield return new WaitForSeconds(0.2f);
            cubeMaterial.color = normalColor;
        }
    }
    
    void ResetAttack()
    {
        canAttack = true;
    }
    
    // Автоматическая атака при столкновении с игроком
    void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag(playerTag))
        {
            // Дополнительный урон при прямом столкновении
            HeroHealthSystem playerHealth = collision.gameObject.GetComponent<HeroHealthSystem>();
            if (playerHealth != null)
            {
                playerHealth.TakeDamage(attackDamage * 0.5f);
            }
        }
    }
    
    // Визуализация в редакторе
    void OnDrawGizmosSelected()
    {
        // Зона обнаружения (желтая)
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);
        
        // Зона атаки (красная)
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
        
        // Направление взгляда (синяя линия)
        Gizmos.color = Color.blue;
        Gizmos.DrawRay(transform.position, transform.forward * 2);
    }
}