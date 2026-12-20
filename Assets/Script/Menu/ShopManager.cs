using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using Bazaar.Data;

[System.Serializable]
public class ConsumableShopProduct
{
    [Header("Bazaar")]
    [Tooltip("Product ID دقیقاً مطابق شناسه تعریف‌شده در پنل کافه‌بازار")]
    public string productId;

    [Header("Reward")]
    [Min(0)]
    [Tooltip("مقدار گلدی که پس از خرید موفق به بازیکن داده می‌شود")]
    public int goldReward;

    [Header("Button")]
    [Tooltip("دکمه خرید همین محصول")]
    public Button buyButton;
}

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

    [Space(5)]
    [Header("Product SKU - Non Consumable")]
    // این دو محصول دائمی هستند و نباید Consume شوند.
    [SerializeField] private string silverProductId;
    [SerializeField] private string goldProductId;
    // شناسه قدیمی فصل اول؛ فعلاً منطق خرید آن غیرفعال است و برای حفظ داده Inspector نگه داشته شده.
    [SerializeField] private string seasonOneProductId;

    [Space(5)]
    [Header("Consumable Products")]
    [Tooltip("محصولات مصرف‌شدنی؛ هر محصول می‌تواند دکمه و مقدار گلد جداگانه داشته باشد.")]
    [SerializeField] private List<ConsumableShopProduct> consumableProducts =
        new List<ConsumableShopProduct>();

    [SerializeField] private PurchaseManager _purchaseManager;

    // فقط یک خرید هم‌زمان مجاز است.
    private bool _isBuying;

    // آخرین خرید مصرف‌شدنی که پاداشش ثبت شده یا باید پس از راه‌اندازی بازیابی شود.
    private const string PendingConsumeTokenKey = "shop_pending_consume_token";
    private const string PendingConsumeProductKey = "shop_pending_consume_product";

    private void Awake()
    {
        if (SilverBuyButton != null)
            SilverBuyButton.onClick.AddListener(BuySilverPack);

        if (GoldBuyButton != null)
            GoldBuyButton.onClick.AddListener(BuyGoldPack);

        // دکمه هر محصول مصرف‌شدنی از روی لیست Inspector وصل می‌شود.
        if (consumableProducts != null)
        {
            foreach (ConsumableShopProduct product in consumableProducts)
            {
                if (product == null || product.buyButton == null)
                    continue;

                ConsumableShopProduct selectedProduct = product;
                selectedProduct.buyButton.onClick.AddListener(
                    () => BuyConsumable(selectedProduct)
                );
            }
        }

        // اول بازی همه چیز بسته باشه
        CloseDialog();
    }

    // ------------------------------------------------------------
    // خریدهای دائمی (Non-Consumable)
    // ------------------------------------------------------------

    // بسته حمایتی سیلور: خرید دائمی و فقط یک‌بار
    public async void BuySilverPack()
    {
        if (_isBuying)
            return;

        _isBuying = true;
        LoadingPanel(true);

        if (SilverBuyButton != null)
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
                // خرید دائمی است؛ عمداً Consume نمی‌شود.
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
            _isBuying = false;

            if (SilverBuyButton != null)
                SilverBuyButton.interactable = true;
        }
    }

    // بسته حمایتی گلد: خرید دائمی و فقط یک‌بار
    public async void BuyGoldPack()
    {
        if (_isBuying)
            return;

        _isBuying = true;
        LoadingPanel(true);

        if (GoldBuyButton != null)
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
                // خرید دائمی است؛ عمداً Consume نمی‌شود.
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
            _isBuying = false;

            if (GoldBuyButton != null)
                GoldBuyButton.interactable = true;
        }
    }

    // ------------------------------------------------------------
    // خریدهای مصرف‌شدنی (Consumable)
    // ------------------------------------------------------------

    private async void BuyConsumable(ConsumableShopProduct product)
    {
        if (_isBuying || product == null)
            return;

        if (string.IsNullOrEmpty(product.productId) || product.goldReward < 0)
        {
            Debug.LogWarning("ShopManager: تنظیمات محصول مصرف‌شدنی معتبر نیست.");
            ErrorPanel(true);
            return;
        }

        _isBuying = true;
        LoadingPanel(true);

        if (product.buyButton != null)
            product.buyButton.interactable = false;

        try
        {
            if (_purchaseManager == null || !await _purchaseManager.Init())
            {
                ErrorPanel(true);
                return;
            }

            // ابتدا خریدهای قبلی که هنوز Consume نشده‌اند بازیابی می‌شوند.
            // تا وقتی خرید قبلی تعیین‌تکلیف نشده، خرید دیگری آغاز نمی‌کنیم.
            if (!await RecoverPendingConsumables())
            {
                Debug.LogWarning("ShopManager: خرید مصرف‌شدنی قبلی هنوز در انتظار Consume است.");
                ErrorPanel(true);
                return;
            }

            var purchase = await _purchaseManager.Purchase(product.productId);
            string token = "";

            if (purchase.status == Status.Success &&
                purchase.data != null &&
                !string.IsNullOrEmpty(purchase.data.purchaseToken))
            {
                token = purchase.data.purchaseToken;
            }

            // اگر نتیجه خرید به بازی برنگشت، فهرست خریدهای ثبت‌شده بازار را بررسی می‌کنیم.
            if (string.IsNullOrEmpty(token))
                token = await _purchaseManager.RecoverPurchase(product.productId);

            if (string.IsNullOrEmpty(token))
            {
                // بازیکن احتمالاً خرید را لغو کرده یا خریدی ثبت نشده است.
                CloseDialog();
                return;
            }

            bool consumed = await ProcessConsumablePurchase(product, token);

            // حتی اگر Consume موقتاً شکست بخورد، گلد فقط یک بار ثبت شده
            // و توکن برای تلاش مجدد ذخیره می‌ماند.
            if (!consumed)
                Debug.LogWarning("ShopManager: پاداش ثبت شد؛ Consume در تلاش بعدی دوباره انجام می‌شود.");

            ThanksPanel(true);
        }
        catch (System.Exception e)
        {
            Debug.LogException(e);
            ErrorPanel(true);
        }
        finally
        {
            _isBuying = false;

            if (product.buyButton != null)
                product.buyButton.interactable = true;
        }
    }

    // بازیابی همه خریدهای مصرف‌شدنی جامانده.
    private async Task<bool> RecoverPendingConsumables()
    {
        string pendingToken = SecurePrefs.GetString(PendingConsumeTokenKey, "");
        string pendingProductId = SecurePrefs.GetString(PendingConsumeProductKey, "");

        // اول توکنی را بررسی می‌کنیم که قبل از بسته‌شدن بازی ذخیره شده بود.
        if (!string.IsNullOrEmpty(pendingToken))
        {
            ConsumableShopProduct pendingProduct = FindConsumableProduct(pendingProductId);

            if (pendingProduct == null)
            {
                Debug.LogError("ShopManager: محصول خرید قبلی در لیست Consumable Products پیدا نشد: " + pendingProductId);
                return false;
            }

            bool? isPending = await _purchaseManager.IsPurchasePending(
                pendingProductId,
                pendingToken
            );

            if (!isPending.HasValue)
                return false;

            // اگر توکن دیگر در فهرست بازار نیست، یعنی Consume قبلاً انجام شده؛
            // احتمال بسته‌شدن بازی قبل از پاک‌کردن وضعیت محلی وجود دارد.
            if (!isPending.Value)
            {
                ClearPendingConsume(pendingToken);
            }
            else
            {
                DataManager.AddGoldForPurchaseOnce(
                    pendingToken,
                    pendingProduct.goldReward
                );

                var consumeResult = await _purchaseManager.Consume(pendingToken);

                if (consumeResult.status != Status.Success)
                {
                    bool? stillPending = await _purchaseManager.IsPurchasePending(
                        pendingProductId,
                        pendingToken
                    );

                    if (!stillPending.HasValue || stillPending.Value)
                        return false;
                }

                ClearPendingConsume(pendingToken);
            }
        }

        // خریدهایی را هم پیدا می‌کنیم که ممکن است بازی قبل از ذخیره توکن بسته شده باشد.
        if (consumableProducts == null)
            return true;

        foreach (ConsumableShopProduct product in consumableProducts)
        {
            if (product == null || string.IsNullOrEmpty(product.productId))
                continue;

            // در حالت عادی فقط یک خرید باز می‌ماند؛ سقف برای جلوگیری از حلقه بی‌نهایت است.
            for (int attempt = 0; attempt < 10; attempt++)
            {
                string recoveredToken = await _purchaseManager.RecoverPurchase(product.productId);

                if (string.IsNullOrEmpty(recoveredToken))
                    break;

                bool consumed = await ProcessConsumablePurchase(product, recoveredToken);

                if (!consumed)
                    return false;
            }
        }

        return true;
    }

    // ثبت پاداش و سپس Consume؛ توکن قبل از هر دو مرحله ذخیره می‌شود.
    private async Task<bool> ProcessConsumablePurchase(
        ConsumableShopProduct product,
        string token)
    {
        if (product == null || string.IsNullOrEmpty(token))
            return false;

        SavePendingConsume(token, product.productId);

        // DataManager با ثبت توکن تضمین می‌کند یک خرید دوبار گلد ندهد.
        bool rewardAdded = DataManager.AddGoldForPurchaseOnce(
            token,
            product.goldReward
        );

        if (rewardAdded)
            Debug.Log("ShopManager: Consumable reward added: " + product.goldReward);
        else
            Debug.Log("ShopManager: Reward already recorded for this purchase token.");

        var consumeResult = await _purchaseManager.Consume(token);

        if (consumeResult.status == Status.Success)
        {
            ClearPendingConsume(token);
            return true;
        }

        Debug.LogWarning("ShopManager: Consume failed: " + consumeResult.message);

        // ممکن است درخواست Consume در بازار موفق شده باشد ولی پاسخ آن به بازی نرسیده باشد.
        bool? stillPending = await _purchaseManager.IsPurchasePending(
            product.productId,
            token
        );

        if (stillPending.HasValue && !stillPending.Value)
        {
            ClearPendingConsume(token);
            return true;
        }

        // توکن در SecurePrefs می‌ماند تا در خرید بعدی دوباره تلاش شود.
        return false;
    }

    private ConsumableShopProduct FindConsumableProduct(string productId)
    {
        if (consumableProducts == null)
            return null;

        foreach (ConsumableShopProduct product in consumableProducts)
        {
            if (product != null && product.productId == productId)
                return product;
        }

        return null;
    }

    private void SavePendingConsume(string token, string productId)
    {
        SecurePrefs.SetString(PendingConsumeTokenKey, token);
        SecurePrefs.SetString(PendingConsumeProductKey, productId);
        SecurePrefs.Save();
    }

    private void ClearPendingConsume(string token)
    {
        string savedToken = SecurePrefs.GetString(PendingConsumeTokenKey, "");

        if (savedToken != token)
            return;

        SecurePrefs.DeleteKey(PendingConsumeTokenKey);
        SecurePrefs.DeleteKey(PendingConsumeProductKey);
        SecurePrefs.Save();
    }

    // ------------------------------------------------------------
    // مدیریت پنل‌ها
    // ------------------------------------------------------------

    // دکمه‌های بازگشت (همه به‌جز لودینگ) رو توی اینسپکتور به این تابع وصل کن
    public void CloseDialog()
    {
        HideAllPanels();

        if (dialogPanel != null)
            dialogPanel.SetActive(false);
    }

    // همه زیرشاخه‌ها رو خاموش می‌کنه (خود دیالوگ پدر دست نمی‌خوره)
    private void HideAllPanels()
    {
        if (lodingPanel != null) lodingPanel.SetActive(false);
        if (successPanel != null) successPanel.SetActive(false);
        if (thankYouPanel != null) thankYouPanel.SetActive(false);
        if (connectionErrorPanel != null) connectionErrorPanel.SetActive(false);
    }

    // true: اول بقیه رو خاموش کن، بعد دیالوگ و فقط همین پنل رو روشن کن
    // false: کل دیالوگ بسته می‌شه
    private void ErrorPanel(bool status)
    {
        HideAllPanels();

        if (dialogPanel != null) dialogPanel.SetActive(status);
        if (connectionErrorPanel != null) connectionErrorPanel.SetActive(status);
    }

    private void LoadingPanel(bool status)
    {
        HideAllPanels();

        if (dialogPanel != null) dialogPanel.SetActive(status);
        if (lodingPanel != null) lodingPanel.SetActive(status);
    }

    private void ThanksPanel(bool status)
    {
        HideAllPanels();

        if (dialogPanel != null) dialogPanel.SetActive(status);
        if (thankYouPanel != null) thankYouPanel.SetActive(status);
    }

    private void SuccessPanel(bool status)
    {
        HideAllPanels();

        if (dialogPanel != null) dialogPanel.SetActive(status);
        if (successPanel != null) successPanel.SetActive(status);
    }
}
