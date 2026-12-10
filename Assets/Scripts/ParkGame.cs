using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using Unity.MLAgents;
using Unity.MLAgents.Policies;
using Unity.MLAgents.Actuators;
using Unity.Barracuda;

namespace ParkSmart
{
    public class ParkGame : MonoBehaviour
    {
        enum ScreenState { Menu, Driving, Result, Between }
        enum Mode { Solo, AI, Challenge, Train }
        ScreenState screen = ScreenState.Menu;
        Mode mode = Mode.Solo;
        int difficulty;
        bool aiTurn, trainingReady;
        public bool Training { get { return mode == Mode.Train && trainingReady; } }
        public bool IsHuman { get { return (mode == Mode.Solo || (mode == Mode.Challenge && !aiTurn)) && screen == ScreenState.Driving; } }
        public ParkCar car;
        [SerializeField] ParkingLearner learner;
        [SerializeField] BehaviorParameters behavior;
        [SerializeField] DecisionRequester requester;
        [SerializeField] Camera cam;
        [SerializeField] Transform obstacles, goalVisual;
        [SerializeField] Material road, paint, cyan, dark, metal, glass, orange, white, grass;
        [SerializeField, HideInInspector] bool editorSceneBuilt;
        GUIStyle title, subtitle, label, small, button, card;
        Texture2D panelTex, buttonTex;
        Font font;
        readonly Vector3 target = new Vector3(0, .55f, 13);
        public Vector3 Target { get { return target; } }
        public float Distance { get { Vector3 d = car.transform.position - target; d.y = 0; return d.magnitude; } }
        public float Elapsed { get; private set; }
        public float ParkHold { get; private set; }
        float flash;
        string finalReason = "";
        bool success;
        int attempts, completed, stageSeed;
        System.Random layoutRandom;
        Result humanResult, aiResult;
        float Limit { get { return difficulty == 0 ? 100 : difficulty == 1 ? 85 : 70; } }
        struct Result { public bool success; public float time; public int hits; public float accuracy, score; }
        readonly string[] names = { "OPEN LOT", "NARROW AISLE", "REVERSE POCKET" };
        readonly string[] descriptions = {
        "Wide approach and generous space. Learn the handling.",
        "Parked cars and offset barriers demand careful steering.",
        "Start beyond the bay. Reverse and align in a tight pocket."
    };
        bool ModelAvailable { get { return Resources.Load<NNModel>("ParkingAgent") != null; } }

        void Awake()
        {
            Application.runInBackground = true;
            Time.timeScale = 1;
            if (editorSceneBuilt)
            {
                if (!car || !learner || !behavior || !requester || !cam || !obstacles || !goalVisual ||
                    !road || !paint || !cyan || !dark || !metal || !glass || !orange || !white || !grass)
                {
                    Debug.LogError("ParkSmart: saved scene references are missing. Create a fresh editable scene using the ParkSmart menu.", this);
                    enabled = false;
                    return;
                }
                car.Configure(this);
                car.controlled = false;
                learner.game = this;
                learner.car = car;
                requester.enabled = false;
                learner.enabled = false;
            }
            else
            {
                BuildMaterials();
                BuildWorld();
                BuildCar();
                CreatePresentationCamera();
            }
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            RefreshLayout(1234);
            ResetPosition();
            if (Academy.Instance.IsCommunicatorOn)
            {
                mode = Mode.Train;
                screen = ScreenState.Driving;
                trainingReady = true;
                StartTraining();
            }
        }

