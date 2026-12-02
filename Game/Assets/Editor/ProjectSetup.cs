using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEditor.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

namespace Raft.EditorTools
{
    // Dựng bản thử 1 một lần: dữ liệu (ScriptableObject), tile, prefab, giao diện, scene.
    // Thứ gì đã có thì giữ nguyên (không ghi đè chỉnh sửa tay). Muốn dựng lại thứ nào thì xoá asset đó rồi chạy lại.
    // Menu "Raft/Dựng bản thử", hoặc: Unity -batchmode -quit -executeMethod Raft.EditorTools.ProjectSetup.Build
    public static class ProjectSetup
    {
        const string Data = "Assets/Data", Tiles = "Assets/Tiles", Prefabs = "Assets/Prefabs", UiPrefabs = "Assets/Prefabs/UI";
        const string ScenePath = "Assets/Scenes/Main.unity";
        static Font font;
        static Material litMat, unlitMat;
        const string SettingsDir = "Assets/Settings";
        const string UrpPkg = "Packages/com.unity.render-pipelines.universal";

        // URP + 2D Renderer để có ánh sáng 2D (mặt trời theo giờ, đèn bếp lửa). Tạo một lần, gắn vào Graphics + mọi mức Quality.
        static void EnsurePipeline()
        {
            Directory.CreateDirectory(SettingsDir);
            AssetDatabase.Refresh();
            var rp = Load<UniversalRenderPipelineAsset>(SettingsDir + "/URP-2D.asset");
            if (rp == null)
            {
                var data = ScriptableObject.CreateInstance<Renderer2DData>();
                AssetDatabase.CreateAsset(data, SettingsDir + "/Renderer2D.asset");
                ResourceReloader.ReloadAllNullIn(data, UrpPkg);
                rp = UniversalRenderPipelineAsset.Create(data);
                AssetDatabase.CreateAsset(rp, SettingsDir + "/URP-2D.asset");
            }
            GraphicsSettings.defaultRenderPipeline = rp;
            int cur = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = rp;
            }
            QualitySettings.SetQualityLevel(cur, false);
            AssetDatabase.SaveAssets();
            litMat = Load<Material>(UrpPkg + "/Runtime/Materials/Sprite-Lit-Default.mat");
            unlitMat = Load<Material>(UrpPkg + "/Runtime/Materials/Sprite-Unlit-Default.mat");
        }

        // Thứ cần nhìn rõ cả ban đêm (dấu hiệu, khung chọn, khói độc, mưa): không bị ánh sáng làm tối.
        static T Unlit<T>(T r) where T : Renderer { if (unlitMat != null) r.sharedMaterial = unlitMat; return r; }

