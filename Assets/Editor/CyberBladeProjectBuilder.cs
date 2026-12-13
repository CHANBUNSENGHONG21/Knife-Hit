using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

[InitializeOnLoad]
public static class CyberBladeProjectBuilder
{
    private const string SPRITES_DIR = "Assets/Sprites";
    private const string KNIVES_DIR = "Assets/Sprites/Knives";
    private const string PREFABS_DIR = "Assets/Prefabs";
    private const string LEVELS_DIR = "Assets/ScriptableObjects";
    private const string SCENES_DIR = "Assets/Scenes";
    private const string FONTS_DIR = "Assets/Fonts";

    // Bump this version to trigger an automatic one-time rebuild on domain reload
    private const int BUILD_VERSION = 15;

    private static TMP_FontAsset cyberFont;

    static CyberBladeProjectBuilder()
    {
        EditorApplication.delayCall += () =>
        {
            if ((!File.Exists("Assets/Scenes/MainGame.unity") || EditorPrefs.GetInt("CyberBlade_BuildVer", 0) < BUILD_VERSION)
                && !EditorApplication.isPlayingOrWillChangePlaymode)
            {
                BuildCompleteProject();
            }
        };
    }

    [MenuItem("Tools/CyberBlade/Build Complete Project")]
    public static void BuildCompleteProject()
    {
        EnsureFolders();
        EnsureTMPEssentials();
        EnsureCyberFont();
        SetupTagsAndSortingLayers();

        GenerateFuturisticSprites(
            out Sprite bgGridSprite,
            out Sprite orbitRingSprite,
            out Sprite coreSprite,
            out Sprite bladeSprite,
            out Sprite spawnRingSprite,
            out Sprite shardSprite,
            out Sprite ammoIconSprite,
            out Sprite cyberCardSprite,
            out Sprite radialGlowSprite,
            out Sprite moteSprite,
            out Sprite scanlineSprite);

        KnifeSkinData[] skins = GenerateKnifeSkins(bladeSprite);
        LevelData[] levels = Generate20Levels();

        CreatePrefabs(bladeSprite, shardSprite, ammoIconSprite, cyberCardSprite,
            out GameObject knifePrefab,
            out GameObject obstaclePrefab,
            out GameObject shardPrefab,
            out GameObject ammoIconPrefab,
            out GameObject levelBtnPrefab,
            out GameObject skinItemPrefab,
            out GameObject bossShieldPrefab);

        BuildMainGameScene(
            levels,
            skins,
            bgGridSprite,
            orbitRingSprite,
            coreSprite,
            spawnRingSprite,
            cyberCardSprite,
            radialGlowSprite,
            moteSprite,
            scanlineSprite,
            knifePrefab,
            obstaclePrefab,
            shardPrefab,
            ammoIconPrefab,
            levelBtnPrefab,
            skinItemPrefab,
            bossShieldPrefab);

        EditorPrefs.SetInt("CyberBlade_BuildVer", BUILD_VERSION);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("<color=#00F2FF>[CYBER BLADE // OVERDRIVE]</color> Futuristic redesign built! Press Play in MainGame.unity.");
    }

    private static void EnsureFolders()
    {
        string[] folders = { "Assets/_Scripts", PREFABS_DIR, LEVELS_DIR, SPRITES_DIR, "Assets/Audio", SCENES_DIR, "Assets/Editor", FONTS_DIR };
        foreach (string f in folders)
        {
            if (!Directory.Exists(f)) Directory.CreateDirectory(f);
        }
    }

    private static void EnsureCyberFont()
    {
        string fontAssetPath = $"{FONTS_DIR}/CyberTechFont SDF.asset";
        cyberFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fontAssetPath);
        if (cyberFont != null) return;

        try
        {
            string ttfDest = $"{FONTS_DIR}/CyberTechFont.ttf";
            if (!File.Exists(ttfDest))
            {
                string[] candidates =
                {
                    @"C:\Windows\Fonts\bahnschrift.ttf",
                    @"C:\Windows\Fonts\consolab.ttf",
                    @"C:\Windows\Fonts\segoeuib.ttf"
                };
                foreach (string src in candidates)
                {
                    if (File.Exists(src))
                    {
                        File.Copy(src, ttfDest, true);
                        break;
                    }
                }
            }

            if (File.Exists(ttfDest))
            {
                AssetDatabase.ImportAsset(ttfDest, ImportAssetOptions.ForceUpdate);
                Font sourceFont = AssetDatabase.LoadAssetAtPath<Font>(ttfDest);
                if (sourceFont != null)
                {
                    TMP_FontAsset created = TMP_FontAsset.CreateFontAsset(sourceFont);
                    if (created != null)
                    {
                        created.name = "CyberTechFont SDF";
                        AssetDatabase.CreateAsset(created, fontAssetPath);
                        if (created.atlasTexture != null)
                        {
                            created.atlasTexture.name = "CyberTechFont Atlas";
                            AssetDatabase.AddObjectToAsset(created.atlasTexture, fontAssetPath);
                        }
                        if (created.material != null)
                        {
                            created.material.name = "CyberTechFont Material";
                            AssetDatabase.AddObjectToAsset(created.material, fontAssetPath);
                        }
                        AssetDatabase.SaveAssets();
                        cyberFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fontAssetPath);
                    }
                }
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning($"[CyberBlade] Could not create custom TMP font, using default: {ex.Message}");
        }