        void CreatePresentationCamera()
        {
            cam = new GameObject("Presentation Camera").AddComponent<Camera>();
            cam.tag = "MainCamera";
            cam.fieldOfView = 48;
            cam.nearClipPlane = .2f;
            cam.farClipPlane = 180;
            cam.backgroundColor = new Color(.035f, .06f, .10f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.gameObject.AddComponent<AudioListener>();
            cam.transform.position = new Vector3(27, 34, -29);
            cam.transform.LookAt(new Vector3(0, 0, 2));
        }

#if UNITY_EDITOR
    public void BuildEditableScene() {
        if (Application.isPlaying || editorSceneBuilt) {
            Debug.LogWarning("Create a fresh editable scene outside Play mode using the ParkSmart menu.");
            return;
        }
        difficulty = 0;
        BuildMaterials();
        BuildWorld();
        BuildCar();
        CreatePresentationCamera();
        RefreshLayout(1234);
        car.transform.SetPositionAndRotation(new Vector3(-3, .7f, -16), Quaternion.identity);
        car.controlled = false;
        requester.enabled = false;
        learner.enabled = false;
        var roots = gameObject.scene.GetRootGameObjects();
        var environment = new GameObject("Environment - Editable").transform;
        var lighting = new GameObject("Lighting - Editable").transform;
        foreach (var root in roots) {
            if (root == gameObject || root == car.gameObject || root == cam.gameObject ||
                root == obstacles.gameObject || root == goalVisual.gameObject) continue;
            root.transform.SetParent(root.GetComponent<Light>() ? lighting : environment, true);
        }
        editorSceneBuilt = true;
        UnityEditor.EditorUtility.SetDirty(this);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
    }
#endif

        Material Mat(string name, Color color, float metallic = 0, float smooth = .25f)
        {
#if UNITY_EDITOR
        if (!Application.isPlaying) {
            const string folder = "Assets/ParkSmartGenerated/Materials";
            Directory.CreateDirectory(folder);
            UnityEditor.AssetDatabase.Refresh();
            string path = folder + "/" + name + ".mat";
            var saved = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(path);
            if (saved) return saved;
            var asset = new Material(Shader.Find("Standard"));
            asset.name = name;
            asset.color = color;
            asset.SetFloat("_Metallic", metallic);
            asset.SetFloat("_Glossiness", smooth);
            UnityEditor.AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
#endif
            var m = new Material(Shader.Find("Standard"));
            m.name = name;
            m.color = color;
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Glossiness", smooth);
            return m;
        }

        void BuildMaterials()
        {
            road = Mat("Midnight asphalt", new Color(.09f, .12f, .16f));
            paint = Mat("Warm lane paint", new Color(.85f, .87f, .78f));
            cyan = Mat("Electric mint", new Color(.1f, .9f, .7f), .25f, .55f);
            dark = Mat("Graphite", new Color(.025f, .035f, .055f), .25f, .4f);
            metal = Mat("Brushed aluminium", new Color(.35f, .4f, .46f), .7f, .55f);
            glass = Mat("Blue glass", new Color(.07f, .19f, .25f), .5f, .8f);
            orange = Mat("Safety orange", new Color(1, .37f, .08f));
            white = Mat("Light", new Color(.9f, .96f, 1));
            grass = Mat("Landscape", new Color(.12f, .25f, .22f));
        }

        void RemoveGeneratedObject(UnityEngine.Object item)
        {
            if (!item) return;
#if UNITY_EDITOR
        if (!Application.isPlaying) {
            UnityEngine.Object.DestroyImmediate(item);
            return;
        }
#endif
            UnityEngine.Object.Destroy(item);
        }

        GameObject Box(string name, Vector3 pos, Vector3 scale, Material mat, Transform parent = null, bool solid = false)
        {
            var o = GameObject.CreatePrimitive(PrimitiveType.Cube);
            o.name = name;
            o.transform.SetParent(parent, false);
            o.transform.localPosition = pos;
            o.transform.localScale = scale;
            o.GetComponent<Renderer>().sharedMaterial = mat;
            if (solid) o.layer = 8;
            else RemoveGeneratedObject(o.GetComponent<Collider>());
            return o;
        }

        void BuildWorld()
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.53f, .61f, .69f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(.06f, .10f, .15f);
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = .009f;
            QualitySettings.shadows = ShadowQuality.All;
            QualitySettings.shadowDistance = 90;
            var sun = new GameObject("Golden hour sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(42, -35, 0);
            sun.color = new Color(1, .86f, .7f);
            sun.intensity = 1.15f;
            sun.shadows = LightShadows.Soft;
            var floor = Box("Asphalt", new Vector3(0, -.25f, 0), new Vector3(33, .5f, 47), road);
            floor.AddComponent<BoxCollider>();
            Box("Landscape", new Vector3(0, -.6f, 0), new Vector3(100, .5f, 100), grass);
            Box("West curb", new Vector3(-16.4f, .25f, 0), new Vector3(.5f, .5f, 47), paint, null, true);
            Box("East curb", new Vector3(16.4f, .25f, 0), new Vector3(.5f, .5f, 47), paint, null, true);
            Box("North curb", new Vector3(0, .25f, 23.4f), new Vector3(33, .5f, .5f), paint, null, true);
            Box("South curb", new Vector3(0, .25f, -23.4f), new Vector3(33, .5f, .5f), paint, null, true);
            for (int i = -4; i <= 4; i++)
            {
                float x = i * 3.1f;
                Box("Bay stripe", new Vector3(x, .015f, 14), new Vector3(.09f, .025f, 7), paint);
                Box("Rear stripe", new Vector3(x + 1.5f, .015f, 17.5f), new Vector3(3, .025f, .09f), paint);
            }
            for (int z = -20; z < 6; z += 5)
                Box("Lane dash", new Vector3(7, .018f, z), new Vector3(.12f, .025f, 2.2f), paint);
            for (int side = -1; side <= 1; side += 2) for (int z = -18; z <= 18; z += 12)
                {
                    Box("Planter", new Vector3(side * 14.8f, .35f, z), new Vector3(1.4f, .7f, 2.6f), dark);
                    Box("Shrub", new Vector3(side * 14.8f, 1, z), new Vector3(1.2f, .8f, 2.3f), grass);
                    Box("Lamp pole", new Vector3(side * 15, 3.5f, z + 3), new Vector3(.13f, 7, .13f), metal);
                    Box("Lamp head", new Vector3(side * 14.4f, 7, z + 3), new Vector3(1.5f, .16f, .5f), white);
                }
            for (int i = 0; i < 14; i++)
            {
                float x = (i % 2 == 0 ? -1 : 1) * (21 + (i % 3) * 4);
                Box("City silhouette", new Vector3(x, 3 + i % 4 * 1.5f, -30 + i * 4), new Vector3(5, 6 + i % 4 * 3, 3), dark);
            }
            goalVisual = new GameObject("Target bay - Generated Per Level").transform;
            obstacles = new GameObject("Challenge obstacles - Generated Per Level").transform;
        }

        void CarArt(Transform parent, Material bodyMat)
        {
            Box("Body", Vector3.zero, new Vector3(1.65f, .65f, 3.4f), bodyMat, parent);
            Box("Cabin", new Vector3(0, .49f, -.15f), new Vector3(1.4f, .55f, 1.7f), glass, parent);
            Box("Roof", new Vector3(0, .79f, -.22f), new Vector3(1.3f, .08f, 1.25f), bodyMat, parent);
            Box("Bonnet stripe", new Vector3(0, .34f, 1.15f), new Vector3(.21f, .02f, .75f), dark, parent);
            for (int side = -1; side <= 1; side += 2)
            {
                Box("Headlight", new Vector3(side * .55f, .08f, 1.71f), new Vector3(.4f, .18f, .045f), white, parent);
                Box("Taillight", new Vector3(side * .55f, .08f, -1.71f), new Vector3(.4f, .16f, .045f), orange, parent);
                Box("Mirror", new Vector3(side * .88f, .46f, .4f), new Vector3(.2f, .13f, .24f), bodyMat, parent);
            }
            for (int i = 0; i < 4; i++)
            {
                var w = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                w.name = "Wheel" + i;
                w.transform.SetParent(parent, false);
                w.transform.localPosition = new Vector3(i % 2 == 0 ? -.86f : .86f, -.22f, i < 2 ? 1.04f : -1.04f);
                w.transform.localRotation = Quaternion.Euler(0, 0, 90);
                w.transform.localScale = new Vector3(.63f, .15f, .63f);
                w.GetComponent<Renderer>().sharedMaterial = dark;
                RemoveGeneratedObject(w.GetComponent<Collider>());
            }
        }

        void BuildCar()
        {
            var o = new GameObject("Learning car");
            o.SetActive(false);
            var col = o.AddComponent<BoxCollider>();
            col.size = new Vector3(1.65f, .75f, 3.4f);
            col.center = new Vector3(0, .05f, 0);
            o.AddComponent<Rigidbody>();
            CarArt(o.transform, cyan);
            car = o.AddComponent<ParkCar>();
            if (Application.isPlaying) car.Configure(this);
            else { car.game = this; car.body = o.GetComponent<Rigidbody>(); car.controlled = false; }
            behavior = o.AddComponent<BehaviorParameters>();
            behavior.BehaviorName = "ParkingAgent";
            behavior.BrainParameters.VectorObservationSize = 20;
            behavior.BrainParameters.NumStackedVectorObservations = 1;
            behavior.BrainParameters.ActionSpec = ActionSpec.MakeContinuous(2);
            behavior.BehaviorType = BehaviorType.Default;
            learner = o.AddComponent<ParkingLearner>();
            learner.game = this;
            learner.car = car;
            requester = o.AddComponent<DecisionRequester>();
            requester.DecisionPeriod = 5;
            requester.TakeActionsBetweenDecisions = true;
            requester.enabled = false;
            learner.enabled = false;
            o.SetActive(true);
        }

        void ClearChildren(Transform parent)
        {
            if (!parent) return;
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                var child = parent.GetChild(i);
                child.gameObject.SetActive(false);
                RemoveGeneratedObject(child.gameObject);
            }
        }

        void RefreshLayout(int seed)
        {
            layoutRandom = new System.Random(seed);
            ClearChildren(obstacles);
            ClearChildren(goalVisual);
            float halfWidth = difficulty == 0 ? 1.8f : 1.5f;
            Box("Target left", new Vector3(-halfWidth, .03f, 13), new Vector3(.12f, .04f, 6), cyan, goalVisual);
            Box("Target right", new Vector3(halfWidth, .03f, 13), new Vector3(.12f, .04f, 6), cyan, goalVisual);
            Box("Target back", new Vector3(0, .03f, 16), new Vector3(halfWidth * 2, .04f, .12f), cyan, goalVisual);
            for (int i = 0; i < 3; i++)
                Box("Target chevron", new Vector3(0, .035f, 11 + i), new Vector3(.65f, .025f, .15f), cyan, goalVisual);
            for (int i = -3; i <= 3; i++) if (i != 0)
                {
                    if (difficulty == 0 && Mathf.Abs(i) == 1) continue;
                    var p = new GameObject("Parked vehicle");
                    p.transform.SetParent(obstacles);
                    p.transform.position = new Vector3(i * 3.1f, .65f, 13 + (float)layoutRandom.NextDouble() * .35f);
                    CarArt(p.transform, Mathf.Abs(i) % 2 == 0 ? metal : orange);
                    var c = p.AddComponent<BoxCollider>();
                    c.size = new Vector3(1.75f, 1.3f, 3.5f);
                    p.layer = 8;
                }
            if (difficulty >= 1)
            {
                Box("Offset barrier A", new Vector3(-7, .55f, -4), new Vector3(8, 1.1f, .65f), orange, obstacles, true);
                Box("Offset barrier B", new Vector3(8, .55f, 4), new Vector3(7, 1.1f, .65f), orange, obstacles, true);
                for (int i = 0; i < 5; i++)
                    Box("Bollard", new Vector3(-11 + i * 1.4f, .45f, 5), new Vector3(.3f, .9f, .3f), orange, obstacles, true);
            }
            if (difficulty == 2)
            {
                Box("Rear pocket wall", new Vector3(0, .45f, 17.2f), new Vector3(8, .9f, .45f), orange, obstacles, true);
                Box("Approach island", new Vector3(-6, .35f, -12), new Vector3(4, .7f, 4), paint, obstacles, true);
            }
        }

        void ResetPosition()
        {
            Vector3 pos = difficulty == 2 ? new Vector3(7, .7f, 17) : new Vector3(-3, .7f, -16);
            Quaternion rot = Quaternion.Euler(0, difficulty == 2 ? 90 : 0, 0);
            if (Training)
            {
                pos.x += (float)layoutRandom.NextDouble() * 2 - 1;
                rot *= Quaternion.Euler(0, (float)layoutRandom.NextDouble() * 16 - 8, 0);
            }
            car.ResetCar(pos, rot);
            Elapsed = 0; ParkHold = 0; flash = 0;
        }

        void StartRound(Mode selected)
        {
            mode = selected;
            aiTurn = selected == Mode.AI;
            success = false;
            stageSeed = 2026 + difficulty * 111;
            humanResult = new Result(); aiResult = new Result();
            RefreshLayout(stageSeed); ResetPosition();
            screen = ScreenState.Driving;
            ConfigureDriver();
        }
        void ConfigureDriver()
        {
            car.controlled = true;
            bool autonomous = mode == Mode.AI || (mode == Mode.Challenge && aiTurn);
            if (autonomous)
            {
                behavior.Model = Resources.Load<NNModel>("ParkingAgent");
                behavior.BehaviorType = BehaviorType.InferenceOnly;
                learner.enabled = true; requester.enabled = true;
            }
            else { requester.enabled = false; learner.enabled = false; }
        }
        void StartTraining()
        {
            behavior.BehaviorType = BehaviorType.Default;
            car.controlled = true;
            learner.enabled = true; requester.enabled = true;
            BeginTrainingEpisode();
        }
        public void BeginTrainingEpisode()
        {
            difficulty = Mathf.Clamp(Mathf.RoundToInt(Academy.Instance.EnvironmentParameters.GetWithDefault("difficulty", 0)), 0, 2);
            RefreshLayout(UnityEngine.Random.Range(1, 1000000));
            ResetPosition(); car.controlled = true;
        }
        public void RegisterHit() { flash = .3f; learner.Hit(); }
        void Update()
        {
            flash = Mathf.Max(0, flash - Time.unscaledDeltaTime);
            if (screen != ScreenState.Driving) return;
            if (!Training && Input.GetKeyDown(KeyCode.Escape)) { BackToMenu(); return; }
            if (!Training && Input.GetKeyDown(KeyCode.R)) { ResetPosition(); return; }
            Elapsed += Time.deltaTime;
            float angle = Vector3.Angle(car.transform.forward, Vector3.forward);
            Vector3 d = car.transform.position - target;
            bool aligned = Mathf.Abs(d.x) < (difficulty == 0 ? .85f : .55f) && Mathf.Abs(d.z) < .95f && angle < 12 && car.body.velocity.magnitude < .3f;
            ParkHold = aligned ? ParkHold + Time.deltaTime : 0;
            if (ParkHold >= 1.5f) Finish(true, "Parked cleanly");
            else if (Elapsed >= Limit) Finish(false, "Time expired");
            else if (car.hits >= 5) Finish(false, "Collision limit reached");
            else if (Mathf.Abs(car.transform.position.x) > 18 || Mathf.Abs(car.transform.position.z) > 26 || car.transform.position.y < -3)
                Finish(false, "Outside the parking lot");
        }
        void Finish(bool won, string reason)
        {
            if (Training) { learner.Complete(won); return; }
            success = won; finalReason = reason;
            var r = new Result { success = won, time = Elapsed, hits = car.hits, accuracy = Mathf.Clamp01(1 - Distance / 5) * 100 };
            r.score = won ? Mathf.Max(0, 1000 - Elapsed * 4 - car.hits * 100) : 0;
            SaveResult(r); attempts++; if (won) completed++;
            car.controlled = false;
            car.body.velocity = Vector3.zero; car.body.angularVelocity = Vector3.zero;
            requester.enabled = false; learner.enabled = false;
            if (mode == Mode.Challenge && !aiTurn) { humanResult = r; screen = ScreenState.Between; }
            else { if (mode == Mode.Challenge) aiResult = r; screen = ScreenState.Result; }
        }
        void SaveResult(Result r)
        {
            try
            {
                string p = Path.Combine(Application.persistentDataPath, "evaluation.csv");
                if (!File.Exists(p)) File.WriteAllText(p, "utc,mode,driver,level,success,seconds,collisions,position_accuracy,score\n");
                string driver = IsHuman ? "Human" : "AI";
                var c = System.Globalization.CultureInfo.InvariantCulture;
                File.AppendAllText(p, DateTime.UtcNow.ToString("o") + "," + mode + "," + driver + "," + difficulty + "," + r.success + "," + r.time.ToString("F2", c) + "," + r.hits + "," + r.accuracy.ToString("F1", c) + "," + r.score.ToString("F0", c) + "\n");
            }
            catch (Exception e) { Debug.LogWarning("Could not save evaluation: " + e.Message); }
        }
        void BackToMenu()
        {
            if (Training) return;
            car.controlled = false; requester.enabled = false; learner.enabled = false;
            car.body.velocity = Vector3.zero; car.body.angularVelocity = Vector3.zero;
            screen = ScreenState.Menu;
        }
        void LateUpdate()
        {
            if (!cam || !car) return;
            Vector3 aim, position;
            if (screen == ScreenState.Menu) { aim = new Vector3(0, 0, 2); position = new Vector3(27, 34, -29); }
            else { aim = car.transform.position + Vector3.forward * 2; position = car.transform.position + new Vector3(0, 16, -14); }
            cam.transform.position = Vector3.Lerp(cam.transform.position, position, Time.unscaledDeltaTime * 3);
            cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, Quaternion.LookRotation(aim - cam.transform.position), Time.unscaledDeltaTime * 4);
        }

