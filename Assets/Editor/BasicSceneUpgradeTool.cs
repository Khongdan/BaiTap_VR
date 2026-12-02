using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.ProBuilder;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HUBT
{
    /// <summary>
    /// Nang cap BasicScene.unity:
    /// 1. Thay LakesideHouse bang ModernHouse 2 tang phong cach giong BT_VR (khung den + kinh trong suot + bon cay).
    /// 2. Cai dat vat ly that (Rigidbody trong luc + BoxCollider chan dia hinh/vat can) + Animation quay 4 banh xe + SimpleCarDrive cho o to.
    /// 3. Thiet lap 2 Camera tach biet: Main Camera (toan canh + FreeFlyCamera) va CarCamera (camera rieng lai o to, phim 1/2/C de doi).
    /// </summary>
    public static class BasicSceneUpgradeTool
    {
        private const string ScenePath = "Assets/Scenes/BasicScene.unity";
        private const string ModernMatDir = "Assets/Materials/BasicScene/ModernHouse";
        private const string AnimDir = "Assets/Animations/BasicScene";
        private const string ArtifactDir = @"C:\Users\KhongDan\.gemini\antigravity\brain\3f2f60a5-e517-4406-a760-808345ede584";

        [MenuItem("Tools/HUBT/BasicScene - Nang Cap Nha Modern + 2 Camera + Vat Ly O To")]
        public static void ApplyAllUpgrades()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            Terrain terrain = Object.FindFirstObjectByType<Terrain>();
            if (terrain == null)
            {
                Debug.LogError("[BasicSceneUpgradeTool] Khong tim thay Terrain trong BasicScene!");
                return;
            }

            // Bat collider cay tren Terrain qua SerializedObject de o to khong di xuyen qua cay
            TerrainCollider tCol = terrain.GetComponent<TerrainCollider>();
            if (tCol != null)
            {
                SerializedObject so = new SerializedObject(tCol);
                SerializedProperty treeColProp = so.FindProperty("m_EnableTreeColliders");
                if (treeColProp != null)
                {
                    treeColProp.boolValue = true;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            EnsureFolder("Assets/Materials", "BasicScene");
            EnsureFolder("Assets/Materials/BasicScene", "ModernHouse");
            EnsureFolder("Assets", "Animations");
            EnsureFolder("Assets/Animations", "BasicScene");

            // 1. Thay ngoi nha cu bang ModernHouse giong BT_VR tai vi tri ben canh cau
            GameObject bridgeObj = GameObject.Find("BridgeRockBroken");
            Vector3 bridgeCenter = bridgeObj != null ? GetCombinedBounds(bridgeObj).center : new Vector3(257f, 24f, 299f);

            Vector2 houseXZ = new Vector2(287.0f, 317.0f);
            Vector3 toBridge = new Vector3(bridgeCenter.x - houseXZ.x, 0f, bridgeCenter.z - houseXZ.y);
            float houseYaw = Mathf.Atan2(toBridge.x, toBridge.z) * Mathf.Rad2Deg;
            // Trong ModernHouse cua BT_VR, mat tien co cua chinh & tranh o huong -Z nen xoay +180 de mat tien quay ve phia cau & duong dat
            GameObject modernHouse = BuildModernHouseLikeBTVR(terrain, houseXZ, houseYaw + 180f);

            // 2. Bao dam cac cay cau co MeshCollider de o to co trong luc chay qua duoc va bi chan boi lan can cau
            EnsureBridgeColliders();

            // 3. Cai dat o to: Animation quay 4 banh + Rigidbody trong luc + BoxCollider chan vat can + SimpleCarDrive
            GameObject carObj = FindRacingCar();
            SimpleCarDrive carDrive = null;
            if (carObj != null)
            {
                carDrive = SetupCarPhysicsAndWheelAnimation(carObj, terrain);
            }
            else
            {
                Debug.LogWarning("[BasicSceneUpgradeTool] Khong tim thay chiec o to nao trong BasicScene!");
            }

            // 4. Thiet lap 2 Camera: Main Camera (toan canh) + CarCamera (camera rieng lai xe)
            Camera mainCam = SetupPanoramicMainCamera();
            Camera carCam = SetupCarCamera(mainCam, carObj, carDrive);

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            AssetDatabase.Refresh();

            Debug.Log($"[BasicSceneUpgradeTool] Hoan tat! ModernHouse={modernHouse.name}, Car={(carObj != null ? carObj.name : "null")}, MainCam={(mainCam != null ? mainCam.name : "null")}, CarCam={(carCam != null ? carCam.name : "null")}.");

            // 5. Chup 4 anh kiem tra thuc te
            CaptureVerificationShots(mainCam, carCam, modernHouse.transform.position, carObj != null ? carObj.transform.position : houseXZ);
        }

        // ==================== 1. MODERN HOUSE (PHONG CACH BT_VR) ====================

        private static GameObject BuildModernHouseLikeBTVR(Terrain terrain, Vector2 houseXZ, float yawDeg)
        {
            // Xoa ngoi nha cu (LakesideHouse hoac ModernHouse cu)
            GameObject oldRustic = GameObject.Find("LakesideHouse");
            if (oldRustic != null) Object.DestroyImmediate(oldRustic);
            GameObject oldModern = GameObject.Find("ModernHouse");
            if (oldModern != null) Object.DestroyImmediate(oldModern);

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            Material matFrame = SaveMat("Modern_FrameDark", urpLit, new Color(0.14f, 0.15f, 0.17f), 0.35f, 0.48f);
            Material matFloor = SaveMat("Modern_FloorWhite", urpLit, new Color(0.90f, 0.89f, 0.85f), 0.0f, 0.28f);
            Material matTerrace = SaveMat("Modern_Terrace", urpLit, new Color(0.84f, 0.82f, 0.78f), 0.0f, 0.22f);
            Material matPlinth = SaveMat("Modern_Foundation", urpLit, new Color(0.36f, 0.37f, 0.39f), 0.05f, 0.20f);
            Material matAC = SaveMat("Modern_ACUnit", urpLit, new Color(0.92f, 0.92f, 0.94f), 0.1f, 0.4f);
            Material matPlanter = SaveMat("Modern_PlanterWhite", urpLit, new Color(0.93f, 0.93f, 0.92f), 0.0f, 0.25f);
            Material matSoil = SaveMat("Modern_Soil", urpLit, new Color(0.24f, 0.17f, 0.11f), 0.0f, 0.10f);
            Material matTrunk = SaveMat("Modern_TreeTrunk", urpLit, new Color(0.36f, 0.22f, 0.12f), 0.0f, 0.15f);
            Material matLeaves = SaveMat("Modern_TreeLeaves", urpLit, new Color(0.34f, 0.66f, 0.20f), 0.0f, 0.20f);
            Material matWoodAccent = SaveMat("Modern_WoodAccent", urpLit, new Color(0.54f, 0.36f, 0.20f), 0.0f, 0.30f);

            // Kinh trong suot URP Lit giong BT_VR
            Material matGlass = SaveMat("Modern_Glass", urpLit, new Color(0.14f, 0.26f, 0.34f, 0.42f), 0.12f, 0.92f);
            matGlass.SetFloat("_Surface", 1f);
            matGlass.SetFloat("_Blend", 0f);
            matGlass.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            matGlass.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            matGlass.SetFloat("_ZWrite", 0f);
            matGlass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            matGlass.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(matGlass);

            // Khung tranh Venice tai su dung tu BT_VR neu co
            Texture2D paintingTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/BT_VR/tranh_venice.png");
            Material matArtFrame = SaveMat("Modern_ArtFrame", urpLit, new Color(0.10f, 0.09f, 0.09f), 0.2f, 0.55f);
            Material matArtMatte = SaveMat("Modern_ArtMatte", urpLit, new Color(0.95f, 0.95f, 0.95f), 0f, 0.2f);
            Material matArtImage = SaveMat("Modern_ArtImage", urpLit, Color.white, 0f, 0.3f, paintingTex);

            // Do cao dia hinh trong footprint nha de mong cam sau xuong dat, khong bao gio lo lung
            float maxFootY = SampleWorldHeight(terrain, houseXZ.x, houseXZ.y);
            float minFootY = maxFootY;
            for (int dx = -7; dx <= 7; dx += 3)
            {
                for (int dz = -6; dz <= 6; dz += 3)
                {
                    float sy = SampleWorldHeight(terrain, houseXZ.x + dx, houseXZ.y + dz);
                    if (sy > maxFootY) maxFootY = sy;
                    if (sy < minFootY) minFootY = sy;
                }
            }
            float baseY = maxFootY + 0.35f;

            GameObject house = new GameObject("ModernHouse");
            house.transform.position = new Vector3(houseXZ.x, baseY, houseXZ.y);
            house.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);

            // Ti le 1.25x so voi BT_VR cho hai hoa voi thung lung 500x500 va cay cau da
            float s = 1.25f;
            float floorW = 8.4f * s;   // 10.5m
            float floorD = 6.2f * s;   // 7.75m
            float floorH = 0.28f * s;
            float storyH = 2.75f * s;  // ~3.44m moi tang

            // 1. Mong be tong cam sau xuong dia hinh + san hien hien dai (Sidewalk_Base)
            float plinthH = (baseY - minFootY) + 3.5f;
            CreatePBCube("Foundation_Plinth", house.transform,
                new Vector3(0f, -plinthH * 0.5f, 0f),
                new Vector3(13.2f * s, plinthH, 10.0f * s), matPlinth);

            CreatePBCube("Terrace_Base", house.transform,
                new Vector3(0f, 0.12f, 0f),
                new Vector3(13.5f * s, 0.24f, 10.2f * s), matTerrace);

            // Bac thang be tong phia truoc (-Z huong ra duong dat & cau)
            for (int i = 0; i < 3; i++)
            {
                CreatePBCube($"Entrance_Step_{i + 1}", house.transform,
                    new Vector3(0f, 0.04f - i * 0.22f, -5.1f * s - 0.35f - i * 0.55f),
                    new Vector3(3.6f * s, 0.22f, 0.60f), matTerrace);
            }

            // 2. San tang 1, san tang 2 & mai bang 2 lop giong het BT_VR
            CreatePBCube("Floor_1", house.transform, new Vector3(0f, 0.38f, 0f), new Vector3(floorW, floorH, floorD), matFrame);
            CreatePBCube("Floor_1_Inner", house.transform, new Vector3(0f, 0.56f, 0f), new Vector3(floorW - 0.35f, 0.06f, floorD - 0.35f), matFloor);

            CreatePBCube("Floor_2", house.transform, new Vector3(0f, 0.38f + storyH, 0f), new Vector3(floorW + 0.3f, floorH, floorD + 0.5f), matFrame);
            CreatePBCube("Floor_2_Inner", house.transform, new Vector3(0f, 0.56f + storyH, 0f), new Vector3(floorW - 0.35f, 0.06f, floorD - 0.35f), matFloor);

            // Mai bang vuon ra hien dai + vien op go duoi mai
            CreatePBCube("Roof_Slab", house.transform, new Vector3(0f, 0.38f + storyH * 2f, 0f), new Vector3(floorW + 0.9f, 0.42f, floorD + 1.1f), matFrame);
            CreatePBCube("Roof_Inner", house.transform, new Vector3(0f, 0.62f + storyH * 2f, 0f), new Vector3(floorW - 0.6f, 0.08f, floorD - 0.6f), matFloor);
            CreatePBCube("Roof_WoodSoffit", house.transform, new Vector3(0f, 0.14f + storyH * 2f, -floorD * 0.5f - 0.25f), new Vector3(floorW + 0.6f, 0.08f, 0.65f), matWoodAccent);

            // 3. 8 cot thep den vuong vuc chiu luc giong BT_VR
            Vector2[] colPositions =
            {
                new(-floorW * 0.5f + 0.26f, -floorD * 0.5f + 0.26f),
                new( 0f,                    -floorD * 0.5f + 0.26f),
                new( floorW * 0.5f - 0.26f, -floorD * 0.5f + 0.26f),
                new(-floorW * 0.5f + 0.26f,  floorD * 0.5f - 0.26f),
                new( 0f,                     floorD * 0.5f - 0.26f),
                new( floorW * 0.5f - 0.26f,  floorD * 0.5f - 0.26f),
                new(-floorW * 0.5f + 0.26f,  0f),
                new( floorW * 0.5f - 0.26f,  0f)
            };
            for (int i = 0; i < colPositions.Length; i++)
            {
                float colH = (i == 1) ? storyH : storyH * 2f;
                float colY = (i == 1) ? (0.38f + storyH * 1.5f) : (0.38f + storyH);
                CreatePBCube($"Column_{i + 1}", house.transform, new Vector3(colPositions[i].x, colY, colPositions[i].y), new Vector3(0.38f, colH, 0.38f), matFrame);
            }

            // Vach op trang ben trong (tao chieu sau kien truc Modern Villa + chan va cham)
            CreatePBCube("Interior_BackWall", house.transform, new Vector3(0f, 0.38f + storyH, floorD * 0.5f - 0.45f), new Vector3(floorW * 0.55f, storyH * 2f - 0.3f, 0.28f), matFloor);
            CreatePBCube("Interior_WoodPanel", house.transform, new Vector3(floorW * 0.26f, 0.38f + storyH * 0.5f, 0f), new Vector3(0.22f, storyH - 0.2f, floorD * 0.6f), matWoodAccent);

            // 4. Khung cua kinh doi mat tien (-Z) & 4 mat vach kinh lon trong suot giong BT_VR
            CreatePBCube("DoorFrame_Left", house.transform, new Vector3(-1.30f, 1.95f, -floorD * 0.5f + 0.22f), new Vector3(0.16f, 2.95f, 0.20f), matFrame);
            CreatePBCube("DoorFrame_Right", house.transform, new Vector3(1.30f, 1.95f, -floorD * 0.5f + 0.22f), new Vector3(0.16f, 2.95f, 0.20f), matFrame);
            CreatePBCube("DoorFrame_Center", house.transform, new Vector3(0f, 1.95f, -floorD * 0.5f + 0.22f), new Vector3(0.10f, 2.95f, 0.16f), matFrame);

            CreatePBCube("Glass_Front", house.transform, new Vector3(0f, 0.38f + storyH, -floorD * 0.5f + 0.22f), new Vector3(floorW - 0.5f, storyH * 2f - 0.25f, 0.08f), matGlass);
            CreatePBCube("Glass_Back", house.transform, new Vector3(0f, 0.38f + storyH, floorD * 0.5f - 0.22f), new Vector3(floorW - 0.5f, storyH * 2f - 0.25f, 0.08f), matGlass);
            CreatePBCube("Glass_Left", house.transform, new Vector3(-floorW * 0.5f + 0.22f, 0.38f + storyH, 0f), new Vector3(0.08f, storyH * 2f - 0.25f, floorD - 0.5f), matGlass);
            CreatePBCube("Glass_Right", house.transform, new Vector3(floorW * 0.5f - 0.22f, 0.38f + storyH, 0f), new Vector3(0.08f, storyH * 2f - 0.25f, floorD - 0.5f), matGlass);

            // 5. Cuc dieu hoa tren mai giong BT_VR
            float roofTopY = 0.65f + storyH * 2f;
            CreatePBCube("Roof_AC_Unit", house.transform, new Vector3(1.9f, roofTopY + 0.28f, 1.7f), new Vector3(1.35f, 0.55f, 0.90f), matAC);

            // 6. Khung tranh trang tri hien dai phia mat tien giong BT_VR
            BuildPictureFrame(house.transform, new Vector3(-3.2f, 2.25f, -floorD * 0.5f - 0.04f), matArtFrame, matArtMatte, matArtImage);

            // 7. Hai chau cay hien dai 2 ben cua vao giong BT_VR
            BuildModernPlanterTree(house.transform, "Modern_PlanterTree_L", new Vector3(-6.1f, 0.24f, -4.1f), matPlanter, matSoil, matTrunk, matLeaves);
            BuildModernPlanterTree(house.transform, "Modern_PlanterTree_R", new Vector3(6.1f, 0.24f, -4.1f), matPlanter, matSoil, matTrunk, matLeaves);

            // 8. Den noi that am ap tang 1 & tang 2 (nhin qua vach kinh rat dep)
            AddWarmLight(house.transform, "InteriorLight_1F", new Vector3(0f, 2.8f, 0f), 14f, 16f);
            AddWarmLight(house.transform, "InteriorLight_2F", new Vector3(0f, 2.8f + storyH, 0f), 14f, 16f);

            return house;
        }

        private static void BuildPictureFrame(Transform parent, Vector3 localPos, Material matFrame, Material matMatte, Material matImg)
        {
            GameObject root = new GameObject("Modern_PictureFrame");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;
            float w = 1.9f, h = 1.35f, b = 0.12f, d = 0.14f;
            CreatePBCube("Frame_Top", root.transform, new Vector3(0f, (h - b) * 0.5f, 0f), new Vector3(w, b, d), matFrame);
            CreatePBCube("Frame_Bottom", root.transform, new Vector3(0f, -(h - b) * 0.5f, 0f), new Vector3(w, b, d), matFrame);
            CreatePBCube("Frame_Left", root.transform, new Vector3(-(w - b) * 0.5f, 0f, 0f), new Vector3(b, h, d), matFrame);
            CreatePBCube("Frame_Right", root.transform, new Vector3((w - b) * 0.5f, 0f, 0f), new Vector3(b, h, d), matFrame);
            CreatePBCube("Matte", root.transform, new Vector3(0f, 0f, 0.01f), new Vector3(w - b * 2f, h - b * 2f, 0.05f), matMatte);
            CreatePBCube("Artwork", root.transform, new Vector3(0f, 0f, -0.02f), new Vector3(w - b * 2.6f, h - b * 2.6f, 0.03f), matImg);
        }

        private static void BuildModernPlanterTree(Transform parent, string name, Vector3 localPos, Material matBox, Material matSoil, Material matTrunk, Material matLeaves)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;

            CreatePBCube("PlanterBox", root.transform, new Vector3(0f, 0.35f, 0f), new Vector3(1.5f, 0.70f, 1.5f), matBox);
            CreatePBCube("Soil", root.transform, new Vector3(0f, 0.68f, 0f), new Vector3(1.3f, 0.10f, 1.3f), matSoil);

            GameObject trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trunk.name = "Trunk";
            trunk.transform.SetParent(root.transform, false);
            trunk.transform.localPosition = new Vector3(0f, 1.55f, 0f);
            trunk.transform.localScale = new Vector3(0.24f, 0.95f, 0.24f);
            trunk.GetComponent<MeshRenderer>().sharedMaterial = matTrunk;

            GameObject crown1 = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            crown1.name = "Foliage_Main";
            crown1.transform.SetParent(root.transform, false);
            crown1.transform.localPosition = new Vector3(0f, 2.75f, 0f);
            crown1.transform.localScale = new Vector3(1.9f, 1.7f, 1.9f);
            crown1.GetComponent<MeshRenderer>().sharedMaterial = matLeaves;

            GameObject crown2 = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            crown2.name = "Foliage_Top";
            crown2.transform.SetParent(root.transform, false);
            crown2.transform.localPosition = new Vector3(0.25f, 3.55f, -0.15f);
            crown2.transform.localScale = new Vector3(1.25f, 1.15f, 1.25f);
            crown2.GetComponent<MeshRenderer>().sharedMaterial = matLeaves;
        }

        private static void AddWarmLight(Transform parent, string name, Vector3 localPos, float intensity, float range)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            Light l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1.0f, 0.88f, 0.68f);
            l.intensity = intensity;
            l.range = range;
        }

        private static GameObject CreatePBCube(string name, Transform parent, Vector3 localPos, Vector3 size, Material mat)
        {
            ProBuilderMesh pb = ShapeGenerator.GenerateCube(PivotLocation.Center, size);
            pb.gameObject.name = name;
            pb.transform.SetParent(parent, false);
            pb.transform.localPosition = localPos;
            pb.GetComponent<MeshRenderer>().sharedMaterial = mat;
            pb.ToMesh();
            pb.Refresh();
            pb.gameObject.AddComponent<BoxCollider>();
            return pb.gameObject;
        }

        // ==================== 2. BRIDGE COLLIDERS ====================

        private static void EnsureBridgeColliders()
        {
            foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
            {
                if (go.transform.parent != null) continue;
                if (!go.name.ToLower().Contains("bridge")) continue;

                foreach (MeshFilter mf in go.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (mf.sharedMesh == null) continue;
                    if (mf.GetComponent<Collider>() == null)
                    {
                        MeshCollider mc = mf.gameObject.AddComponent<MeshCollider>();
                        mc.sharedMesh = mf.sharedMesh;
                    }
                }
            }
        }

        // ==================== 3. CAR PHYSICS + WHEEL ANIMATION ====================

        private static SimpleCarDrive SetupCarPhysicsAndWheelAnimation(GameObject car, Terrain terrain)
        {
            // Nang cap vat lieu Standard sang URP neu con sot material hong
            UpgradeStandardMaterialsToURP(car);

            // 1. Tao Animation Clip quay 4 banh + Animator Controller co tham so WheelSpeed
            List<string> wheelPaths = FindWheelMeshPaths(car.transform);
            if (wheelPaths.Count > 0)
            {
                string clipPath = $"{AnimDir}/Car_WheelsSpin.anim";
                string ctrlPath = $"{AnimDir}/Car_Wheels.controller";

                if (AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath) != null)
                    AssetDatabase.DeleteAsset(clipPath);

                AnimationClip clip = new AnimationClip { name = "Car_WheelsSpin" };
                foreach (string path in wheelPaths)
                {
                    AnimationCurve curveX = AnimationCurve.Linear(0f, 0f, 1.0f, 360f);
                    clip.SetCurve(path, typeof(Transform), "localEulerAnglesRaw.x", curveX);
                }
                var settings = AnimationUtility.GetAnimationClipSettings(clip);
                settings.loopTime = true;
                AnimationUtility.SetAnimationClipSettings(clip, settings);
                AssetDatabase.CreateAsset(clip, clipPath);

                if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath) != null)
                    AssetDatabase.DeleteAsset(ctrlPath);

                AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
                ctrl.AddParameter("WheelSpeed", AnimatorControllerParameterType.Float);
                AnimatorState state = ctrl.layers[0].stateMachine.AddState("WheelsSpin");
                state.motion = clip;
                state.speed = 1f;
                state.speedParameterActive = true;
                state.speedParameter = "WheelSpeed";
                ctrl.layers[0].stateMachine.defaultState = state;
                EditorUtility.SetDirty(ctrl);

                Animator anim = car.GetComponent<Animator>();
                if (anim == null) anim = car.AddComponent<Animator>();
                anim.runtimeAnimatorController = ctrl;
                anim.applyRootMotion = false;
            }

            // 2. Dat xe dung tren mat dat (cao hon mat Terrain 0.15m de trong luc ha nhe xuong mat duong)
            float groundY = SampleWorldHeight(terrain, car.transform.position.x, car.transform.position.z);
            if (car.transform.position.y < groundY + 0.05f)
            {
                Vector3 p = car.transform.position;
                p.y = groundY + 0.12f;
                car.transform.position = p;
            }

            // 3. Tao PhysicsMaterial ma sat thap de xe luot muot tren Terrain nhung van va cham chan cung voi vach nui & nha
            string pmPath = "Assets/Materials/BasicScene/Car_LowFriction.physicMaterial";
            PhysicsMaterial pm = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(pmPath);
            if (pm == null)
            {
                pm = new PhysicsMaterial("Car_LowFriction");
                AssetDatabase.CreateAsset(pm, pmPath);
            }
            pm.dynamicFriction = 0.04f;
            pm.staticFriction = 0.04f;
            pm.bounciness = 0.0f;
            pm.frictionCombine = PhysicsMaterialCombine.Minimum;
            pm.bounceCombine = PhysicsMaterialCombine.Minimum;
            EditorUtility.SetDirty(pm);

            // 4. Gan BoxCollider khop dung than xe (bo qua WheelCollider neu co)
            BoxCollider box = car.GetComponent<BoxCollider>();
            if (box == null) box = car.AddComponent<BoxCollider>();
            // Tinh kich thuoc local cua xe
            Bounds localBounds = ComputeLocalMeshBounds(car.transform);
            box.center = new Vector3(localBounds.center.x, localBounds.center.y, localBounds.center.z);
            box.size = new Vector3(
                Mathf.Max(1.6f, localBounds.size.x * 0.92f),
                Mathf.Max(1.0f, localBounds.size.y * 0.96f),
                Mathf.Max(3.6f, localBounds.size.z * 0.94f));
            box.sharedMaterial = pm;

            // 5. Gan Rigidbody co TRONG LUC THAT & va cham lien tuc (ContinuousDynamic)
            Rigidbody rb = car.GetComponent<Rigidbody>();
            if (rb == null) rb = car.AddComponent<Rigidbody>();
            rb.mass = 1200f;
            rb.useGravity = true;
            rb.isKinematic = false;
            rb.linearDamping = 0.25f;
            rb.angularDamping = 5f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;

            // 6. Gan SimpleCarDrive
            SimpleCarDrive drive = car.GetComponent<SimpleCarDrive>();
            if (drive == null) drive = car.AddComponent<SimpleCarDrive>();
            drive.controlEnabled = false; // Mac dinh bat dau o Main Camera toan canh, bam 2 hoac C de lai xe

            return drive;
        }

        // ==================== 4. DUAL CAMERA SETUP ====================

        private static Camera SetupPanoramicMainCamera()
        {
            GameObject mainCamObj = GameObject.Find("Main Camera");
            if (mainCamObj == null)
            {
                mainCamObj = new GameObject("Main Camera");
                mainCamObj.tag = "MainCamera";
            }

            Camera cam = mainCamObj.GetComponent<Camera>();
            if (cam == null) cam = mainCamObj.AddComponent<Camera>();
            cam.enabled = true;
            cam.fieldOfView = 55f;
            cam.farClipPlane = 1200f;

            // Goc nhin toan canh tuyet dep bao quat ho nuoc, dong song uon luon, 2 cay cau, guong nuoc, ModernHouse, o to & nui non
            Vector3 panPos = new Vector3(172f, 96f, 52f);
            Vector3 panTarget = new Vector3(256f, 26f, 245f);
            mainCamObj.transform.position = panPos;
            mainCamObj.transform.rotation = Quaternion.LookRotation(panTarget - panPos);

            AudioListener al = mainCamObj.GetComponent<AudioListener>();
            if (al == null) al = mainCamObj.AddComponent<AudioListener>();
            al.enabled = true;

            if (mainCamObj.GetComponent<UniversalAdditionalCameraData>() == null)
                mainCamObj.AddComponent<UniversalAdditionalCameraData>();

            // Giu nguyen FreeFlyCamera tren Main Camera & cap nhat muc nuoc 21.1f
            FreeFlyCamera freeFly = mainCamObj.GetComponent<FreeFlyCamera>();
            if (freeFly != null)
            {
                freeFly.enabled = true;
                freeFly.waterLevel = 21.1f;
            }

            return cam;
        }

        private static Camera SetupCarCamera(Camera overviewCam, GameObject carObj, SimpleCarDrive carDrive)
        {
            GameObject old = GameObject.Find("CarCamera");
            if (old != null) Object.DestroyImmediate(old);

            GameObject camObj = new GameObject("CarCamera");
            Camera cam = camObj.AddComponent<Camera>();
            cam.fieldOfView = 60f;
            cam.farClipPlane = 1000f;
            cam.enabled = false; // Mac dinh bat dau o Main Camera (toan canh), bam [2] hoac [C] de chuyen sang CarCamera

            AudioListener al = camObj.AddComponent<AudioListener>();
            al.enabled = false;

            camObj.AddComponent<UniversalAdditionalCameraData>();

            CarFollowCamera follow = camObj.AddComponent<CarFollowCamera>();
            follow.overviewCamera = overviewCam;
            follow.carCamera = cam;
            follow.carTarget = carObj != null ? carObj.transform : null;
            follow.carDrive = carDrive;
            follow.startInCarCamera = false;
            follow.followOffset = new Vector3(0f, 3.8f, -8.5f);
            follow.lookAheadHeight = 1.6f;

            if (carObj != null)
            {
                camObj.transform.position = carObj.transform.TransformPoint(follow.followOffset);
                camObj.transform.LookAt(carObj.transform.position + Vector3.up * follow.lookAheadHeight);
            }

            return cam;
        }

        // ==================== HELPERS ====================

        private static GameObject FindRacingCar()
        {
            foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
            {
                if (go.transform.parent != null) continue;
                string n = go.name.ToLower();
                if (n.Contains("car") || n.Contains("oto") || n.Contains("racing"))
                    return go;
            }
            return null;
        }

        private static List<string> FindWheelMeshPaths(Transform root)
        {
            List<string> paths = new List<string>();
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t == root) continue;
                string lower = t.name.ToLower();
                if (!lower.Contains("wheel") && !lower.Contains("banh")) continue;
                if (t.GetComponent<MeshRenderer>() == null) continue;

                string path = t.name;
                Transform cur = t.parent;
                while (cur != null && cur != root)
                {
                    path = cur.name + "/" + path;
                    cur = cur.parent;
                }
                paths.Add(path);
            }
            return paths;
        }

        private static Bounds ComputeLocalMeshBounds(Transform root)
        {
            Bounds b = new Bounds(Vector3.zero, Vector3.zero);
            bool first = true;
            Matrix4x4 invRoot = root.worldToLocalMatrix;

            foreach (MeshFilter mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                Matrix4x4 toRoot = invRoot * mf.transform.localToWorldMatrix;
                Bounds mb = mf.sharedMesh.bounds;
                Vector3 min = mb.min;
                Vector3 max = mb.max;
                for (int ix = 0; ix <= 1; ix++)
                for (int iy = 0; iy <= 1; iy++)
                for (int iz = 0; iz <= 1; iz++)
                {
                    Vector3 corner = new Vector3(ix == 0 ? min.x : max.x, iy == 0 ? min.y : max.y, iz == 0 ? min.z : max.z);
                    Vector3 p = toRoot.MultiplyPoint3x4(corner);
                    if (first) { b = new Bounds(p, Vector3.zero); first = false; }
                    else b.Encapsulate(p);
                }
            }
            return b;
        }

        private static void UpgradeStandardMaterialsToURP(GameObject go)
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null) return;
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
            {
                foreach (Material m in r.sharedMaterials)
                {
                    if (m == null || m.shader == null || m.shader.name != "Standard") continue;
                    Texture tex = m.HasProperty("_MainTex") ? m.GetTexture("_MainTex") : null;
                    Color col = m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white;
                    float gloss = m.HasProperty("_Glossiness") ? m.GetFloat("_Glossiness") : 0.4f;
                    bool em = m.IsKeywordEnabled("_EMISSION");
                    Color emCol = m.HasProperty("_EmissionColor") ? m.GetColor("_EmissionColor") : Color.black;

                    m.shader = urpLit;
                    if (tex != null) m.SetTexture("_BaseMap", tex);
                    m.SetColor("_BaseColor", col);
                    m.SetFloat("_Smoothness", gloss);
                    if (em) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emCol); }
                    EditorUtility.SetDirty(m);
                }
            }
        }

        private static Material SaveMat(string name, Shader shader, Color color, float metallic, float smoothness, Texture mainTex = null)
        {
            string path = $"{ModernMatDir}/{name}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
            else mat.shader = shader;

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mainTex != null && mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", mainTex);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Bounds GetCombinedBounds(GameObject go)
        {
            Bounds b = new Bounds(go.transform.position, Vector3.zero);
            bool first = true;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                if (first) { b = r.bounds; first = false; }
                else b.Encapsulate(r.bounds);
            }
            return b;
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

        private static void CaptureVerificationShots(Camera mainCam, Camera carCam, Vector3 housePos, Vector3 carPos)
        {
            Directory.CreateDirectory(ArtifactDir);

            // 1. Goc nhin toan canh tu vi tri Main Camera
            if (mainCam != null)
            {
                CaptureView("verify_upgrade_maincam.png", mainCam.transform.position, mainCam.transform.rotation, mainCam.fieldOfView, 1280, 720);
            }

            // 2. Goc nhin lai xe tu vi tri CarCamera
            if (carCam != null)
            {
                CaptureView("verify_upgrade_carcam.png", carCam.transform.position, carCam.transform.rotation, carCam.fieldOfView, 1280, 720);
            }

            // 3. Can canh ModernHouse + O to + Cau + Guong nuoc
            Vector3 camHouse = new Vector3(250f, 39f, 278f);
            CaptureView("verify_upgrade_modernhouse.png", camHouse, Quaternion.LookRotation((housePos + Vector3.up * 3.5f) - camHouse), 58f, 1280, 720);
        }

        private static void CaptureView(string fileName, Vector3 pos, Quaternion rot, float fov, int width, int height)
        {
            GameObject go = new GameObject("TempCaptureCam");
            Camera cam = go.AddComponent<Camera>();
            cam.transform.position = pos;
            cam.transform.rotation = rot;
            cam.fieldOfView = fov;
            cam.farClipPlane = 1200f;
            cam.clearFlags = CameraClearFlags.Skybox;

            RenderTexture rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            cam.Render();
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
