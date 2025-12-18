using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections;

public class HeroHealthSystem : MonoBehaviour
{
    [System.Serializable]
    public class HealthSettings
    {
        [Header("Основные настройки")]
        public float maxHealth = 100f;
        public float startHealth = 100f;
        public bool invincible = false;
        
        [Header("Регенерация")]
        public bool canRegenerate = false;
        public float regenerationRate = 1f; // HP в секунду
        public float regenerationDelay = 3f; // Задержка после получения урона
        
        [Header("Визуальные эффекты")]
        public Color fullHealthColor = Color.green;
        public Color lowHealthColor = Color.red;
        public float lowHealthPercent = 0.3f;
        public GameObject damageEffectPrefab;
        public GameObject healEffectPrefab;
        public GameObject deathEffectPrefab;
    }
    
    [System.Serializable]
    public class UISettings
    {
        [Header("Текстовое отображение")]
        public TextMeshProUGUI healthText;
        public string textFormat = "{0}/{1} HP";
        
        [Header("Health Bar")]
        public Slider healthSlider;
        public Image healthFillImage;
        
        [Header("Дополнительные элементы")]
        public GameObject lowHealthIndicator; // Мигающая рамка при низком здоровье
        public float lowHealthFlashSpeed = 2f;
        
        [Header("Эффекты UI")]
        public Animation damageAnimation;
        public Animation healAnimation;
    }
    
    [Header("Настройки здоровья")]
    public HealthSettings healthSettings = new HealthSettings();
    
    [Header("Настройки UI")]
    public UISettings uiSettings = new UISettings();
    
    [Header("События")]
    public UnityEvent onTakeDamage;
    public UnityEvent onHeal;
    public UnityEvent onDeath;
    public UnityEvent onHealthChanged;
    
    // Приватные переменные
    private float currentHealth;
    private float lastDamageTime;
    private bool isDead = false;
    private Coroutine regenerationCoroutine;
    private Material originalMaterial;
    private Renderer characterRenderer;
    
    void Start()
    {
        // Инициализация здоровья
        currentHealth = Mathf.Clamp(healthSettings.startHealth, 0, healthSettings.maxHealth);
        
        // Находим рендерер для визуальных эффектов
        characterRenderer = GetComponentInChildren<Renderer>();
        if (characterRenderer != null)
        {
            originalMaterial = characterRenderer.material;
        }
        
        // Инициализация UI
        InitializeUI();
        
        // Обновляем UI
        UpdateUI();
        
        // Запускаем регенерацию если включена
        if (healthSettings.canRegenerate)
        {
            StartCoroutine(HealthRegeneration());
        }
    }
    
    void InitializeUI()
    {
        // Настраиваем Slider если есть
        if (uiSettings.healthSlider != null)
        {
            uiSettings.healthSlider.maxValue = healthSettings.maxHealth;
            uiSettings.healthSlider.minValue = 0;
            uiSettings.healthSlider.value = currentHealth;
        }
    }
    
    // Основной метод получения урона
    public void TakeDamage(float damage)
    {
        if (isDead || healthSettings.invincible) return;
        
        damage = Mathf.Max(0, damage); // Убедимся что урон не отрицательный
        
        // Применяем урон
        currentHealth -= damage;
        lastDamageTime = Time.time;
        
        // Визуальные эффекты
        PlayDamageEffects();
        
        // Проверяем смерть
        if (currentHealth <= 0)
        {
            currentHealth = 0;
            Die();
        }
        
        // Обновляем UI
        UpdateUI();
        
        // Вызываем события
        onTakeDamage?.Invoke();
        onHealthChanged?.Invoke();
        
        // Сбрасываем регенерацию
        if (healthSettings.canRegenerate)
        {
            ResetRegeneration();
        }
    }
    
    // Метод лечения
    public void Heal(float healAmount)
    {
        if (isDead) return;
        
        healAmount = Mathf.Max(0, healAmount); // Убедимся что лечение не отрицательное
        
        float oldHealth = currentHealth;
        currentHealth += healAmount;
        currentHealth = Mathf.Min(currentHealth, healthSettings.maxHealth);
        
        // Если здоровье действительно увеличилось
        if (currentHealth > oldHealth)
        {
            // Визуальные эффекты лечения
            PlayHealEffects();
            
            // Обновляем UI
            UpdateUI();
            
            // Вызываем события
            onHeal?.Invoke();
            onHealthChanged?.Invoke();
        }
    }
    
