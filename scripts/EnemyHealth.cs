using UnityEngine;
using System.Collections;

public class EnemyHealth : MonoBehaviour
{
    [Header("Настройки здоровья")]
    public float maxHealth = 50f;
    public float currentHealth { get; private set; }
    
    [Header("Визуальные эффекты")]
    public Color damageColor = Color.white;
    public float flashDuration = 0.1f;
    public GameObject deathEffect;
    public AudioClip damageSound;
    public AudioClip deathSound;
    
    [Header("Дроп лута (опционально)")]
    public GameObject[] lootItems;
    public float lootDropChance = 0.3f; // 30% шанс
    
    [Header("Настройки агрессии")]
    public bool becomeAggressiveOnDamage = true; // Становиться агрессивным при получении урона
    
    private Renderer enemyRenderer;
    private Material originalMaterial;
    private Color originalColor;
    private AudioSource audioSource;
    private bool isDead = false;
    
    void Start()
    {
        currentHealth = maxHealth;
        
        // Получаем компоненты
        enemyRenderer = GetComponentInChildren<Renderer>();
        if (enemyRenderer != null)
        {
            originalMaterial = enemyRenderer.material;
            originalColor = enemyRenderer.material.color;
        }
        
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }
    }
    
    public void TakeDamage(float damage)
    {
        if (isDead) return;
        
        currentHealth -= damage;
        
        // Визуальный эффект получения урона
        StartCoroutine(DamageFlash());
        
        // Звук получения урона
        if (damageSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(damageSound);
        }
        
        // Если нужно, делаем врага агрессивным
        if (becomeAggressiveOnDamage)
        {
            MakeEnemyAggressive();
        }
        
        // Проверяем смерть
        if (currentHealth <= 0)
        {
            currentHealth = 0;
            Die();
        }
    }
    
    public void Heal(float amount)
    {
        if (isDead) return;
        
        currentHealth += amount;
        currentHealth = Mathf.Min(currentHealth, maxHealth);
    }
    
    void MakeEnemyAggressive()
    {
        // Пытаемся найти компонент поведения врага и активировать агрессию
        MonoBehaviour[] enemyBehaviors = GetComponents<MonoBehaviour>();
        
        foreach (var behavior in enemyBehaviors)
        {
            // Проверяем, есть ли у компонента метод ActivateAggression
            var method = behavior.GetType().GetMethod("ActivateAggression");
            if (method != null)
            {
                method.Invoke(behavior, null);
                break;
            }
            
            // Или метод SetTarget
            var setTargetMethod = behavior.GetType().GetMethod("SetTarget");
            if (setTargetMethod != null)
            {
                // Находим игрока
                GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
                if (playerObj != null)
                {
                    setTargetMethod.Invoke(behavior, new object[] { playerObj.transform });
                }
                break;
            }
        }
    }
    
    void Die()
    {
        if (isDead) return;
        
        isDead = true;
        
        // Звук смерти
        if (deathSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(deathSound);
        }
        
        // Эффект смерти
        if (deathEffect != null)
        {
            Instantiate(deathEffect, transform.position, Quaternion.identity);
        }
        
        // Выпадение лута
        DropLoot();
        
        // Отключаем все компоненты врага
        DisableEnemyComponents();
        
        // Отключаем рендерер
        if (enemyRenderer != null)
        {
            enemyRenderer.enabled = false;
        }
        
        // Отключаем коллайдеры
        Collider[] colliders = GetComponents<Collider>();
        foreach (Collider collider in colliders)
        {
            collider.enabled = false;
        }
        
        // Уничтожаем объект через время
        Destroy(gameObject, 1f);
    }
    
    IEnumerator DamageFlash()
    {
        if (enemyRenderer != null)
        {
            // Сохраняем оригинальный материал
            Material originalMat = enemyRenderer.material;
            
            // Создаем временный материал для мигания
            Material flashMaterial = new Material(originalMat);
            flashMaterial.color = damageColor;
            
            // Применяем материал мигания
            enemyRenderer.material = flashMaterial;
            
            // Ждем
            yield return new WaitForSeconds(flashDuration);
            
            // Возвращаем оригинальный материал если враг не умер
            if (!isDead)
            {
                enemyRenderer.material = originalMat;
            }
        }
    }
    
    void DropLoot()
    {
        if (lootItems.Length == 0) return;
        
        // Проверяем шанс выпадения
        if (Random.value <= lootDropChance)
        {
            // Выбираем случайный предмет
            int lootIndex = Random.Range(0, lootItems.Length);
            GameObject loot = lootItems[lootIndex];
            
            if (loot != null)
            {
                // Создаем лут с небольшим разбросом
                Vector3 dropPosition = transform.position + Vector3.up * 0.5f;
                dropPosition += Random.insideUnitSphere * 0.5f;
                dropPosition.y = transform.position.y + 0.5f;
                
                Instantiate(loot, dropPosition, Quaternion.identity);
            }
        }
    }
    
    void DisableEnemyComponents()
    {
        // Отключаем все скрипты врага кроме этого
        MonoBehaviour[] scripts = GetComponents<MonoBehaviour>();
        foreach (var script in scripts)
        {
            if (script != this && script.enabled)
            {
                script.enabled = false;
            }
        }
        
        // Отключаем Rigidbody если есть
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = true;
            rb.linearVelocity = Vector3.zero;
        }
    }
    
    // Методы для получения информации о здоровье
    public float GetHealthPercentage()
    {
        return currentHealth / maxHealth;
    }
    
    public bool IsDead()
    {
        return isDead;
    }
    
    // Визуализация здоровья в редакторе
    void OnDrawGizmosSelected()
    {
        if (Application.isPlaying && !isDead)
        {
            // Рисуем индикатор здоровья над врагом
            Vector3 position = transform.position + Vector3.up * 2f;
            float healthPercent = GetHealthPercentage();
            
            // Фон
            Gizmos.color = Color.black;
            Gizmos.DrawWireCube(position, new Vector3(2f, 0.2f, 0.1f));
            
            // Здоровье
            Gizmos.color = Color.Lerp(Color.red, Color.green, healthPercent);
            Gizmos.DrawCube(position, new Vector3(healthPercent * 1.8f, 0.15f, 0.05f));
        }
    }
}