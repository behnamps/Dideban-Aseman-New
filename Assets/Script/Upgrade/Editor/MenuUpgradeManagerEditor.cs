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
        "Auto Cannon",
        "Heavy Cannon",
        "Rocket Launcher",
        "Homing Missile"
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

    private GUIStyle titleStyle;
    private GUIStyle sectionTitleStyle;
    private GUIStyle weaponLabelStyle;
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

        float previousLabelWidth = EditorGUIUtility.labelWidth;
        EditorGUIUtility.labelWidth = 125f;

        DrawHeader();

        // ترتیب ثابت و واضح: Damage، Ammo، Health
        DrawUpgradeProfile(
            damageUpgrade,
            "01  |  DAMAGE UPGRADE",
            "Damage multiplier = Base Value + (Value Per Level x Level)");

        DrawUpgradeProfile(
            ammoUpgrade,
            "02  |  AMMO UPGRADE",
            "Ammo multiplier = Base Value + (Value Per Level x Level)");

        DrawUpgradeProfile(
            healthUpgrade,
            "03  |  BASE HEALTH UPGRADE",
            "Fort HP = RoundToInt(Base Value + Value Per Level x Level)");

        DrawWeaponBaseStats();
        DrawUpgradeCards();
        DrawPreviewControls();

        serializedObject.ApplyModifiedProperties();

        if (showTables)
        {
            DrawDamageTable();
            DrawAmmoTable();
            DrawHealthTable();
        }

        EditorGUIUtility.labelWidth = previousLabelWidth;
    }

    private void DrawHeader()
    {
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);

        EditorGUILayout.LabelField(
            "SKYWARDEN  |  UPGRADE BALANCE WORKBENCH",
            titleStyle);

        EditorGUILayout.LabelField(
            "Upgrade tuning and level progression preview",
            sectionTitleStyle);

        EditorGUILayout.HelpBox(
            "Tune the upgrade profiles below. Preview tables use the same formulas as MenuUpgradeManager and RoundManager. This tool does not modify player save data.",
            MessageType.Info);

        EditorGUILayout.EndVertical();
        EditorGUILayout.Space(4);
    }

    private void DrawUpgradeProfile(SerializedProperty profile, string title, string formula)
    {
        if (profile == null)
        {
            EditorGUILayout.HelpBox("Upgrade settings not found: " + title, MessageType.Error);
            return;
        }

        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField(title, sectionTitleStyle);
        EditorGUILayout.HelpBox(formula, MessageType.None);

        DrawTwoFields(
            profile.FindPropertyRelative("maxLevel"),
            new GUIContent("Max Level"),
            profile.FindPropertyRelative("basePrice"),
            new GUIContent("Base Price", "Price paid to upgrade from level 0 to level 1."));

        DrawTwoFields(
            profile.FindPropertyRelative("priceGrowth"),
            new GUIContent("Price Growth", "Example: 1.25 increases each next upgrade price by 25%. Minimum value is 1."),
            profile.FindPropertyRelative("baseValue"),
            new GUIContent("Base Value", "Level 0 value. For Damage and Ammo this is the base multiplier; for Health this is the base HP."));

        EditorGUILayout.PropertyField(
            profile.FindPropertyRelative("valuePerLevel"),
            new GUIContent("Value Per Level", "Added to Base Value for each purchased level."));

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
        EditorGUILayout.LabelField("04  |  BASE WEAPON STATS", sectionTitleStyle);

        EditorGUILayout.HelpBox(
            "Values before permanent upgrades. Weapon order matches the IDs used by the weapon scripts and RoundManager.",
            MessageType.None);

        DrawBaseStatsHeader();

        int ammoCount = baseAmmo != null ? baseAmmo.arraySize : 0;
        int damageCount = baseDamage != null ? baseDamage.arraySize : 0;
        int count = Mathf.Min(WeaponNames.Length, Mathf.Min(ammoCount, damageCount));

        for (int i = 0; i < count; i++)
        {
            EditorGUILayout.BeginHorizontal();

            GUILayout.Label(WeaponNames[i], weaponLabelStyle, GUILayout.Width(125));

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
                "Ammo or damage array does not contain all four weapons. Check OnValidate.",
                MessageType.Warning);
        }

        EditorGUILayout.EndVertical();
        EditorGUILayout.Space(3);
    }

    private void DrawBaseStatsHeader()
    {
        EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
        GUILayout.Label("Weapon", EditorStyles.boldLabel, GUILayout.Width(125));
        GUILayout.Label("Base Ammo", EditorStyles.boldLabel, GUILayout.MinWidth(55));
        GUILayout.Label("Base Damage", EditorStyles.boldLabel, GUILayout.MinWidth(55));
        EditorGUILayout.EndHorizontal();
    }

    private void DrawUpgradeCards()
    {
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField("05  |  UPGRADE CARD REFERENCES", sectionTitleStyle);

        EditorGUILayout.HelpBox(
            "Cards are grouped by upgrade type. Assign the matching button, labels, and shop panel to each card.",
            MessageType.None);

        DrawCardByType(0, "Damage Card");
        DrawCardByType(1, "Ammo Card");
        DrawCardByType(2, "Health Card");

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
                title + " was not found. Check the card Type.",
                MessageType.Warning);
            return;
        }

        SerializedProperty selectedCard = upgradeCards.GetArrayElementAtIndex(matchingIndex);

        EditorGUILayout.BeginVertical(EditorStyles.textArea);
        EditorGUILayout.LabelField(title, sectionTitleStyle);

        EditorGUILayout.PropertyField(
            selectedCard.FindPropertyRelative("type"),
            new GUIContent("Upgrade Type"));

        EditorGUILayout.PropertyField(
            selectedCard.FindPropertyRelative("button"),
            new GUIContent("Buy Button"));

        EditorGUILayout.PropertyField(
            selectedCard.FindPropertyRelative("currentLevelText"),
            new GUIContent("Current Level Text"));

        EditorGUILayout.PropertyField(
            selectedCard.FindPropertyRelative("nextLevelText"),
            new GUIContent("Next Level Text"));

        EditorGUILayout.PropertyField(
            selectedCard.FindPropertyRelative("costText"),
            new GUIContent("Cost Text"));

        EditorGUILayout.PropertyField(
            selectedCard.FindPropertyRelative("shopPanel"),
            new GUIContent("Shop Panel"));

        if (matches > 1)
        {
            EditorGUILayout.HelpBox(
                "More than one card uses this upgrade type. Only the first card is shown. Fix duplicate card types.",
                MessageType.Warning);
        }

        EditorGUILayout.EndVertical();
    }

    private void DrawPreviewControls()
    {
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField("06  |  BALANCE PREVIEW", sectionTitleStyle);

        EditorGUILayout.HelpBox(
            "Tables start at level 0. Each row shows the final stat at that level, the cost paid to reach that level, and the total spent so far.",
            MessageType.None);

        EditorGUILayout.BeginHorizontal();

        previewThroughLevel = EditorGUILayout.IntField(
            new GUIContent("Preview Through Level"),
            previewThroughLevel);

        previewThroughLevel = Mathf.Clamp(previewThroughLevel, 1, MaxPreviewLevel);

        if (GUILayout.Button("Generate / Refresh Tables", GUILayout.Height(24)))
            showTables = true;

        if (GUILayout.Button("Hide Tables", GUILayout.Height(24), GUILayout.Width(95)))
            showTables = false;

        EditorGUILayout.EndHorizontal();

        EditorGUILayout.LabelField(
            "Showing through level " + previewThroughLevel + "  |  Preview limit: " + MaxPreviewLevel,
            EditorStyles.miniLabel);

        EditorGUILayout.EndVertical();
        EditorGUILayout.Space(3);
    }

    private void DrawDamageTable()
    {
        SerializedProperty profile = damageUpgrade;
        if (profile == null)
            return;

        int maxLevel = GetInt(profile, "maxLevel", 1);
        int lastLevel = Mathf.Min(maxLevel, previewThroughLevel);

        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField("DAMAGE BY WEAPON", sectionTitleStyle);
        EditorGUILayout.LabelField(
            "Final Damage = Weapon Base Damage x Damage Multiplier",
            EditorStyles.miniLabel);

        if (maxLevel > previewThroughLevel)
            EditorGUILayout.HelpBox("Upgrade max level is " + maxLevel + ". Showing only through level " + previewThroughLevel + ".", MessageType.Info);

        string[] headers =
        {
            "Level",
            "Multiplier",
            "Auto Cannon",
            "Heavy Cannon",
            "Rocket",
            "Homing",
            "Cost to Reach Level",
            "Total Spent"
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

            // Cost paid to reach this level (level 0 is the starting state).
            int levelPrice = level > 0
                ? CalculatePrice(basePrice, growth, level - 1)
                : 0;

            if (level > 0)
                totalSpent += levelPrice;

            string[] cells =
            {
                level.ToString(CultureInfo.InvariantCulture),
                FormatFloat(multiplier) + "x",
                FormatFloat(GetBaseDamage(0) * multiplier),
                FormatFloat(GetBaseDamage(1) * multiplier),
                FormatFloat(GetBaseDamage(2) * multiplier),
                FormatFloat(GetBaseDamage(3) * multiplier),
                level == 0 ? "-" : FormatInt(levelPrice),
                FormatLong(totalSpent)
            };

            DrawTableRow(cells, widths);
        }

        EditorGUILayout.EndScrollView();
        EditorGUILayout.EndVertical();
        EditorGUILayout.Space(3);
    }

    private void DrawAmmoTable()
    {
        SerializedProperty profile = ammoUpgrade;
        if (profile == null)
            return;

        int maxLevel = GetInt(profile, "maxLevel", 1);
        int lastLevel = Mathf.Min(maxLevel, previewThroughLevel);

        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField("STARTING AMMO BY WEAPON", sectionTitleStyle);
        EditorGUILayout.LabelField(
            "Final Ammo = RoundToInt(Weapon Base Ammo x Ammo Multiplier)",
            EditorStyles.miniLabel);

        if (maxLevel > previewThroughLevel)
            EditorGUILayout.HelpBox("Upgrade max level is " + maxLevel + ". Showing only through level " + previewThroughLevel + ".", MessageType.Info);

        string[] headers =
        {
            "Level",
            "Multiplier",
            "Auto Cannon",
            "Heavy Cannon",
            "Rocket",
            "Homing",
            "Cost to Reach Level",
            "Total Spent"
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

            // Cost paid to reach this level (level 0 is the starting state).
            int levelPrice = level > 0
                ? CalculatePrice(basePrice, growth, level - 1)
                : 0;

            if (level > 0)
                totalSpent += levelPrice;

            string[] cells =
            {
                level.ToString(CultureInfo.InvariantCulture),
                FormatFloat(multiplier) + "x",
                FormatInt(Mathf.RoundToInt(GetBaseAmmo(0) * multiplier)),
                FormatInt(Mathf.RoundToInt(GetBaseAmmo(1) * multiplier)),
                FormatInt(Mathf.RoundToInt(GetBaseAmmo(2) * multiplier)),
                FormatInt(Mathf.RoundToInt(GetBaseAmmo(3) * multiplier)),
                level == 0 ? "-" : FormatInt(levelPrice),
                FormatLong(totalSpent)
            };

            DrawTableRow(cells, widths);
        }

        EditorGUILayout.EndScrollView();
        EditorGUILayout.EndVertical();
        EditorGUILayout.Space(3);
    }

    private void DrawHealthTable()
    {
        SerializedProperty profile = healthUpgrade;
        if (profile == null)
            return;

        int maxLevel = GetInt(profile, "maxLevel", 1);
        int lastLevel = Mathf.Min(maxLevel, previewThroughLevel);

        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField("FORT HP BY LEVEL", sectionTitleStyle);
        EditorGUILayout.LabelField(
            "Final HP = Max(1, RoundToInt(Base Value + Value Per Level x Level))",
            EditorStyles.miniLabel);

        if (maxLevel > previewThroughLevel)
            EditorGUILayout.HelpBox("Upgrade max level is " + maxLevel + ". Showing only through level " + previewThroughLevel + ".", MessageType.Info);

        string[] headers = { "Level", "Fort HP", "Cost to Reach Level", "Total Spent" };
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

            // Cost paid to reach this level (level 0 is the starting state).
            int levelPrice = level > 0
                ? CalculatePrice(basePrice, growth, level - 1)
                : 0;

            if (level > 0)
                totalSpent += levelPrice;

            string[] cells =
            {
                level.ToString(CultureInfo.InvariantCulture),
                FormatInt(hp),
                level == 0 ? "-" : FormatInt(levelPrice),
                FormatLong(totalSpent)
            };

            DrawTableRow(cells, widths);
        }

        EditorGUILayout.EndScrollView();
        EditorGUILayout.EndVertical();
        EditorGUILayout.Space(3);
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
            titleStyle = new GUIStyle(EditorStyles.largeLabel)
            {
                fontSize = 17,
                fontStyle = FontStyle.Bold
            };

            sectionTitleStyle = new GUIStyle(EditorStyles.boldLabel)
            {
                fontSize = 13,
                fontStyle = FontStyle.Bold
            };

            weaponLabelStyle = new GUIStyle(EditorStyles.label)
            {
                fontSize = 12,
                fontStyle = FontStyle.Bold
            };

            tableHeaderStyle = new GUIStyle(EditorStyles.miniLabel)
            {
                fontSize = 11,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true
            };
        }

        if (tableCellStyle == null)
        {
            tableCellStyle = new GUIStyle(EditorStyles.label)
            {
                fontSize = 12,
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