    // Полное лечение
    public void FullHeal()
    {
        Heal(healthSettings.maxHealth);
    }
    
    // Установка здоровья напрямую
    public void SetHealth(float newHealth)
    {
        if (isDead) return;
        
        float oldHealth = currentHealth;
        currentHealth = Mathf.Clamp(newHealth, 0, healthSettings.maxHealth);
        
        if (Mathf.Abs(currentHealth - oldHealth) > 0.01f)
        {
            if (currentHealth > oldHealth)
            {
                PlayHealEffects();
                onHeal?.Invoke();
            }
            else if (currentHealth < oldHealth)
            {
                PlayDamageEffects();
                onTakeDamage?.Invoke();
            }
            
            UpdateUI();
            onHealthChanged?.Invoke();
        }
    }
    
    // Визуальные эффекты получения урона
    void PlayDamageEffects()
    {
        // Эффект на персонаже
        if (healthSettings.damageEffectPrefab != null)
        {
            Instantiate(healthSettings.damageEffectPrefab, transform.position, Quaternion.identity);
        }
        
        // Мигание материала
        if (characterRenderer != null)
        {
            StartCoroutine(DamageFlash());
        }
        
        // Анимация UI
        if (uiSettings.damageAnimation != null)
        {
            uiSettings.damageAnimation.Play();
        }
    }
    
    // Визуальные эффекты лечения
    void PlayHealEffects()
    {
        if (healthSettings.healEffectPrefab != null)
        {
            Instantiate(healthSettings.healEffectPrefab, transform.position, Quaternion.identity);
        }
        
        if (uiSettings.healAnimation != null)
        {
            uiSettings.healAnimation.Play();
        }
    }
    
    // Мигание при получении урона
    IEnumerator DamageFlash()
    {
        if (characterRenderer == null) yield break;
        
        Color originalColor = Color.white;
        var material = characterRenderer.material;
        
        if (material.HasProperty("_Color"))
        {
            originalColor = material.color;
            material.color = Color.red;
            yield return new WaitForSeconds(0.1f);
            material.color = originalColor;
        }
    }
    
    // Смерть персонажа
    void Die()
    {
        if (isDead) return;
        
        isDead = true;
        
        // Эффект смерти
        if (healthSettings.deathEffectPrefab != null)
        {
            Instantiate(healthSettings.deathEffectPrefab, transform.position, Quaternion.identity);
        }
        
        // Отключаем компоненты
        var collider = GetComponent<Collider>();
        if (collider != null) collider.enabled = false;
        
        var rigidbody = GetComponent<Rigidbody>();
        if (rigidbody != null)
        {
            rigidbody.isKinematic = true;
            rigidbody.linearVelocity = Vector3.zero;
        }
        
        var controller = GetComponent<CharacterController>();
        if (controller != null) controller.enabled = false;
        
        // Вызываем событие смерти
        onDeath?.Invoke();
        
        // Можно добавить деактивацию через время
        // Invoke("DeactivateCharacter", 2f);
    }
    
    void DeactivateCharacter()
    {
        gameObject.SetActive(false);
    }
    
    // Обновление всех UI элементов
    void UpdateUI()
    {
        UpdateHealthText();
        UpdateHealthBar();
        UpdateLowHealthIndicator();
    }
    
    void UpdateHealthText()
    {
        if (uiSettings.healthText != null)
        {
            uiSettings.healthText.text = string.Format(
                uiSettings.textFormat, 
                Mathf.CeilToInt(currentHealth), 
                Mathf.CeilToInt(healthSettings.maxHealth)
            );
            
            // Меняем цвет текста в зависимости от здоровья
            float healthPercent = currentHealth / healthSettings.maxHealth;
            if (healthPercent <= healthSettings.lowHealthPercent)
            {
                uiSettings.healthText.color = Color.Lerp(
                    healthSettings.lowHealthColor, 
                    healthSettings.fullHealthColor, 
                    healthPercent / healthSettings.lowHealthPercent
                );
            }
            else
            {
                uiSettings.healthText.color = healthSettings.fullHealthColor;
            }
        }
    }
    