        void Styles()
        {
            if (title != null) return;
            panelTex = new Texture2D(1, 1); panelTex.SetPixel(0, 0, new Color(.025f, .045f, .075f, .95f)); panelTex.Apply();
            buttonTex = new Texture2D(1, 1); buttonTex.SetPixel(0, 0, new Color(.08f, .25f, .28f, 1)); buttonTex.Apply();
            title = new GUIStyle(GUI.skin.label) { font = font, fontSize = 48, fontStyle = FontStyle.Bold }; title.normal.textColor = Color.white;
            subtitle = new GUIStyle(GUI.skin.label) { font = font, fontSize = 16 }; subtitle.normal.textColor = new Color(.2f, .94f, .77f);
            label = new GUIStyle(GUI.skin.label) { font = font, fontSize = 20, wordWrap = true }; label.normal.textColor = Color.white;
            small = new GUIStyle(label) { fontSize = 14 }; small.normal.textColor = new Color(.65f, .75f, .8f);
            button = new GUIStyle(GUI.skin.button) { font = font, fontSize = 18, alignment = TextAnchor.MiddleCenter };
            button.normal.background = buttonTex; button.normal.textColor = Color.white;
            button.hover.background = buttonTex; button.hover.textColor = new Color(.2f, 1, .8f);
            card = new GUIStyle(GUI.skin.box); card.normal.background = panelTex;
        }
        bool Btn(float x, float y, float w, string text, bool enabled = true)
        {
            GUI.enabled = enabled;
            bool clicked = GUI.Button(new Rect(x, y, w, 45), text, button);
            GUI.enabled = true; return clicked;
        }
        void Text(float x, float y, float w, string t, GUIStyle style) { GUI.Label(new Rect(x, y, w, 90), t, style); }
        void OnGUI()
        {
            Styles();
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(Screen.width / 1280f, Screen.height / 720f, 1));
            if (screen == ScreenState.Menu)
            {
                GUI.Box(new Rect(35, 35, 490, 650), "", card);
                Text(65, 58, 430, "P A R K S M A R T", subtitle);
                Text(63, 89, 440, "OWN THE SPACE.", title);
                Text(65, 160, 420, "Precision parking / Player vs AI", label);
                Text(65, 212, 420, "CHOOSE YOUR CHALLENGE", subtitle);
                for (int i = 0; i < 3; i++)
                {
                    if (Btn(65, 245 + i * 52, 420, (difficulty == i ? ">  " : "") + names[i]))
                    {
                        difficulty = i; RefreshLayout(2026 + i * 111); ResetPosition();
                    }
                }
                Text(65, 409, 420, descriptions[difficulty], small);
                if (Btn(65, 465, 420, "PLAY SOLO")) StartRound(Mode.Solo);
                if (Btn(65, 520, 204, "WATCH AI", ModelAvailable)) StartRound(Mode.AI);
                if (Btn(281, 520, 204, "CHALLENGE AI", ModelAvailable)) StartRound(Mode.Challenge);
                Text(65, 578, 420, ModelAvailable ? "AI model ready. Test it on every level." : "AI locked: train and import ParkingAgent.onnx first.", small);
                Text(65, 625, 420, "WASD / arrows  |  SPACE brake  |  R retry  |  ESC menu", small);
                Text(825, 625, 420, "3 LEVELS  /  5-HIT LIMIT\nPark facing the far curb. Hold still for 1.5 seconds.", label);
            }
            else if (screen == ScreenState.Driving)
            {
                GUI.Box(new Rect(25, 22, 1230, 95), "", card);
                Text(45, 35, 400, Training ? "RL TRAINING" : names[difficulty], subtitle);
                Text(45, 65, 400, Training ? "Python trainer connected" : IsHuman ? "YOUR TURN" : "AI DRIVING", label);
                Text(490, 40, 240, "TIME  " + Mathf.Max(0, Limit - Elapsed).ToString("F1") + " s", label);
                Text(770, 40, 240, "HITS  " + car.hits + " / 5", label);
                Text(1010, 40, 210, "SPEED  " + (car.body.velocity.magnitude * 3.6f).ToString("F0") + " km/h", label);
                GUI.Box(new Rect(325, 622, 630, 72), "", card);
                string hint = ParkHold > 0 ? "HOLD STILL  " + Mathf.Clamp01(ParkHold / 1.5f).ToString("P0") : "Park inside the mint bay, face the far curb, then stop.";
                Text(348, 635, 590, hint, label);
                if (!Training) Text(30, 675, 900, "WASD / arrows: drive    SPACE: brake    R: retry    ESC: menu", small);
                if (flash > 0)
                {
                    GUI.color = new Color(1, .2f, .1f, flash);
                    GUI.DrawTexture(new Rect(0, 0, 1280, 720), Texture2D.whiteTexture);
                    GUI.color = Color.white;
                }
            }
            else
            {
                GUI.Box(new Rect(325, 80, 630, 560), "", card);
                Text(365, 110, 550, screen == ScreenState.Between ? "YOUR ATTEMPT SAVED" : success ? "PARKING COMPLETE" : "TRY ANOTHER LINE", label);
                Text(365, 195, 550, finalReason, subtitle);
                if (screen == ScreenState.Between)
                {
                    Text(365, 260, 550, "Now the AI attempts the same layout from the same start.", label);
                    if (Btn(365, 460, 550, "START AI ATTEMPT"))
                    {
                        aiTurn = true; RefreshLayout(stageSeed); ResetPosition();
                        screen = ScreenState.Driving; ConfigureDriver();
                    }
                }
                else if (mode == Mode.Challenge)
                {
                    Text(365, 250, 550, "PLAYER   " + Describe(humanResult) + "\n\nAI             " + Describe(aiResult), label);
                    string verdict = humanResult.score > aiResult.score ? "YOU WIN" : humanResult.score < aiResult.score ? "AI WINS" : "DRAW";
                    Text(365, 390, 550, verdict, subtitle);
                }
                else
                {
                    Text(365, 250, 550, "Time                 " + Elapsed.ToString("F1") + " s\nCollisions          " + car.hits + " / 5\nSession wins     " + completed + " / " + attempts, label);
                }
                if (screen != ScreenState.Between && Btn(365, 465, 550, "RETRY CHALLENGE")) StartRound(mode);
                if (Btn(365, 525, 550, "MAIN MENU")) BackToMenu();
                Text(365, 585, 550, "Results saved locally to evaluation.csv", small);
            }
        }
        string Describe(Result r)
        {
            return (r.success ? "PARKED" : "FAILED") + "  /  " + r.time.ToString("F1") + "s  /  " + r.hits + " hits  /  " + r.score.ToString("F0") + " pts";
        }
    }
}