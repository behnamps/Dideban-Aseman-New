using System.Collections;
using System.Collections.Generic;
using UnityEngine;


public class ShowPoints : MonoBehaviour
{

    [SerializeField] private float radius = .5f;
    [SerializeField] private Color color;

    private void OnDrawGizmos()
    {
        Gizmos.color = color;
        Gizmos.DrawSphere(transform.position, radius);
    }
}