        [MenuItem("Raft/Build Prototype Assets")]
        public static void Build()
        {
            AssetDatabase.Refresh();
            EnsurePipeline();
            foreach (var d in new[] { Data, Data + "/Items", Data + "/Buildings", Data + "/Traits", Data + "/Colonists", Tiles, Prefabs, UiPrefabs, "Assets/Scenes" })
                Directory.CreateDirectory(d);
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // ---------------- tile
            var waterT = new[] { WaterTile(0), WaterTile(1), WaterTile(2) };     // nước động (AnimatedTile)
            var raftT = new[] { TileAsset("raft_0", "Tiles/raft_0"), TileAsset("raft_1", "Tiles/raft_1") };
            var sandT = new[] { TileAsset("sand_0", "Tiles/sand_0"), TileAsset("sand_1", "Tiles/sand_1") };
            var grassT = new[] { TileAsset("grass_0", "Tiles/grass_0"), TileAsset("grass_1", "Tiles/grass_1") };
            var smokeT = TileAsset("smoke", "Tiles/smoke");

            // ---------------- vật phẩm
            var wood = Item("Wood", "Wood", "Items/wood");
            var rope = Item("Rope", "Rope", "Items/rope");
            var scrap = Item("Scrap", "Scrap", "Items/scrap");
            var stone = Item("Stone", "Stone", "Items/stone");
            var fish = Item("RawFish", "Raw fish", "Items/fish", it => { it.food = 25; it.healthRisk = 4; });
            var cooked = Item("CookedFish", "Cooked fish", "Items/cooked", it => { it.food = 45; it.moodBonus = 10; });
            var water = Item("Water", "Water", "Items/water");

            // ---------------- công trình
            var floor = Build("Floor", "Raft floor", "Extends the raft by one tile. Must be placed next to the raft edge.", BuildKind.Floor, "Tiles/raft_0", 3f, A(wood, 2));
            var bed = Build("Tent", "Tent", "A place to sleep. Crew who sleep in a tent recover faster and stay in a better mood than on the bare floor.", BuildKind.Bed, "Buildings/tent", 5f, A(wood, 3), A(rope, 2));
            var storage = Build("Chest", "Chest", "Stores up to 40 items. Salvaged, fished and gathered goods are carried here; crew take materials and food from it.", BuildKind.Storage, "Buildings/chest", 4f, A(wood, 5));
            var stove = Build("Firepit", "Firepit", "Crew grill raw fish here. Cooked fish is more filling, safer to eat and lifts mood.", BuildKind.Stove, "Buildings/firepit", 6f, A(stone, 4), A(wood, 2));
            if (stove.lightRadius <= 0f)
            {
                stove.lightRadius = 2.3f;
                stove.lightColor = new Color(1f, 0.62f, 0.3f);
                stove.lightIntensity = 1.1f;
                stove.lightFlicker = true;
                EditorUtility.SetDirty(stove);
            }
            var catcher = Build("Catcher", "Water catcher", "Fills with water only while it rains (up to 12 portions). Crew drink from it, and carry the water to a water tank so it can keep collecting.", BuildKind.Catcher, "Buildings/catcher", 5f, A(wood, 3), A(rope, 2));
            var tank = Build("WaterTank", "Water tank", "Stores up to 40 portions of water. Crew carry water here from the catchers and can drink from it.", BuildKind.WaterTank, "Buildings/tank", 6f, A(wood, 6), A(scrap, 2));

            // ---------------- tab thanh xây (bản thử)
            var cats = new List<BuildCategory>
            {
                Category("Raft", "Raft", "Fx/cat_raft", floor, storage),
                Category("Rest", "Rest", "Fx/cat_rest", bed),
                Category("Food", "Food", "Fx/cat_food", stove),
                Category("Water", "Water", "Fx/cat_water", catcher, tank),
            };

            // ---------------- đặc điểm (bản thử)
            var glutton = Trait("Glutton", "Glutton", "Gets hungry faster.", t => t.hungerRate = 1.4f);
            var shortSleeper = Trait("ShortSleeper", "Short sleeper", "Gets tired more slowly.", t => t.restRate = 0.7f);
            var cheerful = Trait("Cheerful", "Cheerful", "Higher mood.", t => t.moodOffset = 12f);

            // ---------------- thuyền viên (bản thử)
            var minh = Crew("Minh", "crew_a", new[] { WorkType.Fish, WorkType.Cook }, new[] { WorkType.Build }, glutton);
            var lan = Crew("Lan", "crew_b", new[] { WorkType.Build, WorkType.Salvage }, new[] { WorkType.Fish }, cheerful);
            var tung = Crew("Tung", "crew_c", new[] { WorkType.Gather, WorkType.Haul }, new[] { WorkType.Cook }, shortSleeper, "Tung");

            // ---------------- đảo
            var island = Load<IslandDef>(Data + "/Island.asset");
            if (island == null)
            {
                island = ScriptableObject.CreateInstance<IslandDef>();
                island.displayName = "Deserted island";
                island.map =
                    "....ssss......\n" +
                    "..ssggggss....\n" +
                    ".ssgTggTgss...\n" +
                    "ssggggRgggs...\n" +
                    "sgTggggggTgs..\n" +
                    "sggggRggggs...\n" +
                    "sggTgggTggs...\n" +
                    "ssgggRgggss...\n" +
                    ".ssgTgggss....\n" +
                    "..ssssss......";
                AssetDatabase.CreateAsset(island, Data + "/Island.asset");
            }

            // ---------------- cấu hình
            var cfg = Load<GameConfig>(Data + "/GameConfig.asset");
            if (cfg == null)
            {
                cfg = ScriptableObject.CreateInstance<GameConfig>();
                cfg.island = island;
                cfg.rawFish = fish;
                cfg.cookedFish = cooked;
                cfg.waterIcon = Spr("Items/water");
                cfg.waterItem = water;
                cfg.treeYield = A(wood, 3);
                cfg.rockYield = A(stone, 2);
                cfg.flotsamLoot = new List<LootEntry>
                {
                    new LootEntry { item = wood, min = 1, max = 2, weight = 6 },
                    new LootEntry { item = rope, min = 1, max = 1, weight = 2 },
                    new LootEntry { item = scrap, min = 1, max = 1, weight = 1.5f },
                };
                cfg.startBuildings = new List<StartBuilding>
                {
                    new StartBuilding { def = storage, cell = new Vector2Int(0, 3) },
                    new StartBuilding { def = catcher, cell = new Vector2Int(3, 3) },
                    new StartBuilding { def = tank, cell = new Vector2Int(2, 3) },
                };
                cfg.startItems = new List<ItemAmount> { A(wood, 12), A(rope, 3), A(scrap, 0), A(stone, 0), A(fish, 4), A(cooked, 2) };
                cfg.colonists = new List<ColonistDef> { minh, lan, tung };
                cfg.buildCategories = cats;
                AssetDatabase.CreateAsset(cfg, Data + "/GameConfig.asset");
            }
            else if (cfg.buildCategories == null || cfg.buildCategories.Count == 0)
            {
                // cấu hình cũ chưa có tab: chỉ điền thêm, giữ nguyên chỗ đã sửa tay
                cfg.buildCategories = cats;
                EditorUtility.SetDirty(cfg);
            }
            AssetDatabase.SaveAssets();

            // ---------------- prefab
            var colonistP = ColonistPrefab();
            var buildingP = SimplePrefab<Building>("Building", null);
            var pileP = SimplePrefab<ItemPile>("ItemPile", null);
            var flotsamP = FlotsamPrefab();
            var treeP = NodePrefab("Tree", "Buildings/palm");
            var rockP = NodePrefab("Rock", "Buildings/rock");
            var graveP = GravePrefab();
            var hudP = HudPrefab();

            // ---------------- scene
            if (!File.Exists(ScenePath))
                BuildScene(cfg, waterT, raftT, sandT, grassT, smokeT, colonistP, buildingP, pileP, flotsamP, treeP, rockP, graveP, hudP);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            PlayerSettings.productName = "Raft Colony (prototype)";
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            AssetDatabase.SaveAssets();
            Debug.Log("[Raft] Prototype assets built.");
        }

        // ================================================================ dữ liệu

        static T Load<T>(string path) where T : Object { return AssetDatabase.LoadAssetAtPath<T>(path); }
        static Sprite Spr(string artPath) { return Load<Sprite>("Assets/Art/" + artPath + ".png"); }
        static ItemAmount A(ItemDef it, int n) { return new ItemAmount { item = it, amount = n }; }

        static TileBase TileAsset(string name, string art)
        {
            string p = Tiles + "/" + name + ".asset";
            var t = Load<Tile>(p);
            if (t != null) return t;
            t = ScriptableObject.CreateInstance<Tile>();
            t.sprite = Spr(art);
            t.colliderType = Tile.ColliderType.None;
            AssetDatabase.CreateAsset(t, p);
            return t;
        }

        // Ô nước động: 8 khung hình (Art/Tiles/water_<v>_<f>.png, vẽ ở art_raft.py), mỗi ô chạy tốc độ hơi khác nhau
        // nên mặt biển không nhấp nháy đồng loạt.
        const int WaterFrames = 8;
        static TileBase WaterTile(int v)
        {
            string p = Tiles + "/water_" + v + "_anim.asset";
            var t = Load<AnimatedTile>(p);
            if (t != null) return t;
            t = ScriptableObject.CreateInstance<AnimatedTile>();
            t.m_AnimatedSprites = new Sprite[WaterFrames];
            for (int f = 0; f < WaterFrames; f++) t.m_AnimatedSprites[f] = Spr("Tiles/water_" + v + "_" + f);
            t.m_MinSpeed = 3f;
            t.m_MaxSpeed = 4.5f;
            t.m_AnimationStartTime = 0f;
            t.m_TileColliderType = Tile.ColliderType.None;
            AssetDatabase.CreateAsset(t, p);
            return t;
        }

