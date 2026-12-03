using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class camerapov : MonoBehaviour

{
    [Header("Target Settings")]
    [SerializeField] private Transform target;
    [SerializeField] private Vector3 targetChestOffset = new Vector3(0f, 1.2f, 0f);

    [Header("Follow & Comfort Settings")]
    [SerializeField] private float smoothTime = 0.18f; // Tiempo de respuesta (0.15 - 0.25 es ideal)
    [SerializeField] private Vector3 offset = new Vector3(-10f, 12f, -10f);
    
    [Header("Look Ahead (Anticipación)")]
    [SerializeField] private float lookAheadDistance = 2f;
    [SerializeField] private float lookAheadSmooth = 5f;

    [Header("Wall Transparency Settings")]
    [SerializeField] private LayerMask wallLayer;
    [SerializeField] private Material transparentMaterial;
    [SerializeField] private float detectionRadius = 0.6f; // Grosor de detección

    private Vector3 currentVelocity;
    private Vector3 lastTargetPosition;
    private Vector3 currentLookAhead;

    private Dictionary<Renderer, Material> hiddenWalls = new Dictionary<Renderer, Material>();
    private HashSet<Renderer> currentWalls = new HashSet<Renderer>();
    private List<Renderer> wallsToRestore = new List<Renderer>();

    private void Start()
    {
        if (target != null)
            lastTargetPosition = target.position;
    }

    private void LateUpdate()
    {
        if (target == null) return;

        FollowTarget();
        DetectBlockingWalls();
    }

    private void FollowTarget()
    {
        // Calcular velocidad del jugador para anticipar el movimiento
        Vector3 targetDelta = (target.position - lastTargetPosition) / Time.deltaTime;
        lastTargetPosition = target.position;

        // Ignorar eje Y para que saltar no mueva el look-ahead hacia arriba/abajo
        targetDelta.y = 0f;

        Vector3 desiredLookAhead = targetDelta.sqrMagnitude > 0.1f 
            ? targetDelta.normalized * lookAheadDistance 
            : Vector3.zero;

        currentLookAhead = Vector3.Lerp(currentLookAhead, desiredLookAhead, lookAheadSmooth * Time.deltaTime);

        Vector3 desiredPosition = target.position + offset + currentLookAhead;
        transform.position = Vector3.SmoothDamp(transform.position, desiredPosition, ref currentVelocity, smoothTime);
    }

    private void DetectBlockingWalls()
    {
        currentWalls.Clear();

        Vector3 targetCenter = target.position + targetChestOffset;
        Vector3 direction = targetCenter - transform.position;
        float distance = direction.magnitude;

        // SphereCastAll evita que los bordes de las paredes tapen al jugador
        RaycastHit[] hits = Physics.SphereCastAll(transform.position, detectionRadius, direction.normalized, distance, wallLayer);

        foreach (RaycastHit hit in hits)
        {
            Renderer wallRenderer = hit.collider.GetComponent<Renderer>();
            if (wallRenderer != null)
            {
                currentWalls.Add(wallRenderer);

                if (!hiddenWalls.ContainsKey(wallRenderer))
                {
                    hiddenWalls.Add(wallRenderer, wallRenderer.sharedMaterial);
                    wallRenderer.material = transparentMaterial;
                }
            }
        }

        wallsToRestore.Clear();

        foreach (var pair in hiddenWalls)
        {
            if (!currentWalls.Contains(pair.Key))
            {
                if (pair.Key != null)
                    pair.Key.material = pair.Value;

                wallsToRestore.Add(pair.Key);
            }
        }

        foreach (Renderer wallRenderer in wallsToRestore)
        {
            hiddenWalls.Remove(wallRenderer);
        }
    }

    [ContextMenu("Calculate Current Offset")]
    private void CalculateOffset()
    {
        if (target != null)
            offset = transform.position - target.position;
    }
}
