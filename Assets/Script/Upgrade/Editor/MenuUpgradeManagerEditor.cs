using System;
using System.Globalization;
using UnityEditor;
using UnityEngine;

// ابزار اختصاصی بالانس ارتقاها؛ فقط در Unity Editor اجرا می‌شود.
[CustomEditor(typeof(MenuUpgradeManager))]
public class MenuUpgradeManagerEditor : Editor
{
    private static readonly string[] WeaponNames =
    {
        "اتوکنون",
        "هوی‌کنون",
        "راکت لانچر",
        "هومینگ میسل"
    };

    private const int MaxPreviewLevel = 200;

    private SerializedProperty damageUpgrade;
    private SerializedProperty ammoUpgrade;
    private SerializedProperty healthUpgrade;
    private SerializedProperty baseAmmo;
    private SerializedProperty baseDamage;
    private SerializedProperty upgradeCards;

    private int previewThroughLevel = 40;
    private bool showTables;

    private Vector2 damageScroll;
    private Vector2 ammoScroll;
    private Vector2 healthScroll;

    private GUIStyle tableHeaderStyle;
    private GUIStyle tableCellStyle;

    private void OnEnable()
    {
        damageUpgrade = serializedObject.FindProperty("damageUpgrade");
        ammoUpgrade = serializedObject.FindProperty("ammoUpgrade");
        healthUpgrade = serializedObject.FindProperty("healthUpgrade");
        baseAmmo = serializedObject.FindProperty("baseAmmo");
        baseDamage = serializedObject.FindProperty("baseDamage");
        upgradeCards = serializedObject.FindProperty("upgradeCards");
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        EnsureStyles();

        DrawHeader();

        // ترتیب ثابت و واضح: Damage، Ammo، Health
        DrawUpgradeProfile(
            damageUpgrade,
            "01  |  ارتقای دمیج",
            "ضریب دمیج همه سلاح‌ها = Base Value + (Value Per Level × Level)");

        DrawUpgradeProfile(
            ammoUpgrade,
            "02  |  ارتقای مهمات",
            "ضریب مهمات همه سلاح‌ها = Base Value + (Value Per Level × Level)");

        DrawUpgradeProfile(
            healthUpgrade,
            "03  |  ارتقای سلامت پایگاه",
            "HP پایگاه = گرد کردن Base Value + (Value Per Level × Level)");

        DrawWeaponBaseStats();
        DrawUpgradeCards();
        DrawPreviewControls();

        serializedObject.ApplyModifiedProperties();

        if (showTables)
        {
            // داده‌ها از SerializedProperty خوانده می‌شوند؛ جدول همیشه با مقادیر فعلی هماهنگ است.
            DrawDamageTable();
            DrawAmmoTable();
            DrawHealthTable();
        }
    }

    private void DrawHeader()
    {
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);

        EditorGUILayout.LabelField(
            "SKYWARDEN  |  UPGRADE BALANCE WORKBENCH",
            EditorStyles.largeLabel);

        EditorGUILayout.LabelField(
            "پنل تنظیم و محاسبه اقتصاد ارتقاها",
            EditorStyles.boldLabel);

        EditorGUILayout.HelpBox(
            "پارامترهای ارتقا را در بخش‌های زیر تنظیم کن. جدول‌ها دقیقاً از فرمول‌های فعلی MenuUpgradeManager و RoundManager استفاده می‌کنند و هیچ داده‌ای از بازی یا ذخیره بازیکن را تغییر نمی‌دهند.",
            MessageType.Info);

