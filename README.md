# SpudLLM

Chạy Qwen4-35B-A3B **offline trên máy Windows yếu, không cần card đồ hoạ**. Mở lên, bấm 1 nút, chờ tải model, rồi chat bằng tiếng Việt.

> **English:** Run Qwen4-35B-A3B offline on low-end Windows PCs. No GPU, 8 GB RAM + SSD. One-click app built on llama.cpp: it downloads the model (about 30 GB), verifies it, picks settings for your RAM and opens a chat window. The interface is in Vietnamese. Experimental.

## Cài đặt

1. Vào mục **Releases** bên phải, tải file `SpudLLM-v0.2.0-win-x64.zip`.
2. Giải nén cả thư mục, mở `SpudLLM.exe`. Windows hiện cảnh báo xanh vì phần mềm chưa có chữ ký số: bấm **More info**, rồi **Run anyway**.
3. Bấm **Tải AI về máy** và chờ (khoảng 30 GB, rớt mạng thì lần sau tải tiếp). Xong thì khung chat tự mở.

Gặp lỗi thì mở mục **Issues**, ghi giúp: CPU, RAM, loại ổ cứng, và tốc độ hiện dưới câu trả lời.

## Vì sao máy yếu chạy được

- Model là loại MoE: tổng 35 tỷ tham số nhưng mỗi chữ chỉ tính khoảng 3 tỷ, nên CPU kham được.
- Bảng tra Engram (khoảng 11,5 GB) nằm trên SSD, cần dòng nào đọc dòng đó.
- Phần còn lại cũng đọc thẳng từ SSD (mmap). Thiếu RAM thì Windows tự bỏ phần ít dùng, nên model lớn hơn RAM vẫn chạy.

Toàn bộ phần tính toán là của [llama.cpp](https://github.com/ggml-org/llama.cpp). Phần mềm này lo phần dò máy, chọn bản model, tải và kiểm tra file, đặt thông số, và khung chat.

## Yêu cầu

| | Tối thiểu | Nên có |
|---|---|---|
| Windows | 10 / 11, 64-bit | |
| CPU | có AVX2 (Intel đời 4, AMD Ryzen trở lên) | 4 nhân thật trở lên |
| RAM | 8 GB | 16 GB |
| Ổ cứng | SSD, trống 26–38 GB tuỳ bản | SSD NVMe |

Không dùng ổ HDD: sẽ chậm tới mức không xài được.

## Tốc độ đo thật

Đo ngày 25/12/2026, i9-11900H **khoá còn 4 nhân, không dùng card**, SSD NVMe, Linux, giới hạn RAM bằng cgroup (tính cả bộ nhớ đệm), bản 3-bit, mỗi mức 3 câu hỏi.

| RAM cho phép dùng | Tốc độ trả lời |
|---|---|
| 13 GB | 8,0–9,1 token/giây |
| 6 GB (chế độ tiết kiệm RAM) | 5,2–6,7 token/giây |

Máy của bạn sẽ khác: CPU đời thấp, RAM 1 kênh hoặc SSD SATA sẽ chậm hơn số trên. Khung chat hiện tốc độ thật sau mỗi câu trả lời.

## Hạn chế đã biết

- Bản thử nghiệm: chưa thử trên máy 8 GB RAM thật và SSD SATA.
- Bản nén 2–3 bit thỉnh thoảng chen chữ Hán vào câu tiếng Việt, và có thể trả lời sai.
- Mới đo bản 3-bit (mặc định). Bản 2-bit và 4-bit có trong Tuỳ chọn nhưng chưa thử.
- Chỉ chạy bằng CPU, chưa dùng card đồ hoạ.

## Riêng tư

AI chỉ nghe ở `127.0.0.1`, máy khác không vào được. Phần mềm chỉ lên mạng để tải model từ Hugging Face, sau đó rút mạng vẫn dùng được. Lịch sử chat nằm trong trình duyệt trên máy.

## Tự build

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

Đóng gói đủ bộ: tải `llama-b13708-bin-win-cpu-x64.zip` từ trang phát hành của llama.cpp, rồi chạy `dong_goi.ps1 -Engine <đường dẫn file zip đó>`.

## Giấy phép

Mã nguồn: MIT. llama.cpp: MIT. Model Qwen4-35B-A3B và bản nén của Unsloth: Apache 2.0, tải trực tiếp từ Hugging Face, không kèm trong gói.