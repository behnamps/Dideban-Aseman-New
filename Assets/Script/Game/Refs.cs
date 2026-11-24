using System;
using UnityEngine;
using UnityEngine.UI;

public sealed class Refs : MonoBehaviour
{
    public static Refs I { get; private set; }

    [Header("Gameplay")]
    [SerializeField] private Transform drone;
    [SerializeField] private Transform playerBase;
    [SerializeField] private Transform ptPoint;  //Player Target Point
    [SerializeField] private Canvas mainCanvas;
    [SerializeField] private GameObject controlFreak;

    // Gameplay
    public Transform Drone => drone;
    public Transform PlayerBase => playerBase;
    public Transform PTPoint => ptPoint;
    public Canvas MainCanvas => mainCanvas;
    public GameObject ControlFreak => controlFreak;

    private void Awake()
    {
        if (I != null && I != this)
        {
            Debug.LogError(
                "More than one Refs instance exists in the scene!",
                this
            );

            Destroy(gameObject);
            return;
        }

        I = this;
    }

    private void OnDestroy()
    {
        if (I == this)
            I = null;
    }
}