        if (cyberFont == null)
            cyberFont = TMP_Settings.defaultFontAsset;
    }

    private static void EnsureTMPEssentials()
    {
        if (Directory.Exists("Assets/TextMesh Pro")) return;

        string tmpPackage = Path.GetFullPath("Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage");
        if (File.Exists(tmpPackage))
        {
#pragma warning disable CS0618
            AssetDatabase.ImportPackage(tmpPackage, false);
#pragma warning restore CS0618
        }
    }

    private static void SetupTagsAndSortingLayers()
    {
        SerializedObject tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);

        SerializedProperty tagsProp = tagManager.FindProperty("tags");
        AddTagIfMissing(tagsProp, "Core");
        AddTagIfMissing(tagsProp, "Blade");

        SerializedProperty sortingLayersProp = tagManager.FindProperty("m_SortingLayers");
        EnsureSortingLayer(sortingLayersProp, "Background");
        EnsureSortingLayer(sortingLayersProp, "Blades");
        EnsureSortingLayer(sortingLayersProp, "Core");

        tagManager.ApplyModifiedProperties();
    }

    private static void AddTagIfMissing(SerializedProperty tagsProp, string tag)
    {
        for (int i = 0; i < tagsProp.arraySize; i++)
        {
            if (tagsProp.GetArrayElementAtIndex(i).stringValue == tag) return;
        }
        int idx = tagsProp.arraySize;
        tagsProp.InsertArrayElementAtIndex(idx);
        tagsProp.GetArrayElementAtIndex(idx).stringValue = tag;
    }

    private static void EnsureSortingLayer(SerializedProperty layersProp, string layerName)
    {
        for (int i = 0; i < layersProp.arraySize; i++)
        {
            SerializedProperty entry = layersProp.GetArrayElementAtIndex(i);
            if (entry.FindPropertyRelative("name").stringValue == layerName) return;
        }
        int idx = layersProp.arraySize;
        layersProp.InsertArrayElementAtIndex(idx);
        SerializedProperty newEntry = layersProp.GetArrayElementAtIndex(idx);
        newEntry.FindPropertyRelative("name").stringValue = layerName;
        newEntry.FindPropertyRelative("uniqueID").intValue = Mathf.Abs(layerName.GetHashCode());
    }

    // =========================================================================
    // PROCEDURAL FUTURISTIC SPRITES (ANTI-ALIASED SDF)
    // =========================================================================

    private static void GenerateFuturisticSprites(
        out Sprite bgGridSprite,
        out Sprite orbitRingSprite,
        out Sprite coreSprite,
        out Sprite bladeSprite,
        out Sprite spawnRingSprite,
        out Sprite shardSprite,
        out Sprite ammoIconSprite,
        out Sprite cyberCardSprite,
        out Sprite radialGlowSprite,
        out Sprite moteSprite,
        out Sprite scanlineSprite)
    {
        bgGridSprite = CreateCyberGridSprite($"{SPRITES_DIR}/CyberGridBg.png", 512);
        orbitRingSprite = CreateOrbitRingSprite($"{SPRITES_DIR}/OuterOrbitRing.png", 512);
        coreSprite = CreateReactorCoreSprite($"{SPRITES_DIR}/CoreReactor.png", 512);
        bladeSprite = ImportExistingSprite($"{KNIVES_DIR}/Knife_01_Steel.png", 384f)
            ?? CreateEnergyBladeSprite($"{SPRITES_DIR}/KnifeV3.png", 128, 512,
                new Color(0.25f, 0.95f, 1f, 1f), new Color(0f, 0.85f, 1f, 1f), new Color(0.15f, 0.95f, 1f, 1f));
        spawnRingSprite = CreateSpawnRingSprite($"{SPRITES_DIR}/SpawnRing.png", 256, 128);
        shardSprite = CreateCyberCoinSprite($"{SPRITES_DIR}/CyberCoin.png", 256);
        ammoIconSprite = CreateHorizontalAmmoSprite($"{SPRITES_DIR}/AmmoKnifeIcon.png", 128, 48);
        cyberCardSprite = CreateChamferedCardSprite($"{SPRITES_DIR}/CyberCard9Slice.png", 128);
        radialGlowSprite = CreateRadialGlowSprite($"{SPRITES_DIR}/BgRadialGlow.png", 256);
        moteSprite = CreateGlowDotSprite($"{SPRITES_DIR}/BgGlowMote.png", 64);
        scanlineSprite = CreateScanlineSprite($"{SPRITES_DIR}/BgScanline.png", 128);
    }

    private static KnifeSkinData[] GenerateKnifeSkins(Sprite defaultBlade)
    {
        return new KnifeSkinData[]
        {
            new KnifeSkinData {
                skinName = "STEEL DAGGER", price = 0, bladeSprite = defaultBlade,
                accentColor = new Color(0.75f, 0.92f, 1f, 1f)
            },
            new KnifeSkinData {
                skinName = "FROST SHARD", price = 10,
                bladeSprite = ImportExistingSprite($"{KNIVES_DIR}/Knife_02_Frost.png", 384f) ?? defaultBlade,
                accentColor = new Color(0.33f, 0.85f, 1f, 1f)
            },
            new KnifeSkinData {
                skinName = "GALAXY KRIS", price = 25,
                bladeSprite = ImportExistingSprite($"{KNIVES_DIR}/Knife_03_Galaxy.png", 384f) ?? defaultBlade,
                accentColor = new Color(0.72f, 0.30f, 1f, 1f)
            },
            new KnifeSkinData {
                skinName = "INFERNO FANG", price = 40,
                bladeSprite = ImportExistingSprite($"{KNIVES_DIR}/Knife_04_Flame.png", 384f) ?? defaultBlade,
                accentColor = new Color(1f, 0.48f, 0.10f, 1f)
            },
            new KnifeSkinData {
                skinName = "CYBER TANTO", price = 60,
                bladeSprite = ImportExistingSprite($"{KNIVES_DIR}/Knife_05_Cyber.png", 384f) ?? defaultBlade,
                accentColor = new Color(0f, 0.95f, 1f, 1f)
            },
            new KnifeSkinData {
                skinName = "SOLAR SOVEREIGN", price = 100,
                bladeSprite = ImportExistingSprite($"{KNIVES_DIR}/Knife_06_Gold.png", 384f) ?? defaultBlade,
                accentColor = new Color(1f, 0.82f, 0.18f, 1f)
            }
        };
    }

    private static Sprite ImportExistingSprite(string path, float ppu)
    {
        if (!File.Exists(path)) return null;
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spritePixelsPerUnit = ppu;
            importer.alphaIsTransparency = true;
            importer.filterMode = FilterMode.Bilinear;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static Sprite CreateCyberGridSprite(string path, int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color bg = new Color(0.015f, 0.028f, 0.058f, 1f);
        Color gridLine = new Color(0.06f, 0.17f, 0.28f, 1f);
        Color subLine = new Color(0.032f, 0.085f, 0.15f, 1f);
        Color nodeGlow = new Color(0.12f, 0.55f, 0.78f, 1f);

        int majorStep = 64;
        int minorStep = 16;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                int mx = x % majorStep;
                int my = y % majorStep;
                int dxNode = Mathf.Min(mx, majorStep - mx);
                int dyNode = Mathf.Min(my, majorStep - my);
                float nodeDist = Mathf.Sqrt(dxNode * dxNode + dyNode * dyNode);

                if (nodeDist < 3.2f)
                    tex.SetPixel(x, y, Color.Lerp(gridLine, nodeGlow, 1f - nodeDist / 3.2f));
                else if (mx == 0 || my == 0)
                    tex.SetPixel(x, y, gridLine);
                else if (x % minorStep == 0 || y % minorStep == 0)
                    tex.SetPixel(x, y, subLine);
                else
                    tex.SetPixel(x, y, bg);
            }
        }
        tex.Apply();
        return SaveTextureAsSprite(tex, path, 100f, Vector4.zero, TextureWrapMode.Repeat);
    }

    private static Sprite CreateOrbitRingSprite(string path, int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float c = size * 0.5f;
        float r = size * 0.46f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x - c;
                float dy = y - c;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float angle = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
                bool dash = Mathf.Repeat(angle, 10f) < 5.5f;
                float ring = Mathf.Clamp01(1f - Mathf.Abs(d - r) / 2.2f);
                float alpha = dash ? ring * 0.35f : 0f;
                tex.SetPixel(x, y, new Color(0f, 0.9f, 1f, alpha));
            }
        }
        tex.Apply();
        return SaveTextureAsSprite(tex, path, 128f);
    }

    private static Sprite CreateReactorCoreSprite(string path, int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float c = size * 0.5f;
        float outerR = size * 0.44f;
        float innerPlateR = size * 0.39f;
        float hubOuterR = size * 0.21f;
        float hubCoreR = size * 0.16f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x - c;
                float dy = y - c;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float angle = (Mathf.Atan2(dy, dx) * Mathf.Rad2Deg + 360f) % 360f;

                Color col = Color.clear;

                // Soft outer neon halo
                if (d > outerR && d < outerR + 18f)
                {
                    float glow = Mathf.Pow(1f - (d - outerR) / 18f, 2f) * 0.65f;
                    col = new Color(0.2f, 0.95f, 1f, glow);
                }

                // Crisp outer neon ring
                float rimDist = Mathf.Abs(d - outerR);
                if (rimDist < 5.5f)
                {
                    float a = Mathf.Clamp01(1f - rimDist / 5.5f);
                    col = Color.Lerp(col, new Color(0.85f, 1f, 1f, 1f), a);
                }

                // Dark metallic base inside rim
                if (d < outerR - 2f)
                {
                    col = new Color(0.03f, 0.06f, 0.10f, 0.96f);

                    // 5 segmented armor plates
                    if (d > hubOuterR + 4f && d < innerPlateR)
                    {
                        float sectorAngle = angle % 72f;
                        bool inGap = sectorAngle < 4.5f || sectorAngle > 67.5f;
                        if (!inGap)
                        {
                            // Subtle scanline texture
                            float scan = (y % 4 == 0) ? 0.04f : 0f;
                            col = new Color(0.09f + scan, 0.16f + scan, 0.24f + scan, 0.95f);

                            // Thin cyan border on plate edges
                            if (sectorAngle < 6.5f || sectorAngle > 65.5f || d > innerPlateR - 2.5f || d < hubOuterR + 6.5f)
                            {
                                col = new Color(0.15f, 0.65f, 0.8f, 0.9f);
                            }
                        }
                    }

                    // Inner hub ring
                    float hubRim = Mathf.Abs(d - hubOuterR);
                    if (hubRim < 3.5f)
                    {
                        col = Color.Lerp(col, new Color(0.1f, 0.85f, 1f, 1f), Mathf.Clamp01(1f - hubRim / 3.5f));
                    }

                    // Bright inner energy core
                    if (d < hubCoreR)
                    {
                        float t = d / hubCoreR;
                        col = Color.Lerp(new Color(0.75f, 1f, 1f, 1f), new Color(0.15f, 0.85f, 1f, 1f), t);

                        // Center triangle emblem (pointing down)
                        float nx = dx / hubCoreR;
                        float ny = dy / hubCoreR;
                        bool inTri = ny < 0.35f && ny > -0.55f && Mathf.Abs(nx) < (ny + 0.55f) * 0.65f;
                        bool triEdge = inTri && (ny > 0.23f || Mathf.Abs(Mathf.Abs(nx) - (ny + 0.55f) * 0.65f) < 0.11f);
                        if (triEdge)
                        {
                            col = new Color(0.02f, 0.05f, 0.08f, 1f);
                        }
                    }
                }

                tex.SetPixel(x, y, col);
            }
        }
        tex.Apply();
        // PPU 512 -> 1.0 world unit at scale 1, so scale 2.2 = 2.2 world units diameter!
        return SaveTextureAsSprite(tex, path, 512f);
    }

    private static Sprite CreateEnergyBladeSprite(string path, int width, int height, Color bladeEdgeCol, Color glowCol, Color rimCol)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        for (int y = 0; y < height; y++)
        {
            float ny = (float)y / height;
            for (int x = 0; x < width; x++)
            {
                float nx = Mathf.Abs((x - width * 0.5f) / (width * 0.5f));
                Color col = Color.clear;

                if (ny > 0.30f)
                {
                    float tTip = ny > 0.68f ? (ny - 0.68f) / 0.32f : 0f;
                    float bladeHalfW = Mathf.Lerp(0.24f, 0.01f, tTip);
                    float dist = nx - bladeHalfW;
                    if (dist <= 0f)
                    {
                        if (nx < bladeHalfW * 0.28f)
                        {
                            col = Color.white;
                        }
                        else
                        {
                            float edge = nx / bladeHalfW;
                            col = Color.Lerp(bladeEdgeCol, Color.white, edge * 0.35f);
                        }
                    }
                    else if (dist < 0.34f)
                    {
                        float glow = Mathf.Pow(1f - dist / 0.34f, 2.4f) * 0.65f;
                        col = new Color(glowCol.r, glowCol.g, glowCol.b, glow);
                    }
                }
                else if (ny > 0.23f)
                {
                    float wingSlope = (0.30f - ny) * 2.2f;
                    float guardHalfW = 0.68f - wingSlope;
                    if (nx <= guardHalfW)
                    {
                        bool rim = nx > guardHalfW - 0.12f || ny > 0.285f || ny < 0.242f;
                        col = rim ? rimCol : new Color(0.08f, 0.14f, 0.22f, 1f);
                    }
                }
                else if (ny > 0.085f)
                {
                    if (nx <= 0.135f)
                    {
                        bool segment = Mathf.Repeat(ny * 45f, 1f) < 0.25f;
                        col = nx > 0.09f
                            ? new Color(rimCol.r, rimCol.g, rimCol.b, 0.9f)
                            : (segment ? new Color(0.14f, 0.24f, 0.35f, 1f) : new Color(0.05f, 0.10f, 0.16f, 1f));
                    }
                }
                else if (ny > 0.02f)
                {
                    float py = (ny - 0.052f) / 0.032f;
                    float px = nx / 0.17f;
                    float pd = Mathf.Sqrt(px * px + py * py);
                    if (pd <= 1f && pd >= 0.42f)
                    {
                        col = Color.Lerp(rimCol, Color.white, 0.4f);
                    }
                    else if (pd < 0.42f)
                    {
                        col = new Color(0.02f, 0.05f, 0.09f, 0.9f);
                    }
                }

                tex.SetPixel(x, y, col);
            }
        }
        tex.Apply();
        return SaveTextureAsSprite(tex, path, 256f);
    }

    private static Sprite CreateSpawnRingSprite(string path, int width, int height)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        float cx = width * 0.5f;
        float cy = height * 0.5f;
        float rx = width * 0.42f;
        float ry = height * 0.34f;

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float nx = (x - cx) / rx;
                float ny = (y - cy) / ry;
                float d = Mathf.Sqrt(nx * nx + ny * ny);
                float ring = Mathf.Clamp01(1f - Mathf.Abs(d - 1f) / 0.14f);
                tex.SetPixel(x, y, new Color(0f, 0.92f, 1f, ring * 0.85f));
            }
        }
        tex.Apply();
        return SaveTextureAsSprite(tex, path, 256f);
    }

    private static Sprite CreateCyberCoinSprite(string path, int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float c = size * 0.5f;
        float outerR = size * 0.38f;
        float innerR = size * 0.29f;
        float coreR = size * 0.14f;

        Color goldBright = new Color(1f, 0.86f, 0.18f, 1f);
        Color goldDark = new Color(0.28f, 0.19f, 0.03f, 0.95f);
        Color goldGlow = new Color(1f, 0.78f, 0.05f, 1f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x - c;
                float dy = y - c;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                Color col = Color.clear;

                if (d > outerR && d < outerR + 18f)
                {
                    float glow = Mathf.Pow(1f - (d - outerR) / 18f, 2f) * 0.7f;
                    col = new Color(goldGlow.r, goldGlow.g, goldGlow.b, glow);
                }
                else if (d <= outerR)
                {
                    if (d > innerR)
                    {
                        // Outer metallic gold coin rim
                        float rimHighlight = Mathf.Clamp01(1f - Mathf.Abs(d - (outerR + innerR) * 0.5f) / 6f);
                        col = Color.Lerp(goldBright, new Color(1f, 0.96f, 0.65f, 1f), rimHighlight * 0.6f);
                    }
                    else
                    {
                        col = goldDark;
                        // Inner thin gold ring
                        if (Mathf.Abs(d - (innerR - 6f)) < 2.2f)
                            col = goldBright;

                        // Center vertical cyber coin bar / emblem
                        if (d < coreR || (Mathf.Abs(dx) < size * 0.032f && Mathf.Abs(dy) < innerR * 0.62f))
                        {
                            col = d < coreR * 0.6f ? new Color(1f, 0.98f, 0.78f, 1f) : goldBright;
                        }
                    }
                }

                tex.SetPixel(x, y, col);
            }
        }
        tex.Apply();
        return SaveTextureAsSprite(tex, path, 256f);
    }

    private static Sprite CreateHorizontalAmmoSprite(string path, int width, int height)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        for (int y = 0; y < height; y++)
        {
            float ny = Mathf.Abs((y - height * 0.5f) / (height * 0.5f));
            for (int x = 0; x < width; x++)
            {
                float nx = (float)x / width;
                Color col = Color.clear;
                if (nx > 0.22f)
                {
                    float halfH = nx > 0.72f ? Mathf.Lerp(0.32f, 0.02f, (nx - 0.72f) / 0.28f) : 0.32f;
                    if (ny <= halfH)
                    {
                        col = ny < halfH * 0.45f ? Color.white : new Color(0f, 0.95f, 1f, 1f);
                    }
                    else if (ny < halfH + 0.22f)
                    {
                        col = new Color(0f, 0.85f, 1f, 0.35f);
                    }
                }
                else if (nx > 0.15f && ny < 0.52f)
                {
                    col = new Color(0.3f, 0.85f, 1f, 1f);
                }
                else if (nx > 0.04f && ny < 0.22f)
                {
                    col = new Color(0.15f, 0.4f, 0.55f, 1f);
                }
                tex.SetPixel(x, y, col);
            }
        }
        tex.Apply();
        return SaveTextureAsSprite(tex, path, 100f);
    }

    private static Sprite CreateChamferedCardSprite(string path, int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float chamfer = 18f;
        float border = 2.6f;

        for (int y = 0; y < size; y++)
        {
            float ny = (float)y / (size - 1);
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Min(x, size - 1 - x);
                float dy = Mathf.Min(y, size - 1 - y);
                float chamferDist = dx + dy;

                if (chamferDist < chamfer)
                {
                    tex.SetPixel(x, y, Color.clear);
                    continue;
                }

                bool isOuterEdge = dx < border || dy < border || chamferDist < chamfer + border * 1.414f;
                bool isCornerAccent = chamferDist < chamfer + 7f && (dx < 14f || dy < 14f);
                bool isInnerBevel = !isOuterEdge && (dx < border + 3f || dy < border + 3f) && ny > 0.72f;

                if (isOuterEdge || isCornerAccent)
                {
                    tex.SetPixel(x, y, new Color(0.22f, 0.96f, 1f, 0.96f));
                }
                else if (isInnerBevel)
                {
                    tex.SetPixel(x, y, new Color(0.10f, 0.35f, 0.52f, 0.92f));
                }
                else
                {
                    // Rich top-to-bottom dark cyber-glass gradient
                    Color topFill = new Color(0.055f, 0.11f, 0.21f, 0.92f);
                    Color botFill = new Color(0.025f, 0.05f, 0.11f, 0.94f);
                    tex.SetPixel(x, y, Color.Lerp(botFill, topFill, ny));
                }
            }
        }
        tex.Apply();
        // 9-slice border: 26px on all 4 sides
        return SaveTextureAsSprite(tex, path, 100f, new Vector4(26, 26, 26, 26));
    }

    private static Sprite CreateRadialGlowSprite(string path, int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float c = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) / c;
                float a = Mathf.Pow(Mathf.Clamp01(1f - d), 2.2f);
                tex.SetPixel(x, y, new Color(0.08f, 0.75f, 1f, a));
            }
        }
        tex.Apply();
        return SaveTextureAsSprite(tex, path, 64f);
    }

    private static Sprite CreateGlowDotSprite(string path, int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float c = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) / c;
                float a = Mathf.Pow(Mathf.Clamp01(1f - d), 1.8f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        return SaveTextureAsSprite(tex, path, 64f);
    }

    private static Sprite CreateScanlineSprite(string path, int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
        {
            float ny = Mathf.Abs((y - size * 0.5f) / (size * 0.5f));
            float line = Mathf.Pow(Mathf.Clamp01(1f - ny), 3.2f) * 0.22f;
            float core = ny < 0.06f ? 0.35f : 0f;
            Color col = new Color(0f, 0.92f, 1f, Mathf.Clamp01(line + core));
            for (int x = 0; x < size; x++)
                tex.SetPixel(x, y, col);
        }
        tex.Apply();
        Texture2D whiteTex = new Texture2D(8, 8, TextureFormat.RGBA32, false);
        for (int i = 0; i < 64; i++) whiteTex.SetPixel(i % 8, i / 8, Color.white);
        whiteTex.Apply();
        SaveTextureAsSprite(whiteTex, $"{SPRITES_DIR}/SolidBar.png", 100f);

        return SaveTextureAsSprite(tex, path, 100f);
    }

    private static Sprite CreateBossShieldSprite(string path, int width, int height)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        for (int y = 0; y < height; y++)
        {
            float ny = Mathf.Abs((y - height * 0.5f) / (height * 0.5f));
            for (int x = 0; x < width; x++)
            {
                float nx = Mathf.Abs((x - width * 0.5f) / (width * 0.5f));
                if (nx > 0.96f)
                {
                    tex.SetPixel(x, y, Color.clear);
                    continue;
                }
                float edgeFade = Mathf.Clamp01((0.96f - nx) / 0.12f);
                if (ny < 0.35f)
                    tex.SetPixel(x, y, new Color(1f, 0.92f, 0.96f, edgeFade));
                else if (ny < 0.72f)
                    tex.SetPixel(x, y, new Color(1f, 0.16f, 0.42f, edgeFade));
                else
                    tex.SetPixel(x, y, new Color(1f, 0.1f, 0.35f, (1f - ny) * 1.4f * edgeFade));
            }
        }
        tex.Apply();
        return SaveTextureAsSprite(tex, path, 100f);
    }

    private static Sprite SaveTextureAsSprite(Texture2D tex, string path, float ppu, Vector4 border = default, TextureWrapMode wrap = TextureWrapMode.Clamp)
    {
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spritePixelsPerUnit = ppu;
            importer.wrapMode = wrap;
            if (border != default)
            {
                importer.spriteBorder = border;
            }
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    // =========================================================================
    // 20-LEVEL CAMPAIGN DATA
    // =========================================================================

    private static LevelData[] Generate20Levels()
    {
        var specs = new (int lvl, string title, bool boss, int knives, int obs, int shards, RotationMode mode, float speed)[]
        {
            (1,  "BOOT SECTOR ALPHA",          false, 5,  0, 1, RotationMode.Steady,       72f),
            (2,  "NEON CONDUIT",               false, 6,  1, 1, RotationMode.Steady,      -82f),
            (3,  "DATA SPIRE",                 false, 6,  1, 2, RotationMode.Oscillate,    92f),
            (4,  "GRID FIREWALL",              false, 6,  1, 1, RotationMode.PulseStop,   102f),
            (5,  "BOSS: AEGIS REACTOR",        true,  7,  2, 3, RotationMode.ErraticBoss, 118f),
            (6,  "CHROME FOUNDRY",             false, 7,  1, 1, RotationMode.Steady,      108f),
            (7,  "LASER RELAY",                false, 7,  2, 2, RotationMode.Oscillate,   116f),
            (8,  "SUB-ZERO SERVER",            false, 8,  2, 1, RotationMode.PulseStop,   122f),
            (9,  "VOLT CORRIDOR",              false, 8,  2, 2, RotationMode.PulseStop,   130f),
            (10, "BOSS: HYPERION CORE",        true,  8,  2, 3, RotationMode.ErraticBoss, 140f),
            (11, "PLASMA REFINERY",            false, 8,  2, 1, RotationMode.Steady,     -132f),
            (12, "CYBER NEXUS",                false, 8,  2, 2, RotationMode.Oscillate,   138f),
            (13, "SYNTH OVERPASS",             false, 9,  3, 2, RotationMode.PulseStop,   144f),
            (14, "QUANTUM VAULT",              false, 9,  3, 2, RotationMode.Oscillate,   150f),
            (15, "BOSS: OMEGA NEXUS",          true,  10, 3, 4, RotationMode.ErraticBoss, 158f),
            (16, "VOID MAINFRAME",             false, 9,  3, 2, RotationMode.Steady,      152f),
            (17, "TITANIUM CORE",              false, 10, 3, 2, RotationMode.Oscillate,   158f),
            (18, "NEURAL MATRIX",              false, 10, 3, 2, RotationMode.PulseStop,   164f),
            (19, "APEX PERIMETER",             false, 10, 4, 3, RotationMode.Oscillate,   168f),
            (20, "FINAL BOSS: CHRONOS CORE",   true,  11, 4, 5, RotationMode.ErraticBoss, 175f),
        };

        LevelData[] results = new LevelData[specs.Length];
        Color cyan = Color.white; // Keeps CoreReactor's crisp cyan/white glow intact on standard levels
        Color bossCrimson = new Color(1f, 0.22f, 0.42f, 1f);

        for (int i = 0; i < specs.Length; i++)
        {
            var s = specs[i];
            string assetPath = $"{LEVELS_DIR}/Level_{s.lvl:00}.asset";
            LevelData asset = AssetDatabase.LoadAssetAtPath<LevelData>(assetPath);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<LevelData>();
                AssetDatabase.CreateAsset(asset, assetPath);
            }

            asset.levelNumber = s.lvl;
            asset.sectorTitle = s.title;
            asset.isBossLevel = s.boss;
            asset.knivesRequired = s.knives;
            asset.preMountedObstacles = s.obs;
            asset.collectibleShards = s.shards;
            asset.rotationMode = s.mode;
            asset.baseAngularSpeed = s.speed;
            asset.coreAccentColor = s.boss ? bossCrimson : cyan;

            EditorUtility.SetDirty(asset);
            results[i] = asset;
        }
        return results;
    }

    // =========================================================================
    // PREFABS
    // =========================================================================

    private static void CreatePrefabs(
        Sprite bladeSprite,
        Sprite shardSprite,
        Sprite ammoIconSprite,
        Sprite cyberCardSprite,
        out GameObject knifePrefab,
        out GameObject obstaclePrefab,
        out GameObject shardPrefab,
        out GameObject ammoIconPrefab,
        out GameObject levelBtnPrefab,
        out GameObject skinItemPrefab,
        out GameObject bossShieldPrefab)
    {
        // 1. KnifePrefab
        GameObject knifeRoot = new GameObject("Knife");
        knifeRoot.tag = "Blade";
        GameObject knifeVis = new GameObject("Sprite");
        knifeVis.transform.SetParent(knifeRoot.transform);
        knifeVis.transform.localScale = new Vector3(0.65f, 0.54f, 1f); // Shorter tactical blade
        SpriteRenderer kSr = knifeVis.AddComponent<SpriteRenderer>();
        kSr.sprite = bladeSprite;
        kSr.color = Color.white;
        kSr.sortingLayerName = "Blades";

        Rigidbody2D kRb = knifeRoot.AddComponent<Rigidbody2D>();
        kRb.bodyType = RigidbodyType2D.Kinematic;
        kRb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        BoxCollider2D kCol = knifeRoot.AddComponent<BoxCollider2D>();
        kCol.size = new Vector2(0.10f, 0.72f); // Forgiving hitbox for smoother close-gap throws
        kCol.offset = new Vector2(0f, 0.05f);
        kCol.isTrigger = true;
        knifeRoot.AddComponent<KnifeProjectile>();

        knifePrefab = PrefabUtility.SaveAsPrefabAsset(knifeRoot, $"{PREFABS_DIR}/KnifePrefab.prefab");
        Object.DestroyImmediate(knifeRoot);

        // 2. ObstacleBladePrefab
        GameObject obsRoot = Object.Instantiate(knifePrefab);
        obsRoot.name = "ObstacleBlade";
        obsRoot.tag = "Blade";
        Object.DestroyImmediate(obsRoot.GetComponent<KnifeProjectile>());
        Object.DestroyImmediate(obsRoot.GetComponent<Rigidbody2D>());
        obsRoot.GetComponentInChildren<SpriteRenderer>().color = new Color(1f, 0.1f, 0.35f, 1f); // Crimson
        obstaclePrefab = PrefabUtility.SaveAsPrefabAsset(obsRoot, $"{PREFABS_DIR}/ObstacleBladePrefab.prefab");
        Object.DestroyImmediate(obsRoot);

        // 3. EnergyShardPrefab
        GameObject shardRoot = new GameObject("EnergyShard");
        shardRoot.transform.localScale = new Vector3(0.45f, 0.45f, 1f);
        SpriteRenderer sSr = shardRoot.AddComponent<SpriteRenderer>();
        sSr.sprite = shardSprite;
        sSr.color = Color.white;
        sSr.sortingLayerName = "Blades";
        CircleCollider2D sCol = shardRoot.AddComponent<CircleCollider2D>();
        sCol.radius = 0.45f;
        sCol.isTrigger = true;
        shardRoot.AddComponent<ShardPickup>();
        shardPrefab = PrefabUtility.SaveAsPrefabAsset(shardRoot, $"{PREFABS_DIR}/EnergyShardPrefab.prefab");
        Object.DestroyImmediate(shardRoot);

        // 4. AmmoIconPrefab – horizontal row holding a rotated (-90 deg) skin knife blade
        //    so the full blade silhouette displays clearly at 62px wide instead of a thin sliver
        GameObject ammoRoot = new GameObject("AmmoIcon", typeof(RectTransform));
        ammoRoot.GetComponent<RectTransform>().sizeDelta = new Vector2(64f, 22f);

        GameObject ammoArt = new GameObject("KnifeArt", typeof(RectTransform), typeof(Image));
        ammoArt.transform.SetParent(ammoRoot.transform, false);
        RectTransform artRt = ammoArt.GetComponent<RectTransform>();
        artRt.sizeDelta = new Vector2(22f, 64f);
        artRt.localRotation = Quaternion.Euler(0f, 0f, -90f); // Point blade right
        Image ammoImg = ammoArt.GetComponent<Image>();
        ammoImg.sprite = bladeSprite;
        ammoImg.color = Color.white;
        ammoImg.preserveAspect = true;

        ammoIconPrefab = PrefabUtility.SaveAsPrefabAsset(ammoRoot, $"{PREFABS_DIR}/AmmoIconPrefab.prefab");
        Object.DestroyImmediate(ammoRoot);

        // 5. LevelButtonPrefab (Chamfered cyber button)
        GameObject btnRoot = new GameObject("LevelButtonPrefab", typeof(RectTransform), typeof(Image), typeof(Button), typeof(CyberButtonFX));
        btnRoot.GetComponent<RectTransform>().sizeDelta = new Vector2(185f, 185f);
        Image btnImg = btnRoot.GetComponent<Image>();
        btnImg.sprite = cyberCardSprite;
        btnImg.type = Image.Type.Sliced;
        btnImg.color = new Color(0f, 0.95f, 1f, 1f);

        GameObject btnTxtObj = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        btnTxtObj.transform.SetParent(btnRoot.transform, false);
        RectTransform txtRect = btnTxtObj.GetComponent<RectTransform>();
        txtRect.anchorMin = Vector2.zero;
        txtRect.anchorMax = Vector2.one;
        txtRect.offsetMin = Vector2.zero;
        txtRect.offsetMax = Vector2.zero;
        TextMeshProUGUI btnTmp = btnTxtObj.GetComponent<TextMeshProUGUI>();
        if (cyberFont != null) btnTmp.font = cyberFont;
        btnTmp.text = "LVL\n01";
        btnTmp.fontSize = 32;
        btnTmp.fontStyle = FontStyles.Bold;
        btnTmp.characterSpacing = 3f;
        btnTmp.alignment = TextAlignmentOptions.Center;
        btnTmp.color = Color.white;
        Shadow btnSh = btnTxtObj.AddComponent<Shadow>();
        btnSh.effectColor = new Color(0f, 0f, 0f, 0.85f);
        btnSh.effectDistance = new Vector2(2f, -2f);

        levelBtnPrefab = PrefabUtility.SaveAsPrefabAsset(btnRoot, $"{PREFABS_DIR}/LevelButtonPrefab.prefab");
        Object.DestroyImmediate(btnRoot);

        // 6. SkinItemPrefab (Shop card with Preview, SkinName, ActionBtn)
        GameObject skinRoot = new GameObject("SkinItemPrefab", typeof(RectTransform), typeof(Image));
        skinRoot.GetComponent<RectTransform>().sizeDelta = new Vector2(420f, 360f);
        Image skinCardImg = skinRoot.GetComponent<Image>();
        skinCardImg.sprite = cyberCardSprite;
        skinCardImg.type = Image.Type.Sliced;
        skinCardImg.color = Color.white;

        GameObject previewObj = new GameObject("Preview", typeof(RectTransform), typeof(Image));
        previewObj.transform.SetParent(skinRoot.transform, false);
        RectTransform pRt = previewObj.GetComponent<RectTransform>();
        pRt.anchorMin = new Vector2(0.15f, 0.40f);
        pRt.anchorMax = new Vector2(0.85f, 0.90f);
        pRt.offsetMin = Vector2.zero;
        pRt.offsetMax = Vector2.zero;

        CreateTMP("SkinName", skinRoot.transform, "CYBER DAGGER", 24, new Vector2(0.06f, 0.24f), new Vector2(0.94f, 0.38f), TextAlignmentOptions.Center, Color.white);
        CreateSlicedButton("ActionBtn", skinRoot.transform, "EQUIP", 24, new Vector2(0.14f, 0.06f), new Vector2(0.86f, 0.22f), new Color(0f, 0.95f, 1f, 1f), Color.black, cyberCardSprite);

        skinItemPrefab = PrefabUtility.SaveAsPrefabAsset(skinRoot, $"{PREFABS_DIR}/SkinItemPrefab.prefab");
        Object.DestroyImmediate(skinRoot);

        // 7. BossShieldPrefab (orbiting energy barrier on Boss stages)
        Sprite shieldSprite = CreateBossShieldSprite($"{SPRITES_DIR}/BossShieldArc.png", 160, 40);
        GameObject shieldRoot = new GameObject("BossShieldPrefab");
        shieldRoot.AddComponent<BossShield>();

        GameObject shieldArc = new GameObject("ShieldArc");
        shieldArc.tag = "Blade";
        shieldArc.transform.SetParent(shieldRoot.transform, false);
        shieldArc.transform.localPosition = new Vector3(0f, 1.66f, 0f);
        shieldArc.transform.localScale = new Vector3(0.85f, 0.60f, 1f);
        SpriteRenderer shSr = shieldArc.AddComponent<SpriteRenderer>();
        shSr.sprite = shieldSprite;
        shSr.sortingLayerName = "Blades";
        BoxCollider2D shCol = shieldArc.AddComponent<BoxCollider2D>();
        shCol.size = new Vector2(1.45f, 0.24f);
        shCol.isTrigger = true;

        bossShieldPrefab = PrefabUtility.SaveAsPrefabAsset(shieldRoot, $"{PREFABS_DIR}/BossShieldPrefab.prefab");
        Object.DestroyImmediate(shieldRoot);
    }

    // =========================================================================
    // FUTURISTIC SCENE & HUD BUILDER
    // =========================================================================

    private static void BuildMainGameScene(
        LevelData[] levels,
        KnifeSkinData[] skins,
        Sprite bgGridSprite,
        Sprite orbitRingSprite,
        Sprite coreSprite,
        Sprite spawnRingSprite,
        Sprite cyberCardSprite,
        Sprite radialGlowSprite,
        Sprite moteSprite,
        Sprite scanlineSprite,
        GameObject knifePrefab,
        GameObject obstaclePrefab,
        GameObject shardPrefab,
        GameObject ammoIconPrefab,
        GameObject levelBtnPrefab,
        GameObject skinItemPrefab,
        GameObject bossShieldPrefab)
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // 1. Main Camera
        GameObject camObj = new GameObject("Main Camera");
        camObj.tag = "MainCamera";
        camObj.transform.position = new Vector3(0f, 0f, -10f);
        Camera cam = camObj.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.018f, 0.028f, 0.055f, 1f);
        cam.orthographic = true;
        cam.orthographicSize = 5f;
        camObj.AddComponent<AudioListener>();

        // 1b. Cyber Grid Background (oversized slightly for seamless scroll drift)
        GameObject bgObj = new GameObject("CyberGridBackground");
        bgObj.transform.position = Vector3.zero;
        bgObj.transform.localScale = new Vector3(1.5f, 2.2f, 1f);
        SpriteRenderer bgSr = bgObj.AddComponent<SpriteRenderer>();
        bgSr.sprite = bgGridSprite;
        bgSr.drawMode = SpriteDrawMode.Tiled;
        bgSr.size = new Vector2(8f, 7f);
        bgSr.sortingLayerName = "Background";
        bgSr.sortingOrder = -10;

        // 1c. Dual-Tone Ambient Backdrop Glows, Side Energy Rails & Sweeping Scanline
        GameObject glowObj = new GameObject("CoreAmbientGlow");
        glowObj.transform.position = new Vector3(0f, 1.8f, 0f);
        glowObj.transform.localScale = new Vector3(2.15f, 2.15f, 1f);
        SpriteRenderer glowSr = glowObj.AddComponent<SpriteRenderer>();
        glowSr.sprite = radialGlowSprite;
        glowSr.color = new Color(0f, 0.90f, 1f, 0.30f);
        glowSr.sortingLayerName = "Background";
        glowSr.sortingOrder = -8;

        GameObject secGlowObj = new GameObject("SecondaryPlasmaGlow");
        secGlowObj.transform.position = new Vector3(0f, -2.0f, 0f);
        secGlowObj.transform.localScale = new Vector3(2.5f, 1.9f, 1f);
        SpriteRenderer secGlowSr = secGlowObj.AddComponent<SpriteRenderer>();
        secGlowSr.sprite = radialGlowSprite;
        secGlowSr.color = new Color(0.55f, 0.18f, 0.95f, 0.20f);
        secGlowSr.sortingLayerName = "Background";
        secGlowSr.sortingOrder = -9;

        GameObject leftRailObj = new GameObject("LeftEnergyRail");
        leftRailObj.transform.position = new Vector3(-2.72f, 0f, 0f);
        leftRailObj.transform.localScale = new Vector3(0.05f, 11f, 1f);
        SpriteRenderer leftRailSr = leftRailObj.AddComponent<SpriteRenderer>();
        leftRailSr.sprite = moteSprite;
        leftRailSr.color = new Color(0f, 0.92f, 1f, 0.22f);
        leftRailSr.sortingLayerName = "Background";
        leftRailSr.sortingOrder = -7;

        GameObject rightRailObj = new GameObject("RightEnergyRail");
        rightRailObj.transform.position = new Vector3(2.72f, 0f, 0f);
        rightRailObj.transform.localScale = new Vector3(0.05f, 11f, 1f);
        SpriteRenderer rightRailSr = rightRailObj.AddComponent<SpriteRenderer>();
        rightRailSr.sprite = moteSprite;
        rightRailSr.color = new Color(0f, 0.92f, 1f, 0.22f);
        rightRailSr.sortingLayerName = "Background";
        rightRailSr.sortingOrder = -7;

        GameObject scanObj = new GameObject("ScanlineFX");
        scanObj.transform.position = new Vector3(0f, 5f, 0f);
        scanObj.transform.localScale = new Vector3(6.5f, 1.6f, 1f);
        SpriteRenderer scanSr = scanObj.AddComponent<SpriteRenderer>();
        scanSr.sprite = scanlineSprite;
        scanSr.sortingLayerName = "Background";
        scanSr.sortingOrder = -6;

        // 2. CyberCore (2.7-unit diameter reactor)
        GameObject coreObj = new GameObject("CyberCore");
        coreObj.transform.position = new Vector3(0f, 1.8f, 0f);
        CyberCore cyberCore = coreObj.AddComponent<CyberCore>();
        CircleCollider2D coreCol = coreObj.AddComponent<CircleCollider2D>();
        coreCol.radius = 1.22f; // Matches rim of 2.7-unit CoreReactor sprite
        coreCol.isTrigger = true;
        coreObj.tag = "Core";

        GameObject orbitObj = new GameObject("OuterOrbitRing");
        orbitObj.transform.SetParent(coreObj.transform, false);
        orbitObj.transform.localScale = new Vector3(1.55f, 1.55f, 1f);
        SpriteRenderer orbitSr = orbitObj.AddComponent<SpriteRenderer>();
        orbitSr.sprite = orbitRingSprite;
        orbitSr.sortingLayerName = "Background";

        GameObject innerOrbitObj = new GameObject("InnerOrbitRing");
        innerOrbitObj.transform.SetParent(coreObj.transform, false);
        innerOrbitObj.transform.localScale = new Vector3(1.22f, 1.22f, 1f);
        SpriteRenderer innerOrbitSr = innerOrbitObj.AddComponent<SpriteRenderer>();
        innerOrbitSr.sprite = orbitRingSprite;
        innerOrbitSr.color = new Color(0.3f, 0.9f, 1f, 0.65f);
        innerOrbitSr.sortingLayerName = "Background";

        GameObject techReticleObj = new GameObject("TechReticleRing");
        techReticleObj.transform.SetParent(coreObj.transform, false);
        techReticleObj.transform.localScale = new Vector3(2.08f, 2.08f, 1f);
        SpriteRenderer techReticleSr = techReticleObj.AddComponent<SpriteRenderer>();
        techReticleSr.sprite = orbitRingSprite;
        techReticleSr.color = new Color(0.55f, 0.35f, 1f, 0.32f);
        techReticleSr.sortingLayerName = "Background";

        // 2b. Animated Background Controller
        GameObject bgFxObj = new GameObject("CyberBackgroundFX");
        CyberBackgroundFX bgFx = bgFxObj.AddComponent<CyberBackgroundFX>();
        bgFx.gridTransform = bgObj.transform;
        bgFx.outerRingTransform = orbitObj.transform;
        bgFx.innerRingTransform = innerOrbitObj.transform;
        bgFx.techReticleTransform = techReticleObj.transform;
        bgFx.scanlineTransform = scanObj.transform;
        bgFx.ambientGlowRenderer = glowSr;
        bgFx.secondaryGlowRenderer = secGlowSr;
        bgFx.leftRailRenderer = leftRailSr;
        bgFx.rightRailRenderer = rightRailSr;
        bgFx.moteSprite = moteSprite;

        GameObject coreVis = new GameObject("CoreSprite");
        coreVis.transform.SetParent(coreObj.transform, false);
        coreVis.transform.localScale = new Vector3(2.7f, 2.7f, 1f);
        SpriteRenderer coreSr = coreVis.AddComponent<SpriteRenderer>();
        coreSr.sprite = coreSprite;
        coreSr.sortingLayerName = "Core";

        GameObject itemsHolder = new GameObject("AttachedItemsHolder");
        itemsHolder.transform.SetParent(coreObj.transform, false);

        cyberCore.obstacleBladePrefab = obstaclePrefab;
        cyberCore.energyShardPrefab = shardPrefab;
        cyberCore.bossShieldPrefab = bossShieldPrefab;
        cyberCore.attachedItemsHolder = itemsHolder.transform;
        cyberCore.coreSpriteRenderer = coreSr;

        // 3. SpawnPoint + Glowing Launch Pad Ring
        GameObject spawnPoint = new GameObject("SpawnPoint");
        spawnPoint.transform.position = new Vector3(0f, -3.4f, 0f);
        GameObject padObj = new GameObject("LaunchPadRing");
        padObj.transform.SetParent(spawnPoint.transform, false);
        padObj.transform.localPosition = new Vector3(0f, -0.58f, 0f);
        padObj.transform.localScale = new Vector3(0.9f, 0.9f, 1f);
        SpriteRenderer padSr = padObj.AddComponent<SpriteRenderer>();
        padSr.sprite = spawnRingSprite;
        padSr.sortingLayerName = "Background";

        // 4. EventSystem
        GameObject esObj = new GameObject("EventSystem");
        esObj.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
        esObj.AddComponent<InputSystemUIInputModule>();
