# KK_MetalloidMaker v2.0

Plugin **BepInEx** cho **Koikatsu! / Koikatsu Party (KK, HF Patch)** tạo nhân vật **Metalloid** phong cách **Liquid Mercury / Chrome** chuẩn theo series *The Metal Sun Rises (TMSR / MS)* của **Marble_Dragon** ngay trong **Character Maker** và **CharaStudio**.

## Điểm nâng cấp lớn ở bản v2.0

1. **Liquid-Mercury Studio Chrome Cubemap & ReflectionProbe tích hợp sẵn**
   - Trong Character Maker và nhiều map tối của Koikatsu, shader `Standard` mặc định không có Reflection Probe nên kim loại bị phẳng và xám.
   - Bản v2.0 tự tạo **Studio Chrome Cubemap (`Liquid Mercury (TMSR Chrome)`)** gắn riêng lên từng nhân vật Metalloid (không ảnh hưởng các nhân vật thường khác trong scene!) với các dải đèn softbox đứng tương phản cao + viền bóng tối sâu — tạo đúng hiệu ứng **dải sáng bóng gương chạy dọc đùi/ngực/tóc + đường viền tối sắc nét** y hệt artwork của Marble_Dragon!
   - Chọn được 3 kiểu phản chiếu: **Liquid Mercury (TMSR Chrome)**, **Bright Mirror Studio**, hoặc **Scene Environment Only** (nếu bạn dùng `KK_Graphics` / Reflection Probe riêng trong Studio), kèm thanh trượt **Chrome Brightness (`0.2 – 3.5`)**.

2. **Đúng 5 kim loại chuẩn màu theo ảnh mẫu + chế độ Custom**
   - **Cobalt (`#1FB29E`)**: Xanh ngọc lục bảo ánh kim sâu, mắt cảm biến **Cyber Ring** + nền mắt tối.
   - **Silver (`#DCE0E6`)**: Bạc chrome sáng bóng gương, mắt cyan sáng + **lòng trắng mắt trắng** đúng chuẩn nhân vật Silver của Marble_Dragon.
   - **Lead (`#36363C`)**: Xám chì / đen bóng gunmetal có vệt sáng bạc sắc nét, mắt cảm biến **Cyber Ring** + nền mắt tối.
   - **Copper (`#E03B04`)**: Đồng đỏ-cam rực rỡ bóng gương + nền mắt tối.
   - **Gold (`#EDA614`)**: Vàng 24k ấm bóng gương + nền mắt tối.

3. **Mắt cảm biến phát sáng (Optical Sensors) chuẩn `_AlphaMask` + Vòng ngực Cyan phát sáng đặc trưng**
   - Hỗ trợ đọc cả `_MainTex` và `_AlphaMask` của Koikatsu nên giữ nguyên dáng tròng mắt anime sắc nét (không bị lỗi vuông mắt) và không làm mất/lủng tóc khi lột texture.
   - 3 kiểu mắt: **Solid Glowing Iris**, **Cyber Optical Sensor (Ring)** (kiểu Cobalt & Lead Beta), và **Original Eye Pattern (Glowing)**.
   - **Glowing Cyan Chest Rings (TMSR Signature)**: Tự động gắn cặp vòng tròn + hạt bi nhỏ phát sáng màu cyan ngay trên xương ngực (`cf_s_bnipacc_L/R`) chuyển động theo vật lý/pose, có thanh chỉnh **Ring Scale** & **Ring Depth Offset** và nút bật/tắt 1 click.

4. **3 Nút giai đoạn biến đổi nhanh (Transformation Stages)**
   - **Full Metalloid**: Biến đổi hoàn chỉnh toàn thân, mặt, tóc, mắt và vòng cyan.
   - **Body Only (Mid-TF)**: Chỉ hóa kim loại cơ thể (mặt/tóc vẫn là người bình thường — đúng cảnh đang chuyển hóa dở trong TMSR).
   - **Human + Glowing Eyes**: Giữ người thường, chỉ bật mắt cyan phát sáng.

5. **Tự động lưu/tải vào Character Card (`.png`) và Studio Scene**
   - Dùng `KKAPI` + `ExtensibleSaveFormat`, tương thích ngược cả card lưu từ bản v1.0.

---

## Cài đặt

Copy file `dist/KK_MetalloidMaker.dll` vào:
```text
<Thư mục Koikatsu>\BepInEx\plugins\KK_MetalloidMaker.dll
```

## Cách dùng nhanh

- **Character Maker**: Mở **Body → Metalloid** → chọn 1 trong 5 kim loại (`Cobalt`, `Silver`, `Lead`, `Copper`, `Gold`) → tinh chỉnh thêm **Chrome Brightness**, **Eye Iris Style**, **Glowing Cyan Rings**, từng vùng áp dụng hoặc màu **Accent** cho giáp/phụ kiện 2.0.
- **CharaStudio**: Chọn nhân vật → **Anim → CurrentState → Metalloid**, hoặc nhấn **`Ctrl + Shift + M`** để mở cửa sổ nổi đầy đủ. Bật **Bloom** trong Studio để mắt & vòng ngực cyan tỏa sáng rực rỡ nhất.

## Tự build lại từ mã nguồn

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```
