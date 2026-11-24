using UnityEngine;
using UnityEngine.UI;
using Bazaar.Data;

public class ShopManager : MonoBehaviour
{
    [Header("UI Panels")]
    // پنل پدر: همیشه اول این فعال می‌شه، بعد یکی از زیرشاخه‌هاش
    [SerializeField] private GameObject dialogPanel;
    [SerializeField] private GameObject connectionErrorPanel;
    [SerializeField] private GameObject lodingPanel;
    [SerializeField] private GameObject successPanel;
    // پنل تشکر از حمایت بازیکن
    [SerializeField] private GameObject thankYouPanel;

    [Space(5)]
    [Header("UI Button")]

    [SerializeField] private Button SilverBuyButton;
    [SerializeField] private Button GoldBuyButton;
    //[SerializeField] private Button seasonOneBuyButton;

    [Space(5)]
    [Header("Product SKU")]
    // شناسه محصول‌ها، همونی که توی پنل بازار ساختی
    [SerializeField] private string silverProductId;
    [SerializeField] private string goldProductId;
    [SerializeField] private string seasonOneProductId;

    [SerializeField] private PurchaseManager _purchaseManager;


    private void Awake()
    {
        SilverBuyButton.onClick.AddListener(BuySilverPack);
        GoldBuyButton.onClick.AddListener(BuyGoldPack);
        //seasonOneBuyButton.onClick.AddListener(BuySeasonOne);

        // اول بازی همه چیز بسته باشه
        CloseDialog();
    }

    // بسته حمایتی سیلور: خرید دائمی و فقط یک‌بار
    public async void BuySilverPack()
    {
        LoadingPanel(true);
        SilverBuyButton.interactable = false;

        try
        {
            var isSuccess = await _purchaseManager.Init();

            if (!isSuccess)
            {
                ErrorPanel(true);
                return;
            }

            var purchase = await _purchaseManager.Purchase(silverProductId);

            if (purchase.status == Status.Success && purchase.data != null)
            {
                // خرید موفق؛ محصول مصرف نمی‌شود
                ThanksPanel(true);
            }
            else
            {
                // بررسی خرید قبلی و بازیابی مالکیت
                var token = await _purchaseManager.RecoverPurchase(silverProductId);

                if (!string.IsNullOrEmpty(token))
                    ThanksPanel(true);
                else
                    CloseDialog();
            }
        }
        catch (System.Exception e)
        {
            Debug.LogException(e);
            ErrorPanel(true);
        }
        finally
        {
            SilverBuyButton.interactable = true;
        }
    }

    // بسته حمایتی گلد: خرید دائمی و فقط یک‌بار
    public async void BuyGoldPack()
    {
        LoadingPanel(true);
        GoldBuyButton.interactable = false;

        try
        {
            var isSuccess = await _purchaseManager.Init();

            if (!isSuccess)
            {
                ErrorPanel(true);
                return;
            }

            var purchase = await _purchaseManager.Purchase(goldProductId);

            if (purchase.status == Status.Success && purchase.data != null)
            {
                // خرید موفق؛ محصول مصرف نمی‌شود
                ThanksPanel(true);
            }
            else
            {
                // بررسی خرید قبلی و بازیابی مالکیت
                var token = await _purchaseManager.RecoverPurchase(goldProductId);

                if (!string.IsNullOrEmpty(token))
                    ThanksPanel(true);
                else
                    CloseDialog();
            }
        }
        catch (System.Exception e)
        {
            Debug.LogException(e);
            ErrorPanel(true);
        }
        finally
        {
            GoldBuyButton.interactable = true;
        }
    }

    // فصل یک: محصول اصلی، خرید دائمی، مصرف نمی‌شه
    //public async void BuySeasonOne()
    //{
    //    LoadingPanel(true);
    //    seasonOneBuyButton.interactable = false;

    //    try
    //    {
    //        var isSuccess = await _purchaseManager.Init();
    //        if (isSuccess == false)
    //        {
    //            ErrorPanel(true);
    //        }
    //        else
    //        {
    //            var purchase = await _purchaseManager.Purchase(seasonOneProductId);

    //            string token = "";

    //            if (purchase.status == Status.Success && purchase.data != null)
    //            {
    //                // خرید موفق بود (یا خرید قبلی برگشت)
    //                token = purchase.data.purchaseToken;
    //            }
    //            else
    //            {
    //                // خرید ناموفق گزارش شد، ولی شاید پول رفته باشه یا قبلاً خریده باشه
    //                token = await _purchaseManager.RecoverPurchase(seasonOneProductId);
    //            }

    //            if (token != "")
    //            {
    //                // اینجا فصل یک رو فعال کن
    //                // اگه چندبار اجرا بشه اشکالی نداره چون فقط فعالش می‌کنه
    //                //buttenAction.SeasonPurchased("Season1");

    //                // لودینگ می‌ره و پنل موفقیت میاد
    //                SuccessPanel(true);
    //            }
    //            else
    //            {
    //                // بازیکن انصراف داد یا چیزی نخرید
    //                CloseDialog();
    //            }
    //        }
    //    }
    //    catch (System.Exception e)
    //    {
    //        Debug.LogException(e);
    //        ErrorPanel(true);
    //    }

    //    seasonOneBuyButton.interactable = true;
    //}


    // ---------- مدیریت پنل‌ها ----------

    // دکمه‌های بازگشت (همه به‌جز لودینگ) رو توی اینسپکتور به این تابع وصل کن
    public void CloseDialog()
    {
        HideAllPanels();
        dialogPanel.SetActive(false);
    }

    // همه زیرشاخه‌ها رو خاموش می‌کنه (خود دیالوگ پدر دست نمی‌خوره)
    private void HideAllPanels()
    {
        lodingPanel.SetActive(false);
        successPanel.SetActive(false);
        thankYouPanel.SetActive(false);
        connectionErrorPanel.SetActive(false);
    }

    // true: اول بقیه رو خاموش کن، بعد دیالوگ و فقط همین پنل رو روشن کن
    // false: کل دیالوگ بسته می‌شه
    private void ErrorPanel(bool status)
    {
        HideAllPanels();
        dialogPanel.SetActive(status);
        connectionErrorPanel.SetActive(status);
    }

    private void LoadingPanel(bool status)
    {
        HideAllPanels();
        dialogPanel.SetActive(status);
        lodingPanel.SetActive(status);
    }

    private void ThanksPanel(bool status)
    {
        HideAllPanels();
        dialogPanel.SetActive(status);
        thankYouPanel.SetActive(status);
    }

    private void SuccessPanel(bool status)
    {
        HideAllPanels();
        dialogPanel.SetActive(status);
        successPanel.SetActive(status);
    }
}