        static ItemDef Item(string file, string display, string art, System.Action<ItemDef> setup = null)
        {
            string p = Data + "/Items/" + file + ".asset";
            var it = Load<ItemDef>(p);
            var carry = Spr(art.Replace("Items/", "Items/carry_"));        // Art/Items/carry_<tên>.png (8x8)
            var floating = Spr(art.Replace("Items/", "Items/float_"));     // Art/Items/float_<tên>.png (chìm một phần)
            if (it != null)
            {
                // asset cũ: chỉ điền thêm
                if (it.carrySprite == null && carry != null) { it.carrySprite = carry; EditorUtility.SetDirty(it); }
                if (it.floatSprite == null && floating != null) { it.floatSprite = floating; EditorUtility.SetDirty(it); }
                return it;
            }
            it = ScriptableObject.CreateInstance<ItemDef>();
            it.displayName = display;
            it.icon = Spr(art);
            it.carrySprite = carry;
            it.floatSprite = floating;
            setup?.Invoke(it);
            AssetDatabase.CreateAsset(it, p);
            return it;
        }

        static BuildDef Build(string file, string display, string description, BuildKind kind, string art, float work, params ItemAmount[] cost)
        {
            string p = Data + "/Buildings/" + file + ".asset";
            var b = Load<BuildDef>(p);
            var icon = Spr(art.StartsWith("Buildings/") ? "Icons/" + art : "Icons/Buildings/" + file.ToLower());   // Art/Icons/Buildings/<tên>.png
            if (b != null)
            {
                if (b.icon == null && icon != null) { b.icon = icon; EditorUtility.SetDirty(b); }   // asset cũ: chỉ điền thêm
                return b;
            }
            b = ScriptableObject.CreateInstance<BuildDef>();
            b.displayName = display;
            b.description = description;
            b.icon = icon;
            b.kind = kind;
            b.sprite = Spr(art);
            b.work = work;
            b.cost = new List<ItemAmount>(cost);
            AssetDatabase.CreateAsset(b, p);
            return b;
        }

        static BuildCategory Category(string file, string display, string icon, params BuildDef[] builds)
        {
            string dir = Data + "/BuildCategories";
            if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder(Data, "BuildCategories");
            string p = dir + "/" + file + ".asset";
            var c = Load<BuildCategory>(p);
            if (c != null) return c;
            c = ScriptableObject.CreateInstance<BuildCategory>();
            c.displayName = display;
            c.icon = Spr(icon);
            c.builds = new List<BuildDef>(builds);
            AssetDatabase.CreateAsset(c, p);
            return c;
        }

        static TraitDef Trait(string file, string display, string desc, System.Action<TraitDef> setup)
        {
            string p = Data + "/Traits/" + file + ".asset";
            var t = Load<TraitDef>(p);
            if (t != null) return t;
            t = ScriptableObject.CreateInstance<TraitDef>();
            t.displayName = display;
            t.description = desc;
            setup(t);
            AssetDatabase.CreateAsset(t, p);
            return t;
        }

        static ColonistDef Crew(string file, string art, WorkType[] good, WorkType[] bad, TraitDef trait, string display = null)
        {
            string p = Data + "/Colonists/" + file + ".asset";
            var c = Load<ColonistDef>(p);
            if (c != null)
            {
                // asset cũ chưa có hình bơi: chỉ điền thêm, giữ nguyên chỗ đã sửa tay
                if (c.swim1 == null) { c.swim1 = Spr("Units/" + art + "_swim1"); c.swim2 = Spr("Units/" + art + "_swim2"); EditorUtility.SetDirty(c); }
                if (c.sit == null) { c.sit = Spr("Units/" + art + "_sit"); EditorUtility.SetDirty(c); }
                return c;
            }
            c = ScriptableObject.CreateInstance<ColonistDef>();
            c.displayName = display ?? file;
            c.idle = Spr("Units/" + art + "_idle");
            c.walk1 = Spr("Units/" + art + "_walk1");
            c.walk2 = Spr("Units/" + art + "_walk2");
            c.work = Spr("Units/" + art + "_work");
            c.swim1 = Spr("Units/" + art + "_swim1");
            c.swim2 = Spr("Units/" + art + "_swim2");
            c.sit = Spr("Units/" + art + "_sit");
            c.strengths = new List<WorkType>(good);
            c.weaknesses = new List<WorkType>(bad);
            c.traits = new List<TraitDef> { trait };
            AssetDatabase.CreateAsset(c, p);
            return c;
        }

        // ================================================================ prefab thế giới

        static GameObject SaveOrLoad(string path, System.Func<GameObject> make)
        {
            var existing = Load<GameObject>(path);
            if (existing != null) return existing;
            var go = make();
            var saved = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return saved;
        }

