using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HUBT
{
    /// <summary>
    /// To duong dat (Layer_Dirt) chay quanh ho nuoc quay lai cau BridgeRockBroken
    /// va dung ngoi nha go mai ngoi (LakesideHouse) ngay ben canh cau trong BasicScene.unity.
    /// </summary>
    public static class BasicSceneRoadAndHouseTool
    {
        private const string ScenePath = "Assets/Scenes/BasicScene.unity";
        private const string HouseAssetDir = "Assets/Materials/BasicScene/House";
        private const string ArtifactDir = @"C:\Users\KhongDan\.gemini\antigravity\brain\3f2f60a5-e517-4406-a760-808345ede584";

        [MenuItem("Tools/HUBT/BasicScene - To Duong Dat Quanh Ho & Tao Nha Ben Cau")]
        public static void ApplyRoadAndHouse()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            Terrain terrain = Object.FindFirstObjectByType<Terrain>();
            GameObject waterObj = GameObject.Find("Water_RiverAndLake");
            GameObject bridgeObj = GameObject.Find("BridgeRockBroken");

            if (terrain == null || terrain.terrainData == null)
            {
                Debug.LogError("[BasicSceneRoadAndHouseTool] Khong tim thay Terrain trong BasicScene!");
                return;
            }

            float waterY = waterObj != null ? waterObj.transform.position.y : 21.1f;
            Vector3 bridgeCenter = bridgeObj != null ? bridgeObj.transform.position : new Vector3(251.69f, 18.41f, 301.45f);
            if (bridgeObj != null)
            {
                Bounds b = GetCombinedBounds(bridgeObj);
                bridgeCenter = b.center;
            }

            EnsureFolder("Assets/Materials", "BasicScene");
            EnsureFolder("Assets/Materials/BasicScene", "House");

            // 1. Vi tri dat ngoi nha ngay bai co bang phang ben bo Dong-Bac sat cau BridgeRockBroken
            Vector2 houseXZ = new Vector2(283f, 313f);
            float houseGroundY = SampleWorldHeight(terrain, houseXZ.x, houseXZ.y);

            // Huong mat truoc ngoi nha quay ve phia cay cau & con duong dat
            Vector3 toBridge = new Vector3(bridgeCenter.x - houseXZ.x, 0f, bridgeCenter.z - houseXZ.y);
            float houseYaw = Mathf.Atan2(toBridge.x, toBridge.z) * Mathf.Rad2Deg;

            // 2. To Terrain duong dat (Layer_Dirt) di tu dau cau bo Tay -> quanh toan bo ho nuoc -> bo Dong -> ve lai dau cau & san nha
            PaintDirtRoadAroundLake(terrain, waterY, houseXZ);

            // 3. Dung ngoi nha go mai ngoi (LakesideHouse) tai vi tri ben canh cau
            BuildLakesideHouse(terrain, houseXZ, houseGroundY, houseYaw);

            // 4. Loai bo cay (neu co) moc trung ben trong footprint ngoi nha
            ClearTreesInRadius(terrain, houseXZ, 11f);

            EditorUtility.SetDirty(terrain.terrainData);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            AssetDatabase.Refresh();

            Debug.Log($"[BasicSceneRoadAndHouseTool] Hoan tat! Da to duong dat quanh ho quay lai cau va tao LakesideHouse tai ({houseXZ.x:F1}, {houseGroundY:F1}, {houseXZ.y:F1}), yaw={houseYaw:F1}.");

            // 5. Chup anh kiem tra (toan canh tu tren cao, goc cau + nha, can canh nha, va Game View Main Camera)
            CaptureVerificationShots(terrain, bridgeCenter, new Vector3(houseXZ.x, houseGroundY, houseXZ.y));
        }

        // ==================== 1. PAINT DIRT ROAD AROUND LAKE ====================

        private static void PaintDirtRoadAroundLake(Terrain terrain, float waterY, Vector2 houseXZ)
        {
            TerrainData td = terrain.terrainData;
            int layerCount = td.alphamapLayers;
            int dirtLayer = FindDirtLayerIndex(td);
            if (dirtLayer < 0 || layerCount < 2)
            {
                Debug.LogError("[BasicSceneRoadAndHouseTool] Khong tim thay Layer_Dirt tren Terrain!");
                return;
            }

            // Cac diem moc (Waypoints) tao thanh 1 vong duong dat khep kin:
            // Bat dau tu dau Tay-Nam cua cau -> doc bo Tay song -> vong quanh bo Tay/Nam/Dong ho nuoc -> doc bo Dong song -> san nha -> ve dau Dong-Bac cua cau
            Vector2[] rawWaypoints = new Vector2[]
            {
                new Vector2(237f, 286f), // Dau cau bo Tay-Nam (sat BridgeRockBroken)
                new Vector2(226f, 272f),
                new Vector2(220f, 246f),
                new Vector2(218f, 214f),
                new Vector2(204f, 182f),
                new Vector2(182f, 152f), // Bo Tay-Bac ho nuoc
                new Vector2(162f, 124f), // Bo Tay ho nuoc
                new Vector2(154f, 92f),
                new Vector2(164f, 58f),  // Bo Tay-Nam ho nuoc
                new Vector2(190f, 32f),  // Vong qua bo Nam ho nuoc
                new Vector2(226f, 24f),
                new Vector2(262f, 34f),  // Bo Dong-Nam ho nuoc
                new Vector2(288f, 58f),
                new Vector2(304f, 92f),  // Bo Dong ho nuoc
                new Vector2(298f, 126f),
                new Vector2(288f, 156f), // Cua song bo Dong
                new Vector2(308f, 186f),
                new Vector2(326f, 218f),
                new Vector2(330f, 252f),
                new Vector2(314f, 284f),
                new Vector2(292f, 298f), // Luon sat truoc cua ngoi nha ben cau
                new Vector2(276f, 303f),
                new Vector2(263f, 304f)  // Ve lai dau cau bo Dong-Bac (sat BridgeRockBroken)
            };

            // Lay mau day theo duong cong Catmull-Rom muot ma
            List<Vector2> roadSamples = SampleCatmullRom(rawWaypoints, 24);

            // Nhanh duong dat ngan noi tu con duong chinh vao thang hien truoc nha (houseXZ)
            Vector2 houseFront = houseXZ + new Vector2(-8.5f, -7.0f);
            Vector2[] drivewayWaypoints = new Vector2[]
            {
                new Vector2(286f, 300f),
                Vector2.Lerp(new Vector2(286f, 300f), houseFront, 0.5f),
                houseFront
            };
            List<Vector2> drivewaySamples = SamplePolyline(drivewayWaypoints, 12);

            // Bao dam moi diem tren duong dat deu nam tren dat kho (cao hon mat nuoc)
            Vector2 lakeCenter = new Vector2(225f, 95f);
            for (int i = 2; i < roadSamples.Count - 2; i++)
            {
                Vector2 p = roadSamples[i];
                float h = SampleWorldHeight(terrain, p.x, p.y);
                if (h <= waterY + 1.8f)
                {
                    Vector2 outDir = (p - lakeCenter).normalized;
                    if (outDir.sqrMagnitude < 0.01f) outDir = Vector2.right;
                    for (int step = 1; step <= 18; step++)
                    {
                        Vector2 cand = p + outDir * (step * 2.0f);
                        if (SampleWorldHeight(terrain, cand.x, cand.y) > waterY + 2.2f)
                        {
                            roadSamples[i] = cand;
                            break;
                        }
                    }
                }
            }

            // Lam muot nhe sau khi day ra khoi mep nuoc
            for (int pass = 0; pass < 3; pass++)
            {
                List<Vector2> smoothed = new List<Vector2>(roadSamples);
                for (int i = 2; i < roadSamples.Count - 2; i++)
                {
                    smoothed[i] = roadSamples[i - 1] * 0.25f + roadSamples[i] * 0.5f + roadSamples[i + 1] * 0.25f;
                }
                roadSamples = smoothed;
            }

            int amRes = td.alphamapResolution;
            float[,,] alpha = td.GetAlphamaps(0, 0, amRes, amRes);
            Vector3 tPos = terrain.transform.position;
            Vector3 tSize = td.size;

            // Tham so be rong duong dat (tu nhien, nhin ro tu tren cao va khi di bo)
            float coreHalfWidth = 3.8f;
            float featherWidth = 3.2f;
            float maxCheckDist = coreHalfWidth + featherWidth + 3.0f;
            float maxCheckDistSq = maxCheckDist * maxCheckDist;

            for (int iz = 0; iz < amRes; iz++)
            {
                float nz = (float)iz / (amRes - 1);
                float wz = tPos.z + nz * tSize.z;

                for (int ix = 0; ix < amRes; ix++)
                {
                    float nx = (float)ix / (amRes - 1);
                    float wx = tPos.x + nx * tSize.x;

                    // Khong to duoi long nuoc sau
                    float worldY = td.GetInterpolatedHeight(nx, nz) + tPos.y;
                    if (worldY <= waterY + 0.35f) continue;

                    // Tinh khoang cach nho nhat toi tuyen duong dat quanh ho
                    float minDistSq = MinDistSqToPolyline(wx, wz, roadSamples);
                    float driveDistSq = MinDistSqToPolyline(wx, wz, drivewaySamples);
                    if (driveDistSq < minDistSq) minDistSq = driveDistSq;

                    // San dat nho phia truoc & xung quanh chan ngoi nha
                    float houseDist = Vector2.Distance(new Vector2(wx, wz), houseXZ);
                    float yardBlend = 1f - SmoothRange(7.5f, 12.5f, houseDist);

                    float roadBlend = 0f;
                    if (minDistSq < maxCheckDistSq)
                    {
                        float d = Mathf.Sqrt(minDistSq);
                        // Nhieu nhe o vien duong cho giong to bang co Paint Texture tu nhien
                        float edgeNoise = (Mathf.PerlinNoise(wx * 0.14f + 13.7f, wz * 0.14f + 29.3f) - 0.5f) * 1.9f;
                        roadBlend = 1f - SmoothRange(coreHalfWidth + edgeNoise * 0.5f, coreHalfWidth + featherWidth + edgeNoise, d);
                    }

                    // Mo nhe o vach da qua doc de tu nhien
                    float shoreFade = SmoothRange(waterY + 0.35f, waterY + 1.6f, worldY);
                    float paintStrength = Mathf.Clamp01(Mathf.Max(roadBlend, yardBlend * 0.88f)) * shoreFade;
                    if (paintStrength <= 0.005f) continue;

                    // Giup con duong dat ro net nhung van hoa quyen tu nhien voi co xung quanh
                    float targetDirt = Mathf.Max(alpha[iz, ix, dirtLayer], paintStrength * 0.94f);
                    float remaining = Mathf.Max(0f, 1f - targetDirt);

                    float otherSum = 0f;
                    for (int l = 0; l < layerCount; l++)
                    {
                        if (l != dirtLayer) otherSum += alpha[iz, ix, l];
                    }

                    alpha[iz, ix, dirtLayer] = targetDirt;
                    for (int l = 0; l < layerCount; l++)
                    {
                        if (l == dirtLayer) continue;
                        alpha[iz, ix, l] = otherSum > 0.0001f ? (alpha[iz, ix, l] / otherSum) * remaining : (l == 0 ? remaining : 0f);
                    }
                }
            }

            td.SetAlphamaps(0, 0, alpha);
        }

        // ==================== 2. BUILD LAKESIDE HOUSE NEAR BRIDGE ====================

        private static void BuildLakesideHouse(Terrain terrain, Vector2 houseXZ, float groundY, float yawDeg)
        {
            // Xoa ban cu neu da chay tool truoc do
            GameObject existing = GameObject.Find("LakesideHouse");
            if (existing != null)
                Object.DestroyImmediate(existing);

            // Tao materials URP Lit voi texture van tu nhien luu thanh asset ben vung
            Material matStone = CreateTexturedURPMaterial("House_Stone", new Color(0.46f, 0.44f, 0.41f), 0.18f, 0.0f, 16, 0.16f);
            Material matPlaster = CreateTexturedURPMaterial("House_Plaster", new Color(0.91f, 0.86f, 0.76f), 0.15f, 0.0f, 12, 0.06f);
            Material matWoodDark = CreateTexturedURPMaterial("House_WoodDark", new Color(0.32f, 0.20f, 0.12f), 0.25f, 0.0f, 20, 0.12f);
            Material matWoodDeck = CreateTexturedURPMaterial("House_WoodDeck", new Color(0.55f, 0.37f, 0.21f), 0.28f, 0.0f, 22, 0.10f);
            Material matRoof = CreateTexturedURPMaterial("House_RoofTile", new Color(0.58f, 0.22f, 0.15f), 0.26f, 0.0f, 26, 0.14f);
            Material matWindow = CreateEmissiveURPMaterial("House_WindowGlass", new Color(0.28f, 0.42f, 0.52f), new Color(1.0f, 0.78f, 0.42f) * 0.65f, 0.85f);
            Material matBrass = CreateTexturedURPMaterial("House_Brass", new Color(0.84f, 0.68f, 0.28f), 0.75f, 0.85f, 8, 0.03f);
            Material matLantern = CreateEmissiveURPMaterial("House_LanternGlow", new Color(1.0f, 0.90f, 0.62f), new Color(1.0f, 0.76f, 0.32f) * 2.2f, 0.5f);

            // Lay do cao cao nhat trong footprint ngoi nha de nen da luon vung chac, khong bi lun/lo
            float maxFootY = groundY;
            float minFootY = groundY;
            for (int dx = -6; dx <= 6; dx += 3)
            {
                for (int dz = -6; dz <= 6; dz += 3)
                {
                    float sy = SampleWorldHeight(terrain, houseXZ.x + dx, houseXZ.y + dz);
                    if (sy > maxFootY) maxFootY = sy;
                    if (sy < minFootY) minFootY = sy;
                }
            }
            float floorY = maxFootY + 0.55f;

            GameObject root = new GameObject("LakesideHouse");
            root.transform.position = new Vector3(houseXZ.x, floorY, houseXZ.y);
            root.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);

            // Kich thuoc ngoi nha go thung lung (ti le hai hoa voi cau da BridgeRockBroken ~19m)
            float W = 11.6f;     // Chieu ngang (truc X)
            float D = 8.6f;      // Chieu sau than nha (truc Z)
            float wallH = 4.6f;  // Chieu cao tuong
            float roofH = 3.5f;  // Chieu cao dinh mai tam giac
            float porchD = 3.2f; // Hien go phia truoc (+Z huong ve cau)

            // 1. Nen mong da (keo sau xuong dat de khong bao gio lo lung tren dia hinh nghieng)
            float plinthH = (floorY - minFootY) + 3.2f;
            CreateBox("Foundation_Main", root.transform,
                new Vector3(0f, -plinthH * 0.5f + 0.05f, 0f),
                new Vector3(W + 0.6f, plinthH, D + 0.6f), matStone);

            // Mong hien phia truoc
            CreateBox("Foundation_Porch", root.transform,
                new Vector3(0f, -plinthH * 0.5f - 0.05f, D * 0.5f + porchD * 0.5f + 0.1f),
                new Vector3(W + 0.4f, plinthH - 0.1f, porchD + 0.2f), matStone);

            // 2. Than nha (Tuong vang kem + he cot & da go kieu nha go chau Au)
            CreateBox("Walls_Main", root.transform,
                new Vector3(0f, wallH * 0.5f, 0f),
                new Vector3(W, wallH, D), matPlaster);

            // 4 cot go o 4 goc + 2 cot giua truoc/sau
            float colW = 0.42f;
            float[] cx = { -W * 0.5f, 0f, W * 0.5f };
            float[] cz = { -D * 0.5f, D * 0.5f };
            foreach (float x in cx)
            {
                foreach (float z in cz)
                {
                    if (Mathf.Approximately(x, 0f) && z > 0f) continue; // Cho cua chinh phia truoc
                    CreateBox($"TimberCol_{x:F0}_{z:F0}", root.transform,
                        new Vector3(x, wallH * 0.5f, z),
                        new Vector3(colW, wallH + 0.1f, colW), matWoodDark);
                }
            }

            // Thanh da go ngang chan tuong & dinh tuong
            CreateBox("TimberTrim_Bottom", root.transform, new Vector3(0f, 0.22f, 0f), new Vector3(W + 0.22f, 0.36f, D + 0.22f), matWoodDark);
            CreateBox("TimberTrim_Top", root.transform, new Vector3(0f, wallH - 0.15f, 0f), new Vector3(W + 0.26f, 0.34f, D + 0.26f), matWoodDark);

            // 3. Hai tuong tam giac hoi mai (luu mesh asset ben vung)
            Mesh gableMesh = CreateAndSaveTriangularPrismMesh("House_GableMesh", D, roofH, W);
            GameObject gableObj = new GameObject("Gable_Walls");
            gableObj.transform.SetParent(root.transform, false);
            gableObj.transform.localPosition = new Vector3(0f, wallH, 0f);
            gableObj.AddComponent<MeshFilter>().sharedMesh = gableMesh;
            gableObj.AddComponent<MeshRenderer>().sharedMaterial = matPlaster;
            gableObj.AddComponent<MeshCollider>().sharedMesh = gableMesh;

            // 4. Mai ngoi do 2 do doc vuon ra ngoai (overhang) + thanh noc go
            float slopeRun = D * 0.5f + 1.15f;
            float slopeRise = roofH + 0.55f;
            float slopeLen = Mathf.Sqrt(slopeRun * slopeRun + slopeRise * slopeRise);
            float slopeAngle = Mathf.Atan2(slopeRise, slopeRun) * Mathf.Rad2Deg;
            float roofWidth = W + 2.1f;

            // Mai truoc (+Z) & mai sau (-Z)
            CreateRotatedBox("Roof_SlopeFront", root.transform,
                new Vector3(0f, wallH + roofH - slopeRise * 0.5f + 0.25f, slopeRun * 0.5f),
                new Vector3(roofWidth, 0.34f, slopeLen),
                Quaternion.Euler(slopeAngle, 0f, 0f), matRoof);

            CreateRotatedBox("Roof_SlopeBack", root.transform,
                new Vector3(0f, wallH + roofH - slopeRise * 0.5f + 0.25f, -slopeRun * 0.5f),
                new Vector3(roofWidth, 0.34f, slopeLen),
                Quaternion.Euler(-slopeAngle, 0f, 0f), matRoof);

            // Thanh noc go tren dinh mai
            CreateBox("Roof_RidgeBeam", root.transform,
                new Vector3(0f, wallH + roofH + 0.28f, 0f),
                new Vector3(roofWidth + 0.2f, 0.42f, 0.45f), matWoodDark);

            // 5. Ong khoi da ben phai mai sau
            CreateBox("Chimney_Body", root.transform,
                new Vector3(W * 0.28f, wallH + roofH * 0.65f + 0.4f, -D * 0.22f),
                new Vector3(1.35f, 4.4f, 1.35f), matStone);
            CreateBox("Chimney_Cap", root.transform,
                new Vector3(W * 0.28f, wallH + roofH * 0.65f + 2.7f, -D * 0.22f),
                new Vector3(1.70f, 0.30f, 1.70f), matWoodDark);

            // 6. Hien go phia truoc (+Z) co san go, 4 cot hien, mai che hien, lan can & bac thang
            float porchCenterZ = D * 0.5f + porchD * 0.5f;
            float porchFrontZ = D * 0.5f + porchD;

            CreateBox("Porch_Deck", root.transform,
                new Vector3(0f, 0.08f, porchCenterZ),
                new Vector3(W + 0.2f, 0.24f, porchD), matWoodDeck);

            // Mai che hien go
            CreateRotatedBox("Porch_Roof", root.transform,
                new Vector3(0f, wallH - 0.55f, porchCenterZ + 0.25f),
                new Vector3(W + 1.0f, 0.24f, porchD + 1.1f),
                Quaternion.Euler(14f, 0f, 0f), matRoof);

            // 4 cot hien
            float[] porchPostX = { -W * 0.46f, -1.65f, 1.65f, W * 0.46f };
            foreach (float px in porchPostX)
            {
                CreateBox($"Porch_Post_{px:F1}", root.transform,
                    new Vector3(px, (wallH - 0.85f) * 0.5f + 0.1f, porchFrontZ - 0.18f),
                    new Vector3(0.28f, wallH - 0.85f, 0.28f), matWoodDark);
            }

            // Lan can go hai ben hien (chua loi len cau thang o giua)
            float railLen = (W * 0.46f) - 1.65f;
            float railCenterX = 1.65f + railLen * 0.5f;
            CreateBox("Porch_RailLeftTop", root.transform, new Vector3(-railCenterX, 1.15f, porchFrontZ - 0.18f), new Vector3(railLen, 0.14f, 0.16f), matWoodDark);
            CreateBox("Porch_RailRightTop", root.transform, new Vector3(railCenterX, 1.15f, porchFrontZ - 0.18f), new Vector3(railLen, 0.14f, 0.16f), matWoodDark);
            CreateBox("Porch_RailLeftMid", root.transform, new Vector3(-railCenterX, 0.65f, porchFrontZ - 0.18f), new Vector3(railLen, 0.10f, 0.12f), matWoodDeck);
            CreateBox("Porch_RailRightMid", root.transform, new Vector3(railCenterX, 0.65f, porchFrontZ - 0.18f), new Vector3(railLen, 0.10f, 0.12f), matWoodDeck);
            CreateBox("Porch_RailSideL", root.transform, new Vector3(-W * 0.46f, 1.15f, porchCenterZ), new Vector3(0.16f, 0.14f, porchD), matWoodDark);
            CreateBox("Porch_RailSideR", root.transform, new Vector3(W * 0.46f, 1.15f, porchCenterZ), new Vector3(0.16f, 0.14f, porchD), matWoodDark);

            // Bac thang go di xuong con duong dat
            for (int s = 0; s < 4; s++)
            {
                CreateBox($"Porch_Step_{s + 1}", root.transform,
                    new Vector3(0f, -0.22f - s * 0.28f, porchFrontZ + 0.35f + s * 0.55f),
                    new Vector3(3.1f, 0.24f, 0.62f), matWoodDeck);
            }

            // 7. Cua chinh go + tay nam dong + den hien am ap
            float frontWallZ = D * 0.5f;
            CreateBox("Door_Frame", root.transform, new Vector3(0f, 1.48f, frontWallZ + 0.04f), new Vector3(2.15f, 2.95f, 0.18f), matWoodDark);
            CreateBox("Door_Panel", root.transform, new Vector3(0f, 1.42f, frontWallZ + 0.10f), new Vector3(1.80f, 2.75f, 0.14f), matWoodDeck);
            CreateBox("Door_Knob", root.transform, new Vector3(0.65f, 1.35f, frontWallZ + 0.22f), new Vector3(0.16f, 0.16f, 0.16f), matBrass);

            // Den hien gan ben cua chinh
            GameObject lantern = CreateBox("Porch_Lantern", root.transform, new Vector3(1.42f, 2.55f, frontWallZ + 0.28f), new Vector3(0.28f, 0.42f, 0.28f), matLantern);
            Light porchLight = lantern.AddComponent<Light>();
            porchLight.type = LightType.Point;
            porchLight.color = new Color(1.0f, 0.80f, 0.45f);
            porchLight.intensity = 12f;
            porchLight.range = 14f;

            // 8. He thong cua so kinh khung go co nan & cua chop tren ca 4 mat tuong
            // Mat truoc (2 cua so 2 ben cua chinh)
            CreateWindow(root.transform, "Win_FrontL", new Vector3(-3.55f, 2.35f, frontWallZ + 0.06f), 0f, matWoodDark, matWindow);
            CreateWindow(root.transform, "Win_FrontR", new Vector3(3.55f, 2.35f, frontWallZ + 0.06f), 0f, matWoodDark, matWindow);

            // Mat sau (2 cua so)
            CreateWindow(root.transform, "Win_BackL", new Vector3(-3.2f, 2.35f, -frontWallZ - 0.06f), 180f, matWoodDark, matWindow);
            CreateWindow(root.transform, "Win_BackR", new Vector3(3.2f, 2.35f, -frontWallZ - 0.06f), 180f, matWoodDark, matWindow);

            // Mat hong Trai & Phai (moi ben 2 cua so + 1 cua so ap mai)
            CreateWindow(root.transform, "Win_Left1", new Vector3(-W * 0.5f - 0.06f, 2.35f, -1.8f), -90f, matWoodDark, matWindow);
            CreateWindow(root.transform, "Win_Left2", new Vector3(-W * 0.5f - 0.06f, 2.35f, 1.8f), -90f, matWoodDark, matWindow);
            CreateWindow(root.transform, "Win_Right1", new Vector3(W * 0.5f + 0.06f, 2.35f, -1.8f), 90f, matWoodDark, matWindow);
            CreateWindow(root.transform, "Win_Right2", new Vector3(W * 0.5f + 0.06f, 2.35f, 1.8f), 90f, matWoodDark, matWindow);

            // Cua so nho o tam giac ap mai 2 ben hong
            CreateWindow(root.transform, "Win_AtticL", new Vector3(-W * 0.5f - 0.06f, wallH + 1.35f, 0f), -90f, matWoodDark, matWindow, 0.72f);
            CreateWindow(root.transform, "Win_AtticR", new Vector3(W * 0.5f + 0.06f, wallH + 1.35f, 0f), 90f, matWoodDark, matWindow, 0.72f);
        }

        private static void CreateWindow(Transform parent, string name, Vector3 localPos, float rotY, Material matFrame, Material matGlass, float scale = 1f)
        {
            GameObject win = new GameObject(name);
            win.transform.SetParent(parent, false);
            win.transform.localPosition = localPos;
            win.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
            win.transform.localScale = Vector3.one * scale;

            // Khung ngoai
            CreateBox("Frame", win.transform, Vector3.zero, new Vector3(1.95f, 1.75f, 0.16f), matFrame);
            // Kinh
            CreateBox("Glass", win.transform, new Vector3(0f, 0f, 0.05f), new Vector3(1.62f, 1.42f, 0.10f), matGlass);
            // Nan chu thap
            CreateBox("MullionV", win.transform, new Vector3(0f, 0f, 0.10f), new Vector3(0.10f, 1.46f, 0.08f), matFrame);
            CreateBox("MullionH", win.transform, new Vector3(0f, 0f, 0.10f), new Vector3(1.66f, 0.10f, 0.08f), matFrame);
            // Be cua so
            CreateBox("Sill", win.transform, new Vector3(0f, -0.92f, 0.12f), new Vector3(2.22f, 0.16f, 0.34f), matFrame);
        }

        private static Mesh CreateAndSaveTriangularPrismMesh(string assetName, float depthZ, float heightY, float widthX)
        {
            string meshPath = $"{HouseAssetDir}/{assetName}.asset";
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (existing != null)
                AssetDatabase.DeleteAsset(meshPath);

            Mesh m = new Mesh();
            m.name = assetName;

            float hx = widthX * 0.5f;
            float hz = depthZ * 0.5f;

            // 2 mat tam giac trai (-X) & phai (+X) + 2 mat nghieng + day
            Vector3[] verts = new Vector3[]
            {
                // Left triangle (-X)
                new Vector3(-hx, 0f, -hz),
                new Vector3(-hx, 0f,  hz),
                new Vector3(-hx, heightY, 0f),
                // Right triangle (+X)
                new Vector3( hx, 0f,  hz),
                new Vector3( hx, 0f, -hz),
                new Vector3( hx, heightY, 0f),
                // Front slope (+Z)
                new Vector3(-hx, 0f,  hz),
                new Vector3( hx, 0f,  hz),
                new Vector3( hx, heightY, 0f),
                new Vector3(-hx, heightY, 0f),
                // Back slope (-Z)
                new Vector3( hx, 0f, -hz),
                new Vector3(-hx, 0f, -hz),
                new Vector3(-hx, heightY, 0f),
                new Vector3( hx, heightY, 0f),
            };

            Vector2[] uvs = new Vector2[]
            {
                new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 1),
                new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 1),
                new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1),
                new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1),
            };

            int[] tris = new int[]
            {
                0, 1, 2,
                3, 4, 5,
                6, 7, 8, 6, 8, 9,
                10, 11, 12, 10, 12, 13
            };

            m.vertices = verts;
            m.uv = uvs;
            m.triangles = tris;
            m.RecalculateNormals();
            m.RecalculateBounds();

            AssetDatabase.CreateAsset(m, meshPath);
            return m;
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

        // ==================== MATERIALS & PROCEDURAL TEXTURES ====================

        private static Material CreateTexturedURPMaterial(string name, Color baseColor, float smoothness, float metallic, float noiseScale, float noiseAmp)
        {
            string texPath = $"{HouseAssetDir}/{name}_Tex.png";
            Texture2D tex = GenerateNoiseTexture(texPath, baseColor, noiseScale, noiseAmp, name.GetHashCode());

            string matPath = $"{HouseAssetDir}/{name}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (mat == null)
            {
                mat = new Material(urpLit);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else
            {
                mat.shader = urpLit;
            }

            mat.SetColor("_BaseColor", Color.white);
            mat.SetTexture("_BaseMap", tex);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateEmissiveURPMaterial(string name, Color baseColor, Color emissionColor, float smoothness)
        {
            string matPath = $"{HouseAssetDir}/{name}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (mat == null)
            {
                mat = new Material(urpLit);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else
            {
                mat.shader = urpLit;
            }

            mat.SetColor("_BaseColor", baseColor);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", 0.1f);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emissionColor);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Texture2D GenerateNoiseTexture(string assetPath, Color baseColor, float scale, float amp, int seed)
        {
            int res = 128;
            Texture2D tex = new Texture2D(res, res, TextureFormat.RGB24, true);
            float ox = (seed & 255) * 0.37f;
            float oy = ((seed >> 8) & 255) * 0.53f;

            for (int y = 0; y < res; y++)
            {
                for (int x = 0; x < res; x++)
                {
                    float u = (float)x / res;
                    float v = (float)y / res;
                    float n1 = Mathf.PerlinNoise(u * scale + ox, v * scale + oy);
                    float n2 = Mathf.PerlinNoise(u * scale * 2.5f + ox + 11f, v * scale * 2.5f + oy + 7f);
                    float delta = ((n1 * 0.7f + n2 * 0.3f) - 0.5f) * 2f * amp;
                    Color c = new Color(
                        Mathf.Clamp01(baseColor.r + delta),
                        Mathf.Clamp01(baseColor.g + delta),
                        Mathf.Clamp01(baseColor.b + delta));
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();

            File.WriteAllBytes(assetPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);

            TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp != null)
            {
                imp.wrapMode = TextureWrapMode.Repeat;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        // ==================== HELPERS ====================

        private static void ClearTreesInRadius(Terrain terrain, Vector2 centerXZ, float radius)
        {
            TerrainData td = terrain.terrainData;
            Vector3 tPos = terrain.transform.position;
            Vector3 tSize = td.size;
            TreeInstance[] trees = td.treeInstances;
            List<TreeInstance> kept = new List<TreeInstance>(trees.Length);

            foreach (var ti in trees)
            {
                float wx = tPos.x + ti.position.x * tSize.x;
                float wz = tPos.z + ti.position.z * tSize.z;
                if (Vector2.Distance(new Vector2(wx, wz), centerXZ) >= radius)
                    kept.Add(ti);
            }
            if (kept.Count != trees.Length)
                td.treeInstances = kept.ToArray();
        }

        private static int FindDirtLayerIndex(TerrainData td)
        {
            for (int i = 0; i < td.terrainLayers.Length; i++)
            {
                if (td.terrainLayers[i] != null && td.terrainLayers[i].name.ToLower().Contains("dirt"))
                    return i;
            }
            return td.terrainLayers.Length > 1 ? 1 : -1;
        }

        private static float SampleWorldHeight(Terrain terrain, float wx, float wz)
        {
            return terrain.SampleHeight(new Vector3(wx, 0f, wz)) + terrain.transform.position.y;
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

        private static float SmoothRange(float e0, float e1, float x)
        {
            float t = Mathf.Clamp01((x - e0) / (e1 - e0));
            return t * t * (3f - 2f * t);
        }

        private static List<Vector2> SampleCatmullRom(Vector2[] pts, int segSteps)
        {
            List<Vector2> result = new List<Vector2>();
            int n = pts.Length;
            for (int i = 0; i < n - 1; i++)
            {
                Vector2 p0 = pts[Mathf.Max(0, i - 1)];
                Vector2 p1 = pts[i];
                Vector2 p2 = pts[i + 1];
                Vector2 p3 = pts[Mathf.Min(n - 1, i + 2)];

                for (int s = 0; s < segSteps; s++)
                {
                    float t = (float)s / segSteps;
                    float t2 = t * t;
                    float t3 = t2 * t;
                    Vector2 p = 0.5f * (
                        (2f * p1) +
                        (-p0 + p2) * t +
                        (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
                        (-p0 + 3f * p1 - 3f * p2 + p3) * t3
                    );
                    result.Add(p);
                }
            }
            result.Add(pts[n - 1]);
            return result;
        }

        private static List<Vector2> SamplePolyline(Vector2[] pts, int segSteps)
        {
            List<Vector2> result = new List<Vector2>();
            for (int i = 0; i < pts.Length - 1; i++)
            {
                for (int s = 0; s < segSteps; s++)
                {
                    result.Add(Vector2.Lerp(pts[i], pts[i + 1], (float)s / segSteps));
                }
            }
            result.Add(pts[pts.Length - 1]);
            return result;
        }

        private static float MinDistSqToPolyline(float x, float z, List<Vector2> pts)
        {
            Vector2 p = new Vector2(x, z);
            float minSq = float.MaxValue;
            for (int i = 0; i < pts.Count - 1; i++)
            {
                Vector2 a = pts[i];
                Vector2 b = pts[i + 1];
                Vector2 ab = b - a;
                float abLenSq = ab.sqrMagnitude;
                float t = abLenSq > 0.0001f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / abLenSq) : 0f;
                Vector2 closest = a + ab * t;
                float dSq = (p - closest).sqrMagnitude;
                if (dSq < minSq) minSq = dSq;
            }
            return minSq;
        }

        private static void EnsureFolder(string parent, string child)
        {
            string full = $"{parent}/{child}";
            if (!AssetDatabase.IsValidFolder(full))
                AssetDatabase.CreateFolder(parent, child);
        }

        // ==================== VERIFICATION SCREENSHOTS ====================

        private static void CaptureVerificationShots(Terrain terrain, Vector3 bridgeCenter, Vector3 houseBase)
        {
            Directory.CreateDirectory(ArtifactDir);

            // 1. Toan canh tu tren cao thay tron vong duong dat quanh ho -> quay lai cau + nha
            CaptureView("verify_basicscene_road_top.png", new Vector3(245f, 420f, 195f), Quaternion.Euler(90f, 0f, 0f), 1024, 1024);

            // 2. Goc nhin cau BridgeRockBroken + ngoi nha + duong dat
            Vector3 mid = (bridgeCenter + houseBase) * 0.5f + new Vector3(0f, 4f, 0f);
            Vector3 camBridgePos = new Vector3(222f, 48f, 266f);
            CaptureView("verify_basicscene_bridge_house.png", camBridgePos, Quaternion.LookRotation(mid - camBridgePos), 1280, 720);

            // 3. Can canh ngoi nha ben canh cau tu duong dat
            Vector3 camClosePos = new Vector3(260f, houseBase.y + 8f, 294f);
            CaptureView("verify_basicscene_house_closeup.png", camClosePos, Quaternion.LookRotation((houseBase + Vector3.up * 3.5f) - camClosePos), 1280, 720);

            // 4. Game View tu Main Camera hien tai cua scene
            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                CaptureFromCamera("verify_basicscene_maincam_after.png", mainCam, 1280, 720);
            }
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

            CaptureFromCamera(fileName, cam, width, height);
            Object.DestroyImmediate(go);
        }

        private static void CaptureFromCamera(string fileName, Camera cam, int width, int height)
        {
            RenderTexture prevRT = cam.targetTexture;
            RenderTexture rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            cam.Render();

            RenderTexture.active = rt;
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();

            File.WriteAllBytes(Path.Combine(ArtifactDir, fileName), tex.EncodeToPNG());

            cam.targetTexture = prevRT;
            RenderTexture.active = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
        }
    }
}
