using System.Collections.Generic;
using UnityEngine;

public class SimplePool : MonoBehaviour
{
    public GameObject prefab;
    public int startCount = 10;

    private List<GameObject> items = new List<GameObject>();

    private void Awake()
    {
        for (int i = 0; i < startCount; i++)
            Create();
    }
    private GameObject Create()
    {
        GameObject go = Instantiate(prefab, transform);
        go.SetActive(false);
        items.Add(go);
        return go;
    }

    // اولین آبجکت غیرفعال را پیدا می‌کند و روشن می‌کند
    public GameObject Get(Vector3 position, Quaternion rotation)
    {
        GameObject go = null;

        for (int i = 0; i < items.Count; i++)
        {
            if (!items[i].activeSelf)
            {
                go = items[i];
                break;
            }
        }

        if (go == null)
            go = Create(); // پول پر بود، یکی جدید بساز

        go.transform.SetPositionAndRotation(position, rotation);
        go.SetActive(true);
        return go;
    }
}
