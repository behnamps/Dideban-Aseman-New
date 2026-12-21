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
    [Tooltip("مقدار طلایی که پس از خرید موفق به بازیکن داده می‌شود")]
    public int goldReward;

    [Header("Button")]
    [Tooltip("دکمه خرید همین محصول")]
    public Button buyButton;
}

public class ShopManager : MonoBehaviour
{
    [Header("UI Panels")]
    [SerializeField] private GameObject dialogPanel;
    [SerializeField] private GameObject connectionErrorPanel;
    [SerializeField] private GameObject lodingPanel;
    [SerializeField] private GameObject thankYouPanel;

    [Header("Four Consumable Products")]
    [Tooltip("برای هر یک از چهار محصول، شناسه بازار، مقدار طلا و دکمه را در Inspector تنظیم کن.")]
    [SerializeField] private List<ConsumableShopProduct> consumableProducts =
        new List<ConsumableShopProduct>();

    [SerializeField] private PurchaseManager __purchaseManager;

    // فقط یک خرید یا بازیابی خرید در هر لحظه مجاز است.
    private bool isBuying;

    // توکن خرید قبل از ثبت پاداش و Consume ذخیره می‌شود تا پس از بسته‌شدن ناگهانی بازی بازیابی شود.
    private const string PendingConsumeTokenKey = "shop_pending_consume_token";
    private const string PendingConsumeProductKey = "shop_pending_consume_product";

    private void Awake()
    {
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

        if (consumableProducts == null || consumableProducts.Count != 4)
            Debug.LogWarning("ShopManager: باید دقیقاً چهار محصول مصرف‌شدنی در Inspector تنظیم شود.", this);

        CloseDialog();
    }

    // خریدهای مصرف‌شدنی جامانده در شروع بازی هم بازیابی می‌شوند.
    private async void Start()
    {
        if (_purchaseManager == null)
        {
            Debug.LogError("ShopManager: PurchaseManager در Inspector تنظیم نشده است.", this);
            return;
        }

        isBuying = true;

        try
        {
            if (!await _purchaseManager.Init())
                return;

            if (!await RecoverPendingConsumables())
            {
                Debug.LogWarning(
                    "ShopManager: بعضی خریدهای مصرف‌شدنی هنوز در انتظار Consume هستند.",
                    this);
            }
        }
        catch (System.Exception e)
        {
            Debug.LogException(e, this);
        }
        finally
        {
            isBuying = false;
        }
    }

    // ------------------------------------------------------------
    // خرید یک محصول مصرف‌شدنی
    // ------------------------------------------------------------

    private async void BuyConsumable(ConsumableShopProduct product)
    {
        if (isBuying || product == null)
            return;

        if (string.IsNullOrWhiteSpace(product.productId) || product.goldReward < 0)
        {
            Debug.LogWarning("ShopManager: تنظیمات محصول مصرف‌شدنی معتبر نیست.", this);
            ErrorPanel(true);
            return;
        }

        if (_purchaseManager == null)
        {
            Debug.LogError("ShopManager: PurchaseManager تنظیم نشده است.", this);
            ErrorPanel(true);
            return;
        }

        isBuying = true;
        LoadingPanel(true);

        if (product.buyButton != null)
            product.buyButton.interactable = false;

        try
        {
            if (!await _purchaseManager.Init())
            {
                ErrorPanel(true);
                return;
            }

            // پیش از خرید جدید، خریدهای مصرف‌نشده قبلی تعیین‌تکلیف می‌شوند.
            if (!await RecoverPendingConsumables())
            {
                Debug.LogWarning("ShopManager: خرید قبلی هنوز در انتظار Consume است.", this);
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

            // اگر پاسخ خرید توکن نداشت، خریدهای ثبت‌شده در بازار را بررسی می‌کنیم.
            if (string.IsNullOrEmpty(token))
                token = await _purchaseManager.RecoverPurchase(product.productId);

            if (string.IsNullOrEmpty(token))
            {
                // خرید لغو شده یا بازار هنوز خرید موفقی ثبت نکرده است.
                CloseDialog();
                return;
            }

            bool consumed = await ProcessConsumablePurchase(product, token);

            // پاداش ثبت شده است؛ اگر Consume موقتاً شکست خورده باشد، توکن برای بازیابی می‌ماند.
            if (!consumed)
                Debug.LogWarning("ShopManager: طلا ثبت شد؛ Consume در شروع بعدی بازی دوباره تلاش می‌شود.", this);

            ThanksPanel(true);
        }
        catch (System.Exception e)
        {
            Debug.LogException(e, this);
            ErrorPanel(true);
        }
        finally
        {
            isBuying = false;

            if (product.buyButton != null)
                product.buyButton.interactable = true;
        }
    }

    // ------------------------------------------------------------
    // بازیابی خریدهای مصرف‌نشده
    // ------------------------------------------------------------

    private async Task<bool> RecoverPendingConsumables()
    {
        string pendingToken = SecurePrefs.GetString(PendingConsumeTokenKey, "");
        string pendingProductId = SecurePrefs.GetString(PendingConsumeProductKey, "");

        // ابتدا توکنی را بررسی می‌کنیم که پیش از بسته‌شدن قبلی بازی ذخیره شده بود.
        if (!string.IsNullOrEmpty(pendingToken))
        {
            ConsumableShopProduct pendingProduct = FindConsumableProduct(pendingProductId);

            if (pendingProduct == null)
            {
                Debug.LogError(
                    "ShopManager: محصول خرید قبلی در لیست چهار محصول پیدا نشد: " + pendingProductId,
                    this);
                return false;
            }

            bool? isPending = await _purchaseManager.IsPurchasePending(
                pendingProductId,
                pendingToken
            );

            if (!isPending.HasValue)
                return false;

            if (!isPending.Value)
            {
                // اگر بازار دیگر این توکن را pending نمی‌داند، Consume انجام شده است.
                // پاداش پیش از درخواست Consume ثبت شده بود.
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

        // خریدهایی را هم پیدا می‌کنیم که بازی پیش از ذخیره توکن بسته شده باشد.
        if (consumableProducts == null)
            return true;

        foreach (ConsumableShopProduct product in consumableProducts)
        {
            if (product == null || string.IsNullOrWhiteSpace(product.productId))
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

        // DataManager تضمین می‌کند یک توکن خرید دوبار طلا دریافت نکند.
        bool rewardAdded = DataManager.AddGoldForPurchaseOnce(
            token,
            product.goldReward
        );

        if (rewardAdded)
            Debug.Log("ShopManager: Gold reward added: " + product.goldReward);
        else
            Debug.Log("ShopManager: Reward already recorded for this purchase token.");

        var consumeResult = await _purchaseManager.Consume(token);

        if (consumeResult.status == Status.Success)
        {
            ClearPendingConsume(token);
            return true;
        }

        Debug.LogWarning("ShopManager: Consume failed: " + consumeResult.message, this);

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

        // توکن در SecurePrefs می‌ماند تا در شروع بعدی بازی یا خرید بعدی دوباره تلاش شود.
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

    public void CloseDialog()
    {
        HideAllPanels();

        if (dialogPanel != null)
            dialogPanel.SetActive(false);
    }

    private void HideAllPanels()
    {
        if (lodingPanel != null) lodingPanel.SetActive(false);
        if (thankYouPanel != null) thankYouPanel.SetActive(false);
        if (connectionErrorPanel != null) connectionErrorPanel.SetActive(false);
    }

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
}
