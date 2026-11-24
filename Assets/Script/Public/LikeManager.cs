using UnityEngine;


public class LikeManager : MonoBehaviour {


    public int showLikeWindow;
    public GameObject likeWindow;

    void Start () {
        //اگر 1 نبود پنجره نمایش داده شود
        if(SecurePrefs.GetInt("LikeStatus") != 1)
        {
            showLikeWindow = SecurePrefs.GetInt("ShowLikeWindow");
            //6 عدد نهایی است
            switch (showLikeWindow)
            {
                case 3:
                    likeWindow.SetActive(true);
                    break;
                case 6:
                    likeWindow.SetActive(true);
                    break;
            }
        }

    }

    public void AddComment()
    {
        SecurePrefs.SetInt("LikeStatus", 1);
        likeWindow.SetActive(false);
    }

    public void CommentDiscard()
    {
        likeWindow.SetActive(false);
    }

}
