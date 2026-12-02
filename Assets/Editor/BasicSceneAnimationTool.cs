using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HUBT
{
    /// <summary>
    /// Them Guong nuoc go quay ben bo song gan cau (Waterwheel)
    /// va Dan chim bay luon vo canh (FlockOfBirds) bang Unity Animation (.anim + Animator) vao BasicScene.unity.
    /// </summary>
    public static class BasicSceneAnimationTool
    {
        private const string ScenePath = "Assets/Scenes/BasicScene.unity";
        private const string AnimDir = "Assets/Animations/BasicScene";
        private const string AssetDir = "Assets/Materials/BasicScene/Animations";
        private const string HouseMatDir = "Assets/Materials/BasicScene/House";
        private const string ArtifactDir = @"C:\Users\KhongDan\.gemini\antigravity\brain\3f2f60a5-e517-4406-a760-808345ede584";

        [MenuItem("Tools/HUBT/BasicScene - Them Guong Nuoc & Dan Chim Bay")]
        public static void AddWaterwheelAndBirds()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            Terrain terrain = Object.FindFirstObjectByType<Terrain>();
            GameObject waterObj = GameObject.Find("Water_RiverAndLake");
            GameObject bridgeObj = GameObject.Find("BridgeRockBroken");

            if (terrain == null)
            {
                Debug.LogError("[BasicSceneAnimationTool] Khong tim thay Terrain trong BasicScene!");
                return;
            }

            float waterY = waterObj != null ? waterObj.transform.position.y : 21.1f;

            EnsureFolder("Assets", "Animations");
            EnsureFolder("Assets/Animations", "BasicScene");
            EnsureFolder("Assets/Materials", "BasicScene");
            EnsureFolder("Assets/Materials/BasicScene", "Animations");

            // 1. Dung Guong nuoc go quay ben bo Dong dong song ngay gan cau & ngoi nha
            Vector3 wheelPos = BuildWaterwheel(terrain, waterY);

            // 2. Dung Dan chim bay luon vo canh phia tren thung lung, cau & ho nuoc
            BuildFlockOfBirds(waterY);

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            AssetDatabase.Refresh();

            Debug.Log($"[BasicSceneAnimationTool] Hoan tat! Da them Waterwheel tai {wheelPos} va FlockOfBirds (6 chim vo canh bay luon).");

            // 3. Chup anh kiem tra thuc te
            CaptureVerificationShots(wheelPos, bridgeObj != null ? bridgeObj.transform.position : new Vector3(251.7f, 21f, 295f));
        }

        // ==================== 1. GUONG NUOC GO (WATERWHEEL) ====================

        private static Vector3 BuildWaterwheel(Terrain terrain, float waterY)
        {
            GameObject old = GameObject.Find("Waterwheel");
            if (old != null) Object.DestroyImmediate(old);

            // Tai su dung vat lieu go/da URP cua ngoi nha cho dong bo tham my
            Material matStone = LoadOrCreateURPMat($"{HouseMatDir}/House_Stone.mat", $"{AssetDir}/Wheel_Stone.mat", new Color(0.46f, 0.44f, 0.41f), 0.18f, 0f);
            Material matWoodDark = LoadOrCreateURPMat($"{HouseMatDir}/House_WoodDark.mat", $"{AssetDir}/Wheel_WoodDark.mat", new Color(0.32f, 0.20f, 0.12f), 0.25f, 0f);
            Material matWoodDeck = LoadOrCreateURPMat($"{HouseMatDir}/House_WoodDeck.mat", $"{AssetDir}/Wheel_WoodLight.mat", new Color(0.55f, 0.37f, 0.21f), 0.28f, 0f);
            Material matIron = CreateSolidURPMat($"{AssetDir}/Wheel_Iron.mat", new Color(0.22f, 0.23f, 0.25f), 0.55f, 0.80f);

            // Tim chinh xac mep nuoc bo Dong ngay phia ha luu sat cau BridgeRockBroken (Z ~ 288)
            float targetZ = 288f;
            float shoreX = 266f;
            for (float x = 256f; x <= 280f; x += 0.5f)
            {
                float h = SampleWorldHeight(terrain, x, targetZ);
                if (h >= waterY + 0.15f)
                {
                    shoreX = x;
                    break;
                }
            }

            // Dat tam truc guong nuoc nho ra phia long song ~1.8m so voi mep bo de canh guong nhung xuong nuoc
            float wheelX = shoreX - 1.5f;
            float wheelZ = targetZ;
            float wheelRadius = 3.8f;
            float axleY = waterY + wheelRadius - 0.85f; // Day guong nhung sau 0.85m vao mat nuoc!

            // Song chay tu Tay-Bac (242, 305) ve Dong-Nam (276, 275):
            // Voi yaw = -48 do (312 do): Local +X huong vao bo Dong-Bac (+0.67, +0.74), Local -Z huong xuoi dong chay!
            float riverFlowYaw = -48f;

            GameObject root = new GameObject("Waterwheel");
            root.transform.position = new Vector3(wheelX, axleY, wheelZ);
            root.transform.rotation = Quaternion.Euler(0f, riverFlowYaw, 0f);

            // --- A. Tru da & gia do bang go gan chac vao bo song (phia +X la phia bo Dong-Bac) ---
            GameObject support = new GameObject("SupportStructure");
            support.transform.SetParent(root.transform, false);

            // Be mong da cam sau vao bo dat Dong-Bac phia sau guong nuoc
            CreateBox("Pier_Base", support.transform, new Vector3(3.1f, -3.6f, 0f), new Vector3(3.6f, 8.2f, 3.8f), matStone);
            CreateBox("Pier_TopCap", support.transform, new Vector3(3.1f, 0.65f, 0f), new Vector3(3.9f, 0.42f, 4.1f), matStone);

            // 2 cot go chu A & xa ngang do truc guong nuoc
            CreateRotatedBox("Frame_PostFront", support.transform, new Vector3(2.15f, -0.35f, 1.25f), new Vector3(0.36f, 4.2f, 0.36f), Quaternion.Euler(14f, 0f, 0f), matWoodDark);
            CreateRotatedBox("Frame_PostBack", support.transform, new Vector3(2.15f, -0.35f, -1.25f), new Vector3(0.36f, 4.2f, 0.36f), Quaternion.Euler(-14f, 0f, 0f), matWoodDark);
            CreateBox("Frame_TopBeam", support.transform, new Vector3(2.15f, 1.35f, 0f), new Vector3(0.42f, 0.38f, 3.0f), matWoodDark);

            // Coc go nho phia ngoai (-X) cam xuong day song giu dau truc
            CreateBox("Outer_Pillar", support.transform, new Vector3(-1.35f, -4.0f, 0f), new Vector3(0.38f, 8.6f, 0.38f), matWoodDark);
            CreateBox("Outer_Bearing", support.transform, new Vector3(-1.35f, 0.0f, 0f), new Vector3(0.54f, 0.58f, 0.65f), matIron);
            CreateBox("Inner_Bearing", support.transform, new Vector3(1.55f, 0.0f, 0f), new Vector3(0.60f, 0.65f, 0.72f), matIron);

            // Truc ngang xuyen qua guong nuoc (doc theo truc X)
            CreateRotatedCylinder("MainAxle", support.transform, new Vector3(0.35f, 0f, 0f), new Vector3(0.42f, 2.25f, 0.42f), Quaternion.Euler(0f, 0f, 90f), matWoodDark);

            // --- B. Phan banh xe guong nuoc quay (WheelRotor - quay quanh truc X) ---
            GameObject rotor = new GameObject("WheelRotor");
            rotor.transform.SetParent(root.transform, false);
            rotor.transform.localPosition = Vector3.zero;

            // Truc giua + 2 vong dai sat
            CreateRotatedCylinder("Hub_Wood", rotor.transform, Vector3.zero, new Vector3(0.95f, 1.05f, 0.95f), Quaternion.Euler(0f, 0f, 90f), matWoodDark);
            CreateRotatedCylinder("Hub_BandL", rotor.transform, new Vector3(-0.75f, 0f, 0f), new Vector3(1.02f, 0.12f, 1.02f), Quaternion.Euler(0f, 0f, 90f), matIron);
            CreateRotatedCylinder("Hub_BandR", rotor.transform, new Vector3(0.75f, 0f, 0f), new Vector3(1.02f, 0.12f, 1.02f), Quaternion.Euler(0f, 0f, 90f), matIron);

            float halfWidth = 0.78f;
            int rimSegments = 16;
            float outerSegLen = 2f * Mathf.PI * wheelRadius / rimSegments + 0.12f;
            float innerR = wheelRadius * 0.60f;
            float innerSegLen = 2f * Mathf.PI * innerR / rimSegments + 0.08f;

            // 2 vanh tron ngoai, 2 vanh tron trong & 16 ban dap muc nuoc (paddles)
            for (int i = 0; i < rimSegments; i++)
            {
                float angleDeg = i * (360f / rimSegments);
                float rad = angleDeg * Mathf.Deg2Rad;
                float cy = Mathf.Cos(rad);
                float sz = Mathf.Sin(rad);

                // Vanh ngoai 2 ben
                CreateRotatedBox($"OuterRimL_{i}", rotor.transform,
                    new Vector3(-halfWidth, cy * wheelRadius, sz * wheelRadius),
                    new Vector3(0.20f, 0.34f, outerSegLen),
                    Quaternion.Euler(angleDeg, 0f, 0f), matWoodDark);

                CreateRotatedBox($"OuterRimR_{i}", rotor.transform,
                    new Vector3(halfWidth, cy * wheelRadius, sz * wheelRadius),
                    new Vector3(0.20f, 0.34f, outerSegLen),
                    Quaternion.Euler(angleDeg, 0f, 0f), matWoodDark);

                // Vanh trong 2 ben
                CreateRotatedBox($"InnerRimL_{i}", rotor.transform,
                    new Vector3(-halfWidth, cy * innerR, sz * innerR),
                    new Vector3(0.16f, 0.24f, innerSegLen),
                    Quaternion.Euler(angleDeg, 0f, 0f), matWoodDeck);

                CreateRotatedBox($"InnerRimR_{i}", rotor.transform,
                    new Vector3(halfWidth, cy * innerR, sz * innerR),
                    new Vector3(0.16f, 0.24f, innerSegLen),
                    Quaternion.Euler(angleDeg, 0f, 0f), matWoodDeck);

                // Ban dap go muc nuoc nam giua 2 vanh
                float paddleR = wheelRadius - 0.18f;
                CreateRotatedBox($"Paddle_{i}", rotor.transform,
                    new Vector3(0f, cy * paddleR, sz * paddleR),
                    new Vector3(halfWidth * 2f + 0.08f, 0.85f, 0.14f),
                    Quaternion.Euler(angleDeg + 12f, 0f, 0f), matWoodDeck);
            }

            // 8 thanh nan hoa (spokes) moi ben
            for (int s = 0; s < 4; s++)
            {
                float angleDeg = s * 45f;
                CreateRotatedBox($"SpokeL_{s}", rotor.transform,
                    new Vector3(-halfWidth, 0f, 0f),
                    new Vector3(0.18f, wheelRadius * 2f - 0.15f, 0.26f),
                    Quaternion.Euler(angleDeg, 0f, 0f), matWoodDark);

                CreateRotatedBox($"SpokeR_{s}", rotor.transform,
                    new Vector3(halfWidth, 0f, 0f),
                    new Vector3(0.18f, wheelRadius * 2f - 0.15f, 0.26f),
                    Quaternion.Euler(angleDeg, 0f, 0f), matWoodDark);
            }

            // --- C. Tao Unity Animation Clip (.anim) + Animator Controller cho guong nuoc quay lien tuc ---
            AnimationClip spinClip = CreateSpinAnimationClip(
                $"{AnimDir}/Waterwheel_Spin.anim",
                "WheelRotor",
                "localEulerAnglesRaw.x",
                0f, 360f, 8.5f); // Quay deu theo chieu dong chay xuoi ve ho (-Z tai day guong)

            AnimatorController spinCtrl = CreateSingleStateController($"{AnimDir}/Waterwheel.controller", "Waterwheel_Spin", spinClip);
            Animator anim = root.AddComponent<Animator>();
            anim.runtimeAnimatorController = spinCtrl;
            anim.applyRootMotion = false;

            return root.transform.position;
        }

        // ==================== 2. DAN CHIM BAY LUON (FLOCK OF BIRDS) ====================

        private static void BuildFlockOfBirds(float waterY)
        {
            GameObject old = GameObject.Find("FlockOfBirds");
            if (old != null) Object.DestroyImmediate(old);

            Material matBirdBody = CreateSolidURPMat($"{AssetDir}/Bird_Body.mat", new Color(0.96f, 0.95f, 0.92f), 0.15f, 0f);
            Material matBirdWing = CreateSolidURPMat($"{AssetDir}/Bird_Wing.mat", new Color(0.88f, 0.86f, 0.82f), 0.15f, 0f);
            Material matBirdTip = CreateSolidURPMat($"{AssetDir}/Bird_Accent.mat", new Color(0.22f, 0.24f, 0.28f), 0.20f, 0f);
            Material matBirdBeak = CreateSolidURPMat($"{AssetDir}/Bird_Beak.mat", new Color(0.92f, 0.62f, 0.18f), 0.25f, 0f);

            // Tao & luu mesh canh chim + than chim thanh asset ben vung
            Mesh bodyMesh = CreateAndSaveBirdBodyMesh($"{AssetDir}/Bird_BodyMesh.asset");
            Mesh wingLMesh = CreateAndSaveBirdWingMesh($"{AssetDir}/Bird_WingLMesh.asset", true);
            Mesh wingRMesh = CreateAndSaveBirdWingMesh($"{AssetDir}/Bird_WingRMesh.asset", false);

            // Animation Clip vo canh (Wing_L & Wing_R)
            AnimationClip flapClip = CreateBirdFlapClip($"{AnimDir}/Bird_Flap.anim", 0.85f);
            AnimatorController flapCtrl = CreateSingleStateController($"{AnimDir}/Bird_Flap.controller", "Bird_Flap", flapClip);

            GameObject flockRoot = new GameObject("FlockOfBirds");
            flockRoot.transform.position = Vector3.zero;

            // Nhom 1 (3 con): bay luon vong tren khu vuc cau BridgeRockBroken, ngoi nha & song
            GameObject orbitBridge = new GameObject("Orbit_BridgeValley");
            orbitBridge.transform.SetParent(flockRoot.transform, false);
            orbitBridge.transform.position = new Vector3(258f, waterY + 29f, 280f);

            // Nhom 2 (3 con): bay luon vong rong phia tren ho nuoc & thung lung
            GameObject orbitLake = new GameObject("Orbit_LakeSky");
            orbitLake.transform.SetParent(flockRoot.transform, false);
            orbitLake.transform.position = new Vector3(230f, waterY + 35f, 155f);

            // Tao 3 chu chim trong nhom cau/song (quay cung chieu kim dong ho -> +Y tang => huong bay la tiep tuyen)
            // Khi Orbit quay +Y (CCW nhin tu duoi / CW nhin tu tren xuong):
            // Diem tai (R, y, 0) di chuyen ve huong -Z (yaw = 180)
            SpawnBirdInOrbit(orbitBridge.transform, "Bird_1", 34f, 0f, 0f, 1.35f, true, bodyMesh, wingLMesh, wingRMesh, matBirdBody, matBirdWing, matBirdTip, matBirdBeak, flapCtrl, 1.00f);
            SpawnBirdInOrbit(orbitBridge.transform, "Bird_2", 40f, 2.8f, -14f, 1.25f, true, bodyMesh, wingLMesh, wingRMesh, matBirdBody, matBirdWing, matBirdTip, matBirdBeak, flapCtrl, 0.92f);
            SpawnBirdInOrbit(orbitBridge.transform, "Bird_3", 29f, -2.2f, -24f, 1.20f, true, bodyMesh, wingLMesh, wingRMesh, matBirdBody, matBirdWing, matBirdTip, matBirdBeak, flapCtrl, 1.08f);

            // Tao 3 chu chim trong nhom ho nuoc (quay nguoc chieu lai cho tu nhien)
            SpawnBirdInOrbit(orbitLake.transform, "Bird_4", 48f, 1.5f, 20f, 1.40f, false, bodyMesh, wingLMesh, wingRMesh, matBirdBody, matBirdWing, matBirdTip, matBirdBeak, flapCtrl, 0.96f);
            SpawnBirdInOrbit(orbitLake.transform, "Bird_5", 55f, 4.5f, 6f, 1.30f, false, bodyMesh, wingLMesh, wingRMesh, matBirdBody, matBirdWing, matBirdTip, matBirdBeak, flapCtrl, 1.05f);
            SpawnBirdInOrbit(orbitLake.transform, "Bird_6", 42f, -1.8f, -8f, 1.22f, false, bodyMesh, wingLMesh, wingRMesh, matBirdBody, matBirdWing, matBirdTip, matBirdBeak, flapCtrl, 0.89f);

            // Animation Clip bay luon vong tron + nhip len xuong nhe cho 2 nhom chim
            AnimationClip orbitBridgeClip = CreateFlockOrbitClip($"{AnimDir}/Flock_OrbitBridge.anim", 26f, true, waterY + 29f, 3.2f);
            AnimatorController orbitBridgeCtrl = CreateSingleStateController($"{AnimDir}/Flock_OrbitBridge.controller", "Flock_OrbitBridge", orbitBridgeClip);
            Animator animBridge = orbitBridge.AddComponent<Animator>();
            animBridge.runtimeAnimatorController = orbitBridgeCtrl;
            animBridge.applyRootMotion = false;

            AnimationClip orbitLakeClip = CreateFlockOrbitClip($"{AnimDir}/Flock_OrbitLake.anim", 32f, false, waterY + 35f, 3.8f);
            AnimatorController orbitLakeCtrl = CreateSingleStateController($"{AnimDir}/Flock_OrbitLake.controller", "Flock_OrbitLake", orbitLakeClip);
            Animator animLake = orbitLake.AddComponent<Animator>();
            animLake.runtimeAnimatorController = orbitLakeCtrl;
            animLake.applyRootMotion = false;
        }

        private static void SpawnBirdInOrbit(
            Transform orbitParent, string name, float radius, float heightOffset, float angleOffsetDeg,
            float scale, bool clockwiseTopDown,
            Mesh bodyMesh, Mesh wingLMesh, Mesh wingRMesh,
            Material matBody, Material matWing, Material matTip, Material matBeak,
            AnimatorController flapCtrl, float flapSpeed)
        {
            float rad = angleOffsetDeg * Mathf.Deg2Rad;
            Vector3 localPos = new Vector3(Mathf.Cos(rad) * radius, heightOffset, Mathf.Sin(rad) * radius);

            // Huong tiep tuyen theo chieu quay quanh truc Y
            // clockwiseTopDown (rotY tang 0 -> +360): tiep tuyen tai goc rad la (sin, 0, -cos)
            // nguoc lai (rotY giam 0 -> -360): tiep tuyen la (-sin, 0, cos)
            Vector3 tangent = clockwiseTopDown
                ? new Vector3(Mathf.Sin(rad), 0f, -Mathf.Cos(rad))
                : new Vector3(-Mathf.Sin(rad), 0f, Mathf.Cos(rad));

            float yaw = Mathf.Atan2(tangent.x, tangent.z) * Mathf.Rad2Deg;
            float bankRoll = clockwiseTopDown ? -14f : 14f; // Nghieng canh vao tam vong luon

            GameObject bird = new GameObject(name);
            bird.transform.SetParent(orbitParent, false);
            bird.transform.localPosition = localPos;
            bird.transform.localRotation = Quaternion.Euler(0f, yaw, bankRoll);
            bird.transform.localScale = Vector3.one * scale;

            // Than chim
            GameObject body = new GameObject("Body");
            body.transform.SetParent(bird.transform, false);
            body.AddComponent<MeshFilter>().sharedMesh = bodyMesh;
            body.AddComponent<MeshRenderer>().sharedMaterial = matBody;

            // Mo chim thon gon
            GameObject beak = CreateBox("Beak", body.transform, new Vector3(0f, 0.03f, 0.88f), new Vector3(0.10f, 0.07f, 0.24f), matBeak);
            Object.DestroyImmediate(beak.GetComponent<Collider>());

            // Duoi chim thon gon mau toi
            GameObject tail = CreateRotatedBox("Tail", body.transform, new Vector3(0f, 0.04f, -0.84f), new Vector3(0.36f, 0.04f, 0.42f), Quaternion.Euler(6f, 0f, 0f), matTip);
            Object.DestroyImmediate(tail.GetComponent<Collider>());

            // Canh trai (pivot tai vai)
            GameObject wingL = new GameObject("Wing_L");
            wingL.transform.SetParent(bird.transform, false);
            wingL.transform.localPosition = new Vector3(-0.16f, 0.06f, 0.05f);
            wingL.AddComponent<MeshFilter>().sharedMesh = wingLMesh;
            wingL.AddComponent<MeshRenderer>().sharedMaterial = matWing;

            // Canh phai (pivot tai vai)
            GameObject wingR = new GameObject("Wing_R");
            wingR.transform.SetParent(bird.transform, false);
            wingR.transform.localPosition = new Vector3(0.16f, 0.06f, 0.05f);
            wingR.AddComponent<MeshFilter>().sharedMesh = wingRMesh;
            wingR.AddComponent<MeshRenderer>().sharedMaterial = matWing;

            // Animator vo canh rieng tung con chim (toc do lech nhau nhe cho tu nhien)
            Animator anim = bird.AddComponent<Animator>();
            anim.runtimeAnimatorController = flapCtrl;
            anim.speed = flapSpeed;
            anim.applyRootMotion = false;
        }

        // ==================== PROCEDURAL BIRD MESHES (SAVED AS ASSETS) ====================

        private static Mesh CreateAndSaveBirdBodyMesh(string assetPath)
        {
            if (AssetDatabase.LoadAssetAtPath<Mesh>(assetPath) != null)
                AssetDatabase.DeleteAsset(assetPath);

            // Hinh thoi khi dong hoc (8 dinh: mui, duoi, tren, duoi, trai, phai)
            Mesh m = new Mesh { name = "Bird_BodyMesh" };
            Vector3[] v = new Vector3[]
            {
                new Vector3(0f, 0.05f, 0.82f),   // 0: nose/head
                new Vector3(0f, 0.24f, 0.10f),   // 1: top
                new Vector3(0f, -0.18f, 0.08f),  // 2: bottom
                new Vector3(-0.24f, 0.02f, 0.05f), // 3: left
                new Vector3(0.24f, 0.02f, 0.05f),  // 4: right
                new Vector3(0f, 0.04f, -0.78f),  // 5: tail base
            };

            int[] t = new int[]
            {
                // Front 4 faces
                0, 4, 1,
                0, 1, 3,
                0, 3, 2,
                0, 2, 4,
                // Back 4 faces
                5, 1, 4,
                5, 3, 1,
                5, 2, 3,
                5, 4, 2
            };

            m.vertices = v;
            m.triangles = t;
            m.RecalculateNormals();
            m.RecalculateBounds();
            AssetDatabase.CreateAsset(m, assetPath);
            return m;
        }

        private static Mesh CreateAndSaveBirdWingMesh(string assetPath, bool isLeft)
        {
            if (AssetDatabase.LoadAssetAtPath<Mesh>(assetPath) != null)
                AssetDatabase.DeleteAsset(assetPath);

            Mesh m = new Mesh { name = isLeft ? "Bird_WingLMesh" : "Bird_WingRMesh" };
            float s = isLeft ? -1f : 1f;

            // Canh chim co do day nhe, uon nhe ra sau kieu canh hai au / dai bang (dai ~1.55m moi ben)
            Vector3[] v = new Vector3[]
            {
                // Top surface (0..3)
                new Vector3(0f, 0.04f, 0.28f),           // 0: root front top
                new Vector3(0f, 0.04f, -0.32f),          // 1: root back top
                new Vector3(s * 0.85f, 0.12f, 0.12f),    // 2: mid front top
                new Vector3(s * 0.85f, 0.08f, -0.30f),   // 3: mid back top
                new Vector3(s * 1.62f, 0.02f, -0.22f),   // 4: wingtip

                // Bottom surface (5..8)
                new Vector3(0f, -0.04f, 0.28f),          // 5
                new Vector3(0f, -0.04f, -0.32f),         // 6
                new Vector3(s * 0.85f, 0.04f, 0.12f),    // 7
                new Vector3(s * 0.85f, 0.00f, -0.30f),   // 8
            };

            int[] t = isLeft ? new int[]
            {
                // Top
                0, 1, 3, 0, 3, 2,
                2, 3, 4,
                // Bottom
                5, 7, 8, 5, 8, 6,
                7, 4, 8,
                // Leading edge
                0, 2, 7, 0, 7, 5,
                2, 4, 7,
                // Trailing edge
                1, 6, 8, 1, 8, 3,
                3, 8, 4
            } : new int[]
            {
                // Top
                0, 3, 1, 0, 2, 3,
                2, 4, 3,
                // Bottom
                5, 8, 7, 5, 6, 8,
                7, 8, 4,
                // Leading edge
                0, 7, 2, 0, 5, 7,
                2, 7, 4,
                // Trailing edge
                1, 8, 6, 1, 3, 8,
                3, 4, 8
            };

            m.vertices = v;
            m.triangles = t;
            m.RecalculateNormals();
            m.RecalculateBounds();
            AssetDatabase.CreateAsset(m, assetPath);
            return m;
        }

        // ==================== ANIMATION CLIP & CONTROLLER BUILDERS ====================

        private static AnimationClip CreateSpinAnimationClip(string assetPath, string childPath, string propertyName, float startVal, float endVal, float duration)
        {
            if (AssetDatabase.LoadAssetAtPath<AnimationClip>(assetPath) != null)
                AssetDatabase.DeleteAsset(assetPath);

            AnimationClip clip = new AnimationClip { name = Path.GetFileNameWithoutExtension(assetPath) };
            AnimationCurve curve = AnimationCurve.Linear(0f, startVal, duration, endVal);
            clip.SetCurve(childPath, typeof(Transform), propertyName, curve);

            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            AssetDatabase.CreateAsset(clip, assetPath);
            return clip;
        }

        private static AnimationClip CreateBirdFlapClip(string assetPath, float duration)
        {
            if (AssetDatabase.LoadAssetAtPath<AnimationClip>(assetPath) != null)
                AssetDatabase.DeleteAsset(assetPath);

            AnimationClip clip = new AnimationClip { name = Path.GetFileNameWithoutExtension(assetPath) };

            // Canh trai (Wing_L): xoay quanh truc Z (+36 upstroke -> -32 downstroke -> +36)
            AnimationCurve leftZ = new AnimationCurve(
                new Keyframe(0f, 34f),
                new Keyframe(duration * 0.45f, -32f),
                new Keyframe(duration, 34f)
            );
            // Canh phai (Wing_R): doi xung nguoc dau voi canh trai
            AnimationCurve rightZ = new AnimationCurve(
                new Keyframe(0f, -34f),
                new Keyframe(duration * 0.45f, 32f),
                new Keyframe(duration, -34f)
            );
            // Than chim nhap nho nhe theo nhip dap canh
            AnimationCurve bodyY = new AnimationCurve(
                new Keyframe(0f, -0.08f),
                new Keyframe(duration * 0.45f, 0.12f),
                new Keyframe(duration, -0.08f)
            );

            clip.SetCurve("Wing_L", typeof(Transform), "localEulerAnglesRaw.z", leftZ);
            clip.SetCurve("Wing_R", typeof(Transform), "localEulerAnglesRaw.z", rightZ);
            clip.SetCurve("Body", typeof(Transform), "localPosition.y", bodyY);

            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            AssetDatabase.CreateAsset(clip, assetPath);
            return clip;
        }

        private static AnimationClip CreateFlockOrbitClip(string assetPath, float duration, bool clockwiseTopDown, float baseY, float bobAmp)
        {
            if (AssetDatabase.LoadAssetAtPath<AnimationClip>(assetPath) != null)
                AssetDatabase.DeleteAsset(assetPath);

            AnimationClip clip = new AnimationClip { name = Path.GetFileNameWithoutExtension(assetPath) };

            float endYaw = clockwiseTopDown ? 360f : -360f;
            AnimationCurve yawCurve = AnimationCurve.Linear(0f, 0f, duration, endYaw);
            clip.SetCurve("", typeof(Transform), "localEulerAnglesRaw.y", yawCurve);

            // Song do cao nhe khi luon tren bau troi
            AnimationCurve yCurve = new AnimationCurve(
                new Keyframe(0f, baseY),
                new Keyframe(duration * 0.25f, baseY + bobAmp),
                new Keyframe(duration * 0.50f, baseY),
                new Keyframe(duration * 0.75f, baseY - bobAmp),
                new Keyframe(duration, baseY)
            );
            clip.SetCurve("", typeof(Transform), "localPosition.y", yCurve);

            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            AssetDatabase.CreateAsset(clip, assetPath);
            return clip;
        }

        private static AnimatorController CreateSingleStateController(string controllerPath, string stateName, AnimationClip clip)
        {
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath) != null)
                AssetDatabase.DeleteAsset(controllerPath);

            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            AnimatorState state = ctrl.layers[0].stateMachine.AddState(stateName);
            state.motion = clip;
            ctrl.layers[0].stateMachine.defaultState = state;
            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }

        // ==================== HELPERS ====================

        private static Material LoadOrCreateURPMat(string preferredPath, string fallbackPath, Color color, float smoothness, float metallic)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(preferredPath);
            if (mat != null) return mat;
            return CreateSolidURPMat(fallbackPath, color, smoothness, metallic);
        }

        private static Material CreateSolidURPMat(string path, Color color, float smoothness, float metallic)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (mat == null)
            {
                mat = new Material(urpLit);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = urpLit;
            }
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static GameObject CreateBox(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
        {
            return CreateRotatedBox(name, parent, localPos, scale, Quaternion.identity, mat);
        }

        private static GameObject CreateRotatedBox(string name, Transform parent, Vector3 localPos, Vector3 scale, Quaternion rot, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = rot;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        private static GameObject CreateRotatedCylinder(string name, Transform parent, Vector3 localPos, Vector3 scale, Quaternion rot, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = rot;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        private static float SampleWorldHeight(Terrain terrain, float wx, float wz)
        {
            return terrain.SampleHeight(new Vector3(wx, 0f, wz)) + terrain.transform.position.y;
        }

        private static void EnsureFolder(string parent, string child)
        {
            string full = $"{parent}/{child}";
            if (!AssetDatabase.IsValidFolder(full))
                AssetDatabase.CreateFolder(parent, child);
        }

        // ==================== VERIFICATION SCREENSHOTS ====================

        private static void CaptureVerificationShots(Vector3 wheelPos, Vector3 bridgePos)
        {
            Directory.CreateDirectory(ArtifactDir);

            // 1. Can canh Guong nuoc + Cau da + Nha go
            Vector3 camWheel = new Vector3(244f, 34f, 267f);
            CaptureView("verify_basicscene_waterwheel.png", camWheel, Quaternion.LookRotation((wheelPos + new Vector3(4f, 2f, 4f)) - camWheel), 1280, 720);

            // 2. Goc nhin Dan chim bay tren bau troi thung lung + nha + cau + guong nuoc
            Vector3 camBirds = new Vector3(215f, 44f, 228f);
            CaptureView("verify_basicscene_birds.png", camBirds, Quaternion.LookRotation(new Vector3(268f, 42f, 285f) - camBirds), 1280, 720);

            // 3. Can canh 1 nhom chim dang luon tren cao
            Vector3 camBirdClose = new Vector3(276f, 54f, 264f);
            CaptureView("verify_basicscene_birds_closeup.png", camBirdClose, Quaternion.LookRotation(new Vector3(294f, 50f, 276f) - camBirdClose), 1280, 720);
        }

        private static void CaptureView(string fileName, Vector3 pos, Quaternion rot, int width, int height)
        {
            GameObject go = new GameObject("TempCaptureCam");
            Camera cam = go.AddComponent<Camera>();
            cam.transform.position = pos;
            cam.transform.rotation = rot;
            cam.fieldOfView = 60f;
            cam.farClipPlane = 1200f;
            cam.clearFlags = CameraClearFlags.Skybox;

            RenderTexture rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            cam.Render(); // Warmup URP lighting/shadows
            cam.Render();

            RenderTexture.active = rt;
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();

            File.WriteAllBytes(Path.Combine(ArtifactDir, fileName), tex.EncodeToPNG());

            cam.targetTexture = null;
            RenderTexture.active = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(go);
        }
    }
}
