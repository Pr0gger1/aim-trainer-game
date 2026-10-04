using AimTrainer.Audio;
using AimTrainer.Bonuses;
using AimTrainer.Core;
using AimTrainer.Data;
using AimTrainer.Effects;
using AimTrainer.Player;
using AimTrainer.Targets;
using AimTrainer.UI;
using AimTrainer.UI.Controllers;
using AimTrainer.Weapons;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace AimTrainer.EditorTools
{
    /// <summary>
    /// Сборка игровой сцены: мир, игрок, подсистемы уровня, интерфейс и пауза.
    /// </summary>
    public static class GameSceneComposer
    {
        private const string GroundMaterialPath = "Assets/Materials/Ground.mat";
        private const string GangModelPath = "Assets/Gang members - characters pack/Prefabs/Man_1.prefab";

        private static readonly Vector3 ArenaCenter = new(0f, 1.8f, 7f);
        private static readonly Vector3 ArenaExtents = new(7f, 1.7f, 1.2f);

        private static Material _floorMaterial;
        private static Material _wallMaterial;
        private static Material _coverMaterial;

        [MenuItem("Tools/Aim Trainer/Rebuild Game Scene", priority = 40)]
        public static void Build()
        {
            SceneComposer.NewScene();

            SceneComposer.CreateEventSystem();
            SceneComposer.CreateGameManager();

            LevelManager level = ComposeWorld();
            HudController hud = GameHudComposer.ComposeHud(level);
            GameHudComposer.ComposePauseMenu(hud, level.transform);

            AssetDatabase.SaveAssets();
            SceneComposer.Save(SceneNames.Game);
            Debug.Log("[GameSceneComposer] Игровая сцена собрана.");
        }

        // ─── Мир ──────────────────────────────────────────────────

        private static LevelManager ComposeWorld()
        {
            ResolveMaterials();

            Cube("Floor", new Vector3(0f, -0.4f, 4f), new Vector3(44f, 0.8f, 44f), _floorMaterial);

            // Стена за мишенями: даёт фону цвет и закрывает обзор за ареной.
            Cube("BackWall", new Vector3(0f, 5f, 10.5f), new Vector3(40f, 12f, 0.6f), _wallMaterial);
            Cube("LeftWall", new Vector3(-20f, 5f, 0f), new Vector3(0.6f, 12f, 40f), _wallMaterial);
            Cube("RightWall", new Vector3(20f, 5f, 0f), new Vector3(0.6f, 12f, 40f), _wallMaterial);

            // Укрытия: дают уровню глубину и разные дистанции до мишеней.
            Cube("Cover_A", new Vector3(-6.5f, 0.5f, 2.5f), new Vector3(1.2f, 2f, 1.2f), _coverMaterial);
            Cube("Cover_B", new Vector3(6.5f, 0.75f, 3.5f), new Vector3(1.2f, 2.5f, 1.2f), _coverMaterial);
            Cube("Cover_C", new Vector3(0f, 0.4f, 5f), new Vector3(3f, 1.6f, 0.8f), _coverMaterial);

            AccentStrip(new Vector3(0f, 4.6f, 10.1f), new Vector3(24f, 0.12f, 0.08f));
            AccentStrip(new Vector3(0f, 0.05f, 10.1f), new Vector3(24f, 0.06f, 0.08f));

            var light = new GameObject("Directional Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.96f, 0.88f);
            light.intensity = 1.1f;
            light.shadows = LightShadows.Soft;
            light.transform.rotation = Quaternion.Euler(48f, -32f, 0f);
            light.gameObject.AddComponent<UniversalAdditionalLightData>();

            return ComposePlayer();
        }

        /// <summary>
        /// Берёт материалы из подключённых ассетов, а при их отсутствии —
        /// из материалов, созданных генератором контента.
        /// </summary>
        private static void ResolveMaterials()
        {
            var assets = UnityEditor.AssetDatabase.LoadAssetAtPath<GameAssets>(GameAssets.ResourcePath);

            _floorMaterial = assets != null && assets.floorMaterial != null
                ? assets.floorMaterial
                : UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(GroundMaterialPath);

            _wallMaterial = assets != null && assets.wallMaterial != null ? assets.wallMaterial : AccentMaterial();
            _coverMaterial = assets != null && assets.coverMaterial != null
                ? assets.coverMaterial
                : CreateCoverMaterial();
        }

        private static Material CreateCoverMaterial()
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", UiTheme.Hex("#28303F"));
            material.SetFloat("_Smoothness", 0.4f);
            return material;
        }

        private static GameObject Cube(string name, Vector3 position, Vector3 scale, Material material = null)
        {
            var host = GameObject.CreatePrimitive(PrimitiveType.Cube);
            host.name = name;
            host.transform.position = position;
            host.transform.localScale = scale;

            if (material != null)
                host.GetComponent<MeshRenderer>().sharedMaterial = material;

            return host;
        }

        /// <summary>Светящаяся полоса на стене: работает как акцент интерьера арены.</summary>
        private static void AccentStrip(Vector3 position, Vector3 scale)
        {
            Cube("AccentStrip", position, scale, AccentMaterial());
        }

        private static Material AccentMaterial()
        {
            const string path = "Assets/Materials/AccentStrip.mat";

            var material = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
                return material;

            material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "AccentStrip" };
            material.SetColor("_BaseColor", UiTheme.Accent);
            material.SetColor("_EmissionColor", UiTheme.Accent * 2.5f);
            material.EnableKeyword("_EMISSION");

            UnityEditor.AssetDatabase.CreateAsset(material, path);
            return material;
        }

        // ─── Игрок и подсистемы ────────────────────────────────────

        private static LevelManager ComposePlayer()
        {
            var player = new GameObject("Player");
            player.transform.position = new Vector3(0f, 0.1f, 0f);

            var body = player.AddComponent<CharacterController>();
            body.height = 2f;
            body.radius = 0.35f;
            body.center = new Vector3(0f, 1f, 0f);
            body.stepOffset = 0.3f;
            body.skinWidth = 0.08f;
            body.slopeLimit = 45f;

            Camera camera = ComposeCamera(player.transform, out WeaponViewModel viewmodel);
            AddCharacterModel(player.transform);

            var controller = player.AddComponent<FirstPersonController>();
            SceneComposer.SetObjectReferences(controller,
                ("controller", body),
                ("playerCamera", camera.transform));

            return ComposeSystems(controller, camera, viewmodel);
        }

        private static Camera ComposeCamera(Transform parent, out WeaponViewModel viewModel)
        {
            var head = new GameObject("PlayerCamera");
            head.transform.SetParent(parent, false);
            head.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            head.tag = "MainCamera";

            var camera = head.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = UiTheme.Background;
            camera.fieldOfView = 78f;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 300f;

            head.AddComponent<AudioListener>();
            head.AddComponent<UniversalAdditionalCameraData>();

            // Модель оружия в руках живёт на камере: так она всегда
            // в кадре и следует за поворотом головы.
            viewModel = head.AddComponent<WeaponViewModel>();

            return camera;
        }

        /// <summary>Модель персонажа с процедурной походкой.</summary>
        private static void AddCharacterModel(Transform player)
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(GangModelPath);
            if (prefab == null)
            {
                Debug.LogWarning("[GameSceneComposer] Модель персонажа не найдена, используется только камера.");
                return;
            }

            var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            model.name = "CharacterModel";
            model.transform.SetParent(player, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localScale = Vector3.one;

            var animator = model.GetComponent<Animator>();
            if (animator != null)
                animator.enabled = false;

            model.AddComponent<ProceduralWalk>();

            AlignFeet(model.transform, player.position.y);
            HideHead(model);
        }

        /// <summary>Ставит ноги модели на уровень пола.</summary>
        private static void AlignFeet(Transform model, float floorY)
        {
            SkinnedMeshRenderer[] renderers = model.GetComponentsInChildren<SkinnedMeshRenderer>();
            if (renderers.Length == 0)
                return;

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);

            model.position += Vector3.up * (floorY - bounds.min.y);
        }

        /// <summary>Скрывает части головы: камера и так занимает это место.</summary>
        private static void HideHead(GameObject model)
        {
            foreach (SkinnedMeshRenderer renderer in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                string name = renderer.gameObject.name;
                if (name == "eye_l" || name == "eye_r" || name == "jaw_1" || name == "jaw_2" ||
                    name == "tongue" || name == "glasses")
                {
                    renderer.enabled = false;
                }
            }
        }

        private static LevelManager ComposeSystems(FirstPersonController controller, Camera camera,
            WeaponViewModel viewModel)
        {
            var host = new GameObject("Systems");

            var weapon = host.AddComponent<WeaponController>();
            SceneComposer.SetObjectReference(weapon, "aimCamera", camera);

            var bonuses = host.AddComponent<BonusManager>();
            var effects = host.AddComponent<EffectsDirector>();

            // Менеджер мишеней стоит в центре области появления:
            // его позиция служит точкой отсчёта для всех спавнов.
            var targetsHost = new GameObject("Targets");
            targetsHost.transform.position = ArenaCenter;
            TargetManager targets = targetsHost.AddComponent<TargetManager>();

            var level = host.AddComponent<LevelManager>();
            SceneComposer.SetObjectReferences(level,
                ("targets", targets),
                ("weapon", weapon),
                ("bonuses", bonuses),
                ("player", controller),
                ("playerCamera", camera),
                ("effects", effects),
                ("viewmodel", viewModel));

            return level;
        }
    }
}