        EditorGUILayout.EndVertical();
        EditorGUILayout.Space(4);
    }

    private void DrawUpgradeProfile(SerializedProperty profile, string title, string formula)
    {
        if (profile == null)
        {
            EditorGUILayout.HelpBox("بخش تنظیمات پیدا نشد: " + title, MessageType.Error);
            return;
        }

        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(formula, MessageType.None);

        DrawTwoFields(
            profile.FindPropertyRelative("maxLevel"),
            new GUIContent("حداکثر لول"),
            profile.FindPropertyRelative("basePrice"),
            new GUIContent("قیمت پایه"));

        DrawTwoFields(
            profile.FindPropertyRelative("priceGrowth"),
            new GUIContent("Price Growth  (مثلاً 1.25)"),
            profile.FindPropertyRelative("baseValue"),
            new GUIContent("Base Value"));

        EditorGUILayout.PropertyField(
            profile.FindPropertyRelative("valuePerLevel"),
            new GUIContent("Value Per Level", "مقداری که با هر لول به Base Value اضافه می‌شود."));

        EditorGUILayout.EndVertical();
        EditorGUILayout.Space(3);
    }

    private void DrawTwoFields(
        SerializedProperty first,
        GUIContent firstLabel,
        SerializedProperty second,
        GUIContent secondLabel)
    {
        EditorGUILayout.BeginHorizontal();

        if (first != null)
            EditorGUILayout.PropertyField(first, firstLabel);

        if (second != null)
            EditorGUILayout.PropertyField(second, secondLabel);

        EditorGUILayout.EndHorizontal();
    }

    private void DrawWeaponBaseStats()
    {
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField("04  |  مقادیر پایه هر سلاح", EditorStyles.boldLabel);

        EditorGUILayout.HelpBox(
            "این مقادیر قبل از اعمال ارتقای دائمی هستند. ترتیب دقیقاً مطابق شناسه‌هایی است که Weapon Scriptها و RoundManager استفاده می‌کنند.",
            MessageType.None);

        DrawBaseStatsHeader();

        int count = Mathf.Min(
            WeaponNames.Length,
            Mathf.Max(baseAmmo != null ? baseAmmo.arraySize : 0,
                      baseDamage != null ? baseDamage.arraySize : 0));

        for (int i = 0; i < count; i++)
        {
            EditorGUILayout.BeginHorizontal();

            GUILayout.Label(WeaponNames[i], GUILayout.Width(125));

            if (baseAmmo != null && i < baseAmmo.arraySize)
            {
                EditorGUILayout.PropertyField(
                    baseAmmo.GetArrayElementAtIndex(i),
                    GUIContent.none,
                    GUILayout.MinWidth(55));
            }

            if (baseDamage != null && i < baseDamage.arraySize)
            {
                EditorGUILayout.PropertyField(
                    baseDamage.GetArrayElementAtIndex(i),
                    GUIContent.none,
                    GUILayout.MinWidth(55));
            }

            EditorGUILayout.EndHorizontal();
        }

        if (count != WeaponNames.Length)
        {
            EditorGUILayout.HelpBox(
                "تعداد خانه‌های آرایه مهمات یا دمیج با تعداد سلاح‌ها هماهنگ نیست. OnValidate باید آن را اصلاح کند.",
                MessageType.Warning);
        }

        EditorGUILayout.EndVertical();
        EditorGUILayout.Space(3);
    }

    private void DrawBaseStatsHeader()
    {
        EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
        GUILayout.Label("سلاح", EditorStyles.boldLabel, GUILayout.Width(125));
        GUILayout.Label("مهمات پایه", EditorStyles.boldLabel, GUILayout.MinWidth(55));
        GUILayout.Label("دمیج پایه", EditorStyles.boldLabel, GUILayout.MinWidth(55));
        EditorGUILayout.EndHorizontal();
    }

    private void DrawUpgradeCards()
    {
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField("05  |  اتصال کارت‌های ارتقا", EditorStyles.boldLabel);

        EditorGUILayout.HelpBox(
            "کارت‌ها بر اساس نوع ارتقا مرتب نمایش داده می‌شوند؛ نوع کارت را با نوع دکمه و متن‌های همان کارت هماهنگ نگه دار.",
            MessageType.None);

        DrawCardByType(0, "کارت دمیج");
        DrawCardByType(1, "کارت مهمات");
        DrawCardByType(2, "کارت سلامت");

        EditorGUILayout.EndVertical();
        EditorGUILayout.Space(3);
    }

    private void DrawCardByType(int expectedType, string title)
    {
        if (upgradeCards == null)
            return;

        int matchingIndex = -1;
        int matches = 0;

        for (int i = 0; i < upgradeCards.arraySize; i++)
        {
            SerializedProperty card = upgradeCards.GetArrayElementAtIndex(i);
            SerializedProperty type = card.FindPropertyRelative("type");

            if (type != null && type.enumValueIndex == expectedType)
            {
                if (matchingIndex < 0)
                    matchingIndex = i;

                matches++;
            }
        }

        if (matchingIndex < 0)
        {
            EditorGUILayout.HelpBox(
                title + " پیدا نشد. مقدار Type کارت را بررسی کن.",
                MessageType.Warning);
            return;
        }

        SerializedProperty selectedCard = upgradeCards.GetArrayElementAtIndex(matchingIndex);

        EditorGUILayout.BeginVertical(EditorStyles.textArea);
        EditorGUILayout.LabelField(title, EditorStyles.boldLabel);

        EditorGUILayout.PropertyField(
            selectedCard.FindPropertyRelative("type"),
            new GUIContent("نوع ارتقا"));

        EditorGUILayout.PropertyField(
            selectedCard.FindPropertyRelative("button"),
            new GUIContent("دکمه خرید"));

        EditorGUILayout.PropertyField(
            selectedCard.FindPropertyRelative("currentLevelText"),
            new GUIContent("متن لول فعلی"));

        EditorGUILayout.PropertyField(
            selectedCard.FindPropertyRelative("nextLevelText"),
            new GUIContent("متن لول بعدی"));

        EditorGUILayout.PropertyField(
            selectedCard.FindPropertyRelative("costText"),
            new GUIContent("متن قیمت"));

        EditorGUILayout.PropertyField(
            selectedCard.FindPropertyRelative("shopPanel"),
            new GUIContent("پنل فروشگاه"));

        if (matches > 1)
        {
            EditorGUILayout.HelpBox(
                "چند کارت با این نوع ارتقا ثبت شده است. فقط اولین کارت نمایش داده شد؛ نوع کارت‌های تکراری را اصلاح کن.",
                MessageType.Warning);
        }

        EditorGUILayout.EndVertical();
    }

    private void DrawPreviewControls()
    {
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField("06  |  محاسبه و پیش‌نمایش بالانس", EditorStyles.boldLabel);

        EditorGUILayout.HelpBox(
            "جدول از لول صفر شروع می‌شود. در هر ردیف، مقدار نهایی همان لول، هزینه خرید لول بعدی و مجموع هزینه‌ای که تا آن لول پرداخت شده نمایش داده می‌شود.",
            MessageType.None);

        EditorGUILayout.BeginHorizontal();

        previewThroughLevel = EditorGUILayout.IntField(
            new GUIContent("نمایش تا لول"),
            previewThroughLevel);

        previewThroughLevel = Mathf.Clamp(previewThroughLevel, 1, MaxPreviewLevel);

        if (GUILayout.Button("محاسبه / نوسازی جدول‌ها", GUILayout.Height(24)))
            showTables = true;

        if (GUILayout.Button("بستن جدول‌ها", GUILayout.Height(24), GUILayout.Width(95)))
            showTables = false;

        EditorGUILayout.EndHorizontal();

        EditorGUILayout.LabelField(
            "سقف نمایش: " + previewThroughLevel + " لول  |  حداکثر قابل نمایش: " + MaxPreviewLevel,
            EditorStyles.miniLabel);

        EditorGUILayout.EndVertical();
        EditorGUILayout.Space(3);
    }

    private void DrawDamageTable()
    {
        DrawTableSection(
            "جدول دمیج",
            "دمیج هر سلاح = دمیج پایه همان سلاح × ضریب دمیج ارتقا",
            ref damageScroll);

        SerializedProperty profile = damageUpgrade;
        if (profile == null)
            return;

        int maxLevel = GetInt(profile, "maxLevel", 1);
        int lastLevel = Mathf.Min(maxLevel, previewThroughLevel);

        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField("مقادیر دمیج سلاح‌ها در هر لول", EditorStyles.boldLabel);

        if (maxLevel > previewThroughLevel)
            EditorGUILayout.HelpBox("حداکثر لول این ارتقا " + maxLevel + " است؛ در حال حاضر فقط تا لول " + previewThroughLevel + " نمایش داده می‌شود.", MessageType.Info);

        string[] headers =
        {
            "لول",
            "ضریب",
            "اتوکنون",
            "هوی‌کنون",
            "راکت",
            "هومینگ",
            "قیمت لول بعد",
            "هزینه تجمعی"
        };

        float[] widths = { 42, 68, 80, 80, 80, 80, 95, 100 };

        damageScroll = EditorGUILayout.BeginScrollView(
            damageScroll, true, true, GUILayout.Height(290));

        DrawTableHeader(headers, widths);

        float baseValue = GetFloat(profile, "baseValue", 1f);
        float valuePerLevel = GetFloat(profile, "valuePerLevel", 0.1f);
        int basePrice = GetInt(profile, "basePrice", 0);
        float growth = GetFloat(profile, "priceGrowth", 1f);

        long totalSpent = 0;

        for (int level = 0; level <= lastLevel; level++)
        {
            float multiplier = CalculateUpgradeValue(baseValue, valuePerLevel, level);
            int nextPrice = CalculatePrice(basePrice, growth, level);
            bool isMax = level >= maxLevel;

            string[] cells =
            {
                level.ToString(CultureInfo.InvariantCulture),
                FormatFloat(multiplier) + "x",
                FormatFloat(GetBaseDamage(0) * multiplier),
                FormatFloat(GetBaseDamage(1) * multiplier),
                FormatFloat(GetBaseDamage(2) * multiplier),
                FormatFloat(GetBaseDamage(3) * multiplier),
                isMax ? "حداکثر" : FormatInt(nextPrice),
                FormatLong(totalSpent)
            };

            DrawTableRow(cells, widths);

            if (!isMax)
                totalSpent += nextPrice;
        }

        EditorGUILayout.EndScrollView();
        EditorGUILayout.EndVertical();
        EditorGUILayout.Space(3);
    }

    private void DrawAmmoTable()
    {
        DrawTableSection(
            "جدول مهمات",
            "مهمات نهایی هر سلاح = گرد کردن (مهمات پایه همان سلاح × ضریب مهمات ارتقا)",
            ref ammoScroll);

        SerializedProperty profile = ammoUpgrade;
        if (profile == null)
            return;

        int maxLevel = GetInt(profile, "maxLevel", 1);
        int lastLevel = Mathf.Min(maxLevel, previewThroughLevel);

        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField("مهمات شروع هر سلاح در هر لول", EditorStyles.boldLabel);

        if (maxLevel > previewThroughLevel)
            EditorGUILayout.HelpBox("حداکثر لول این ارتقا " + maxLevel + " است؛ در حال حاضر فقط تا لول " + previewThroughLevel + " نمایش داده می‌شود.", MessageType.Info);

        string[] headers =
        {
            "لول",
            "ضریب",
            "اتوکنون",
            "هوی‌کنون",
            "راکت",
            "هومینگ",
            "قیمت لول بعد",
            "هزینه تجمعی"
        };

        float[] widths = { 42, 68, 80, 80, 80, 80, 95, 100 };

        ammoScroll = EditorGUILayout.BeginScrollView(
            ammoScroll, true, true, GUILayout.Height(290));

        DrawTableHeader(headers, widths);

        float baseValue = GetFloat(profile, "baseValue", 1f);
        float valuePerLevel = GetFloat(profile, "valuePerLevel", 0.1f);
        int basePrice = GetInt(profile, "basePrice", 0);
        float growth = GetFloat(profile, "priceGrowth", 1f);

        long totalSpent = 0;

        for (int level = 0; level <= lastLevel; level++)
        {
            float multiplier = CalculateUpgradeValue(baseValue, valuePerLevel, level);
            int nextPrice = CalculatePrice(basePrice, growth, level);
            bool isMax = level >= maxLevel;

            string[] cells =
            {
                level.ToString(CultureInfo.InvariantCulture),
                FormatFloat(multiplier) + "x",
                FormatInt(Mathf.RoundToInt(GetBaseAmmo(0) * multiplier)),
                FormatInt(Mathf.RoundToInt(GetBaseAmmo(1) * multiplier)),
                FormatInt(Mathf.RoundToInt(GetBaseAmmo(2) * multiplier)),
                FormatInt(Mathf.RoundToInt(GetBaseAmmo(3) * multiplier)),
                isMax ? "حداکثر" : FormatInt(nextPrice),
                FormatLong(totalSpent)
            };

            DrawTableRow(cells, widths);

            if (!isMax)
                totalSpent += nextPrice;
        }

        EditorGUILayout.EndScrollView();
        EditorGUILayout.EndVertical();
        EditorGUILayout.Space(3);
    }

    private void DrawHealthTable()
    {
        DrawTableSection(
            "جدول سلامت پایگاه",
            "HP پایگاه = بیشینه ۱ و گرد کردن (Base Value + Value Per Level × Level)",
            ref healthScroll);

        SerializedProperty profile = healthUpgrade;
        if (profile == null)
            return;

        int maxLevel = GetInt(profile, "maxLevel", 1);
        int lastLevel = Mathf.Min(maxLevel, previewThroughLevel);

        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField("HP نهایی پایگاه در هر لول", EditorStyles.boldLabel);

        if (maxLevel > previewThroughLevel)
            EditorGUILayout.HelpBox("حداکثر لول این ارتقا " + maxLevel + " است؛ در حال حاضر فقط تا لول " + previewThroughLevel + " نمایش داده می‌شود.", MessageType.Info);

        string[] headers = { "لول", "HP پایگاه", "قیمت لول بعد", "هزینه تجمعی" };
        float[] widths = { 65, 110, 125, 125 };

        healthScroll = EditorGUILayout.BeginScrollView(
            healthScroll, true, true, GUILayout.Height(290));

        DrawTableHeader(headers, widths);

        float baseValue = GetFloat(profile, "baseValue", 100f);
        float valuePerLevel = GetFloat(profile, "valuePerLevel", 10f);
        int basePrice = GetInt(profile, "basePrice", 0);
        float growth = GetFloat(profile, "priceGrowth", 1f);

        long totalSpent = 0;

        for (int level = 0; level <= lastLevel; level++)
        {
            int hp = Mathf.Max(
                1,
                Mathf.RoundToInt(CalculateUpgradeValue(baseValue, valuePerLevel, level)));

            int nextPrice = CalculatePrice(basePrice, growth, level);
            bool isMax = level >= maxLevel;

            string[] cells =
            {
                level.ToString(CultureInfo.InvariantCulture),
                FormatInt(hp),
                isMax ? "حداکثر" : FormatInt(nextPrice),
                FormatLong(totalSpent)
            };

            DrawTableRow(cells, widths);

            if (!isMax)
                totalSpent += nextPrice;
        }

        EditorGUILayout.EndScrollView();
        EditorGUILayout.EndVertical();
        EditorGUILayout.Space(3);
    }

    private void DrawTableSection(string title, string formula, ref Vector2 scroll)
    {
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
        EditorGUILayout.LabelField(formula, EditorStyles.miniLabel);
        EditorGUILayout.EndVertical();
    }

    private void DrawTableHeader(string[] cells, float[] widths)
    {
        EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);

        for (int i = 0; i < cells.Length; i++)
            GUILayout.Label(cells[i], tableHeaderStyle, GUILayout.Width(widths[i]), GUILayout.Height(30));

        EditorGUILayout.EndHorizontal();
    }

    private void DrawTableRow(string[] cells, float[] widths)
    {
        EditorGUILayout.BeginHorizontal();

        for (int i = 0; i < cells.Length; i++)
            GUILayout.Label(cells[i], tableCellStyle, GUILayout.Width(widths[i]), GUILayout.Height(23));

        EditorGUILayout.EndHorizontal();
    }

    private void EnsureStyles()
    {
        if (tableHeaderStyle == null)
        {
            tableHeaderStyle = new GUIStyle(EditorStyles.miniLabel)
            {
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true
            };
        }

        if (tableCellStyle == null)
        {
            tableCellStyle = new GUIStyle(EditorStyles.label)
            {
                alignment = TextAnchor.MiddleCenter,
                clipping = TextClipping.Clip
            };
        }
    }

    private int GetBaseAmmo(int index)
    {
        if (baseAmmo == null || index < 0 || index >= baseAmmo.arraySize)
            return 0;

        return Mathf.Max(0, baseAmmo.GetArrayElementAtIndex(index).intValue);
    }

    private float GetBaseDamage(int index)
    {
        if (baseDamage == null || index < 0 || index >= baseDamage.arraySize)
            return 0f;

        return Mathf.Max(0f, baseDamage.GetArrayElementAtIndex(index).floatValue);
    }

    private static float CalculateUpgradeValue(float baseValue, float valuePerLevel, int level)
    {
        return Mathf.Max(0f, baseValue + valuePerLevel * level);
    }

    // همان فرمول MenuUpgradeManager.GetPrice، همراه با سقف ایمنی آن
    private static int CalculatePrice(int basePrice, float priceGrowth, int currentLevel)
    {
        basePrice = Mathf.Max(0, basePrice);
        priceGrowth = Mathf.Max(1f, priceGrowth);
        currentLevel = Mathf.Max(0, currentLevel);

        double price = basePrice * Math.Pow(priceGrowth, currentLevel);

        if (double.IsNaN(price) || price < 0d)
            return 0;

        if (double.IsInfinity(price) || price > 999999999d)
            return 999999999;

        return (int)Math.Round(price);
    }

    private static int GetInt(SerializedProperty parent, string name, int fallback)
    {
        SerializedProperty property = parent != null ? parent.FindPropertyRelative(name) : null;
        return property != null ? property.intValue : fallback;
    }

    private static float GetFloat(SerializedProperty parent, string name, float fallback)
    {
        SerializedProperty property = parent != null ? parent.FindPropertyRelative(name) : null;
        return property != null ? property.floatValue : fallback;
    }

    private static string FormatFloat(float value)
    {
        return value.ToString("0.###", CultureInfo.InvariantCulture);
    }

    private static string FormatInt(int value)
    {
        return value.ToString("N0", CultureInfo.InvariantCulture);
    }

    private static string FormatLong(long value)
    {
        return value.ToString("N0", CultureInfo.InvariantCulture);
    }
}
