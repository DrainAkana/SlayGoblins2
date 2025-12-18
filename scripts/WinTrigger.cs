using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class WinTrigger : MonoBehaviour
{
    [Header("UI Elements")]
    public GameObject winPanel; // Панель победы
    public TextMeshProUGUI winText; // Текст победы
    public string winMessage = "YOU WIN!";
    
    [Header("Effects")]
    public AudioClip winSound;
    public ParticleSystem winParticles;
    public float winDelay = 0.5f; // Задержка перед показом
    
    [Header("Game Control")]
    public bool stopTimeOnWin = true;
    public bool lockCursorOnWin = true;
    
    private bool hasWon = false;
    private AudioSource audioSource;
    
    void Start()
    {
        // Скрываем панель в начале
        if (winPanel != null)
        {
            winPanel.SetActive(false);
        }
        
        // Настраиваем текст
        if (winText != null)
        {
            winText.text = winMessage;
        }
        
        // Получаем или добавляем AudioSource
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }
    }
    
    void OnTriggerEnter(Collider other)
    {
        if (hasWon) return;
        
        // Проверяем тег игрока (или можно проверять по компоненту)
        if (other.CompareTag("Player"))
        {
            WinGame();
        }
    }
    
    void OnCollisionEnter(Collision collision)
    {
        if (hasWon) return;
        
        if (collision.gameObject.CompareTag("Player"))
        {
            WinGame();
        }
    }
    
    void WinGame()
    {
        hasWon = true;
        
        // Запускаем эффекты победы
        StartCoroutine(WinSequence());
    }
    
    System.Collections.IEnumerator WinSequence()
    {
        // Задержка перед показом
        yield return new WaitForSeconds(winDelay);
        
        // Звук победы
        if (winSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(winSound);
        }
        
        // Эффекты частиц
        if (winParticles != null)
        {
            winParticles.Play();
        }
        
        // Показываем UI
        ShowWinUI();
        
        // Останавливаем время если нужно
        if (stopTimeOnWin)
        {
            Time.timeScale = 0f;
        }
        
        // Блокируем курсор
        if (lockCursorOnWin)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        
        // Выключаем управление игроком
        DisablePlayerControl();
        
        Debug.Log("ИГРА ОКОНЧЕНА! ВЫ ПОБЕДИЛИ!");
    }
    
    void ShowWinUI()
    {
        if (winPanel != null)
        {
            winPanel.SetActive(true);
            
            // Анимация появления (опционально)
            CanvasGroup canvasGroup = winPanel.GetComponent<CanvasGroup>();
            if (canvasGroup == null)
            {
                canvasGroup = winPanel.AddComponent<CanvasGroup>();
            }
            
            StartCoroutine(FadeInPanel(canvasGroup));
        }
    }
    
    System.Collections.IEnumerator FadeInPanel(CanvasGroup canvasGroup)
    {
        canvasGroup.alpha = 0f;
        
        float duration = 1f;
        float elapsed = 0f;
        
        while (elapsed < duration)
        {
            canvasGroup.alpha = Mathf.Lerp(0f, 1f, elapsed / duration);
            elapsed += Time.unscaledDeltaTime; // Используем unscaled чтобы работало при Time.timeScale = 0
            yield return null;
        }
        
        canvasGroup.alpha = 1f;
    }
    
    void DisablePlayerControl()
    {
        // Ищем компонент управления игроком
        MonoBehaviour playerController = FindObjectOfType<FPSController>();
        if (playerController != null)
        {
            playerController.enabled = false;
        }
        
        // Также можно отключить Rigidbody
        Rigidbody playerRb = GameObject.FindGameObjectWithTag("Player")?.GetComponent<Rigidbody>();
        if (playerRb != null)
        {
            playerRb.isKinematic = true;
        }
    }
    
    // Метод для сброса победы (для тестирования)
    [ContextMenu("Reset Win")]
    public void ResetWin()
    {
        hasWon = false;
        Time.timeScale = 1f;
        
        if (winPanel != null)
        {
            winPanel.SetActive(false);
        }
        
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }
}