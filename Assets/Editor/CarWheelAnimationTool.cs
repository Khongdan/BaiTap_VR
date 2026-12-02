using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HUBT
{
    /// <summary>
    /// Cong cu 1-click trong Unity Editor:
    /// Chon chiec o to trong Hierarchy -> Tools > HUBT > Gan Animation Banh Xe & Code Lai Xe.
    /// Tu dong tao Car_WheelsSpin.anim + Car_Wheels.controller (co tham so WheelSpeed),
    /// gan Animator + SimpleCarDrive, va nang cap vat lieu Standard sang URP Lit neu xe bi mau hong.
    /// </summary>
    public static class CarWheelAnimationTool
    {
        private const string AnimDir = "Assets/Animations/BasicScene";
        private const string ClipPath = AnimDir + "/Car_WheelsSpin.anim";
        private const string ControllerPath = AnimDir + "/Car_Wheels.controller";

        [MenuItem("Tools/HUBT/Gan Animation Banh Xe & Code Lai Xe cho O To Dang Chon")]
        public static void SetupSelectedCar()
        {
            GameObject car = Selection.activeGameObject;
            if (car == null)
            {
                // Tu dong tim neu nguoi dung quen chon
                car = FindCarInScene();
                if (car == null)
                {
                    EditorUtility.DisplayDialog(
                        "Chua chon O To",
                        "Hay bam chon chiec o to (vi du: Free Racing Car) trong cua so Hierarchy truoc, sau do chay lai menu nay!",
                        "OK");
                    return;
                }
            }

            // Tim tat ca cac mesh banh xe (bo qua WheelCollider de tranh trung ten)
            List<string> wheelPaths = FindWheelMeshPaths(car.transform);
            if (wheelPaths.Count == 0)
            {
                EditorUtility.DisplayDialog(
                    "Khong tim thay banh xe",
                    $"Khong tim thay doi tuong con nao chua chu 'Wheel' (co MeshRenderer) ben trong '{car.name}'.\nHay kiem tra lai ban da chon dung Object goc cua o to chua.",
                    "OK");
                return;
            }

            EnsureFolder("Assets", "Animations");
            EnsureFolder("Assets/Animations", "BasicScene");

            // 1. Tao Animation Clip quay deu 4 banh xe (0 -> 360 do quanh truc X, Linear, Loop Time = true)
            if (AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipPath) != null)
                AssetDatabase.DeleteAsset(ClipPath);

            AnimationClip clip = new AnimationClip { name = "Car_WheelsSpin" };
            foreach (string path in wheelPaths)
            {
                AnimationCurve curveX = AnimationCurve.Linear(0f, 0f, 1.0f, 360f);
                clip.SetCurve(path, typeof(Transform), "localEulerAnglesRaw.x", curveX);
            }

            var clipSettings = AnimationUtility.GetAnimationClipSettings(clip);
            clipSettings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, clipSettings);
            AssetDatabase.CreateAsset(clip, ClipPath);

            // 2. Tao Animator Controller co Float Parameter "WheelSpeed" noi lam Speed Multiplier
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath) != null)
                AssetDatabase.DeleteAsset(ControllerPath);

            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            ctrl.AddParameter("WheelSpeed", AnimatorControllerParameterType.Float);

            AnimatorState state = ctrl.layers[0].stateMachine.AddState("WheelsSpin");
            state.motion = clip;
            state.speed = 1f;
            state.speedParameterActive = true;
            state.speedParameter = "WheelSpeed";
            ctrl.layers[0].stateMachine.defaultState = state;
            EditorUtility.SetDirty(ctrl);

            // 3. Gan Animator & SimpleCarDrive vao chiec o to
            Undo.RecordObject(car, "Setup Car Wheel Animation & Drive");
            Animator anim = car.GetComponent<Animator>();
            if (anim == null) anim = Undo.AddComponent<Animator>(car);
            anim.runtimeAnimatorController = ctrl;
            anim.applyRootMotion = false;

            SimpleCarDrive drive = car.GetComponent<SimpleCarDrive>();
            if (drive == null) drive = Undo.AddComponent<SimpleCarDrive>(car);

            // 4. Tu dong nang cap vat lieu Built-in Standard sang URP Lit neu o to bi hong
            int upgradedMats = UpgradeCarMaterialsToURP(car);

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(car.scene);

            string msg = $"Da cai dat thanh cong cho '{car.name}'!\n\n" +
                         $"- Tim thay {wheelPaths.Count} banh xe:\n  • " + string.Join("\n  • ", wheelPaths) + "\n\n" +
                         $"- Da tao Animation: {ClipPath}\n" +
                         $"- Da tao Controller: {ControllerPath} (dong bo WheelSpeed)\n" +
                         $"- Da gan component Animator + SimpleCarDrive\n" +
                         (upgradedMats > 0 ? $"- Da tu dong nang cap {upgradedMats} material sang URP (het loi mau hong)\n" : "") +
                         "\nBam Ctrl+S de luu scene va nhan Play (WASD / Mui ten de lai xe, phim C de doi Camera)!";

            Debug.Log("[CarWheelAnimationTool] " + msg);
            EditorUtility.DisplayDialog("Hoan tat cai dat O To", msg, "OK");
        }

        private static List<string> FindWheelMeshPaths(Transform root)
        {
            List<string> paths = new List<string>();
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t == root) continue;
                string lower = t.name.ToLower();
                if (!lower.Contains("wheel") && !lower.Contains("banh")) continue;

                // Bo qua folder gom nhom "Wheels" va bo qua cac object chi chua WheelCollider khong co MeshRenderer
                if (t.GetComponent<MeshRenderer>() == null) continue;

                paths.Add(GetRelativePath(root, t));
            }
            return paths;
        }

        private static string GetRelativePath(Transform root, Transform target)
        {
            string path = target.name;
            Transform cur = target.parent;
            while (cur != null && cur != root)
            {
                path = cur.name + "/" + path;
                cur = cur.parent;
            }
            return path;
        }

        private static GameObject FindCarInScene()
        {
            foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
            {
                if (go.transform.parent != null) continue;
                string n = go.name.ToLower();
                if (n.Contains("car") || n.Contains("oto") || n.Contains("vehicle"))
                    return go;
            }
            return null;
        }

        private static int UpgradeCarMaterialsToURP(GameObject car)
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null) return 0;

            HashSet<Material> mats = new HashSet<Material>();
            foreach (var r in car.GetComponentsInChildren<Renderer>(true))
            {
                foreach (var m in r.sharedMaterials)
                {
                    if (m != null) mats.Add(m);
                }
            }

            int count = 0;
            foreach (Material m in mats)
            {
                if (m.shader != null && m.shader.name == "Standard")
                {
                    Texture mainTex = m.HasProperty("_MainTex") ? m.GetTexture("_MainTex") : null;
                    Color mainColor = m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white;
                    float gloss = m.HasProperty("_Glossiness") ? m.GetFloat("_Glossiness") : 0.4f;
                    float metallic = m.HasProperty("_Metallic") ? m.GetFloat("_Metallic") : 0.1f;
                    bool hasEmission = m.IsKeywordEnabled("_EMISSION");
                    Color emissionColor = m.HasProperty("_EmissionColor") ? m.GetColor("_EmissionColor") : Color.black;
                    Texture emissionMap = m.HasProperty("_EmissionMap") ? m.GetTexture("_EmissionMap") : null;

                    m.shader = urpLit;
                    if (mainTex != null) m.SetTexture("_BaseMap", mainTex);
                    m.SetColor("_BaseColor", mainColor);
                    m.SetFloat("_Smoothness", gloss);
                    m.SetFloat("_Metallic", metallic);
                    if (hasEmission)
                    {
                        m.EnableKeyword("_EMISSION");
                        m.SetColor("_EmissionColor", emissionColor);
                        if (emissionMap != null) m.SetTexture("_EmissionMap", emissionMap);
                    }
                    EditorUtility.SetDirty(m);
                    count++;
                }
            }
            return count;
        }

        private static void EnsureFolder(string parent, string child)
        {
            string full = $"{parent}/{child}";
            if (!AssetDatabase.IsValidFolder(full))
                AssetDatabase.CreateFolder(parent, child);
        }
    }
}
