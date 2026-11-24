using UnityEngine;

[CreateAssetMenu(fileName = "Story_", menuName = "Game/Story Data")]
public class StoryData : ScriptableObject
{
    [Header("دسته پرونده")]
    public string category;

    [Header("اطلاعات پرونده")]
    public string id;
    public string title;

    [TextArea(10, 25)]
    public string content;

    [Header("قیمت")]
    [Min(0)]
    public int price;
}