# VR_ST4_HUBT — Cảnh quan thiên nhiên 3D (`BasicScene`)

Dự án Unity **`6000.0.23f1` (URP)** tập trung vào **`Assets/Scenes/BasicScene.unity`**.

## Nội dung chính trong `BasicScene.unity`
- **Địa hình & Thiên nhiên (`Terrain` 500×500):** Dãy núi bao quanh, thung lũng, dòng sông uốn lượn đổ ra hồ nước, 3 lớp Texture (`Layer_Grass`, `Layer_Dirt`, `Layer_Rock`), cây Asset Store, Skybox bầu trời và ánh sáng `Directional Light`.
- **Đường đất quanh hồ & Cầu đá:** Tuyến đường đất (`Layer_Dirt`) tô vòng quanh toàn bộ hồ nước nối 2 đầu cầu **`BridgeRockBroken`** (từ gói `MaximeBrunoni/BridgesPack`).
- **Ngôi nhà hiện đại (`ModernHouse`):** Nhà 2 tầng dựng bằng ProBuilder với khung tối màu, 4 mặt vách kính trong suốt URP, sân hiên bậc thang, 2 bồn cây xanh, khung tranh trang trí và đèn nội thất.
- **Chuyển động Animation (`.anim` + `Animator`):**
  - **Guồng nước gỗ (`Waterwheel`)** quay liên tục bên bờ sông cạnh cầu (`Waterwheel_Spin.anim`).
  - **Đàn chim bay lượn (`FlockOfBirds`)** gồm 6 chú chim vỗ cánh bay vòng trên thung lũng & hồ nước (`Bird_Flap.anim`, `Flock_OrbitBridge.anim`, `Flock_OrbitLake.anim`).
  - **Ô tô (`ARCADE - FREE Racing Car`):** Gắn Animation quay 4 bánh xe (`Car_WheelsSpin.anim`) đồng bộ vận tốc vật lý (`WheelSpeed`), có trọng lực thật (`Rigidbody`) và bị chặn khi gặp sườn dốc cao / tường nhà / vật cản (`SimpleCarDrive.cs`).
- **Hệ thống 2 Camera tách biệt:**
  - **`Main Camera`:** Góc nhìn toàn cảnh + bay tự do (`FreeFlyCamera.cs`).
  - **`CarCamera`:** Camera riêng bám sau ô tô để lái (`CarFollowCamera.cs`).

## Phím điều khiển trong Game View
- **`1`**: Chuyển sang **`Main Camera`** (Toàn cảnh + Bay tự do)
  - `W / A / S / D` hoặc **Phím mũi tên**: bay tới / lùi / trái / phải
  - `E / Space` và `Q / Ctrl`: bay lên / hạ xuống
  - **Giữ chuột phải + rê chuột**: xoay góc nhìn 360° | **Shift**: bay nhanh | **Con lăn chuột**: chỉnh tốc độ | **`R`**: reset góc nhìn
- **`2`**: Chuyển sang **`CarCamera`** (Lái ô tô)
  - `W / S` hoặc **`↑ / ↓`**: chạy tiến / lùi
  - `A / D` hoặc **`← / →`**: rẽ trái / phải
  - **`Space`**: phanh | **`Shift`**: tăng tốc
- **`C`**: Chuyển nhanh qua lại giữa **`Main Camera`** và **`CarCamera`**.

## Tối ưu cho GPU tích hợp (Intel UHD Graphics)
- Đã tắt tự khởi chạy OpenXR trên PC (`Standalone Settings`), tắt `useFlipModelSwapchain` & `Windows GraphicsJobs`, hạ Shadow Map xuống `512`, tắt MSAA/HDR/Soft Shadows/Fog và bật `VSync` để tránh lỗi D3D11 timeout (TDR).
