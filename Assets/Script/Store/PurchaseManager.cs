using Bazaar.Data;
using Bazaar.Poolakey;
using Bazaar.Poolakey.Data;
using System.Threading.Tasks;
using UnityEngine;

public class PurchaseManager : MonoBehaviour
{
    // کلید برنامه از پنل پیشخان بازار (تب پرداخت درون برنامه‌ای)
    [SerializeField] private string appKey;

    private Payment _payment;

    // آیا الان به پولکی وصل هستیم یا نه
    private bool _isConnected;


    // ---------- اتصال ----------

    public async Task<bool> Init()
    {
        // اگه قبلاً وصل شدیم، دوباره وصل نمی‌شیم
        if (_isConnected) return true;

        var securityCheck = SecurityCheck.Enable(appKey);
        var paymentConfiguration = new PaymentConfiguration(securityCheck);
        _payment = new Payment(paymentConfiguration);

        var result = await _payment.Connect();
        _isConnected = result.status == Status.Success;

        if (!_isConnected)
            Debug.LogWarning("Poolakey connect failed: " + result.message);

        return _isConnected;
    }


    // ---------- خرید و مصرف ----------

    public async Task<Result<PurchaseInfo>> Purchase(string productId)
    {
        var result = await _payment.Purchase(productId);
        return result;
    }

    public async Task<Result<bool>> Consume(string purchaseToken)
    {
        var result = await _payment.Consume(purchaseToken);
        return result;
    }


    // ---------- پیدا کردن خرید ثبت‌شده در بازار ----------

    // لیست خریدهای بازیکن رو از بازار می‌گیره و دنبال این محصول می‌گرده
    // اگه پیدا کنه توکنش رو برمی‌گردونه، وگرنه متن خالی
    public async Task<string> RecoverPurchase(string productId)
    {
        if (!_isConnected || _payment == null)
            return "";

        var result = await _payment.GetPurchases();

        if (result.status != Status.Success || result.data == null)
        {
            Debug.LogWarning("GetPurchases failed: " + result.message);
            return "";
        }

        foreach (PurchaseInfo purchase in result.data)
        {
            if (purchase == null)
                continue;

            if (purchase.productId != productId)
                continue;

            if (string.IsNullOrEmpty(purchase.purchaseToken))
                continue;

            return purchase.purchaseToken;
        }

        return "";
    }

    // بررسی می‌کند یک خرید هنوز در فهرست خریدهای مصرف‌نشده بازار وجود دارد یا نه.
    // null یعنی دریافت فهرست خریدها ناموفق بوده و نمی‌توان با اطمینان تصمیم گرفت.
    public async Task<bool?> IsPurchasePending(string productId, string purchaseToken)
    {
        if (!_isConnected || _payment == null)
            return null;

        var result = await _payment.GetPurchases();

        if (result.status != Status.Success || result.data == null)
        {
            Debug.LogWarning("GetPurchases failed: " + result.message);
            return null;
        }

        foreach (PurchaseInfo purchase in result.data)
        {
            if (purchase == null)
                continue;

            if (purchase.productId == productId &&
                purchase.purchaseToken == purchaseToken)
            {
                return true;
            }
        }

        return false;
    }


    // ---------- مصرف خریدهای جامونده (فقط برای بسته‌های حمایتی) ----------

    // ابزار کمکی برای مصرف یک خرید جامانده از نوع Consumable.
    // برای محصولات دائمی (Non-Consumable) هرگز از این متد استفاده نکن.
    public async Task ConsumeLeftover(string productId)
    {
        string token = await RecoverPurchase(productId);

        if (token != "")
        {
            await Consume(token);
        }
    }


    void OnApplicationQuit()
    {
        _payment?.Disconnect();
    }
}