using System.Collections.Generic;
using UnityEngine;

public class EnemyTargetBank : MonoBehaviour
{
    public static EnemyTargetBank Instance { get; private set; }

    [Header("Targets")]
    [SerializeField]
    private List<Transform> targets = new List<Transform>();


    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public Transform GetRandomTarget()
    {
        List<Transform> validTargets = new List<Transform>();

        foreach (Transform target in targets)
        {
            if (target != null && target.gameObject.activeInHierarchy)
            {
                validTargets.Add(target);
            }
        }

        if (validTargets.Count == 0)
            return null;

        int randomIndex = Random.Range(0, validTargets.Count);

        return validTargets[randomIndex];
    }


}