#else
        esObj.AddComponent<StandaloneInputModule>();
#endif

        // 5. UI_Canvas
        GameObject canvasObj = new GameObject("UI_Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObj.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.matchWidthOrHeight = 0.5f;

        Color cyanAccent = new Color(0f, 0.95f, 1f, 1f);
        Color goldAccent = new Color(1f, 0.8f, 0.05f, 1f);
        Color cardTint = Color.white; // Uses CyberCard9Slice's dark fill + cyan border

        // HUD_TopBar (3 sleek chamfered cards)
        GameObject hudTop = new GameObject("HUD_TopBar", typeof(RectTransform));
        hudTop.transform.SetParent(canvasObj.transform, false);
        RectTransform hudRect = hudTop.GetComponent<RectTransform>();
        hudRect.anchorMin = new Vector2(0f, 1f);
        hudRect.anchorMax = new Vector2(1f, 1f);
        hudRect.pivot = new Vector2(0.5f, 1f);
        hudRect.anchoredPosition = new Vector2(0f, -32f);
        hudRect.sizeDelta = new Vector2(-48f, 120f);

        // Top-Left: Score Card
        GameObject scoreCard = CreateSlicedCard("ScoreCard", hudTop.transform, new Vector2(0f, 0f), new Vector2(0.24f, 1f), cardTint, cyberCardSprite);
        CreateTMP("ScoreLabel", scoreCard.transform, "SCORE", 20, new Vector2(0.12f, 0.56f), new Vector2(0.9f, 0.9f), TextAlignmentOptions.Left, new Color(0.55f, 0.72f, 0.85f, 1f));
        TextMeshProUGUI scoreText = CreateTMP("ScoreText", scoreCard.transform, "0", 42, new Vector2(0.12f, 0.1f), new Vector2(0.9f, 0.6f), TextAlignmentOptions.Left, cyanAccent);

        // Top-Center: Stage Card
        GameObject stageCard = CreateSlicedCard("StageCard", hudTop.transform, new Vector2(0.26f, 0.08f), new Vector2(0.60f, 0.95f), cardTint, cyberCardSprite);
        TextMeshProUGUI stageTitleText = CreateTMP("StageTitleText", stageCard.transform, "STAGE 01", 32, new Vector2(0.05f, 0.18f), new Vector2(0.95f, 0.88f), TextAlignmentOptions.Center, cyanAccent);

        // Top-Right: Shards Card + Map Button + Pause Button
        GameObject shardsCard = CreateSlicedCard("ShardsCard", hudTop.transform, new Vector2(0.62f, 0f), new Vector2(0.79f, 1f), cardTint, cyberCardSprite);
        CreateTMP("ShardsLabel", shardsCard.transform, "COINS", 18, new Vector2(0.1f, 0.56f), new Vector2(0.9f, 0.9f), TextAlignmentOptions.Center, new Color(0.55f, 0.72f, 0.85f, 1f));
        TextMeshProUGUI shardsText = CreateTMP("ShardsText", shardsCard.transform, "0", 36, new Vector2(0.1f, 0.1f), new Vector2(0.9f, 0.6f), TextAlignmentOptions.Center, goldAccent);

        // MAP button removed – only Pause button remains in top-right HUD (wider, occupying map space too)
        Button hudPauseBtn = CreateSlicedButton("PauseBtn", hudTop.transform, "||", 32, new Vector2(0.805f, 0.08f), new Vector2(1f, 0.92f), cardTint, cyanAccent, cyberCardSprite);

        // Overdrive Meter Bar (centered below HUD_TopBar)
        Sprite solidBarSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SPRITES_DIR}/SolidBar.png");
        GameObject overdriveCard = CreateSlicedCard("OverdriveBarCard", canvasObj.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), cardTint, cyberCardSprite);
        RectTransform odCardRt = overdriveCard.GetComponent<RectTransform>();
        odCardRt.pivot = new Vector2(0.5f, 1f);
        odCardRt.anchoredPosition = new Vector2(0f, -162f);
        odCardRt.sizeDelta = new Vector2(460f, 38f);

        GameObject odFillObj = new GameObject("OverdriveFill", typeof(RectTransform), typeof(Image));
        odFillObj.transform.SetParent(overdriveCard.transform, false);
        RectTransform odFillRt = odFillObj.GetComponent<RectTransform>();
        odFillRt.anchorMin = new Vector2(0.03f, 0.16f);
        odFillRt.anchorMax = new Vector2(0.97f, 0.84f);
        odFillRt.offsetMin = Vector2.zero;
        odFillRt.offsetMax = Vector2.zero;
        Image overdriveFillImg = odFillObj.GetComponent<Image>();
        overdriveFillImg.sprite = solidBarSprite != null ? solidBarSprite : cyberCardSprite;
        overdriveFillImg.type = Image.Type.Filled;
        overdriveFillImg.fillMethod = Image.FillMethod.Horizontal;
        overdriveFillImg.fillAmount = 0f;
        overdriveFillImg.color = new Color(0f, 0.95f, 1f, 0.90f);

        TextMeshProUGUI overdriveStatusText = CreateTMP("OverdriveStatusText", overdriveCard.transform, "OVERDRIVE 0%", 18, new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.95f), TextAlignmentOptions.Center, Color.white);

        // KnifeAmmoPanel (Bottom-Left chamfered capsule)
        GameObject ammoPanelCard = CreateSlicedCard("KnifeAmmoPanel", canvasObj.transform, new Vector2(0f, 0f), new Vector2(0f, 0f), cardTint, cyberCardSprite);
        RectTransform ammoCardRect = ammoPanelCard.GetComponent<RectTransform>();
        ammoCardRect.pivot = new Vector2(0f, 0f);
        ammoCardRect.anchoredPosition = new Vector2(28f, 40f);
        ammoCardRect.sizeDelta = new Vector2(96f, 430f);

        GameObject ammoContainer = new GameObject("AmmoContainer", typeof(RectTransform), typeof(VerticalLayoutGroup));
        ammoContainer.transform.SetParent(ammoPanelCard.transform, false);
        RectTransform acRect = ammoContainer.GetComponent<RectTransform>();
        acRect.anchorMin = Vector2.zero;
        acRect.anchorMax = Vector2.one;
        acRect.offsetMin = new Vector2(10f, 20f);
        acRect.offsetMax = new Vector2(-10f, -20f);
        VerticalLayoutGroup vlg = ammoContainer.GetComponent<VerticalLayoutGroup>();
        vlg.spacing = 6f;
        vlg.childAlignment = TextAnchor.LowerCenter;
        vlg.childControlWidth = false;
        vlg.childControlHeight = false;

        // Panel_MainMenu (upgraded futuristic glass layout so animated cyber grid & motes shine behind)
        GameObject mainMenu = CreateFullPanel("Panel_MainMenu", canvasObj.transform, new Color(0.012f, 0.022f, 0.048f, 0.78f));

        // Soft pulsing outer aura behind TitleCard
        GameObject titleGlowObj = new GameObject("TitleCardGlow", typeof(RectTransform), typeof(Image));
        titleGlowObj.transform.SetParent(mainMenu.transform, false);
        RectTransform tgRt = titleGlowObj.GetComponent<RectTransform>();
        tgRt.anchorMin = new Vector2(0.04f, 0.615f);
        tgRt.anchorMax = new Vector2(0.96f, 0.895f);
        tgRt.offsetMin = Vector2.zero;
        tgRt.offsetMax = Vector2.zero;
        Image titleGlowImg = titleGlowObj.GetComponent<Image>();
        titleGlowImg.sprite = radialGlowSprite;
        titleGlowImg.color = new Color(0f, 0.92f, 1f, 0.28f);

        GameObject titleCard = CreateSlicedCard("TitleCard", mainMenu.transform, new Vector2(0.08f, 0.645f), new Vector2(0.92f, 0.865f), cardTint, cyberCardSprite);
        titleCard.AddComponent<RectMask2D>();

        // Sweeping neon light bar inside TitleCard
        GameObject sweepObj = new GameObject("TitleSweepBar", typeof(RectTransform), typeof(Image));
        sweepObj.transform.SetParent(titleCard.transform, false);
        RectTransform sweepRt = sweepObj.GetComponent<RectTransform>();
        sweepRt.anchorMin = new Vector2(0.5f, 0f);
        sweepRt.anchorMax = new Vector2(0.5f, 1f);
        sweepRt.sizeDelta = new Vector2(140f, 80f);
        sweepRt.localRotation = Quaternion.Euler(0f, 0f, -18f);
        Image sweepImg = sweepObj.GetComponent<Image>();
        sweepImg.color = new Color(0.3f, 0.98f, 1f, 0.18f);

        // Flanking decorative cyber blades inside TitleCard
        Sprite menuBladeSprite = (skins != null && skins.Length > 0) ? skins[0].bladeSprite : null;
        RectTransform leftBladeRt = null;
        RectTransform rightBladeRt = null;
        if (menuBladeSprite != null)
        {
            GameObject lb = new GameObject("LeftDecoBlade", typeof(RectTransform), typeof(Image));
            lb.transform.SetParent(titleCard.transform, false);
            leftBladeRt = lb.GetComponent<RectTransform>();
            leftBladeRt.anchorMin = new Vector2(0.08f, 0.5f);
            leftBladeRt.anchorMax = new Vector2(0.08f, 0.5f);
            leftBladeRt.sizeDelta = new Vector2(46f, 175f);
            leftBladeRt.localRotation = Quaternion.Euler(0f, 0f, -24f);
            Image lbImg = lb.GetComponent<Image>();
            lbImg.sprite = menuBladeSprite;
            lbImg.color = new Color(0.75f, 0.98f, 1f, 0.55f);
            lbImg.preserveAspect = true;

            GameObject rb = new GameObject("RightDecoBlade", typeof(RectTransform), typeof(Image));
            rb.transform.SetParent(titleCard.transform, false);
            rightBladeRt = rb.GetComponent<RectTransform>();
            rightBladeRt.anchorMin = new Vector2(0.92f, 0.5f);
            rightBladeRt.anchorMax = new Vector2(0.92f, 0.5f);
            rightBladeRt.sizeDelta = new Vector2(46f, 175f);
            rightBladeRt.localRotation = Quaternion.Euler(0f, 0f, 24f);
            Image rbImg = rb.GetComponent<Image>();
            rbImg.sprite = menuBladeSprite;
            rbImg.color = new Color(0.75f, 0.98f, 1f, 0.55f);
            rbImg.preserveAspect = true;
        }

        // Crisp 2-part title with gradient + glow divider so both lines always fit cleanly
        TextMeshProUGUI titleMain = CreateTMP("Title", titleCard.transform, "CYBER BLADE", 76, new Vector2(0.06f, 0.44f), new Vector2(0.94f, 0.88f), TextAlignmentOptions.Center, Color.white);
        titleMain.enableVertexGradient = true;
        titleMain.colorGradient = new VertexGradient(
            new Color(0.85f, 1f, 1f, 1f),
            new Color(0.85f, 1f, 1f, 1f),
            cyanAccent,
            cyanAccent);

        Image titleDividerImg = CreateDividerLine("TitleDivider", titleCard.transform, new Vector2(0.16f, 0.38f), new Vector2(0.84f, 0.405f), cyanAccent);

        TextMeshProUGUI titleSub = CreateTMP("TitleSub", titleCard.transform, "// OVERDRIVE //", 32, new Vector2(0.08f, 0.10f), new Vector2(0.92f, 0.34f), TextAlignmentOptions.Center, Color.white);
        titleSub.characterSpacing = 12f;

        GameObject highScoreCard = CreateSlicedCard("HighScoreCard", mainMenu.transform, new Vector2(0.09f, 0.555f), new Vector2(0.49f, 0.625f), cardTint, cyberCardSprite);
        TextMeshProUGUI highScoreText = CreateTMP("HighScoreText", highScoreCard.transform, "HIGH: 0", 30, new Vector2(0.05f, 0.1f), new Vector2(0.95f, 0.9f), TextAlignmentOptions.Center, goldAccent);

        Button modeBadgeBtn = CreateSlicedButton("MenuModeBadgeBtn", mainMenu.transform, "MODE : MEDIUM", 26, new Vector2(0.51f, 0.555f), new Vector2(0.91f, 0.625f), cardTint, cyanAccent, cyberCardSprite);
        TextMeshProUGUI menuModeBadgeText = modeBadgeBtn.GetComponentInChildren<TextMeshProUGUI>();

        Button playBtn = CreateSlicedButton("PlayBtn", mainMenu.transform, "LAUNCH", 40, new Vector2(0.09f, 0.445f), new Vector2(0.57f, 0.535f), new Color(0f, 0.95f, 1f, 1f), Color.white, cyberCardSprite);
        Button endlessBtn = CreateSlicedButton("EndlessBtn", mainMenu.transform, "ENDLESS", 34, new Vector2(0.59f, 0.445f), new Vector2(0.91f, 0.535f), new Color(0.55f, 0.25f, 0.95f, 1f), Color.white, cyberCardSprite);

        Button openLevelSelectBtn = CreateSlicedButton("OpenLevelSelectBtn", mainMenu.transform, "SECTORS", 32, new Vector2(0.16f, 0.345f), new Vector2(0.84f, 0.425f), cardTint, cyanAccent, cyberCardSprite);
        Button openShopBtn = CreateSlicedButton("OpenShopBtn", mainMenu.transform, "SKIN SHOP", 32, new Vector2(0.16f, 0.245f), new Vector2(0.84f, 0.325f), cardTint, goldAccent, cyberCardSprite);
        Button openSettingsBtn = CreateSlicedButton("OpenSettingsBtn", mainMenu.transform, "SETTINGS", 32, new Vector2(0.16f, 0.145f), new Vector2(0.84f, 0.225f), cardTint, new Color(0.72f, 0.88f, 1f, 1f), cyberCardSprite);

        // Equipped Knife Showcase Bar at bottom of Main Menu
        GameObject showcaseCard = CreateSlicedCard("EquippedKnifeCard", mainMenu.transform, new Vector2(0.20f, 0.045f), new Vector2(0.80f, 0.125f), cardTint, cyberCardSprite);
        CreateTMP("EquippedLabel", showcaseCard.transform, "ACTIVE BLADE", 22, new Vector2(0.06f, 0.1f), new Vector2(0.52f, 0.9f), TextAlignmentOptions.Center, new Color(0.65f, 0.88f, 1f, 1f));
        GameObject showcaseKnifeObj = new GameObject("MenuKnifeShowcase", typeof(RectTransform), typeof(Image));
        showcaseKnifeObj.transform.SetParent(showcaseCard.transform, false);
        RectTransform skRt = showcaseKnifeObj.GetComponent<RectTransform>();
        skRt.anchorMin = new Vector2(0.74f, 0.5f);
        skRt.anchorMax = new Vector2(0.74f, 0.5f);
        skRt.sizeDelta = new Vector2(46f, 150f);
        skRt.localRotation = Quaternion.Euler(0f, 0f, -90f);
        Image menuKnifeShowcaseImg = showcaseKnifeObj.GetComponent<Image>();
        if (menuBladeSprite != null) menuKnifeShowcaseImg.sprite = menuBladeSprite;
        menuKnifeShowcaseImg.preserveAspect = true;

        CyberTitleFX titleFx = titleCard.AddComponent<CyberTitleFX>();
        titleFx.outerGlowImage = titleGlowImg;
        titleFx.sweepBar = sweepRt;
        titleFx.dividerImage = titleDividerImg;
        titleFx.leftBlade = leftBladeRt;
        titleFx.rightBlade = rightBladeRt;
        titleFx.launchButton = playBtn.GetComponent<RectTransform>();

        // Panel_Settings (SFX, Music, Vibrate, and Easy / Medium / Hard difficulty toggles)
        GameObject settingsPanel = CreateFullPanel("Panel_Settings", canvasObj.transform, new Color(0.012f, 0.022f, 0.048f, 0.84f));
        GameObject settingsCard = CreateSlicedCard("SettingsCard", settingsPanel.transform, new Vector2(0.09f, 0.13f), new Vector2(0.91f, 0.87f), cardTint, cyberCardSprite);
        CreateTMP("SettingsHeader", settingsCard.transform, "SYSTEM // SETTINGS", 48, new Vector2(0.06f, 0.84f), new Vector2(0.94f, 0.95f), TextAlignmentOptions.Center, cyanAccent);
        CreateDividerLine("SettingsDivider", settingsCard.transform, new Vector2(0.14f, 0.82f), new Vector2(0.86f, 0.832f), cyanAccent);

        Button soundToggleBtn = CreateSlicedButton("SoundToggleBtn", settingsCard.transform, "SFX : ON", 32, new Vector2(0.14f, 0.67f), new Vector2(0.86f, 0.78f), cardTint, cyanAccent, cyberCardSprite);
        Button musicToggleBtn = CreateSlicedButton("MusicToggleBtn", settingsCard.transform, "MUSIC : ON", 32, new Vector2(0.14f, 0.53f), new Vector2(0.86f, 0.64f), cardTint, cyanAccent, cyberCardSprite);
        Button vibrateToggleBtn = CreateSlicedButton("VibrateToggleBtn", settingsCard.transform, "VIBRATE : ON", 32, new Vector2(0.14f, 0.39f), new Vector2(0.86f, 0.50f), cardTint, cyanAccent, cyberCardSprite);
        Button difficultyToggleBtn = CreateSlicedButton("DifficultyToggleBtn", settingsCard.transform, "MODE : MEDIUM", 32, new Vector2(0.14f, 0.25f), new Vector2(0.86f, 0.36f), cardTint, cyanAccent, cyberCardSprite);
        Button settingsBackBtn = CreateSlicedButton("SettingsBackBtn", settingsCard.transform, "BACK", 34, new Vector2(0.22f, 0.06f), new Vector2(0.78f, 0.18f), cardTint, Color.white, cyberCardSprite);

        SettingsUI settingsUI = settingsPanel.AddComponent<SettingsUI>();
        settingsUI.soundToggleBtn       = soundToggleBtn;
        settingsUI.soundToggleText      = soundToggleBtn.GetComponentInChildren<TextMeshProUGUI>();
        settingsUI.musicToggleBtn       = musicToggleBtn;
        settingsUI.musicToggleText      = musicToggleBtn.GetComponentInChildren<TextMeshProUGUI>();
        settingsUI.vibrateToggleBtn     = vibrateToggleBtn;
        settingsUI.vibrateToggleText    = vibrateToggleBtn.GetComponentInChildren<TextMeshProUGUI>();
        settingsUI.difficultyToggleBtn  = difficultyToggleBtn;
        settingsUI.difficultyToggleText = difficultyToggleBtn.GetComponentInChildren<TextMeshProUGUI>();
        UnityEventTools.AddPersistentListener(soundToggleBtn.onClick, settingsUI.OnToggleSound);
        UnityEventTools.AddPersistentListener(musicToggleBtn.onClick, settingsUI.OnToggleMusic);
        UnityEventTools.AddPersistentListener(vibrateToggleBtn.onClick, settingsUI.OnToggleVibrate);
        UnityEventTools.AddPersistentListener(difficultyToggleBtn.onClick, settingsUI.OnCycleDifficulty);

        // Panel_Shop
        GameObject shopPanel = CreateFullPanel("Panel_Shop", canvasObj.transform, new Color(0.012f, 0.022f, 0.048f, 0.86f));
        CreateTMP("ShopHeader", shopPanel.transform, "ARMORY // SKINS", 52, new Vector2(0.08f, 0.875f), new Vector2(0.92f, 0.945f), TextAlignmentOptions.Center, cyanAccent);
        CreateDividerLine("ShopDivider", shopPanel.transform, new Vector2(0.18f, 0.865f), new Vector2(0.82f, 0.872f), cyanAccent);
        TextMeshProUGUI shopCoinsText = CreateTMP("CoinsBalanceText", shopPanel.transform, "COINS: 0", 34, new Vector2(0.1f, 0.805f), new Vector2(0.9f, 0.86f), TextAlignmentOptions.Center, goldAccent);

        GameObject shopGridObj = new GameObject("ShopGridContainer", typeof(RectTransform), typeof(GridLayoutGroup));
        shopGridObj.transform.SetParent(shopPanel.transform, false);
        RectTransform shopGridRect = shopGridObj.GetComponent<RectTransform>();
        shopGridRect.anchorMin = new Vector2(0.06f, 0.15f);
        shopGridRect.anchorMax = new Vector2(0.94f, 0.79f);
        shopGridRect.offsetMin = Vector2.zero;
        shopGridRect.offsetMax = Vector2.zero;
        GridLayoutGroup shopGlg = shopGridObj.GetComponent<GridLayoutGroup>();
        shopGlg.cellSize = new Vector2(430f, 340f);
        shopGlg.spacing = new Vector2(28f, 28f);
        shopGlg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        shopGlg.constraintCount = 2;
        shopGlg.childAlignment = TextAnchor.MiddleCenter;

        KnifeSkinShopUI shopUI = shopPanel.AddComponent<KnifeSkinShopUI>();
        shopUI.gridContainer = shopGridObj.transform;
        shopUI.skinItemPrefab = skinItemPrefab;
        shopUI.coinsBalanceText = shopCoinsText;
        Button shopBackBtn = CreateSlicedButton("ShopBackBtn", shopPanel.transform, "BACK", 34, new Vector2(0.30f, 0.05f), new Vector2(0.70f, 0.12f), cardTint, cyanAccent, cyberCardSprite);

        // Panel_LevelSelect
        GameObject levelSelect = CreateFullPanel("Panel_LevelSelect", canvasObj.transform, new Color(0.012f, 0.022f, 0.048f, 0.86f));
        CreateTMP("Header", levelSelect.transform, "SECTOR SELECT", 54, new Vector2(0.1f, 0.86f), new Vector2(0.9f, 0.94f), TextAlignmentOptions.Center, cyanAccent);
        CreateDividerLine("LevelDivider", levelSelect.transform, new Vector2(0.18f, 0.85f), new Vector2(0.82f, 0.857f), cyanAccent);

        GameObject gridObj = new GameObject("LevelGridContainer", typeof(RectTransform), typeof(GridLayoutGroup));
        gridObj.transform.SetParent(levelSelect.transform, false);
        RectTransform gridRect = gridObj.GetComponent<RectTransform>();
        gridRect.anchorMin = new Vector2(0.06f, 0.16f);
        gridRect.anchorMax = new Vector2(0.94f, 0.83f);
        gridRect.offsetMin = Vector2.zero;
        gridRect.offsetMax = Vector2.zero;
        GridLayoutGroup glg = gridObj.GetComponent<GridLayoutGroup>();
        glg.cellSize = new Vector2(185f, 185f);
        glg.spacing = new Vector2(24f, 24f);
        glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        glg.constraintCount = 4;
        glg.childAlignment = TextAnchor.MiddleCenter;

        LevelSelectUI lsUI = levelSelect.AddComponent<LevelSelectUI>();
        lsUI.gridContainer = gridObj.transform;
        lsUI.levelButtonPrefab = levelBtnPrefab;
        Button lsBackBtn = CreateSlicedButton("BackBtn", levelSelect.transform, "BACK", 34, new Vector2(0.30f, 0.05f), new Vector2(0.70f, 0.12f), cardTint, cyanAccent, cyberCardSprite);

        // Panel_Pause (Framed modal card)
        GameObject pausePanel = CreateFullPanel("Panel_Pause", canvasObj.transform, new Color(0.012f, 0.022f, 0.048f, 0.82f));
        GameObject pauseCard = CreateSlicedCard("PauseCard", pausePanel.transform, new Vector2(0.10f, 0.20f), new Vector2(0.90f, 0.78f), cardTint, cyberCardSprite);
        CreateTMP("PauseTitle", pauseCard.transform, "SYSTEM PAUSED", 56, new Vector2(0.06f, 0.77f), new Vector2(0.94f, 0.92f), TextAlignmentOptions.Center, cyanAccent);
        CreateDividerLine("PauseDivider", pauseCard.transform, new Vector2(0.14f, 0.74f), new Vector2(0.86f, 0.755f), cyanAccent);
        Button resumeBtn = CreateSlicedButton("ResumeBtn", pauseCard.transform, "RESUME", 38, new Vector2(0.14f, 0.53f), new Vector2(0.86f, 0.69f), new Color(0f, 0.95f, 1f, 1f), Color.white, cyberCardSprite);
        Button pauseRestartBtn = CreateSlicedButton("PauseRestartBtn", pauseCard.transform, "RESTART", 34, new Vector2(0.14f, 0.32f), new Vector2(0.86f, 0.47f), cardTint, cyanAccent, cyberCardSprite);
        Button pauseMenuBtn = CreateSlicedButton("PauseMenuBtn", pauseCard.transform, "MAIN MENU", 34, new Vector2(0.14f, 0.11f), new Vector2(0.86f, 0.26f), cardTint, Color.white, cyberCardSprite);

        // Panel_StageClear (Framed modal card)
        GameObject stageClear = CreateFullPanel("Panel_StageClear", canvasObj.transform, new Color(0.010f, 0.035f, 0.055f, 0.82f));
        GameObject stageClearCard = CreateSlicedCard("StageClearCard", stageClear.transform, new Vector2(0.10f, 0.24f), new Vector2(0.90f, 0.74f), cardTint, cyberCardSprite);
        Color emeraldAccent = new Color(0.2f, 1f, 0.7f, 1f);
        TextMeshProUGUI stageClearTitle = CreateTMP("StageClearTitle", stageClearCard.transform, "SECTOR CLEARED", 54, new Vector2(0.06f, 0.68f), new Vector2(0.94f, 0.89f), TextAlignmentOptions.Center, emeraldAccent);
        CreateDividerLine("StageClearDivider", stageClearCard.transform, new Vector2(0.14f, 0.64f), new Vector2(0.86f, 0.658f), emeraldAccent);
        Button nextLevelBtn = CreateSlicedButton("NextLevelBtn", stageClearCard.transform, "NEXT SECTOR", 38, new Vector2(0.14f, 0.39f), new Vector2(0.86f, 0.57f), new Color(0.1f, 0.95f, 0.65f, 1f), Color.white, cyberCardSprite);
        Button stageClearMenuBtn = CreateSlicedButton("StageClearMenuBtn", stageClearCard.transform, "MAIN MENU", 34, new Vector2(0.14f, 0.14f), new Vector2(0.86f, 0.32f), cardTint, cyanAccent, cyberCardSprite);

        // Panel_GameOver (Framed modal card)
        GameObject gameOver = CreateFullPanel("Panel_GameOver", canvasObj.transform, new Color(0.055f, 0.008f, 0.025f, 0.84f));
        GameObject gameOverCard = CreateSlicedCard("GameOverCard", gameOver.transform, new Vector2(0.10f, 0.21f), new Vector2(0.90f, 0.77f), cardTint, cyberCardSprite);
        Color crimsonAccent = new Color(1f, 0.18f, 0.42f, 1f);
        CreateTMP("GameOverTitle", gameOverCard.transform, "BLADE DEFLECTED", 54, new Vector2(0.06f, 0.74f), new Vector2(0.94f, 0.91f), TextAlignmentOptions.Center, crimsonAccent);
        CreateDividerLine("GameOverDivider", gameOverCard.transform, new Vector2(0.14f, 0.70f), new Vector2(0.86f, 0.715f), crimsonAccent);
        TextMeshProUGUI finalScoreText = CreateTMP("FinalScoreText", gameOverCard.transform, "SCORE: 0", 42, new Vector2(0.10f, 0.52f), new Vector2(0.90f, 0.66f), TextAlignmentOptions.Center, goldAccent);
        Button retryBtn = CreateSlicedButton("RetryLevelBtn", gameOverCard.transform, "RETRY", 38, new Vector2(0.14f, 0.30f), new Vector2(0.86f, 0.47f), new Color(1f, 0.12f, 0.36f, 1f), Color.white, cyberCardSprite);
        Button levelMenuBtn = CreateSlicedButton("LevelMenuBtn", gameOverCard.transform, "MAIN MENU", 34, new Vector2(0.14f, 0.09f), new Vector2(0.86f, 0.24f), cardTint, cyanAccent, cyberCardSprite);

        // 6. GameManager
        GameObject gmObj = new GameObject("GameManager");
        GameManager gm = gmObj.AddComponent<GameManager>();
        gm.allLevels = levels;
        gm.allSkins = skins;
        gm.cyberCore = cyberCore;
        gm.knifePrefab = knifePrefab;
        gm.spawnPoint = spawnPoint.transform;
        gm.scoreText = scoreText;
        gm.stageTitleText = stageTitleText;
        gm.shardsText = shardsText;
        gm.highScoreText = highScoreText;
        gm.finalScoreText = finalScoreText;
        gm.stageClearTitle = stageClearTitle;
        gm.ammoPanelContainer = ammoContainer.transform;
        gm.ammoIconPrefab = ammoIconPrefab;
        gm.mainMenuPanel = mainMenu;
        gm.levelSelectPanel = levelSelect;
        gm.shopPanel = shopPanel;
        gm.settingsPanel = settingsPanel;
        gm.pausePanel = pausePanel;
        gm.stageClearPanel = stageClear;
        gm.gameOverPanel = gameOver;
        gm.overdriveFillImage = overdriveFillImg;
        gm.overdriveStatusText = overdriveStatusText;
        gm.menuModeBadgeText = menuModeBadgeText;
        gm.menuKnifeShowcase = menuKnifeShowcaseImg;

        UnityEventTools.AddPersistentListener(playBtn.onClick, gm.OnPlayButton);
        UnityEventTools.AddPersistentListener(endlessBtn.onClick, gm.OnEndlessButton);
        UnityEventTools.AddPersistentListener(modeBadgeBtn.onClick, gm.OnOpenSettingsButton);
        UnityEventTools.AddPersistentListener(openLevelSelectBtn.onClick, gm.OnOpenLevelSelectButton);
        UnityEventTools.AddPersistentListener(openShopBtn.onClick, gm.OnOpenShopButton);
        UnityEventTools.AddPersistentListener(openSettingsBtn.onClick, gm.OnOpenSettingsButton);
        UnityEventTools.AddPersistentListener(settingsBackBtn.onClick, gm.OnMainMenuButton);
        UnityEventTools.AddPersistentListener(shopBackBtn.onClick, gm.OnMainMenuButton);
        UnityEventTools.AddPersistentListener(hudPauseBtn.onClick, gm.OnPauseButton);
        UnityEventTools.AddPersistentListener(resumeBtn.onClick, gm.OnResumeButton);
        UnityEventTools.AddPersistentListener(pauseRestartBtn.onClick, gm.OnRetryLevelButton);
        UnityEventTools.AddPersistentListener(pauseMenuBtn.onClick, gm.OnMainMenuButton);
        UnityEventTools.AddPersistentListener(lsBackBtn.onClick, gm.OnMainMenuButton);
        UnityEventTools.AddPersistentListener(nextLevelBtn.onClick, gm.OnNextLevelButton);
        UnityEventTools.AddPersistentListener(stageClearMenuBtn.onClick, gm.OnMainMenuButton);
        UnityEventTools.AddPersistentListener(retryBtn.onClick, gm.OnRetryLevelButton);
        UnityEventTools.AddPersistentListener(levelMenuBtn.onClick, gm.OnMainMenuButton);

        // Screen Flash Overlay (non-raycast) + CyberVFX manager
        GameObject flashObj = CreateFullPanel("ScreenFlashOverlay", canvasObj.transform, Color.clear);
        Image flashImg = flashObj.GetComponent<Image>();
        flashImg.raycastTarget = false;

        GameObject vfxObj = new GameObject("CyberVFX");
        CyberVFX vfx = vfxObj.AddComponent<CyberVFX>();
        vfx.sparkSprite = moteSprite;
        vfx.screenFlashImage = flashImg;
        vfx.popupFont = cyberFont;

        // AudioManager (procedural cyberpunk SFX & synthwave BGM)
        GameObject audioObj = new GameObject("AudioManager");
        audioObj.AddComponent<AudioManager>();

        string scenePath = $"{SCENES_DIR}/MainGame.unity";
        EditorSceneManager.SaveScene(scene, scenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) };
    }

    private static GameObject CreateFullPanel(string name, Transform parent, Color color)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        obj.GetComponent<Image>().color = color;
        return obj;
    }

    private static GameObject CreateSlicedCard(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Color color, Sprite slicedSprite)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        Image img = obj.GetComponent<Image>();
        img.sprite = slicedSprite;
        img.type = Image.Type.Sliced;
        img.color = color;
        return obj;
    }

    private static TextMeshProUGUI CreateTMP(string name, Transform parent, string text, float fontSize, Vector2 anchorMin, Vector2 anchorMax, TextAlignmentOptions align, Color color)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        TextMeshProUGUI tmp = obj.GetComponent<TextMeshProUGUI>();
        if (cyberFont != null) tmp.font = cyberFont;
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.fontStyle = FontStyles.Bold;
        tmp.characterSpacing = 3.5f;
        tmp.alignment = align;
        tmp.color = color;
        Shadow sh = obj.AddComponent<Shadow>();
        sh.effectColor = new Color(0f, 0f, 0f, 0.85f);
        sh.effectDistance = new Vector2(2f, -2f);
        return tmp;
    }

    private static Image CreateDividerLine(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Color color)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        Image img = obj.GetComponent<Image>();
        img.color = new Color(color.r, color.g, color.b, 0.75f);
        return img;
    }

    private static Button CreateSlicedButton(string name, Transform parent, string label, float fontSize, Vector2 anchorMin, Vector2 anchorMax, Color cardColor, Color textColor, Sprite slicedSprite)
    {
        GameObject obj = CreateSlicedCard(name, parent, anchorMin, anchorMax, cardColor, slicedSprite);
        Button btn = obj.AddComponent<Button>();
        obj.AddComponent<CyberButtonFX>();
        CreateTMP("Label", obj.transform, label, fontSize, Vector2.zero, Vector2.one, TextAlignmentOptions.Center, textColor);
        return btn;
    }
}
