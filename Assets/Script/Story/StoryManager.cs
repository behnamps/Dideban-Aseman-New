using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using RTLTMPro;

// مدیریت پرونده‌های داستانی
public class StoryManager : MonoBehaviour
{
    [Header("اطلاعات پرونده‌ها")]
    public StoryData[] stories;

    [Header("ساخت کارت‌ها")]
    public GameObject cardPrefab;
    public Transform listContent;

    [Header("پنل‌ها")]
    public GameObject storyListPanel;
    public GameObject storyContentPanel;
    public GameObject shopPanel;

    [Header("نمایش داستان")]
    public RTLTextMeshPro storyTitleText;
    public RTLTextMeshPro storyContentText;
    public Button backButton;

    // اطلاعات هر کارت ساخته‌شده
    private class StoryCardInfo
    {
        public StoryData data;
        public RTLTextMeshPro priceText;
    }

    private List<StoryCardInfo> cards = new List<StoryCardInfo>();

    // ------------------------------------------------
    // شروع
    // ------------------------------------------------

    private void Start()
    {
        if (storyListPanel != null)
            storyListPanel.SetActive(true);

        if (storyContentPanel != null)
            storyContentPanel.SetActive(false);

        if (backButton != null)
            backButton.onClick.AddListener(CloseStory);

        CreateCards();
    }

    // ------------------------------------------------
    // ساخت کارت‌ها
    // ------------------------------------------------

    private void CreateCards()
    {
        if (cardPrefab == null || listContent == null)
        {
            Debug.LogError("StoryManager: Prefab یا Content تنظیم نشده است.");
            return;
        }

        if (stories == null) return;

        HashSet<string> usedIds = new HashSet<string>();

        foreach (StoryData story in stories)
        {
            if (story == null) continue;

            if (string.IsNullOrWhiteSpace(story.id))
            {
                Debug.LogWarning("یک پرونده فاقد شناسه است.");
                continue;
            }

            if (!usedIds.Add(story.id))
            {
                Debug.LogWarning("شناسه تکراری پرونده: " + story.id);
                continue;
            }

            // ساخت کارت
            GameObject card = Instantiate(
                cardPrefab,
                listContent,
                false
            );

            Button cardButton = card.GetComponent<Button>();

            // پیدا کردن سه متن داخل کارت
            RTLTextMeshPro categoryText = FindText(card, "CategoryText");
            RTLTextMeshPro titleText = FindText(card, "TitleText");
            RTLTextMeshPro priceText = FindText(card, "PriceText");

            // بررسی ساختار کارت
            if (cardButton == null ||
                categoryText == null ||
                titleText == null ||
                priceText == null)
            {
                Debug.LogError("ساختار کارت داستان صحیح نیست: " + story.title);
                Destroy(card);
                continue;
            }

            // مقداردهی متن‌های کارت
            categoryText.text = story.category;
            titleText.text = story.title;

            // ذخیره اطلاعات کارت برای به‌روزرسانی قیمت
            StoryCardInfo info = new StoryCardInfo();
            info.data = story;
            info.priceText = priceText;

            cards.Add(info);

            RefreshCard(info);

            // اتصال کلیک کارت
            StoryData selectedStory = story;

            cardButton.onClick.AddListener(() =>
            {
                OpenStoryOrBuy(selectedStory);
                BuyProcessEffect.instance.CloseEffectAudio();
            });
        }
    }

    // ------------------------------------------------
    // پیدا کردن متن داخل کارت
    // ------------------------------------------------

    private RTLTextMeshPro FindText(GameObject card, string objectName)
    {
        RTLTextMeshPro[] texts =
            card.GetComponentsInChildren<RTLTextMeshPro>(true);

        foreach (RTLTextMeshPro text in texts)
        {
            if (text.gameObject.name == objectName)
                return text;
        }

        return null;
    }

    // ------------------------------------------------
    // نمایش وضعیت و قیمت کارت
    // ------------------------------------------------

    private void RefreshCard(StoryCardInfo info)
    {
        StoryData story = info.data;

        if (story.price <= 0)
        {
            info.priceText.text = "رایگان";
        }
        else if (DataManager.IsStoryPurchased(story.id))
        {
            info.priceText.text = "خریداری شده";
        }
        else
        {
            info.priceText.text = $"خرید با {story.price.ToString()} سکه";
        }
    }

    // ------------------------------------------------
    // به‌روزرسانی تمام کارت‌ها
    // ------------------------------------------------

    private void RefreshAllCards()
    {
        foreach (StoryCardInfo info in cards)
        {
            RefreshCard(info);
        }
    }

    // ------------------------------------------------
    // کلیک روی کارت
    // ------------------------------------------------

    private void OpenStoryOrBuy(StoryData story)
    {
        if (story == null) return;

        // پرونده رایگان یا قبلاً خریداری شده
        if (story.price <= 0 ||
            DataManager.IsStoryPurchased(story.id))
        {
            OpenStory(story);
            return;
        }

        // بررسی موجودی و خرید
        if (!DataManager.TrySpendGold(story.price))
        {
            // سکه کافی نیست
            if (shopPanel != null)
            {
                shopPanel.SetActive(true);
            }
            else
            {
                Debug.LogError("پنل فروشگاه تنظیم نشده است.");
            }

            return;
        }

        // ثبت دائمی خرید
        DataManager.MarkStoryPurchased(story.id);

        // به‌روزرسانی قیمت کارت‌ها
        RefreshAllCards();

        // نمایش داستان
        OpenStory(story);
    }

    // ------------------------------------------------
    // نمایش محتوای داستان
    // ------------------------------------------------

    private void OpenStory(StoryData story)
    {
        if (story == null) return;

        if (storyTitleText == null || storyContentText == null)
        {
            Debug.LogError("متن‌های پنل داستان تنظیم نشده‌اند.");
            return;
        }

        storyTitleText.text = story.title;
        storyContentText.text = story.content;

        if (storyListPanel != null)
            storyListPanel.SetActive(false);

        if (storyContentPanel != null)
            storyContentPanel.SetActive(true);
    }

    // ------------------------------------------------
    // بازگشت به لیست پرونده‌ها
    // ------------------------------------------------

    private void CloseStory()
    {
        if (storyContentPanel != null)
            storyContentPanel.SetActive(false);

        if (storyListPanel != null)
            storyListPanel.SetActive(true);
    }
}