    void UpdateHealthBar()
    {
        if (uiSettings.healthSlider != null)
        {
            uiSettings.healthSlider.value = currentHealth;
        }
        
        if (uiSettings.healthFillImage != null)
        {
            float healthPercent = currentHealth / healthSettings.maxHealth;
            uiSettings.healthFillImage.fillAmount = healthPercent;
            
            // Меняем цвет заполнения
            uiSettings.healthFillImage.color = Color.Lerp(
                healthSettings.lowHealthColor,
                healthSettings.fullHealthColor,
                healthPercent
            );
        }
    }
    
    void UpdateLowHealthIndicator()
    {
        if (uiSettings.lowHealthIndicator != null)
        {
            float healthPercent = currentHealth / healthSettings.maxHealth;
            bool showIndicator = healthPercent <= healthSettings.lowHealthPercent && !isDead;
            
            uiSettings.lowHealthIndicator.SetActive(showIndicator);
            
            // Мигание при низком здоровье
            if (showIndicator)
            {
                Color indicatorColor = uiSettings.lowHealthIndicator.GetComponent<Image>().color;
                float alpha = Mathf.PingPong(Time.time * uiSettings.lowHealthFlashSpeed, 1f);
                indicatorColor.a = alpha;
                uiSettings.lowHealthIndicator.GetComponent<Image>().color = indicatorColor;
            }
        }
    }
    
    // Регенерация здоровья
    IEnumerator HealthRegeneration()
    {
        while (true)
        {
            yield return new WaitForSeconds(1f); // Проверяем каждую секунду
            
            if (!isDead && 
                currentHealth < healthSettings.maxHealth &&
                Time.time - lastDamageTime >= healthSettings.regenerationDelay)
            {
                Heal(healthSettings.regenerationRate);
            }
        }
    }
    
    void ResetRegeneration()
    {
        if (regenerationCoroutine != null)
        {
            StopCoroutine(regenerationCoroutine);
        }
        
        if (healthSettings.canRegenerate)
        {
            regenerationCoroutine = StartCoroutine(RegenerationDelay());
        }
    }
    
    IEnumerator RegenerationDelay()
    {
        yield return new WaitForSeconds(healthSettings.regenerationDelay);
        
        // После задержки продолжаем регенерацию
        if (healthSettings.canRegenerate)
        {
            StartCoroutine(HealthRegeneration());
        }
    }
    
    // Публичные геттеры для доступа к информации о здоровье
    public float GetCurrentHealth() => currentHealth;
    public float GetMaxHealth() => healthSettings.maxHealth;
    public float GetHealthPercentage() => currentHealth / healthSettings.maxHealth;
    public bool IsDead() => isDead;
    public bool IsLowHealth() => GetHealthPercentage() <= healthSettings.lowHealthPercent;
    
    // Изменение максимального здоровья (для апгрейдов)
    public void IncreaseMaxHealth(float amount, bool healToFull = false)
    {
        healthSettings.maxHealth += amount;
        
        if (healToFull)
        {
            currentHealth = healthSettings.maxHealth;
        }
        else
        {
            // Сохраняем процент здоровья
            float percent = currentHealth / (healthSettings.maxHealth - amount);
            currentHealth = healthSettings.maxHealth * percent;
        }
        
        UpdateUI();
    }
    
    // Метод для тестирования (можно удалить в финальной версии)
    void Update()
    {
        // Тестовые клавиши (удалить в готовой игре)
        if (Input.GetKeyDown(KeyCode.U)) // Урон
        {
            TakeDamage(10);
            Debug.Log("Нанесено 10 урона. Текущее здоровье: " + currentHealth);
        }
        
        if (Input.GetKeyDown(KeyCode.H)) // Лечение
        {
            Heal(15);
            Debug.Log("Восстановлено 15 HP. Текущее здоровье: " + currentHealth);
        }
        
        if (Input.GetKeyDown(KeyCode.F)) // Полное лечение
        {
            FullHeal();
            Debug.Log("Полное лечение! Здоровье: " + currentHealth);
        }
        
        if (Input.GetKeyDown(KeyCode.K)) // Убить
        {
            TakeDamage(currentHealth);
            Debug.Log("Персонаж убит!");
        }
    }
}

// Класс для событий Unity
[System.Serializable]
public class UnityEvent : UnityEngine.Events.UnityEvent { }
