using System.Collections;
using System.Collections.Generic;
using UnityEngine;


[ExecuteInEditMode]
public class WayPointSystem : MonoBehaviour {

    public List<Transform> waypoints = new List<Transform>();
    int index;

	void Update () {

        // we want to make ability to disable updating waypoints in play mode
        if (!Application.isPlaying)
        {
            Transform[] myPoints = GetComponentsInChildren<Transform>();

            if (myPoints.Length > 0)
            {
                waypoints.Clear();
                index = 0;

                foreach (var point in myPoints)
                {
                    if (point != transform)
                    {

                        point.name = "way_" + index.ToString();
                        waypoints.Add(point);

                        index++;
                    }
                }
            }
        }
      
	}

    private void OnDrawGizmos()
    {
        if (waypoints.Count > 0)
        {

            Gizmos.color = Color.green;

            foreach (var point in waypoints)
            {
                Gizmos.DrawSphere(point.position, .5f);
            }

            Gizmos.color = Color.red;

            for (int i = 0; i < waypoints.Count - 1; i++)
            {
                Gizmos.DrawLine(waypoints[i].position, waypoints[i + 1].position);
            }
        }
    }
}