        static SpriteRenderer MakeSR(Transform parent, string name, Sprite s, int order, Vector3 local)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.sortingOrder = order;
            if (litMat != null) sr.sharedMaterial = litMat;
            return sr;
        }

        static T SimplePrefab<T>(string name, Sprite s) where T : Component
        {
            var go = SaveOrLoad(Prefabs + "/" + name + ".prefab", () =>
            {
                var g = new GameObject(name);
                var sr = g.AddComponent<SpriteRenderer>();
                sr.sprite = s;
                if (litMat != null) sr.sharedMaterial = litMat;
                g.AddComponent<T>();
                return g;
            });
            return go.GetComponent<T>();
        }

        static Colonist ColonistPrefab()
        {
            var go = SaveOrLoad(Prefabs + "/Colonist.prefab", () =>
            {
                var g = new GameObject("Colonist");
                var c = g.AddComponent<Colonist>();
                c.body = MakeSR(g.transform, "Body", Spr("Units/crew_a_idle"), 1000, Vector3.zero);
                c.carryIcon = MakeSR(g.transform, "Carry", Spr("Items/carry_wood"), 1001, new Vector3(0, 0.44f, 0));
                c.carryIcon.transform.localScale = Vector3.one * 0.6f;
                c.bubble = MakeSR(g.transform, "Bubble", Spr("Fx/talk"), 1002, new Vector3(0.12f, 0.61f, 0));   // người neo ở chân
                c.bubble.enabled = false;
                Unlit(c.bubble);
                return g;
            });
            return go.GetComponent<Colonist>();
        }

        static Flotsam FlotsamPrefab()
        {
            var go = SaveOrLoad(Prefabs + "/Flotsam.prefab", () =>
            {
                var g = new GameObject("Flotsam");
                var f = g.AddComponent<Flotsam>();
                f.ripple = MakeSR(g.transform, "Ripple", Spr("Fx/ripple"), Layers.Flotsam - 1, Vector3.zero);
                f.icon = MakeSR(g.transform, "Icon", Spr("Items/float_wood"), Layers.Flotsam, Vector3.zero);
                f.markIcon = Unlit(MakeSR(g.transform, "Mark", Spr("Fx/mark"), Layers.Flotsam + 1, new Vector3(0.08f, 0.32f, 0)));
                return g;
            });
            return go.GetComponent<Flotsam>();
        }

        static ResourceNode NodePrefab(string name, string art)
        {
            var go = SaveOrLoad(Prefabs + "/" + name + ".prefab", () =>
            {
                var g = new GameObject(name);
                var nsr = g.AddComponent<SpriteRenderer>();
                nsr.sprite = Spr(art);
                if (litMat != null) nsr.sharedMaterial = litMat;
                var n = g.AddComponent<ResourceNode>();
                n.kind = name == "Tree" ? NodeKind.Tree : NodeKind.Rock;
                n.markIcon = Unlit(MakeSR(g.transform, "Mark", Spr("Fx/mark"), Layers.Mark, new Vector3(0.25f, 0.45f, 0)));
                return g;
            });
            return go.GetComponent<ResourceNode>();
        }

        static GameObject GravePrefab()
        {
            return SaveOrLoad(Prefabs + "/Grave.prefab", () =>
            {
                var g = new GameObject("Grave");
                var sr = g.AddComponent<SpriteRenderer>();
                sr.sprite = Spr("Fx/grave");
                sr.sortingOrder = 1500;
                return g;
            });
        }

        // ================================================================ giao diện (uGUI)

        static RectTransform UiObj(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        // Đặt theo góc trên-trái của cha.
        static RectTransform Place(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        static Image Img(RectTransform rt, Color c, Sprite s = null)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.color = c;
            img.sprite = s;
            return img;
        }

        static Text Txt(RectTransform rt, string s, int size, TextAnchor a = TextAnchor.MiddleLeft, Color? c = null)
        {
            var t = rt.gameObject.AddComponent<Text>();
            t.font = font;
            t.text = s;
            t.fontSize = size;
            t.alignment = a;
            t.color = c ?? new Color(0.95f, 0.95f, 0.9f);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        static Button Btn(RectTransform rt, string label, int size, out Text text)
        {
            var img = Img(rt, new Color(0.22f, 0.3f, 0.42f));
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var t = UiObj("Text", rt);
            Stretch(t);
            text = Txt(t, label, size, TextAnchor.MiddleCenter);
            return b;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        static readonly Color PanelBg = new Color(0.08f, 0.09f, 0.13f, 0.92f);
        static readonly Color FrameOff = new Color(0.12f, 0.13f, 0.18f, 0.92f);
        static readonly Color Dim = new Color(0.75f, 0.78f, 0.82f);

        // Neo một khối vào góc / cạnh của cha: anchor = pivot = (ax, ay), lệch (x, y).
        static RectTransform Anchor(RectTransform rt, float ax, float ay, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(ax, ay);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        static T Layout<T>(RectTransform rt, float spacing, TextAnchor align) where T : HorizontalOrVerticalLayoutGroup
        {
            var l = rt.gameObject.AddComponent<T>();
            l.spacing = spacing; l.childAlignment = align;
            l.childControlWidth = l.childControlHeight = false;
            l.childForceExpandWidth = l.childForceExpandHeight = false;
            return l;
        }

        static StockEntry StockEntryPrefab()
        {
            var go = SaveOrLoad(UiPrefabs + "/StockEntry.prefab", () =>
            {
                var root = UiObj("StockEntry", null);
                root.sizeDelta = new Vector2(170, 24);
                var le = root.gameObject.AddComponent<LayoutElement>();
                le.preferredWidth = 170; le.preferredHeight = 24;
                Img(root, new Color(0.08f, 0.09f, 0.13f, 0.8f));
                var e = root.gameObject.AddComponent<StockEntry>();
                e.icon = Img(Place(UiObj("Icon", root), 4, 0, 24, 24), Color.white);
                e.icon.preserveAspect = true;
                e.label = Txt(Place(UiObj("Label", root), 32, 0, 90, 24), "Name", 13, TextAnchor.MiddleLeft, Dim);
                e.count = Txt(Place(UiObj("Count", root), 110, 0, 54, 24), "0", 14, TextAnchor.MiddleRight);
                return root.gameObject;
            });
            return go.GetComponent<StockEntry>();
        }

        static ColonistPortrait PortraitPrefab()
        {
            var go = SaveOrLoad(UiPrefabs + "/ColonistPortrait.prefab", () =>
            {
                var root = UiObj("ColonistPortrait", null);
                root.sizeDelta = new Vector2(60, 72);
                var le = root.gameObject.AddComponent<LayoutElement>();
                le.preferredWidth = 60; le.preferredHeight = 72;
                var p = root.gameObject.AddComponent<ColonistPortrait>();
                p.frame = Img(root, FrameOff);
                var inner = Place(UiObj("Inner", root), 2, 2, 56, 68);
                var innerImg = Img(inner, new Color(0.2f, 0.26f, 0.36f));
                p.button = root.gameObject.AddComponent<Button>();
                p.button.targetGraphic = innerImg;
                p.portrait = Img(Place(UiObj("Portrait", inner), 4, 0, 48, 48), Color.white);
                p.portrait.preserveAspect = true;
                p.nameText = Txt(Place(UiObj("Name", inner), 0, 48, 56, 18), "Name", 13, TextAnchor.MiddleCenter);
                p.alert = Img(Place(UiObj("Alert", inner), 44, 3, 9, 9), new Color(0.95f, 0.35f, 0.25f));
                return root.gameObject;
            });
            return go.GetComponent<ColonistPortrait>();
        }

        // Nút vuông icon + tên bên dưới, dùng chung cho tab thanh xây và công cụ (kích thước ô icon = box).
        static void IconTile(RectTransform root, float box, out Image frame, out Image bg, out Image icon, out Text label, out Button button)
        {
            var sq = Place(UiObj("Square", root), (root.sizeDelta.x - box) / 2, 0, box, box);
            frame = Img(sq, new Color(0.05f, 0.06f, 0.09f, 0.9f));
            var bgR = Place(UiObj("Bg", sq), 2, 2, box - 4, box - 4);
            bg = Img(bgR, new Color(0.16f, 0.19f, 0.26f));
            button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = bg;
            button.transition = Selectable.Transition.None;
            float ic = 32;
            icon = Img(Place(UiObj("Icon", sq), (box - ic) / 2, (box - ic) / 2, ic, ic), Color.white);
            icon.raycastTarget = false;
            label = Txt(Place(UiObj("Label", root), -6, box + 1, root.sizeDelta.x + 12, 17), "Name", 13, TextAnchor.UpperCenter);
            // vùng bấm phủ cả tên
            var hit = Img(root, new Color(0, 0, 0, 0));
            hit.raycastTarget = true;
        }

        const float CatW = 58, CatBox = 46, CatH = 64;

        static CategoryButton CategoryButtonPrefab()
        {
            var go = SaveOrLoad(UiPrefabs + "/CategoryButton.prefab", () =>
            {
                var root = UiObj("CategoryButton", null);
                root.sizeDelta = new Vector2(CatW, CatH);
                var le = root.gameObject.AddComponent<LayoutElement>();
                le.preferredWidth = CatW; le.preferredHeight = CatH;
                var cb = root.gameObject.AddComponent<CategoryButton>();
                IconTile(root, CatBox, out cb.frame, out cb.background, out cb.icon, out cb.label, out cb.button);
                return root.gameObject;
            });
            return go.GetComponent<CategoryButton>();
        }

        const float BuildW = 80, BuildBox = 56, BuildH = 84;

        static BuildButton BuildButtonPrefab()
        {
            var go = SaveOrLoad(UiPrefabs + "/BuildButton.prefab", () =>
            {
                var root = UiObj("BuildButton", null);
                root.sizeDelta = new Vector2(BuildW, BuildH);
                var le = root.gameObject.AddComponent<LayoutElement>();
                le.preferredWidth = BuildW; le.preferredHeight = BuildH;
                var bb = root.gameObject.AddComponent<BuildButton>();
                IconTile(root, BuildBox, out bb.frame, out bb.background, out bb.icon, out bb.label, out bb.button);
                var ic = bb.icon.rectTransform;
                ic.anchoredPosition = new Vector2(4, -4);
                ic.sizeDelta = new Vector2(BuildBox - 8, BuildBox - 8);
                bb.icon.preserveAspect = true;
                bb.label.rectTransform.sizeDelta = new Vector2(BuildW + 8, 30);
                bb.label.horizontalOverflow = HorizontalWrapMode.Wrap;
                bb.label.fontSize = 12;
                return root.gameObject;
            });
            return go.GetComponent<BuildButton>();
        }

        // Một dòng bảng Việc: rộng 520, cột tên 150, cột lên bờ 60, 6 cột ưu tiên 50.
        const float RowW = 520, NameW = 150, LandW = 60, PrioW = 50;

        static ColonistRow ColonistRowPrefab()
        {
            var go = SaveOrLoad(UiPrefabs + "/ColonistRow.prefab", () =>
            {
                var root = UiObj("ColonistRow", null);
                root.sizeDelta = new Vector2(RowW, 40);
                var le = root.gameObject.AddComponent<LayoutElement>();
                le.preferredWidth = RowW; le.preferredHeight = 40;
                root.gameObject.AddComponent<CanvasGroup>();
                Img(root, new Color(0.12f, 0.13f, 0.18f, 0.9f));
                var r = root.gameObject.AddComponent<ColonistRow>();
                var nameR = Place(UiObj("Name", root), 0, 0, NameW, 40);
                var nameImg = Img(nameR, new Color(0, 0, 0, 0));
                r.nameButton = nameR.gameObject.AddComponent<Button>();
                r.nameButton.targetGraphic = nameImg;
                r.portrait = Img(Place(UiObj("Portrait", nameR), 4, 2, 36, 36), Color.white);
                r.portrait.preserveAspect = true;
                r.nameText = Txt(Place(UiObj("Text", nameR), 44, 0, 100, 40), "Name", 15);
                Text lt;
                r.landingButton = Btn(Place(UiObj("Landing", root), NameW + 4, 5, LandW - 8, 30), "—", 13, out lt);
                r.landingText = lt;
                r.priorityButtons = new Button[6];
                r.priorityTexts = new Text[6];
                for (int i = 0; i < 6; i++)
                {
                    Text pt;
                    r.priorityButtons[i] = Btn(Place(UiObj("P" + i, root), NameW + LandW + i * (PrioW + 2) + 2, 5, PrioW, 30), "2", 14, out pt);
                    r.priorityTexts[i] = pt;
                }
                return root.gameObject;
            });
            return go.GetComponent<ColonistRow>();
        }

        static Hud HudPrefab()
        {
            var stockP = StockEntryPrefab();
            var buildP = BuildButtonPrefab();
            var catP = CategoryButtonPrefab();
            var rowP = ColonistRowPrefab();
            var portraitP = PortraitPrefab();
            var go = SaveOrLoad(UiPrefabs + "/HUD.prefab", () =>
            {
                var canvasGo = new GameObject("HUD", typeof(RectTransform));
                var canvas = canvasGo.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                var scaler = canvasGo.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1280, 720);
                scaler.matchWidthOrHeight = 0.5f;
                canvasGo.AddComponent<GraphicRaycaster>();
                var root = (RectTransform)canvasGo.transform;
                var hud = canvasGo.AddComponent<Hud>();
                var pixel = Spr("Tiles/pixel");
                Text t;

                // ---- trên trái: đồng hồ + tốc độ, dưới là hàng ảnh thuyền viên
                var clock = Anchor(UiObj("Clock", root), 0, 1, 8, -8, 420, 36);
                Img(clock, PanelBg);
                hud.clockText = Txt(Place(UiObj("Time", clock), 10, 0, 230, 36), "Day 1", 16);
                hud.pauseButton = Btn(Place(UiObj("Pause", clock), 236, 5, 32, 26), "II", 13, out t);
                hud.speed1Button = Btn(Place(UiObj("x1", clock), 271, 5, 32, 26), ">", 13, out t);
                hud.speed2Button = Btn(Place(UiObj("x2", clock), 306, 5, 32, 26), ">>", 13, out t);
                hud.speed3Button = Btn(Place(UiObj("x3", clock), 341, 5, 32, 26), ">>>", 12, out t);
                hud.speedText = Txt(Place(UiObj("Speed", clock), 378, 0, 40, 36), "x1", 13, TextAnchor.MiddleCenter, Dim);
                var portraits = Anchor(UiObj("Portraits", root), 0, 1, 8, -50, 600, 72);
                Layout<HorizontalLayoutGroup>(portraits, 6, TextAnchor.UpperLeft);
                hud.portraitContainer = portraits;
                hud.portraitPrefab = portraitP;

                // ---- trái: bảng thông tin thứ đang chọn
                var det = Anchor(UiObj("Details", root), 0, 1, 8, -130, 300, 420);
                var dp = det.gameObject.AddComponent<DetailsPanel>();
                var panel = UiObj("Panel", det);
                Stretch(panel);
                Img(panel, PanelBg);
                dp.panel = panel.gameObject;
                Img(Place(UiObj("PortraitBg", panel), 10, 10, 56, 56), new Color(0.2f, 0.26f, 0.36f));
                dp.portrait = Img(Place(UiObj("Portrait", panel), 14, 14, 48, 48), Color.white);
                dp.portrait.preserveAspect = true;
                dp.title = Txt(Place(UiObj("Title", panel), 76, 10, 180, 26), "Name", 20);
                dp.subtitle = Txt(Place(UiObj("Subtitle", panel), 76, 38, 214, 22), "", 14, TextAnchor.MiddleLeft, new Color(0.75f, 0.9f, 1f));
                dp.closeButton = Btn(Place(UiObj("Close", panel), 266, 8, 26, 26), "x", 15, out t);
                dp.closeButton.image.color = new Color(0.35f, 0.2f, 0.2f);
                var needs = Place(UiObj("Needs", panel), 10, 76, 280, 120);
                dp.needsGroup = needs.gameObject;
                string[] names = { "Hunger", "Thirst", "Rest", "Mood", "Health" };
                dp.bars = new Image[5];
                dp.barValues = new Text[5];
                for (int i = 0; i < 5; i++)
                {
                    float y = i * 22;
                    Txt(Place(UiObj("L" + i, needs), 0, y, 80, 20), names[i], 13, TextAnchor.MiddleLeft, Dim);
                    Img(Place(UiObj("BarBg" + i, needs), 82, y + 6, 160, 9), new Color(0.04f, 0.04f, 0.07f));
                    var fill = Img(Place(UiObj("Bar" + i, needs), 82, y + 6, 160, 9), new Color(0.4f, 0.8f, 0.4f), pixel);
                    fill.type = Image.Type.Filled;
                    fill.fillMethod = Image.FillMethod.Horizontal;
                    dp.bars[i] = fill;
                    dp.barValues[i] = Txt(Place(UiObj("V" + i, needs), 246, y, 34, 20), "0", 13, TextAnchor.MiddleRight);
                }
                dp.landingButton = Btn(Place(UiObj("Landing", panel), 10, 196, 280, 28), "Landing party", 14, out dp.landingText);
                dp.landingButton.image.color = new Color(0.25f, 0.4f, 0.32f);
                var body = Place(UiObj("Body", panel), 12, 232, 276, 180);
                dp.body = Txt(body, "", 13, TextAnchor.UpperLeft, new Color(0.88f, 0.86f, 0.78f));
                dp.body.horizontalOverflow = HorizontalWrapMode.Wrap;
                dp.body.supportRichText = true;

                // ---- trên phải: ghé đảo, bảng Việc, kho
                var dock = Anchor(UiObj("Dock", root), 1, 1, -8, -8, 120, 36);
                hud.dockButton = Btn(dock, "Dock", 16, out hud.dockText);
                hud.dockButton.image.color = new Color(0.25f, 0.5f, 0.35f);
                var work = Anchor(UiObj("WorkButton", root), 1, 1, -134, -8, 100, 36);
                hud.workButton = Btn(work, "Work (L)", 15, out t);
                var stock = Anchor(UiObj("Stock", root), 1, 1, -8, -52, 170, 300);
                Layout<VerticalLayoutGroup>(stock, 2, TextAnchor.UpperRight);
                hud.stockContainer = stock;
                hud.stockEntryPrefab = stockP;

                // ---- bảng Việc: giữa màn hình, ẩn sẵn
                var wp = Anchor(UiObj("WorkPanel", root), 0.5f, 0.5f, 0, 40, RowW + 20, 300);
                Img(wp, new Color(0.07f, 0.08f, 0.11f, 0.97f));
                Txt(Place(UiObj("Title", wp), 12, 6, 300, 28), "Work priorities", 18);
                Txt(Place(UiObj("Help", wp), 12, 32, RowW, 18), "Click a cell to cycle 3 (high) → 2 → 1 → — (off).   + good at it,  − bad at it.", 12, TextAnchor.MiddleLeft, Dim);
                hud.workCloseButton = Btn(Place(UiObj("Close", wp), RowW - 20, 6, 28, 28), "x", 15, out t);
                hud.workCloseButton.image.color = new Color(0.35f, 0.2f, 0.2f);
                var head = Place(UiObj("Header", wp), 10, 54, RowW, 22);
                Txt(Place(UiObj("H_name", head), 6, 0, NameW, 22), "Crew", 13, TextAnchor.MiddleLeft, Dim);
                Txt(Place(UiObj("H_land", head), NameW, 0, LandW, 22), "Ashore", 13, TextAnchor.MiddleCenter, Dim);
                for (int i = 0; i < 6; i++)
                    Txt(Place(UiObj("H" + i, head), NameW + LandW + i * (PrioW + 2) + 2, 0, PrioW, 22), WorkNames.Short((WorkType)i), 13, TextAnchor.MiddleCenter, Dim);
                var rows = Place(UiObj("Rows", wp), 10, 78, RowW, 210);
                Layout<VerticalLayoutGroup>(rows, 4, TextAnchor.UpperLeft);
                hud.workPanel = wp.gameObject;
                hud.workRowContainer = rows;
                hud.workRowPrefab = rowP;

                // ---- dưới trái: hàng tab danh mục; bấm tab bật bảng công trình ngay phía trên
                const float StripPad = 5;
                var cats = Anchor(UiObj("Categories", root), 0, 0, 8, 8, 5 * CatW + 2 * StripPad, CatH + 2 * StripPad);
                Img(cats, PanelBg);
                var catRow = Place(UiObj("Row", cats), StripPad, StripPad, 10 * CatW, CatH);
                Layout<HorizontalLayoutGroup>(catRow, 0, TextAnchor.UpperLeft);
                hud.categoryContainer = catRow;
                hud.categoryButtonPrefab = catP;
                var bp = Anchor(UiObj("BuildPanel", root), 0, 0, 8, 8 + CatH + 2 * StripPad + 6, 400, 30 + BuildH + 8);
                Img(bp, new Color(0.07f, 0.08f, 0.11f, 0.96f));
                hud.buildPanel = bp;
                hud.buildPanelTitle = Txt(Place(UiObj("Title", bp), 10, 4, 300, 22), "Tab", 15, TextAnchor.MiddleLeft, new Color(1f, 0.9f, 0.6f));
                var bc = Place(UiObj("Buttons", bp), 8, 30, 1000, BuildH);
                Layout<HorizontalLayoutGroup>(bc, 6, TextAnchor.UpperLeft);
                hud.buildContainer = bc;
                hud.buildButtonPrefab = buildP;
                var info = Anchor(UiObj("BuildInfo", root), 0, 0, 420, 8 + CatH + 2 * StripPad + 6, 280, 120);
                Img(info, new Color(0.07f, 0.08f, 0.11f, 0.97f));
                hud.buildInfo = info;
                hud.buildInfoTitle = Txt(Place(UiObj("Title", info), 12, 8, 256, 22), "Name", 16, TextAnchor.MiddleLeft, new Color(1f, 0.9f, 0.6f));
                var ib = Place(UiObj("Body", info), 12, 34, 256, 200);
                hud.buildInfoBody = Txt(ib, "", 13, TextAnchor.UpperLeft, new Color(0.88f, 0.9f, 0.92f));
                hud.buildInfoBody.horizontalOverflow = HorizontalWrapMode.Wrap;
                hud.buildInfoBody.supportRichText = true;

                // ---- dưới phải: công cụ cùng kiểu tab (icon vuông + tên dưới, phím tắt ở góc); ô gợi ý phía trên
                string[] toolIcons = { "Fx/tool_select", "Fx/tool_mark", "Fx/tool_cancel" };
                string[] toolNames = { "Select", "Salvage", "Cancel" };
                string[] toolKeys = { "Esc", "V", "C" };
                string[] toolTips = { "<color=#f0d040>Select</color>  [Esc]\nClick crew or buildings to see their info",
                                      "<color=#f0d040>Salvage / gather</color>  [V]\nDrag a box to mark flotsam, trees and rocks to collect",
                                      "<color=#f0d040>Cancel</color>  [C]\nDrag a box to unmark and cancel blueprints" };
                var tools = Anchor(UiObj("Tools", root), 1, 0, -8, 8, 3 * CatW + 2 * StripPad, CatH + 2 * StripPad);
                Img(tools, PanelBg);
                for (int i = 0; i < 3; i++)
                {
                    var tr = Place(UiObj("Tool" + i, tools), StripPad + i * CatW, StripPad, CatW, CatH);
                    var tb = tr.gameObject.AddComponent<ToolButton>();
                    tb.tool = (Tool)i;
                    tb.tooltip = toolTips[i];
                    IconTile(tr, CatBox, out tb.frame, out tb.background, out tb.icon, out tb.label, out tb.button);
                    tb.icon.sprite = Spr(toolIcons[i]);
                    tb.label.text = toolNames[i];
                    var sq = tr.Find("Square");
                    var key = Txt(Place(UiObj("Key", (RectTransform)sq), 0, CatBox - 14, CatBox - 4, 12), toolKeys[i], 9, TextAnchor.LowerRight, new Color(0.85f, 0.88f, 0.92f));
                    key.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.9f);
                }
                var hint = Anchor(UiObj("Hint", root), 1, 0, -8, CatH + 2 * StripPad + 14, 200, 40);
                Img(hint, new Color(0.06f, 0.07f, 0.1f, 0.94f));
                hud.hintBox = hint.gameObject;
                var hintT = UiObj("Text", hint);
                Stretch(hintT);
                hintT.offsetMin = new Vector2(10, 0); hintT.offsetMax = new Vector2(-10, 0);
                hud.hintText = Txt(hintT, "", 12, TextAnchor.MiddleLeft, new Color(0.88f, 0.9f, 0.92f));

                // ---- thông báo
                var msg = Anchor(UiObj("Message", root), 0.5f, 1, 0, -96, 700, 30);
                hud.messageText = Txt(msg, "", 18, TextAnchor.MiddleCenter, new Color(1f, 0.95f, 0.7f));
                msg.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.9f);

                // ---- thua
                var over = Anchor(UiObj("GameOver", root), 0.5f, 0.5f, 0, 0, 420, 170);
                Img(over, new Color(0.08f, 0.06f, 0.08f, 0.95f));
                Txt(Place(UiObj("Title", over), 0, 20, 420, 50), "The whole crew is lost", 24, TextAnchor.MiddleCenter, new Color(1f, 0.7f, 0.6f));
                hud.restartButton = Btn(Place(UiObj("Restart", over), 130, 100, 160, 46), "Restart", 18, out t);
                hud.gameOverPanel = over.gameObject;
                return canvasGo;
            });
            return go.GetComponent<Hud>();
        }

        // ================================================================ scene

        static Tilemap MakeTilemap(Transform grid, string name, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(grid, false);
            go.transform.localPosition = new Vector3(-0.5f, -0.5f, 0);
            var tm = go.AddComponent<Tilemap>();
            var r = go.AddComponent<TilemapRenderer>();
            r.sortingOrder = order;
            if (litMat != null) r.sharedMaterial = litMat;
            return tm;
        }

        static void BuildScene(GameConfig cfg, TileBase[] waterT, TileBase[] raftT, TileBase[] sandT, TileBase[] grassT, TileBase smokeT,
            Colonist colonistP, Building buildingP, ItemPile pileP, Flotsam flotsamP, ResourceNode treeP, ResourceNode rockP, GameObject graveP, Hud hudP)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // tạo scene mới làm Unity giải phóng asset đang giữ -> nạp lại theo đường dẫn
            cfg = Load<GameConfig>(Data + "/GameConfig.asset");
            waterT = new[] { Load<TileBase>(Tiles + "/water_0_anim.asset"), Load<TileBase>(Tiles + "/water_1_anim.asset"), Load<TileBase>(Tiles + "/water_2_anim.asset") };
            raftT = new[] { Load<TileBase>(Tiles + "/raft_0.asset"), Load<TileBase>(Tiles + "/raft_1.asset") };
            sandT = new[] { Load<TileBase>(Tiles + "/sand_0.asset"), Load<TileBase>(Tiles + "/sand_1.asset") };
            grassT = new[] { Load<TileBase>(Tiles + "/grass_0.asset"), Load<TileBase>(Tiles + "/grass_1.asset") };
            smokeT = Load<TileBase>(Tiles + "/smoke.asset");
            colonistP = Load<GameObject>(Prefabs + "/Colonist.prefab").GetComponent<Colonist>();
            buildingP = Load<GameObject>(Prefabs + "/Building.prefab").GetComponent<Building>();
            pileP = Load<GameObject>(Prefabs + "/ItemPile.prefab").GetComponent<ItemPile>();
            flotsamP = Load<GameObject>(Prefabs + "/Flotsam.prefab").GetComponent<Flotsam>();
            treeP = Load<GameObject>(Prefabs + "/Tree.prefab").GetComponent<ResourceNode>();
            rockP = Load<GameObject>(Prefabs + "/Rock.prefab").GetComponent<ResourceNode>();
            graveP = Load<GameObject>(Prefabs + "/Grave.prefab");
            hudP = Load<GameObject>(UiPrefabs + "/HUD.prefab").GetComponent<Hud>();

            // camera
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 8;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.18f, 0.43f, 0.71f);
            camGo.transform.position = new Vector3(1.5f, 1.5f, -10f);  // giữa bè 4x4
            camGo.AddComponent<AudioListener>();
            var ppc = camGo.AddComponent<PixelPerfectCamera>();
            ppc.assetsPPU = 32;
            ppc.refResolutionX = 480;
            ppc.refResolutionY = 270;
            ppc.gridSnapping = PixelPerfectCamera.GridSnapping.UpscaleRenderTexture;
            ppc.cropFrame = PixelPerfectCamera.CropFrame.None;
            camGo.AddComponent<CameraController>();

            // mặt trời: Global Light 2D, màu + độ sáng đổi theo giờ
            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light2D>();
            sun.lightType = Light2D.LightType.Global;
            sun.intensity = 1f;

            // lưới chính: nước + bè
            var gridGo = new GameObject("Grid");
            gridGo.AddComponent<Grid>();
            var world = gridGo.AddComponent<World>();
            world.spriteMaterial = litMat;
            gridGo.AddComponent<PathService>();      // tìm đường Jobs + Burst cho cả đoàn
            world.waterMap = MakeTilemap(gridGo.transform, "Water", -100);
            world.raftMap = MakeTilemap(gridGo.transform, "Raft", -60);

            // đảo: lưới riêng để trượt vào / ra
            var islandGo = new GameObject("Island");
            islandGo.AddComponent<Grid>();
            world.islandMap = MakeTilemap(islandGo.transform, "IslandGround", -70);
            world.smokeMap = MakeTilemap(islandGo.transform, "Smoke", Layers.Smoke);
            Unlit(world.smokeMap.GetComponent<TilemapRenderer>());
            world.waterTiles = waterT; world.raftTiles = raftT; world.sandTiles = sandT; world.grassTiles = grassT; world.smokeTile = smokeT;
            world.raftFront = Spr("Tiles/raft_front"); world.raftCapL = Spr("Tiles/raft_capL"); world.raftCapR = Spr("Tiles/raft_capR");
            world.shoreFront = Spr("Tiles/shore_front"); world.shoreTop = Spr("Tiles/shore_top");
            world.shoreL = Spr("Tiles/shore_L"); world.shoreR = Spr("Tiles/shore_R");
            world.grassEdgeL = Spr("Tiles/grass_edge_L"); world.grassEdgeR = Spr("Tiles/grass_edge_R");
            world.grassEdgeU = Spr("Tiles/grass_edge_U"); world.grassEdgeD = Spr("Tiles/grass_edge_D");
            world.cornerTL = Spr("Tiles/corner_TL"); world.cornerTR = Spr("Tiles/corner_TR");
            world.cornerBL = Spr("Tiles/corner_BL"); world.cornerBR = Spr("Tiles/corner_BR");

            // game manager
            var gmGo = new GameObject("GameManager");
            var gm = gmGo.AddComponent<GameManager>();
            gm.config = cfg;
            gm.colonistPrefab = colonistP;
            gm.buildingPrefab = buildingP;
            gm.pilePrefab = pileP;
            gm.flotsamPrefab = flotsamP;
            gm.treePrefab = treeP;
            gm.rockPrefab = rockP;
            gm.gravePrefab = graveP;
            gm.sun = sun;
            gm.unlitMaterial = unlitMat;
            gm.islandRoot = islandGo.transform;
            gm.rainSprite = Spr("Fx/rain");

            // điều khiển + con trỏ xây
            var ctrl = gmGo.AddComponent<PlayerControls>();
            var cursorGo = new GameObject("BuildCursor");
            var csr = cursorGo.AddComponent<SpriteRenderer>();
            csr.sortingOrder = Layers.Mark;
            csr.enabled = false;
            Unlit(csr);
            ctrl.cursor = csr;
            var boxGo = new GameObject("SelectBox");
            var bsr = boxGo.AddComponent<SpriteRenderer>();
            bsr.sprite = Spr("Tiles/pixel");
            Unlit(bsr);
            bsr.sortingOrder = Layers.Mark;
            bsr.enabled = false;
            ctrl.box = bsr;
            var markerGo = new GameObject("SelectMarker");
            var msr = markerGo.AddComponent<SpriteRenderer>();
            msr.sprite = Spr("Fx/select");
            ctrl.markerSmall = Spr("Fx/select");
            ctrl.markerBig = Spr("Fx/select_big");
            Unlit(msr);
            msr.sortingOrder = Layers.Mark + 1;
            msr.enabled = false;
            ctrl.marker = msr;

            // giao diện + EventSystem
            PrefabUtility.InstantiatePrefab(hudP.gameObject);
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();

            EditorSceneManager.SaveScene(scene, ScenePath);
        }
    }
}
