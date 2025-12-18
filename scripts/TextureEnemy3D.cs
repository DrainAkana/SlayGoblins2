using UnityEngine;

public class TextureEnemy3D : MonoBehaviour
{
    [Header("Target Settings")]
    [SerializeField] private Transform playerTarget;
    [SerializeField] private string playerTag = "Player";
    
    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed = 3f;
    [SerializeField] private float rotationSpeed = 5f;
    [SerializeField] private float stoppingDistance = 1.5f;
    [SerializeField] private float detectionRange = 15f;
    
    [Header("Enemy Settings")]
    [SerializeField] private bool useGravity = true;
    [SerializeField] private float heightOffset = 0.5f; // Коррекция высоты
    
    private Rigidbody rb;
    private MeshRenderer meshRenderer;
    private bool isChasing = false;
    private Vector3 startPosition;
    
    void Start()
    {
        rb = GetComponent<Rigidbody>();
        meshRenderer = GetComponent<MeshRenderer>();
        
        if (rb == null)
        {
            rb = gameObject.AddComponent<Rigidbody>();
            SetupRigidbody();
        }
        
        startPosition = transform.position;
        
        // Автопоиск игрока
        if (playerTarget == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag(playerTag);
            if (playerObj != null)
                playerTarget = playerObj.transform;
        }
        
        // Визуальная настройка
        SetupVisuals();
    }
    
    void SetupRigidbody()
    {
        rb.mass = 1f;
        rb.linearDamping = 1f;
        rb.angularDamping = 0.05f;
        rb.useGravity = useGravity;
        rb.constraints = RigidbodyConstraints.FreezeRotation;
    }
    
    void SetupVisuals()
    {
        // Автоматическое добавление MeshRenderer и материала
        if (meshRenderer == null)
        {
            meshRenderer = gameObject.AddComponent<MeshRenderer>();
        }
        
        // Создаем простой материал если его нет
        if (meshRenderer.material == null || meshRenderer.material.name.Contains("Default"))
        {
            Material enemyMat = new Material(Shader.Find("Standard"));
            enemyMat.color = Color.red;
            meshRenderer.material = enemyMat;
        }
        
        // Добавляем MeshFilter если его нет
        if (GetComponent<MeshFilter>() == null)
        {
            MeshFilter meshFilter = gameObject.AddComponent<MeshFilter>();
            meshFilter.mesh = CreateSimpleMesh(); // Создаем простую геометрию
        }
    }
    
    Mesh CreateSimpleMesh()
    {
        // Создаем простой куб как меш по умолчанию
        return GameObject.CreatePrimitive(PrimitiveType.Cube).GetComponent<MeshFilter>().sharedMesh;
    }
    
    void Update()
    {
        if (playerTarget == null) return;
        
        CheckPlayerDetection();
        
        if (isChasing)
        {
            ChasePlayer();
            LookAtPlayer();
        }
    }
    
    void CheckPlayerDetection()
    {
        float distance = Vector3.Distance(transform.position, playerTarget.position);
        
        if (distance <= detectionRange)
        {
            // Проверка прямой видимости
            if (HasLineOfSight())
            {
                isChasing = true;
            }
            else if (isChasing && distance > detectionRange * 1.5f)
            {
                isChasing = false;
            }
        }
    }
    
    bool HasLineOfSight()
    {
        RaycastHit hit;
        Vector3 direction = (playerTarget.position - transform.position).normalized;
        
        if (Physics.Raycast(transform.position + Vector3.up * heightOffset, direction, out hit, detectionRange))
        {
            return hit.collider.CompareTag(playerTag);
        }
        
        return false;
    }
    
    void ChasePlayer()
    {
        Vector3 targetPosition = playerTarget.position;
        targetPosition.y = transform.position.y; // Сохраняем высоту врага
        
        float distance = Vector3.Distance(transform.position, targetPosition);
        
        if (distance > stoppingDistance)
        {
            Vector3 moveDirection = (targetPosition - transform.position).normalized;
            
            // Используем Rigidbody для плавного движения
            rb.linearVelocity = new Vector3(
                moveDirection.x * moveSpeed,
                rb.linearVelocity.y,
                moveDirection.z * moveSpeed
            );
        }
        else
        {
            // Останавливаемся при достижении дистанции
            rb.linearVelocity = new Vector3(0, rb.linearVelocity.y, 0);
        }
    }
    
    void LookAtPlayer()
    {
        Vector3 direction = playerTarget.position - transform.position;
        direction.y = 0; // Игнорируем разницу по высоте
        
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
    
    void OnDrawGizmosSelected()
    {
        // Дистанция обнаружения
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);
        
        // Дистанция остановки
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, stoppingDistance);
        
        // Линия к игроку
        if (playerTarget != null && isChasing)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawLine(transform.position + Vector3.up, playerTarget.position);
        }
        
        // Стартовая позиция
        Gizmos.color = Color.blue;
        Gizmos.DrawWireSphere(startPosition, 0.5f);
    }
}
