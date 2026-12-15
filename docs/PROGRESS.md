# PROGRESS — Nhật ký tiến độ

> AI/dev cập nhật file này **sau mỗi task**. Mục mới nhất ở trên cùng.

## 📍 Trạng thái hiện tại

|                                 |                                                                                                                                                           |
| ------------------------------- | --------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Giai đoạn                     | 12 ✅ xong (Ôn từ vựng theo chủ đề) · 11 — khóa SNU 1A đang chờ người dùng học thử |
| Task đang làm                 | — (chờ người dùng) |
| Production                      | https://hanbit.onrender.com (Render free, Singapore — ngủ khi không có truy cập, request đầu chậm)                                                |
| Task tiếp theo                 | **T11.1** người dùng học thử 2 bài SNU 1A → soạn tiếp bài 3–8 · T10.1 chờ thử trên điện thoại |
| Việc song song (người dùng) | Tạo monitor UptimeRobot cho `/health` (câu hỏi 14) · (tùy chọn) thêm `docker` làm required check trong ruleset `main-protection` |
| Blocker                         | —                                                                                                                                                        |

## 💻 Môi trường máy dev

|           |                                                                                                                                                |
| --------- | ---------------------------------------------------------------------------------------------------------------------------------------------- |
| OS        | Windows 11 Home (ASUS)                                                                                                                         |
| Ổ đĩa  | C: ~177 GB (ít chỗ trống — **không** đặt cache/dữ liệu lớn ở C) · D: ~297 GB                                                 |
| Docker    | Docker Desktop (per-user, WSL 2), chạy `hello-world` OK · data: `D:\DockerData`                                                          |
| Cache dev | `NUGET_PACKAGES=D:\DevCache\nuget\packages` · `PLAYWRIGHT_BROWSERS_PATH=D:\DevCache\ms-playwright` · npm cache `D:\DevCache\npm-cache` |
| Quy ước | Repo, tool, file tạm lớn → đặt trên ổ **D**                                                                                       |

## ✅ Đã hoàn thành

### 2026-12-15 — T12.8 Âm thanh trò chơi ôn từ
- Đã làm: theo yêu cầu người dùng ("đúng thì có tiếng ting"). `sound-effects.js` tổng hợp âm bằng **Web Audio** (không file âm thanh, không bản quyền, không tải thêm): `correct` = "ting" 2 nốt E6→B6, `wrong` = âm trầm ngắn, `complete` = hợp âm rải C–E–G–C khi xong lượt (phát sau tiếng ting của câu cuối). Gắn vào 5 trò: flashcard (bấm "Đã nhớ"; "Chưa nhớ" im lặng), ghép cặp (đúng/sai từng cặp), xếp chữ và viết (sau khi chấm), phát âm (đạt ≥ 70% / chưa đạt). Nút loa ở đầu mỗi trò (store Alpine `sound`), lựa chọn lưu `hanbit.settings.v1` → `sound` qua `progress-store.js`, mặc định bật, bật lại thì nghe thử một tiếng. Mỗi âm phát sự kiện `hanbit:sfx` (dùng cho test).
- Kiểm tra: build ✅ 0 warning · format ✅ · test ✅ (E2E +2: thứ tự âm sai → đúng ×4 → xong lượt, tắt loa nhớ sau khi tải lại và không phát âm, bật lại nghe thử; flashcard chỉ "ting" khi nhớ; axe sạch với nút loa).

### 2026-12-15 — T12.7 Tạm ẩn "Bài học" và "Ôn tập" (Sắp ra mắt)
- Người dùng đã thử trò Phát âm (T12.6) trên thiết bị thật: OK.
- Đã làm: theo yêu cầu người dùng — người học chưa được vào Bài học và Ôn tập. Cờ `Features:Lessons` / `Features:Review` (production tắt, Development/test bật). Tắt → `/learn/**` và `/review` hiện trang "Sắp ra mắt" (noindex, gợi ý Ôn từ vựng / Học Hangul), `/api/lessons/**`, `/api/exercises/check`, `/api/reviews/**` trả 404; menu (sidebar + thanh dưới) hiện "Sắp ra mắt", không bấm được, ẩn huy hiệu thẻ cần ôn; trang chủ "Xem lộ trình" → "Ôn từ vựng", lợi ích "Ôn đúng lúc sắp quên" → "Ôn từ vựng bằng trò chơi"; tổng quan: thẻ "Tiếp tục" dẫn tới từ vựng, thẻ Ôn tập + Khóa học ghi "sắp ra mắt"; hồ sơ bỏ liên kết "học bài đầu tiên"; sitemap bỏ `/learn`. Mở lại: đặt `Features__Lessons=true` / `Features__Review=true` trên Render.
- Kiểm tra: build ✅ 0 warning · format ✅ · test ✅ (Web +13 ở chế độ tắt: trang, API 404, không còn liên kết, sitemap, tính năng khác vẫn chạy, cấu hình production = tắt; E2E chế độ bật không đổi 164/164; axe ở chế độ tắt sạch trên mọi trang).

### 2026-12-15 — T12.6 Trò 5: Phát âm
- Đã làm: theo yêu cầu người dùng — luyện phát âm, tự chấm %, nhận xét, dưới 70% phải phát âm lại. Nhận dạng giọng nói bằng **Web Speech API của trình duyệt** (ko-KR, tối đa 5 khả năng) — miễn phí, không khóa API, không thêm gói; server chỉ nhận chữ đã nhận dạng. Domain `Vocab/SpeakGame`: % = 1 − khoảng cách Levenshtein / độ dài trên chuỗi phụ âm đầu (bỏ ㅇ câm) / nguyên âm / patchim, lấy cặp khớp nhất giữa các khả năng nghe được và mọi đáp án chấp nhận; nhận xét 5 mức (≥ 95 xuất sắc … < 40 máy chưa nhận ra); chỉ chỗ khác theo âm tiết như trò Viết. `KoreanNumbers`: chữ số máy trả về ("6월", "1개", "20639") đọc lại Hán-Hàn / thuần Hàn / dạng trước danh từ, tháng 6/10 → 유월/시월. API `GET /api/vocab/{topic}/speak`, `POST /api/vocab/pronounce`. Trang `/tu-vung/{slug}/phat-am`: từ + phiên âm + nghĩa, Nghe mẫu, nút micro (bấm lại để dừng), kết quả %, "Máy nghe được", chỗ khác; chưa đạt → phải nói lại, 3 lần chưa đạt → được bỏ qua; tổng kết + từ nên luyện thêm (kèm % tốt nhất); sao (đạt sau khi nói lại = ½ câu); trình duyệt không hỗ trợ (Firefox) / chưa cho quyền micro / mất mạng → hướng dẫn. `Permissions-Policy` mở `microphone=(self)`. Tổng sao mỗi chủ đề thành x/15.
- Giới hạn (đã ghi trên trang): máy nhận dạng trả chữ viết chuẩn của từ nó nghe ra → điểm đo "máy/người Hàn nghe ra đúng từ đến đâu", không chấm ngữ điệu/âm vị chi tiết; từ 1 âm tiết dễ bị nghe nhầm. Nâng cấp nếu cần: Azure Pronunciation Assessment (trả phí, cần khóa).
- Kiểm tra: build ✅ 0 warning · format ✅ · test ✅ (Domain +53: đọc số, chấm %, đáp án thay thế, nhận xét; Infrastructure +1: mọi từ thật đọc đúng = 100%; Web +9: API, trang + 404, header micro; E2E +3 nhận dạng giả lập: chưa đạt → nói lại → bỏ qua → sao, trình duyệt không hỗ trợ, bị chặn micro + axe).
- Tiếp theo: người dùng thử trên điện thoại/Chrome thật · chờ học thử SNU 1A (T11.2)

### 2026-12-15 — T12.5 Sao & kỷ lục trò chơi (đóng giai đoạn 12)
- Đã làm: `LearnerProgress` **schema 2** thêm `games` (key `"{chủ đề}/{trò}"` → `GameRecord`: sao tốt nhất 1–3, thời gian ghép cặp tốt nhất, số lượt, lần chơi gần nhất). Migrate 1 → 2: `ProgressImporter` (file nhập + đồng bộ), `migrate()` trong `progress-store.js` (dữ liệu sẵn trên máy ghi lại tại chỗ, không mất tiến độ), bản trên tài khoản đọc từ DB coi như schema 2; `ProgressSanitizer` kẹp sao/thời gian/key, `ProgressMerger` gộp (sao cao nhất, thời gian ngắn nhất, số lượt lớn nhất). Domain `Vocab/GameScoring`: flashcard/xếp chữ/viết theo tỉ lệ đúng ngay (≥ 90% → 3 sao, ≥ 60% → 2, câu đúng nhờ gợi ý tính ½), ghép cặp theo số lần sai (0 → 3, ≤ 3 → 2); hoàn thành lượt luôn ≥ 1 sao. API `POST /api/vocab/result` (server chấm + gộp với thành tích cũ, không lưu gì; flashcard chỉ tính lượt đủ mọi thẻ). Màn "xong lượt" của 4 trò hiện sao + "Thành tích sao mới!" / "Kỷ lục thời gian mới!"; trang chủ đề hiện sao, số lượt, kỷ lục ghép cặp từng trò; trang `/tu-vung` hiện tổng sao mỗi chủ đề (★ x/12).
- Kiểm tra: build ✅ 0 warning · format ✅ · test ✅ (Domain +39: ngưỡng sao, gợi ý, kỷ lục, kẹp giá trị, làm sạch/gộp `games`; Infrastructure +1 đọc bản schema 1 từ DB (chạy ở CI); Web +14: API kết quả + 10 trường hợp 400, migrate file sao lưu schema 1; E2E +1 migrate localStorage + sao ở 4 trò, trang chủ đề, trang danh sách).
- Chưa làm (có thể thêm sau nếu muốn): trò chơi chưa cộng XP/streak — chỉ lưu sao & kỷ lục.
- Tiếp theo: chờ người dùng học thử SNU 1A (T11.2) · T10.1 thử trên điện thoại

### 2026-12-15 — T12.4 Trò 4: Viết tiếng Hàn
- Đã làm: Domain `Vocab/WriteGame` — chấm sau khi gọn câu trả lời (NFC, chỉ giữ chữ + số, chữ thường → bỏ dấu cách, dấu câu, hoa/thường), chấp nhận mọi đáp án trong `answers` (`밑`/`아래`, `하나`/`한`…). Sai → so với đáp án gần nhất: khác số âm tiết thì báo số âm tiết; cùng độ dài thì chỉ tối đa 3 âm tiết sai theo phụ âm đầu / nguyên âm / patchim (VD "Âm tiết 2: 선 → 산 (nguyên âm ㅓ → ㅏ)", "thiếu patchim ㄱ"); gõ chữ Latin → nhắc bật bàn phím tiếng Hàn. Gợi ý = âm tiết đầu + số âm tiết. API `GET /api/vocab/{topic}/write` (chỉ id + nghĩa), `GET /api/vocab/{topic}/hint/{id}`, `kind = write` ở `/api/vocab/check` (đáp án, phiên âm, ghi chú, chỗ sai; câu trả lời rỗng = "Không biết"). Trang `/tu-vung/{slug}/viet`: ô gõ tự focus, Enter để kiểm tra/sang câu, Gợi ý, Không biết, đọc đáp án sau khi chấm, câu sai hỏi lại cuối lượt; tổng kết đúng ngay / đúng nhờ gợi ý / sai; hướng dẫn cài bàn phím tiếng Hàn. Cả 4 trò đã mở trên trang chủ đề.
- Kiểm tra: build ✅ 0 warning · format ✅ · test ✅ (Domain +29: gọn câu trả lời, đáp án thay thế, NFD, mô tả chỗ sai, đáp án gần nhất, gợi ý; Web +14: API viết/gợi ý/chấm, 4 trang trò chơi + 404; E2E +1 sai → gợi ý → đúng → tổng kết + axe).
- Tiếp theo: T12.5 Sao & tiến độ trò chơi

### 2026-12-15 — T12.3 Trò 3: Nghe và xếp chữ
- Đã làm: Domain `Vocab/BuildGame` — khối đáp án = âm tiết của dạng chuẩn (bỏ dấu cách/dấu câu); từ 1 âm tiết → phụ âm đầu + nguyên âm + patchim (VD 책 → ㅊ ㅐ ㄱ). Khối gây nhiễu (2, từ ≥ 4 âm tiết thì 3) tạo bằng cách đổi 1 thành phần sang chữ dễ nhầm (ㄱ↔ㅋ↔ㄲ, ㅓ↔ㅏ, ㅗ↔ㅜ, ㅐ↔ㅔ, patchim ㄴ↔ㅇ, thêm/bỏ patchim…), không trùng khối đúng; trộn không bao giờ ra đúng thứ tự đáp án; ô chia theo cụm từ (`비가 오다` → 2 + 2). Lượt ≤ 10 từ theo seed. Tách `Shuffler` dùng chung với ghép cặp. API `GET /api/vocab/{topic}/build` + `kind = build` ở `/api/vocab/check` (trả đáp án chuẩn, phiên âm, ghi chú sau khi trả lời). Trang `/tu-vung/{slug}/xep-chu`: nút nghe, nghĩa, ô trả lời (chạm để bỏ khối), khối để chọn, Xóa/Kiểm tra, kết quả + "hỏi lại cuối lượt", tổng kết "đúng ngay lần đầu" + danh sách từ cần ôn.
- Kiểm tra: build ✅ 0 warning · format ✅ · test ✅ (Domain +22: tách khối, gây nhiễu hợp lệ qua 100 seed, đáp án dạng chuẩn, chấm NFC; Infrastructure +3: 20 chủ đề/392 mục, mọi từ thật tạo được câu xếp chữ và màn ghép cặp; Web +6 API; E2E +1 sai → hỏi lại → điểm 3/4 + axe).
- Tiếp theo: T12.4 Viết tiếng Hàn

### 2026-12-15 — T12.2 Trò 2: Ghép cặp tính giờ
- Đã làm: Domain `Vocab/MatchGame` — sinh lượt theo seed: chủ đề ≤ 5 từ → 1 màn, nhiều hơn → 2 màn chia đều (tối đa 10 từ ngẫu nhiên), trong một màn không có 2 từ cùng chữ Hàn (분 "vị"/"phút", 묻다 "hỏi"/"chôn"); chấm cặp so nghĩa NFC. API `GET /api/vocab/{topic}/match?seed=` (từ chỉ có id/chữ Hàn/chữ đọc — nghĩa trộn riêng, không gắn với từ) + `POST /api/vocab/check` (`kind = meaning`, chỉ trả đúng/sai để người chơi thử lại; chủ đề/từ/kiểu sai hoặc câu trả lời > 200 ký tự → 400). Trang `/tu-vung/{slug}/ghep-cap`: màn hướng dẫn → bấm giờ, chạm từ (phát âm) rồi chạm nghĩa hoặc ngược lại, sai viền đỏ + cộng 3 giây, sang màn 2, kết quả tổng thời gian + số lần sai, chơi lại (lượt mới).
- Kiểm tra: build ✅ 0 warning · format ✅ · test ✅ (Domain +15: chia màn, hoán vị nghĩa, seed, không trùng chữ Hàn trong màn qua 200 seed, so nghĩa NFC; Web +11: API không lộ nghĩa trên từ, cùng seed cùng kết quả, 404/400; E2E +1 chơi trọn lượt có 1 lần sai + axe trang mới).
- Tiếp theo: T12.3 Nghe và xếp chữ

### 2026-12-15 — T12.1 Từ vựng theo chủ đề: dữ liệu, trang chủ đề, trò Flashcard
- Người dùng gửi file từ vựng tự soạn (bài 2–8) và yêu cầu ôn theo chủ đề bằng 4 trò chơi; chốt phương án: Flashcard → Ghép cặp tính giờ → Nghe và xếp chữ → Viết tiếng Hàn (giai đoạn 12 trong TASKS).
- Đã làm: `content/topics/*.json` — 20 chủ đề, 392 mục, giữ nguyên nghĩa của người dùng; từ có 2 dạng (`밑 / 아래`, `이거 / 이것`, `잔 / 컵`…) và số thuần Hàn (`하나` / `한`) có `answers` để chấp nhận cả hai khi gõ; mẫu `이 + N`, `N 주세요.` có đáp án chữ Hàn thuần. Phần trong ngoặc làm lộ đáp án (`Đi bộ (걸어요)`, `Tháng 6 (khác 육월)`) chuyển sang `note`. Domain `VocabTopic`/`TopicWord`, validator (slug = tên file, order/id không trùng, nghĩa không trùng trong chủ đề, đáp án phải có chữ Hàn), `IContentRepository.GetVocabTopicsAsync/GetVocabTopicAsync`. Trang `/tu-vung` (20 thẻ chủ đề), `/tu-vung/{slug}` (4 trò + danh sách từ, phiên âm, số bài, nút nghe), `/tu-vung/{slug}/flashcard` (lật thẻ, đảo chiều nghĩa trước, trộn thẻ, "Chưa nhớ" đưa thẻ về cuối, tổng kết "nhớ ngay lần đầu" + ôn lại thẻ chưa nhớ, phím tắt Space/←/→). Mục "Từ vựng" trên sidebar + thanh dưới (6 mục); sitemap thêm 21 trang.
- Kèm theo (PR riêng #70): nâng các gói Microsoft 10.0.15 → 10.0.16 do NuGet báo lỗ hổng làm restore lỗi.
- Kiểm tra: validator ✅ (34 file) · build ✅ 0 warning · test ✅ (Infrastructure +10: validate chủ đề, repository sắp theo order/slug lạ; Web +6: danh sách 20 chủ đề, trang chủ đề, JSON flashcard, 404; E2E +2 flashcard + axe 3 trang mới).
- Tiếp theo: T12.2 Ghép cặp tính giờ

### 2026-12-02 — Bảng phụ âm cuối (patchim) trong phần Hangul
- Người dùng yêu cầu. Đã làm: `Domain/Hangul/Batchim.cs` (tự biên soạn theo 표준 발음법 제8–11항): 7 âm đại diện ㄱ ㄴ ㄷ ㄹ ㅁ ㅂ ㅇ phủ đủ 16 phụ âm cuối đơn, mỗi chữ có ví dụ + cách đọc thực tế; 8 phụ âm cuối kép thường gặp. Trang mới `/hangul/patchim`: thẻ 7 âm (gợi ý đọc cho người Việt, nghe từng ví dụ), nối âm 연음 (6 ví dụ), bảng phụ âm cuối kép + ngoại lệ. Thẻ liên kết trên `/hangul`, sitemap thêm trang.
- Kiểm tra: build ✅ · format ✅ · test ✅ (Domain +5: đủ 16 chữ đúng một lần, ví dụ thật sự có phụ âm cuối đó, cách đọc dùng đúng âm đại diện, phụ âm cuối kép đọc đúng một trong hai chữ; Web +2; E2E axe thêm `/hangul/patchim`).

### 2026-12-02 — Bộ chọn giao diện sáng/tối trên mọi trang
- Người dùng yêu cầu. Trước đây chỉ chọn được ở `/styleguide`. Đã làm: partial `_ThemeSwitcher` (3 kiểu: `full` chữ — hồ sơ + styleguide; `sidebar` 3 biểu tượng màn hình/mặt trời/mặt trăng ở chân sidebar desktop; `header` 1 nút đổi vòng hệ thống → sáng → tối ở header mobile) + `_ThemeIcon`. Mục "Giao diện" mới ở `/profile`. `theme.js`: các bộ chọn trên cùng trang tự đồng bộ qua sự kiện `theme-changed`, thêm `cycle()`. Lưu và áp trước khi vẽ như cũ (`hanbit.settings.v1`).
- Kiểm tra: build ✅ · format ✅ · test ✅ (E2E +3: sidebar chọn tối giữ qua trang khác, nút header mobile đổi vòng, hồ sơ đổi thì sidebar theo).

### 2026-12-02 — T11.1 Khóa "Sơ cấp 1A (theo giáo trình SNU)": bài 1–2
- Người dùng gửi giáo trình 서울대 한국어 1A (PDF, chỉ đọc trên máy, không đưa vào repo) và chọn tạo **khóa riêng**. Đã làm: khóa `snu-1a` — Bài 1 `xin-chao` (안녕하세요?: 16 từ, 5 ngữ pháp, 10 bài tập) và Bài 2 `cai-nay-la-gi` (이거는 뭐예요?: 21 từ, 4 ngữ pháp, 10 bài tập). Bám theo **danh sách từ + điểm ngữ pháp** của sách; giải thích, ví dụ, bài tập tự viết (không chép hội thoại/bài đọc/nhân vật/hình). `content/grammar/snu-1a.json` thêm 6 điểm: câu chào, `N이/가 아닙니다`, `N이/가 있어요/없어요`, `이거/그거/저거는 N이에요`, `N 주세요`, `N하고 / 과·와`; dùng lại `은/는`, `이에요/예요`, `입니다`. Người dùng duyệt nghĩa 25 từ mới (`vocab-reviews.json`). Tên quốc gia không có trong 한국어기초사전 → chỉ xuất hiện trong ví dụ/bài tập. Trang mới `/learn` liệt kê các khóa; mục "Bài học" trỏ về `/learn`; sitemap thêm `/learn` + khóa mới.
- Kiểm tra: validator ✅ · build ✅ 0 warning · test ✅ (Web +2: danh sách khóa, khóa SNU đủ 2 bài và mở được; E2E axe thêm `/learn` + bài 2 SNU).
- Tiếp theo: người dùng học thử → T11.2 soạn bài 3–4

### 2026-11-29 — T10.1 PWA xem offline
- Đã làm: `sw.js` cache (vỏ app JS/CSS/lib lưu sẵn khi cài theo `GET /offline/assets.json`; trang HTML mạng trước ≤ 4 s rồi lưu, mất mạng → bản đã lưu → `/offline`; file tĩnh lưu theo đường dẫn bỏ `?v=`; bỏ qua /api, /internal, /tai-khoan, request ghi). `offline.js` (đăng ký SW mọi trang, store `network`, nút **Tải để xem offline** trên trang khóa học, danh sách trang đã lưu trên `/offline`) + `offline-cache.js` (không tác dụng phụ). Thanh báo offline trong layout; dashboard offline dùng số liệu lần trước (`hanbit.summary.v1`) + ghi chú; đăng xuất xóa trang đã lưu + số liệu lần trước. Manifest thêm `id`. E2E: service worker mặc định chặn, test PWA bật riêng.
- Kiểm tra: build ✅ 0 warning · format ✅ · test ✅ (Web +4 trang /offline, vỏ app (mọi file trả 200), nút tải, SW bỏ qua /api; E2E +5 với SW thật + chế độ offline của Chromium: trang đã mở chạy offline + thanh báo, trang chưa lưu → /offline có danh sách, tải khóa rồi mở bài **chưa từng xem** khi offline (Alpine + module chạy), dashboard số liệu lần trước, API không bị cache; axe thêm /offline).
- Tiếp theo: người dùng thử trên điện thoại (cài lên màn hình chính, tải khóa, bật chế độ máy bay)

### 2026-11-28 — Đóng giai đoạn 9 (nhắc học)
- Người dùng tạo lại cặp khóa VAPID (lần đầu đặt sai → `/health` Degraded nhờ bước kiểm tra khóa) + token; production `/health` Healthy, `/api/reminders` bật (401 khi chưa đăng nhập). Người dùng bật nhắc và gửi thử thành công. Workflow Reminders chạy tay thành công; lịch 15 phút tự chạy.
- Tiếp theo: chọn việc trong Backlog

### 2026-11-28 — T9.1 sửa: chẩn đoán lỗi đăng ký push
- Người dùng bật nhắc trên Android → "Registration failed - push service error" (dịch vụ push từ chối khi đăng ký). Đã làm: kiểm tra cặp khóa VAPID lúc khởi động (`WebPushCrypto.ValidateVapidKeys`: định dạng, 65/32 byte, khóa bí mật sinh đúng khóa công khai) + tự bỏ ngoặc/khoảng trắng khi dán; sai → tắt nhắc học + `/health` Degraded (mục `push`, không lộ khóa). JS: thử lại 1 lần, lỗi dịch ra tiếng Việt kèm hướng xử lý (Chrome bản mới, tắt VPN/chặn quảng cáo, cập nhật Dịch vụ Google Play).
- Kiểm tra: build ✅ · format ✅ · test ✅ (Infrastructure +9 kiểm tra khóa, Web +2 health, E2E +1).

### 2026-11-28 — T9.2 Gửi nhắc học tự động (chờ người dùng đặt token)
- Đã làm: Domain `ReminderPolicy` (tới giờ VN, trễ < 2 giờ, hôm nay chưa nhắc, **hôm nay chưa có XP**; nội dung theo chuỗi ngày + số thẻ đến hạn) + `VietnamTime.ToTime`; Application `ReminderJob` (ứng viên → quy tắc → giữ chỗ nguyên tử → gửi mọi thiết bị → xóa thiết bị hết hạn; không gửi được → trả chỗ để thử lại); `IReminderStore` thêm `GetCandidatesAsync`/`TryClaimAsync`/`ReleaseClaimAsync` (EF `ExecuteUpdate`). Web: `POST /internal/reminders/run` (Bearer token ≥ 32 ký tự, so sánh thời gian hằng; thiếu cấu hình → 404), robots `Disallow: /internal/`. `.github/workflows/reminders.yml` cron 15 phút 05:00–01:00 giờ VN, chờ Render thức (120 s, thử lại 3 lần), thiếu secret → bỏ qua. `render.yaml` thêm `Reminders__RunToken` (`sync: false`).
- Kiểm tra: build ✅ 0 warning · format ✅ · test ✅ (Domain +11 quy tắc + nội dung; Web +16: job chọn đúng người / chạy 2 lần gửi 1 lần / không có tiến độ vẫn nhắc / lỗi → trả chỗ + xóa thiết bị hết hạn, token đúng chuẩn Bearer, token ngắn coi như chưa đặt, tắt → 404; +1 cần DB ở CI: luồng đầy đủ với đồng hồ cố định 20:05 VN — sai token 401, chỉ nhắc người chưa học, chạy lại không nhắc đôi).
- Tiếp theo: người dùng tạo khóa VAPID + token, đặt trên Render + GitHub → bật nhắc trên điện thoại, "Gửi thử", chờ nhắc thật

### 2026-11-28 — T9.1 Nền tảng thông báo nhắc học (chờ người dùng tạo khóa VAPID)
- Đã làm: Domain `ReminderSettings` (giờ VN 05:00–23:00, bước 30 phút, mặc định 20:00), `PushMessage`/`PushDevice`; Application `IReminderStore`/`IPushSender` + `ReminderService` (chỉ nhận endpoint của FCM/Mozilla/WNS/Apple — chống SSRF; gửi thử, xóa thiết bị hết hạn); Infrastructure `WebPushCrypto` (RFC 8291 `aes128gcm` + RFC 8292 VAPID bằng ECDH/HKDF/AES-GCM/ECDSA có sẵn), `WebPushSender` (TTL 12 giờ, 404/410 → xóa), `EfReminderStore`, bảng `reminder_settings` + `push_subscriptions` (migration `AddReminders`, xóa tài khoản → xóa theo). Web: `ReminderFeature` (bật khi có tài khoản + `Push:PublicKey/PrivateKey`), `/api/reminders` (GET/PUT, subscriptions, subscriptions/remove, test). Trình duyệt: `/sw.js` (chỉ nhận push + mở trang khi bấm), `/manifest.webmanifest` + icon PNG 192/512/maskable/apple-touch/badge (render từ favicon.svg bằng Chromium headless), `reminders.js` + mục **Nhắc học** trên /profile (chọn giờ, Bật/Tắt/Gửi thử, hướng dẫn iPhone "Thêm vào Màn hình chính"). `render.yaml` khai báo `Push__PublicKey`/`Push__PrivateKey` (`sync: false`). Bỏ package `WebPush` (bản nháp `aesgcm`).
- Kiểm tra: build ✅ 0 warning · format ✅ · test ✅ (Domain +10 giờ nhắc; Infrastructure +10 — **khớp vector RFC 8291 Phụ lục A**, giải mã lại, chữ ký VAPID kiểm bằng khóa công khai, ánh xạ 201/404/410/429/500; Web +19 chống SSRF/khóa xấu/gửi thử/tắt khi thiếu cấu hình/manifest + sw.js, +4 cần DB ở CI; E2E +3 service worker đăng ký dưới CSP, manifest, tiện ích JS).
- Sau merge: CI trên `main` fail vì E2E `DashboardTests` (race aria-busy/x-show của Alpine) → Render không deploy. Sửa 2 race (dashboard skeleton, phản hồi bài tập `ShouldBeCorrectAsync`) bằng cách chờ trạng thái thay vì đọc ngay.
- Tiếp theo: người dùng tạo khóa VAPID + đặt biến Render → thử "Gửi thử" trên điện thoại → T9.2

### 2026-11-28 — T8.3 Đồng bộ tiến độ với tài khoản (gộp localStorage khi đăng nhập)
- Đã làm: `ProgressMerger` (Domain — gộp bài/thẻ/hoạt động, XP theo phần chênh từ lần đồng bộ trước), `IProgressStore` + `ProgressSyncService` (Application), `EfProgressStore` (jsonb, khóa dòng `FOR UPDATE`, thử lại khi trùng khóa), `GET/PUT /api/progress/sync` (404 khi tắt tài khoản, 401 khi chưa đăng nhập, CSRF). JS: `progress-sync.js` (nạp khi đã đăng nhập — gộp dữ liệu khách lần đầu, đồng bộ sau mỗi thay đổi, tài khoản khác → sao lưu + lấy bản của tài khoản, đăng xuất → đồng bộ rồi xóa máy), `progress-store.js` thêm trạng thái `hanbit.sync.v1` + cờ thay hẳn khi nhập file / xóa tiến độ. Meta `hanbit-user` khi đã đăng nhập; lộ trình cập nhật khi tiến độ tải về; hồ sơ ghi rõ tiến độ lưu trên tài khoản. T8.2 xác nhận: production đăng nhập Google được.
- Kiểm tra: build ✅ 0 warning · format ✅ · test ✅ (Domain +9 gộp, Web +5 service/tắt tài khoản, +6 cần DB ở CI: 401, thiếu CSRF → 400, hai máy gộp + gửi lại không cộng đôi + thay hẳn, tách tài khoản, dữ liệu xấu → 400; Infrastructure +1 DB: 10 cập nhật song song không mất; E2E +5 `progress-sync.js` với API giả).
- Production: người dùng thử đăng nhập 2 máy (điện thoại + máy tính) → đồng bộ được ✅
- Tiếp theo: chọn việc trong Backlog

### 2026-11-28 — T8.2 Identity + đăng nhập Google (chờ người dùng tạo OAuth client)
- Đã làm: package `Identity.EntityFrameworkCore` + `DataProtection.EntityFrameworkCore` (Infrastructure), `Authentication.Google` (Web) — 10.0.15. `HanbitDbContext` → `IdentityDbContext<AppUser>` (`AppUser`: `DisplayName`, `CreatedAt`, `LastSignInAt`) + `IDataProtectionKeyContext` (`data_protection_keys`), FK `learner_progress` → tài khoản (xóa tài khoản → xóa tiến độ); migration `AddIdentity`. `Hosting/AccountServices.cs`: bật khi có DB + Google OAuth; cookie, 401 cho API, `ExternalAccountService` (tìm/tạo tài khoản từ Google, cập nhật tên + lần đăng nhập), `AppUserClaimsPrincipalFactory` (claim `display_name`), `AuthenticatedApiAntiforgeryFilter`. `AccountController` `/tai-khoan/dang-nhap` · `POST /tai-khoan/google` · `/tai-khoan/google-callback` · `POST /tai-khoan/dang-xuat` (chống open redirect). `GET /api/account/me`. UI: trang đăng nhập (nút Google + ghi chú quyền riêng tư), `_AccountMenu` (sidebar + header: chữ cái đầu + tên + Đăng xuất / nút Đăng nhập), thẻ tài khoản trên `/profile`, meta CSRF; `api.js` (`apiFetch`) thay `fetch` ở mọi module gọi API. `render.yaml` khai báo 2 biến Google (`sync: false`). Giảm retry Npgsql 5×5 s → 3×2 s (DB hỏng làm app khởi động chậm ~25 s).
- Kiểm tra: build ✅ 0 warning · format ✅ · test ✅ (Web +13: tắt khi thiếu cấu hình/thiếu DB, filter CSRF; +6 cần DB chạy ở CI: trang đăng nhập, POST → chuyển hướng Google với client_id + /signin-google, khóa Data Protection lưu DB, thiếu token → 400, tạo/tìm tài khoản, đăng xuất, chống open redirect).
- Tiếp theo: người dùng tạo OAuth client Google + đặt biến trên Render → thử đăng nhập thật → T8.3

### 2026-11-28 — T8.1 hoàn tất: production kết nối Neon
- Người dùng tạo Neon (vùng Singapore) + đặt `ConnectionStrings__Hanbit` trên Render (khai báo `sync: false` trong `render.yaml`, PR #56). Lần đầu dán chuỗi dạng URL `postgresql://…` → `/health` **Degraded** (Npgsql không đọc URL) → đổi sang định dạng **.NET** (`Host=…;Database=…;Username=…;Password=…;SSL Mode=Require`) → `/health` **Healthy** ổn định (5/5, < 0,31 s).
- Ghi chú: `Degraded` = có cấu hình DB nhưng không kết nối được (chế độ khách vẫn chạy); không có biến → không kiểm tra DB.
- Tiếp theo: T8.2

### 2026-11-28 — T8.1 PostgreSQL (Neon) + EF Core + migration Initial (chờ người dùng kết nối Neon)
- Quyết định: database dùng **Neon free** (không hết hạn, vùng Singapore) thay cho Render free Postgres (hết hạn 30 ngày rồi xóa dữ liệu) — người dùng đồng ý 2026-11-28.
- Đã làm: package `Npgsql.EntityFrameworkCore.PostgreSQL` 10.0.4 + `Microsoft.EntityFrameworkCore.Design` 10.0.15 (Infrastructure) — nâng mọi package Microsoft 10.0.12 → 10.0.15 cho khớp (tránh NU1605); local tool `dotnet-ef` 10.0.15 (`dotnet-tools.json`). `Infrastructure/Persistence`: `HanbitDbContext` + `LearnerProgressRecord` (bảng `learner_progress`, `data jsonb`), `DesignTimeDbContextFactory`, `AddPersistence` (retry lỗi tạm thời), migration `Initial` (`.editorconfig`: thư mục Migrations là generated code). Web `Hosting/DatabaseServices.cs`: DB **tùy chọn** theo `ConnectionStrings:Hanbit` — không có → chế độ khách như MVP; có → `DatabaseMigrator` áp migration khi khởi động (lỗi chỉ log), health check `database` (Degraded, tối đa 3 s). User-secrets cho `Hanbit.Web` (máy dev). CI: service container `postgres:17` + `HANBIT_TEST_DB`, bước kiểm tra `has-pending-model-changes`.
- Kiểm tra: build ✅ 0 warning · format ✅ · test ✅ (Infrastructure +4: model khớp migration, Initial đầu tiên, mapping snake_case/jsonb, **áp migration + đọc/ghi jsonb trên PostgreSQL thật** — chạy ở CI, bỏ qua trên máy dev chưa có DB; Web +2: không cấu hình → không đăng ký DbContext; DB lỗi → `/health` Degraded trong ≤ 3 s, trang vẫn chạy).
- Tiếp theo: người dùng tạo Neon + đặt `ConnectionStrings__Hanbit` trên Render → xác nhận `/health` → T8.2

### 2026-11-24 — T7.6 Tối ưu cold start + 4G (chờ đo thực tế)
- Đo production trước khi sửa (warm): `/` TTFB 0,30 s / 22 KB, `/hangul` 0,68 s / 88 KB, bài học 1,42 s / 87 KB — HTML **không nén**, request bài học đầu tiên phải đọc tệp từ vựng 1,3 MB. Domain: giữ `hanbit.onrender.com` (người dùng chọn).
- Đã làm: **nén Brotli/Gzip** cho HTML/JSON động (`AddResponseCompression`, mức Fastest, bật cho HTTPS — không có bí mật/token theo người dùng nên không có rủi ro BREACH; file tĩnh vẫn do `MapStaticAssets` nén sẵn). JSON API giữ nguyên chữ Việt/Hàn (`JavaScriptEncoder` UnicodeRanges.All, vẫn mã hóa `< > &`) → nhỏ hơn, nén tốt hơn. `Hosting/ContentWarmup` (BackgroundService) nạp sẵn Hangul/khóa/bài/từ vựng/ngữ pháp vào cache khi khởi động, ghi log thời gian. Dockerfile publish **ReadyToRun** (`-r linux-x64`) → ít JIT lúc khởi động.
- Kiểm tra: build ✅ 0 warning · format ✅ · test ✅ 716/716 (Web +6: HTML/JSON nén br/gzip nhỏ hơn ≥ 2 lần và giải nén đúng, không Accept-Encoding thì không nén, warmup đăng ký + chạy không lỗi); CI `docker` build image ReadyToRun.
- Vấn đề / ghi chú: cold start của Render free chủ yếu do hạ tầng → câu hỏi 14 (đo trên 4G + chọn cách giữ thức).
- Tiếp theo: chờ người dùng (câu hỏi 13, 14)

### 2026-11-24 — T7.5 Rà soát giấy phép krdict
- Đã làm: đối chiếu CC BY-SA 2.0 KR: (1) ghi tác giả/nguồn/giấy phép — footer mọi trang, `/nguon-du-lieu`, link mục từ gốc ở màn học + ôn tập, `sourceUrl` trong API ✅; (2) nêu thay đổi — trang nguồn dữ liệu ✅; (3) **chia sẻ cùng giấy phép** — trước chỉ cam kết bằng chữ → thêm mục **Tải dữ liệu** trên `/nguon-du-lieu` + `GET /nguon-du-lieu/tai-xuong/{tên}` (danh sách cố định: `krdict-beginner.json`, `vocab-reviews.json`, `LICENSE-DATA.md`; tải dạng attachment; tên khác → 404, chống path traversal) — không dẫn link repo GitHub để khỏi lộ tài khoản cá nhân; (4) không dùng tệp đa phương tiện krdict ✅; (5) thư viện bên thứ ba: Alpine/Tailwind MIT, font OFL (cả ảnh OG), axe MPL-2.0 chỉ ở test ✅. `content/LICENSE-DATA.md` thêm link từng từ, mục tải về, ngày rà soát.
- Kiểm tra: build ✅ 0 warning · format ✅ · validator ✅ · test ✅ (Web +7 tải dữ liệu/whitelist/link; Infrastructure +1: mọi mục từ có nguồn 한국어기초사전 + CC BY-SA 2.0 KR + URL khớp mã; axe trang nguồn dữ liệu sạch).
- Tiếp theo: T7.6

### 2026-11-24 — T7.4 Accessibility (axe), SEO, OG image, sitemap
- Đã làm: **axe** — thêm `Deque.AxeCore.Playwright` 4.14.0 (MPL-2.0, chỉ project E2E — người dùng duyệt); `AccessibilityTests` chạy WCAG 2.0/2.1 A+AA + best-practice trên 10 trang × sáng/tối + trạng thái tương tác (bài tập, phản hồi, quiz Hangul, thẻ đã lật), fail khi có lỗi serious/critical. Sửa lỗi axe tìm ra: link trong đoạn văn chỉ phân biệt bằng màu → **luôn gạch chân** (footer, nguồn krdict, breadcrumb, hồ sơ); nhãn không chứa chữ hiển thị → ô chữ Hangul "ㄱ g/k 기역 — bấm để nghe", nút chậm "Nghe chậm 0.7×: …". **SEO** — `Site:BaseUrl` (Production `https://hanbit.onrender.com`; Development lấy từ request): canonical (bỏ query), Open Graph (title/description/url/image 1200×630/locale vi_VN/site_name), `twitter:card`, `theme-color` sáng/tối, favicon SVG (`wwwroot/favicon.svg`), `noindex` cho dashboard/ôn tập/hồ sơ/styleguide/trang lỗi. `SeoController`: `/robots.txt` (chặn `/api/`, trỏ sitemap) + `/sitemap.xml` (13 URL công khai sinh từ nội dung). Ảnh OG `wwwroot/img/og-image.png` (chụp bằng Playwright từ HTML theo token màu + font Be Vietnam Pro/Noto Serif KR — OFL).
- Kiểm tra: build ✅ 0 warning · format ✅ · test ✅ 702/702 (Web +11 SEO; E2E +21 axe).
- Tiếp theo: T7.5

### 2026-11-24 — T7.3 Rate limiting, security headers, Cache-Control
- Đã làm: `Hosting/HttpHardening.cs`: **rate limiting** `/api/*` (Fixed window theo IP, `RateLimit:ApiPermitPerMinute` — Production 120/phút, Development 100.000 để test; vượt → 429 `application/problem+json` tiếng Việt + `Retry-After`; trang không bị giới hạn; dùng `Microsoft.AspNetCore.RateLimiting` có sẵn). **Security headers** mọi phản hồi: `nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy`, `Permissions-Policy`, `COOP`; HTML thêm **CSP** (`default-src 'self'`; script `'self' 'unsafe-eval'` (Alpine bản chuẩn cần) + **SHA-256** của script theme nội tuyến — `Hosting/InlineScripts.cs`; style `'unsafe-inline'` + Google Fonts/jsDelivr; font CDN; `connect-src 'self'`; `object-src 'none'`; `frame-ancestors 'none'`). **Cache-Control**: file tĩnh có `?v=` (asp-append-version) → `public, max-age=31536000, immutable`; không `?v=` (module import) → `no-cache` + ETag; HTML → `no-cache`; API → `no-store`. **WebEncoderOptions** `UnicodeRanges.All`: HTML không còn `&#x…;` cho tiếng Việt/Hàn (đề xuất từ T0.6).
- Kiểm tra: build ✅ 0 warning · format ✅ · test ✅ (Web +6: header, CSP chứa đúng mã băm script nội tuyến duy nhất, cache 3 loại, 429 + Retry-After, HTML không mã hóa; E2E +10: 9 trang chính không vi phạm CSP + Alpine chạy + gọi API, script theme chạy dưới CSP).
- Vấn đề / ghi chú: `'unsafe-eval'` là bắt buộc với Alpine bản chuẩn (chuyển sang bản CSP của Alpine cần viết lại toàn bộ biểu thức trong template — không làm ở MVP).
- Tiếp theo: T7.4

### 2026-11-24 — T7.2 E2E 3 luồng chính
- Đã làm: `tests/Hanbit.E2E/CriticalFlowsTests.cs` — đi như người dùng qua giao diện + kiểm tra localStorage: (1) **mobile** trang chủ → "Bắt đầu miễn phí" → "Học nhóm này" (nguyên âm) → nghe chữ ㅏ (아) → học 10 chữ → quiz 10 câu → +XP, `hangul/nguyen-am` hoàn thành → bottom nav Tổng quan: streak 1, gợi ý bài 1; (2) **desktop** lộ trình → bài 1 → làm đủ 14 bài tập → tiến độ (bài hoàn thành, 14 thẻ, XP) → về lộ trình + reload: bài 1 ✓, bài 2 mở; (3) học bài 1 → dời hạn thẻ về quá khứ ("thời gian trôi") → dashboard "Ôn tập (14 thẻ)" → ôn hết bằng Space + phím 3 → không còn thẻ đến hạn, 14 lượt ôn → dashboard "Ôn tập".
- Kiểm tra: build ✅ 0 warning · format ✅ · test ✅ 655/655 (E2E +3, chạy lặp 3 lần ổn định).
- Tiếp theo: T7.3

### 2026-11-24 — T7.1 /profile: thống kê từ đã thuộc + lịch streak
- Đã làm: Domain `ProgressStatsCalculator` (`WordStatus` Learning/Mastered — ngưỡng 21 ngày; `LevelOf` XP → mức 0–4; lịch 17 tuần bắt đầu thứ Hai tới hôm nay; tổng lượt ôn, số ngày có học, streak). API `POST /api/progress/stats` `{ cards, activity }` → `{ masteredWords, learningWords, totalReviews, activeDays, streak, calendar[], words[] (≤ 500, đã thuộc trước), today }`. `/profile`: Lịch học (heatmap 7 hàng × tuần, một màu nhấn 4 mức `secondary/25…100`, tooltip ngày/XP/lượt ôn, chú thích Ít→Nhiều, cuộn ngang trong khung trên mobile), streak hiện tại/dài nhất, số ngày học + lượt ôn, ô Đã thuộc/Đang học, danh sách từ lọc Tất cả/Đã thuộc/Đang học (ngày ôn tiếp theo). `profile.js` thêm Alpine `profileStats` (làm mới khi tiến độ đổi).
- Kiểm tra: build ✅ 0 warning · format ✅ · test ✅ 652/652 (Domain +13; Web +1; E2E +2) · ảnh chụp OK.
- Tiếp theo: T7.2

### 2026-11-24 — T6.4 Số thẻ đến hạn trên dashboard + điều hướng
- Đã làm: nút Ôn tập trên dashboard hiện **"Ôn tập (n thẻ)"** khi có thẻ đến hạn (PRD §6 luồng 2; ô "Thẻ cần ôn" + dòng "Hôm nay ôn n thẻ" đã có từ T5.4). Partial `_DueBadge` (số thẻ đến hạn từ store `progress`, ẩn khi 0, tối đa "99+", `aria-label` "n thẻ cần ôn") cạnh mục "Ôn tập" trên sidebar và trên icon ở thanh điều hướng dưới đáy.
- Kiểm tra: build ✅ 0 warning · format ✅ · test ✅ (E2E +3: desktop ô số + nút + huy hiệu sidebar = 2; mobile huy hiệu bottom nav = 2; không có thẻ → huy hiệu ẩn, nút "Ôn tập") · ảnh chụp OK.
- Vấn đề / ghi chú: **Giai đoạn 6 xong.**
- Tiếp theo: (chờ người dùng) T7.1

### 2026-11-24 — T6.3 Trang /review + review-session.js
- Đã làm: `ReviewController` (`/review`) + `Views/Review/Index`: trạng thái đang tải / chưa có thẻ (CTA học bài mới) / lỗi (thử lại) / đang ôn / xong. Flashcard: mặt trước chữ Hàn + nút nghe; bấm "Lật thẻ" hoặc **Space** → mặt sau (nghĩa, romanization, từ loại, Hán tự, ví dụ, nguồn krdict) với hiệu ứng lật 3D 280ms chỉ khi `motion-safe` (`--animate-flip-in` trong `Styles/input.css`). GradeButtons 4 mức + khoảng ôn (`intervalLabel`: Ngay / n ngày / tháng / năm), **phím 1–4** chỉ sau khi lật. `review-session.js` (Alpine `reviewSession`): tải thẻ đến hạn (tối đa 50), chấm qua API, "Quên" → đưa thẻ đã lập lịch lại xuống cuối phiên (previews từ server), tổng kết lượt ôn + XP + streak, "Ôn tiếp". `progress-store.js`: `mergeReviewResult`/`applyReviewResult`. `POST /api/reviews/grade` trả thêm `previews`.
- Kiểm tra: build ✅ 0 warning · format ✅ · test ✅ 633/633 (Web +2; E2E +5: trạng thái trống, Space lật + nhãn khoảng ôn, phiên đủ với phím 1/3 + nút, thẻ Quên quay lại cuối → localStorage: 4 XP, 4 lượt ôn, không còn thẻ đến hạn; phím đánh giá bị bỏ qua khi chưa lật; không cuộn ngang 320px) · ảnh chụp OK.
- Vấn đề / ghi chú: màu 4 nút đánh giá — câu hỏi 13.
- Tiếp theo: T6.4

### 2026-11-24 — T6.2 API ôn tập
- Đã làm: Application `Reviews/ReviewService`: `DueAsync` (thẻ từ vựng đến hạn ≤ hiện tại, bỏ trùng, sớm nhất trước, chỉ từ còn trong nội dung + đã duyệt, giới hạn 1–200 (mặc định 50), `Total` = tổng đến hạn; kèm `PreviewIntervals`), `Grade` (`Sm2Scheduler.Schedule` + 1 XP + 1 lượt ôn hôm nay giờ VN + streak). `ReviewsApiController`: `POST /api/reviews/due` `{ cards, limit }` → `{ total, items[{ card, word (VocabDto), previews{again,hard,good,easy} }], today }`; `POST /api/reviews/grade` `{ card, grade, activity }` → `{ card, activity, xp, streak }` (thiếu thẻ/mức sai → 400).
- Kiểm tra: build ✅ 0 warning · format ✅ · test ✅ (Web +8 integration: lọc + sắp xếp + nội dung từ + preview, giới hạn/total, rỗng, Good lập lịch + XP/lượt ôn/streak, chuỗi "again", 400).
- Tiếp theo: T6.3

### 2026-11-24 — T6.1 Sm2Scheduler
- Đã làm: Domain `Srs/Sm2Scheduler`: `ReviewGrade` (Again 0 / Hard 1 / Good 2 / Easy 3), `Schedule(card, grade, now)` thuần theo quy ước ở Quyết định, `PreviewIntervals` (khoảng ôn của từng mức — cho nút đánh giá). Ease làm tròn 2 chữ số, NaN → mặc định 2,5.
- Kiểm tra: build ✅ 0 warning · format ✅ · test ✅ (Domain +17: Again, 3 mức ở lần 1/lần 2/thẻ trưởng thành, biên ease 1,3/5, khoảng 3650, Again rồi Good bắt đầu lại 1 ngày, đến hạn 00:00 giờ VN khi gần nửa đêm UTC, preview).
- Tiếp theo: T6.2

### 2026-11-24 — T5.5 Xuất/nhập tiến độ + POST /api/progress/validate
- Đã làm: Domain `ProgressSanitizer` (kẹp giới hạn thay vì từ chối: ease 1,3–5, interval 0–3650, lặp 0–1000, điểm 0–100, XP ≥ 0, ngày tương lai → hiện tại; bỏ key bài sai mẫu `khóa/bài`, thẻ rỗng/trùng, key thẻ = itemId; hoạt động gộp trùng ngày, bỏ ngày tương lai/quá 365 ngày; trả cảnh báo tiếng Việt). Application `ProgressImporter` (kiểm tra `schemaVersion` → chuỗi migrate theo phiên bản (schema 1 là bản đầu, chưa có bước) → đọc `LearnerProgress` → làm sạch; schema mới hơn/thiếu/sai kiểu → lỗi). API `POST /api/progress/validate` (thân = file sao lưu, ≤ 5 MB) → `{ progress, warnings }` hoặc 400. `progress-store.js`: `backupFileName` (`hanbit-backup-YYYYMMDD.json`), `exportJson`, `replaceProgress`, `clearProgress`. Trang `/profile` (`ProfileController` + `profile.js`): số liệu (XP, bài xong, từ đã học), Xuất tiến độ (tải file), Nhập tiến độ (server kiểm tra → khung xác nhận so sánh hiện tại/tệp + cảnh báo → Khôi phục/Hủy), Xóa tiến độ có xác nhận.
- Kiểm tra: build ✅ 0 warning · format ✅ · test ✅ 601/601 (Domain +8 sanitizer; Web +9: hợp lệ giữ nguyên, kẹp giá trị + cảnh báo, schema 99/thiếu/không phải object/sai kiểu/không phải JSON → 400, trang /profile; E2E +3: **xuất → xóa → nhập → khôi phục đúng** + lộ trình vẫn ✓, tệp sai → báo lỗi không ghi đè, tệp bị sửa → cảnh báo rồi kẹp) · ảnh chụp OK.
- Vấn đề / ghi chú: **Giai đoạn 5 xong.**
- Tiếp theo: (chờ người dùng) T6.1

### 2026-11-24 — T5.4 Dashboard, CourseMap, StreakBadge đọc tiến độ thật
- Đã làm: Domain `ProgressSummaries.Summarize` (streak, XP hôm nay, tổng XP, thẻ đến hạn, số từ đã học, số bài/nhóm hoàn thành) + `LessonCompletion.CompleteHangulQuiz` (XP 5 + 1/câu đúng, không tạo thẻ). Application `Progress/ProgressService` (tóm tắt + bài kế tiếp = bài đầu chưa xong; chấm lại quiz Hangul). API `POST /api/progress/summary` (+ `isNewLearner`, `nextLesson`, `today`) và `POST /api/hangul/quiz/complete` (key `hangul/{nhóm}`, cùng dạng phản hồi hoàn thành bài). JS: `progress-summary.js` (store Alpine `progress`, gọi tóm tắt 1 lần/trang, làm mới khi tiến độ đổi); `dashboard.js` đọc store (người học mới → Học Hangul, đã học → bài kế tiếp); partial `_StreakBadge` (🔥 n, link /dashboard) ở sidebar + header mobile; quiz Hangul gửi kết quả → lưu, hiện +XP + chuỗi ngày. CourseMap đọc tiến độ từ T5.3.
- Kiểm tra: build ✅ 0 warning · format ✅ · test ✅ (Domain +3; Web +7 integration đồng hồ cố định; E2E +2: quiz Hangul → +XP → dashboard streak 1, XP hôm nay ≥ 5, CTA bài 1, badge sidebar 1; người mới → badge 0, CTA Hangul).
- Tiếp theo: (tạm dừng theo yêu cầu người dùng) T5.5

### 2026-11-24 — T5.3 progress-store.js
- Đã làm: `wwwroot/js/progress-store.js` — nơi duy nhất chạm localStorage: `load` (khóa `hanbit.progress.v1`; kiểm tra cấu trúc; JSON hỏng / khác SchemaVersion → cất bản gốc vào `hanbit.progress.backup.<thời điểm>`, dùng tiến độ trống, `issue()` = corrupt/version), `save` (localStorage bị chặn/đầy → giữ trong bộ nhớ trang, `issue()` = unavailable; phát sự kiện `hanbit:progress-changed`), `mergeLessonResult`/`applyLessonResult` (bản ghi bài, upsert thẻ theo itemId, thay hoạt động, cộng XP), `completedLessons`, `lessonContext`, `loadSettings`/`saveSettings` (`hanbit.settings.v1`). `ui.js` báo toast khi dữ liệu bị làm mới / không lưu được. Màn học: kết thúc → `POST /complete` với mọi câu trả lời + phần tiến độ liên quan → lưu; màn tổng kết hiện **+XP** và **🔥 chuỗi ngày**, lỗi → nút "Lưu lại". CourseMap đọc bài đã hoàn thành → mở khóa bài sau. Theme sáng/tối lưu qua store + script `<head>` chỉ đọc để áp trước khi vẽ (ngoại lệ đã chốt).
- Kiểm tra: build ✅ 0 warning · format ✅ · test ✅ (E2E +5: học xong → localStorage có bài hoàn thành, 14 thẻ, XP → **reload** lộ trình: bài 1 ✓, bài 2 mở, bài 3 khóa; JSON hỏng + version 99 → toast, sao lưu bản gốc, trang vẫn chạy; `mergeLessonResult`; theme giữ sau reload).
- Tiếp theo: T5.4

### 2026-11-24 — T5.2 SubmitLessonHandler + POST /api/lessons/{c}/{l}/complete
- Đã làm: Domain `LessonCompletion.Complete` (điểm %, giữ điểm cao nhất, XP theo `XpRules`, mọi từ của bài thành thẻ — từ sai đến hạn ngay, từ khác 00:00 ngày mai giờ VN; thẻ đã có không bị đặt lại, thẻ của từ sai được đưa về hạn ngay; cộng hoạt động + tính streak). Application `SubmitLessonHandler` **chấm lại mọi câu trả lời ở server** (bài thiếu câu trả lời = sai), "hôm nay" qua `IClock`. Endpoint `POST /api/lessons/{c}/{l}/complete` `{ answers[{exerciseId, answer}], previous, cards, activity }` → `{ lessonKey, lessonRecord, newCards, activity, xp, streak, correct, total, score, today }`; giới hạn kích thước (≤ 200 câu, ≤ 20.000 thẻ, ≤ 396 ngày) → 400; bài lạ → 404. MVC JSON: enum chuỗi camelCase.
- Kiểm tra: build ✅ 0 warning · format ✅ · test ✅ (Domain +8; Web +7 integration với đồng hồ cố định 01:00 giờ VN: chấm lại, XP, 14 thẻ / 6 thẻ đến hạn ngay, giữ điểm cao nhất, enum camelCase, 404/400).
- Tiếp theo: T5.3

### 2026-11-24 — T5.1 Model tiến độ + IClock + XpRules + StreakCalculator
- Đã làm: Domain `Progress/`: `LearnerProgress` (SchemaVersion 1, `Empty`, `LessonKey`), `LessonRecord`/`LessonStatus`, `ReviewCard` (giới hạn ease 1.3–5, interval ≤ 3650), `ItemType`, `DailyActivity`; `XpRules` (theo quyết định người dùng); `StreakCalculator` (`Calculate` → current/longest/activeToday — hôm nay chưa học vẫn giữ chuỗi từ hôm qua; `AddActivity` cộng dồn theo ngày, giữ 365 ngày); `VietnamTime` (Asia/Ho_Chi_Minh, thiếu dữ liệu múi giờ → UTC+7 cố định). Application `IClock` (`Today` theo giờ VN); Infrastructure `SystemClock` (TimeProvider) đăng ký DI.
- Kiểm tra: build ✅ 0 warning · format ✅ · test ✅ (Domain +24: XP, streak gồm khoảng trống/ngày 0 XP/ngày tương lai, cắt 365 ngày, qua nửa đêm giờ VN; Infrastructure +1 SystemClock).
- Tiếp theo: T5.2

### 2026-11-24 — T4.6 Màn tổng kết bài học
- Đã làm: `ExerciseGenerator.VocabIdFor` (bài sinh 1 từ → id từ vựng; nối cặp/bài tự soạn → null); `POST /api/exercises/check` trả thêm `vocabId` (chỉ sau khi chấm — gửi trong đề sẽ lộ đáp án bài Việt→Hàn). Runner JSON thêm `nextSlug`. `lesson-runner.js`: `summarize(answers, vocab)` (điểm %, đúng/tổng, từ cần ôn lại không trùng, số bài sai khác), ngưỡng `GREAT_SCORE` 80%. Màn tổng kết: 🎉/💪 + lời nhắn theo điểm, % lớn, đúng x/y, danh sách **từ cần ôn lại** (nút nghe, chữ Hàn, nghĩa), số bài sai khác, nút Học lại / Bài tiếp theo / Về lộ trình. XP + lưu tiến độ ở giai đoạn 5.
- Kiểm tra: build ✅ 0 warning · format ✅ · test ✅ 525/525 (Domain +7 `VocabIdFor`; Web +1 `vocabId` chỉ cho bài sinh 1 từ; E2E +1 `summarize` + màn tổng kết sau 14 bài: tổng, %, link bài tiếp theo/lộ trình) · ảnh chụp OK.
- Vấn đề / ghi chú: **Giai đoạn 4 xong.**
- Tiếp theo: (chờ người dùng) T5.1

### 2026-11-24 — T4.5 UI match_pairs, reorder, type_answer
- Đã làm: `Learn/Lesson` + `lesson-runner.js` hỗ trợ đủ 5 loại. **Nối cặp**: chạm trái rồi phải, cặp đã nối hiện số thứ tự (không dùng thêm màu), chạm lại để gỡ, đủ cặp mới bật "Kiểm tra" → gửi `pairs`. **Sắp xếp**: chạm mảnh ở ngân hàng để thêm vào câu, chạm mảnh trong câu để trả lại, đủ mảnh mới kiểm tra → gửi `tokens`. **Gõ**: ô nhập `lang=ko` tự focus, tắt autocomplete/spellcheck, Enter để kiểm tra, ghi chú bàn phím 두벌식 → gửi `text`. Trạng thái reset khi sang bài.
- Kiểm tra: build ✅ 0 warning · format ✅ · test ✅ (E2E: đi hết 14 bài của bài 1 đủ 5 loại; nối đúng + gỡ cặp; sắp xếp đúng + trả mảnh; gõ có khoảng trắng/dấu câu thừa vẫn đúng) · ảnh chụp nối cặp OK.
- Tiếp theo: T4.6

### 2026-11-24 — T4.4 Màn học /learn/{c}/{l} + lesson-runner.js
- Đã làm: `LearnController.Lesson` (qua `LessonService`, không có → 404) + `LessonPageViewModel` (JSON cho runner: bài tập DTO **không đáp án**, nhúng `<script type="application/json" id="lesson-data">`, System.Text.Json mã hóa `<>` an toàn). View `Learn/Lesson`: LessonProgressBar (nút thoát ✕ về lộ trình + thanh % theo tổng bước), từ vựng từng thẻ (chữ Hàn lớn, romanization + phát âm, `<audio-button>` thường/chậm, nghĩa, từ loại, Hán tự, 2 ví dụ, link nguồn krdict), ngữ pháp từng thẻ (mẫu, nghĩa, giải thích, ví dụ có nút nghe), bài tập `multiple_choice` + `listen_choose` (tự đọc khi hiện, nút Nghe/Nghe chậm; chấm `POST /api/exercises/check`; đúng/sai có icon ✓/✗ + "Gần đúng rồi! Đáp án là …" + giải thích), màn kết thúc tạm (x/y đúng). `wwwroot/js/lesson-runner.js` (Alpine `lessonRunner`; `SUPPORTED_TYPES` lọc loại chưa có UI — T4.5).
- Kiểm tra: build ✅ 0 warning · format ✅ · test ✅ (Web +6: thẻ từ vựng/ngữ pháp, JSON nhúng không lộ đáp án, nav, 404; E2E +4: stepper, làm hết 10 bài chọn đáp án có phản hồi → kết thúc, bài nghe tự đọc, không cuộn ngang 320px) · ảnh chụp OK.
- Tiếp theo: T4.5

### 2026-11-24 — T4.3 API bài học + chấm bài
- Đã làm: Application `Lessons/LessonService` (`GetAsync`: khóa + bài phải có trong mục lục, từ vựng đã duyệt theo thứ tự `vocab_ids`, ngữ pháp, bài tự soạn + 7 bài sinh; `CheckAsync` → `CheckOutcome` Checked/NotFound/InvalidAnswer; đăng ký Scoped). `PartOfSpeechNames.Vietnamese` chuyển vào Domain (tool duyệt nghĩa dùng lại). `Models/Learn/LessonDtos.cs`: `LessonDto`/`VocabDto` (romanization tính bằng `RomanizationService`, từ loại tiếng Việt, link nguồn krdict)/`GrammarDto`/`ExerciseDto` (không đáp án, không giải thích; nối cặp xáo riêng 2 cột, sắp xếp xáo khác thứ tự đúng, seed theo id bài tập). `LessonsApiController`: `GET /api/lessons/{c}/{l}` (404 nếu không có), `POST /api/exercises/check` `{ course, lesson, exerciseId, answer: { index | pairs | tokens | text } }` → `{ correct, correctAnswer, explanationVi }` (404 bài tập lạ, 400 thiếu/sai dạng câu trả lời).
- Kiểm tra: build ✅ 0 warning · format ✅ · test ✅ (Web +13 integration: nội dung bài, JSON không có trường đáp án, xáo mảnh/cột, 404/400, chấm 5 loại, mỗi bài sinh đúng 1 lựa chọn đúng).
- Tiếp theo: T4.4

### 2026-11-24 — T4.2 ExerciseGenerator + AnswerChecker (Domain/Learning)
- Đã làm: `TextNormalizer` (NFC → gộp khoảng trắng → bỏ dấu câu hai đầu → chữ thường). `AnswerChecker.Check(exercise, answer)` cho 5 loại (`ChoiceAnswer` / `PairsAnswer` (mọi thứ tự) / `OrderAnswer` (so chuỗi ghép) / `TextAnswer` (so với `accepted_answers` sau chuẩn hóa)) → `CheckResult(correct, correctAnswer hiển thị, explanation)`; sai loại câu trả lời → null. `ExerciseGenerator.Generate(course, lesson, vocab)`: seed FNV-1a của "khóa/bài" (ổn định giữa các lần chạy) → 7 bài `gen-*`: 2 Hàn→Việt, 2 Việt→Hàn, 2 nghe→nghĩa, 1 nối 5 cặp; nghĩa dùng `ShortMeaning` (nghĩa đầu, trước ";"); nhiễu không trùng nghĩa đáp án (VD 형/오빠 cùng "anh"); < 4 nghĩa khác nhau → không sinh.
- Kiểm tra: build ✅ 0 warning · format ✅ · test ✅ (Domain +32; Infrastructure +1: 5 bài sơ cấp thật đều sinh 7 bài, gộp với bài tự soạn vẫn pass `LessonValidator`).
- Tiếp theo: T4.3

### 2026-11-24 — T4.1 /learn/{course} + CourseMap
- Đã làm: `LearnController` (`GET /learn/{course}`, khóa lạ → 404) + `Views/Learn/Course`. View Component `CourseMap` (`ViewComponents/CourseMapViewComponent.cs` + `Views/Shared/Components/CourseMap/Default.cshtml`): danh sách dọc, nút tròn số thứ tự, tiêu đề, thống kê (từ · ngữ pháp · bài tập), `data-state` locked/open/completed (style bằng variant `group-data-[state=…]`, có icon khóa/✓). Trạng thái mặc định server: bài 1 mở, còn lại khóa; `wwwroot/js/course-map.js` (`lessonStates` — bài hoàn thành → completed, bài đầu chưa xong → open, còn lại locked; `completedLessons()` rỗng tới T5.4). Bấm bài khóa → toast "Hoàn thành bài trước…"; không có JS → mọi bài vẫn là link.
- Kiểm tra: build ✅ 0 warning · format ✅ · test ✅ (Web +5, E2E +4: toast khi bấm bài khóa, bài mở dẫn tới bài học, `lessonStates`, không cuộn ngang 320px) · ảnh chụp mobile OK.
- Tiếp theo: T4.2

### 2026-11-24 — Theo phản hồi người dùng: câu hỏi 9, 10, 12
- Đã làm: (9) sửa `vi` 6 từ trong `vocab-reviews.json` theo đề xuất (PR #30, test gộp nghĩa). (10) đánh dấu ngữ pháp + bài tập T1.8 đã duyệt. (12) Domain `HangulSyllable.ConsonantSyllable` + `HangulPronunciation`: phụ âm đọc ghép ㅏ (ㄱ → 가, ㄲ → 까) — áp dụng cho ô chữ, thẻ học, câu nghe trong quiz; `speech.js`: `voiceScore` ưu tiên giọng Natural/Neural, Online, Google; giọng online lỗi → đọc lại bằng giọng cục bộ. T3.1 đóng.
- Kiểm tra: build ✅ 0 warning · format ✅ · test ✅ 450/450 (Domain +10 ConsonantSyllable; E2E +2: chọn SunHi Natural thay Heami, lỗi mạng → Heami không hiện toast).
- Tiếp theo: (chờ người dùng) T4.1

### 2026-11-24 — T3.4 /hangul/{group}: học từng chữ + quiz 10 câu
- Đã làm: Domain `HangulPronunciation.SpeakText` (chuyển từ Web — dùng chung) + `HangulQuiz` (`Generate(letters, seed, 10)`: mỗi chữ ra trước khi lặp, 3 dạng xoay vòng `CharToRomanization` / `RomanizationToChar` / `ListenToChar`, 4 lựa chọn khác nhau trong nhóm; `Check` stateless tìm chữ theo prompt + dạng). API: `GET /api/hangul/quiz/{group}?seed=` (câu hỏi **không có đáp án**, dạng kebab-case; nhóm lạ → 404), `POST /api/hangul/quiz/check` `{ group, kind, prompt, answer }` → `{ correct, correctAnswer, letter, romanization }` (sai dữ liệu → 400 ValidationProblem). `HangulController.Group` (`/hangul/{group}`, nhóm lạ → 404 thân thiện) + `HangulGroupPageViewModel`/`HangulLetterCard`. View `Hangul/Group`: stepper thẻ chữ (chữ lớn, `<audio-button>` thường/chậm, romanization, tên chữ, cách đọc `vi_hint`, ví dụ có nút nghe), quiz (thanh tiến độ, 3 dạng câu, đúng/sai có icon ✓/✗ + "Gần đúng rồi! Đáp án là …", câu nghe tự đọc), màn kết quả (x/10, Làm lại, Học tiếp nhóm sau). `wwwroot/js/hangul-quiz.js` (Alpine `hangulLesson`). `/hangul` thêm nút "Học nhóm này".
- Kiểm tra: build ✅ 0 warning · format ✅ · test ✅ 435/435 (Domain +16 quiz; Web +16: trang nhóm, 404, link nhóm, API đề không lộ đáp án, chấm đúng/sai, 400; E2E +4: stepper, làm đủ 10 câu có phản hồi + kết quả, JSON đề không có đáp án, không cuộn ngang 320px) · ảnh chụp thẻ học + quiz OK.
- Vấn đề / ghi chú: XP/tiến độ Hangul lưu ở giai đoạn 5. **Giai đoạn 3 xong phần code; tạm dừng theo yêu cầu người dùng.**
- Tiếp theo: (chờ người dùng) T4.1

### 2026-11-24 — T3.3 Ghép âm: HangulComposer + API + bảng ghép âm

- Đã làm: Domain `HangulComposer.TryCompose(c, v, f?)` (chữ cái tương thích → âm tiết theo công thức Unicode qua `HangulSyllable` + romanization qua `RomanizationService`; lỗi trả về `ComposeError(field, thông báo tiếng Việt)` thay vì exception; danh sách 19 đầu / 21 nguyên âm / 27 cuối). `Controllers/Api/HangulApiController`: `GET /api/hangul/compose?c=&v=&f=` → `{ syllable, romanization, initial, vowel, final }` (camelCase) hoặc 400 `ValidationProblemDetails` theo tham số. Partial `Hangul/_Composer` trên `/hangul#ghep-am`: âm tiết lớn + công thức + romanization + nút Nghe, 3 nhóm nút chọn (`aria-pressed`, bấm lại phụ âm cuối để bỏ), mặc định 가 render ở server; `wwwroot/js/hangul-composer.js` (Alpine `hangulComposer`, `AbortController` chống kết quả cũ ghi đè, lỗi hiện `role="alert"`).
- Kiểm tra: build ✅ 0 warning · format ✅ · test ✅ 399/399 (Domain +23 gồm duyệt đủ 11.172 âm tiết; Web +8 integration API: 200/400 ProblemDetails, camelCase; E2E +3: mặc định 가, ㅎ+ㅏ+ㄴ → 한/han rồi bỏ phụ âm cuối → 하, không cuộn ngang 320px).
- Tiếp theo: T3.4

### 2026-11-24 — T3.2 Trang /hangul

- Đã làm: `HangulController` (`GET /hangul`, đọc qua `IContentRepository`) + `Models/Hangul/HangulViewModels.cs`: `HangulGroupInfo` (4 nhóm theo thứ tự học **nguyên âm cơ bản → phụ âm cơ bản → nguyên âm ghép → phụ âm kép**, slug `nguyen-am`/`phu-am`/`nguyen-am-ghep`/`phu-am-kep` cho T3.4), `HangulTileViewModel` (chữ được đọc: phụ âm → tên chữ `name_ko` VD 기역; nguyên âm → âm tiết ㅇ câm VD 아). Domain: `HangulSyllable.VowelSyllable` + `SilentInitial`. Partial `_HangulTile` (ô vuông, chữ lớn Noto Serif KR, romanization, tên chữ; bấm để nghe qua Alpine `audioButton`; `data-letter-id`, `data-state="new"` chờ tiến độ giai đoạn 5). View `Hangul/Index` (lưới 4/5/7 cột).
- Kiểm tra: build ✅ 0 warning · format ✅ · test ✅ 365/365 (Domain +18 `HangulSyllable`; Web +8: 4 nhóm đúng thứ tự, 40 ô, `aria-current`, chữ được đọc theo loại; E2E +5: bấm ㄱ → 기역, ㅏ → 아, CTA trang chủ → /hangul, ô ≥ 44px và không cuộn ngang 320/390px). Test trang lỗi T2.2a đổi sang đường dẫn `/trang-chua-co`.
- Vấn đề / ghi chú: thứ tự nhóm do AI chọn (nguyên âm trước — phổ biến trong giáo trình), đổi được trong `HangulGroupInfo.All`.
- Tiếp theo: T3.3

### 2026-11-24 — T3.1 speech.js + `<audio-button>` (chờ nghe thử trên thiết bị)

- Đã làm: `wwwroot/js/speech.js` (module thuần): `isSupported`, `loadVoices` (chờ `voiceschanged` tối đa 1,5 s — Chrome/Android nạp giọng bất đồng bộ), `pickKoreanVoice` (ưu tiên `ko-KR` cục bộ), `speechStatus` (`ok`/`no-voice`/`unsupported`), `speak(text, { slow, audioUrl })` (rate 1 / 0.7, `cancel()` câu đang đọc, bỏ qua lỗi `interrupted`/`canceled`, không có giọng Hàn → MP3 dự phòng nếu có, ngược lại `SpeechError` có mã), `stop`. `wwwroot/js/audio-button.js` (Alpine `audioButton`: trạng thái đang phát theo lượt, lỗi → toast tiếng Việt hướng dẫn cài giọng). Tag Helper `<audio-button text audio slow size>` → nút loa + nút `0.7×`, `aria-label` "Nghe: …"/"Nghe chậm: …", `aria-busy` khi đang đọc. Nạp `audio-button.js` trong `_Layout`. Demo + dòng trạng thái giọng đọc trên `/styleguide`.
- Kiểm tra: build ✅ 0 warning · format ✅ · test ✅ 334/334 (Web +7 Tag Helper; E2E +4 với `speechSynthesis` giả: đọc đúng text/`ko-KR`/rate 1 và 0.7, không có giọng Hàn → toast + trạng thái "chưa có").
- Vấn đề / ghi chú: headless không có giọng thật → DoD "test thủ công Chrome/Safari/Android" chờ người dùng (câu hỏi 12).
- Tiếp theo: T3.2

### 2026-11-24 — T2.4 /dashboard (skeleton)

- Đã làm: `HomeController.Dashboard` (`GET /dashboard`, nhận `IContentRepository` qua primary constructor) + `DashboardViewModel`/`DashboardCourse` (khóa học từ `content/`: tiêu đề, mô tả, số bài, link bài đầu). `Views/Home/Dashboard.cshtml`: StreakBadge (ngọn lửa + số ngày), 4 ô số liệu (chuỗi ngày, XP hôm nay, thẻ cần ôn, từ đã học), thẻ "Tiếp tục học" (người học mới → "Học Hangul" `/hangul`; có tiến độ → bài kế tiếp), thẻ "Ôn tập", danh sách khóa học. Số liệu tiến độ render **skeleton** (`animate-pulse`, `aria-busy="true"`), `wwwroot/js/dashboard.js` (Alpine `dashboard`) điền trạng thái người học mới — giai đoạn 5 thay bằng `progress-store.js` (không đọc localStorage trực tiếp). Không có JS → skeleton giữ nguyên.
- Kiểm tra: build ✅ 0 warning · format ✅ · test ✅ 323/323 (Web +4: skeleton/aria-busy, khóa học, `aria-current` mục Tổng quan, module nạp trước Alpine; E2E +3: Alpine thay skeleton bằng số 0 + CTA `/hangul`, sidebar → dashboard, không cuộn ngang 320px) · ảnh chụp desktop + mobile tắt JS OK.
- Tiếp theo: T3.1 (giai đoạn 2 hoàn tất)

### 2026-11-24 — T2.3 Trang /nguon-du-lieu

- Đã làm: `CreditsController` (`[Route("nguon-du-lieu")]`) + `Views/Credits/Index.cshtml`: khối ghi công *한국어기초사전 © 국립국어원, CC BY-SA 2.0 KR*; bảng nguồn (link krdict), tác giả (국립국어원, link korean.go.kr), giấy phép (link CC BY-SA 2.0 KR, `rel="license"`), phần Hanbit dùng (từ vựng 초급, không dùng tệp đa phương tiện), phần đã thay đổi (lọc, chuẩn hóa, romanization, duyệt/sửa nghĩa) + cam kết chia sẻ dữ liệu dẫn xuất cùng giấy phép; nội dung tự biên soạn (© Hanbit, giữ mọi quyền; phần chữ chép nguyên văn từ krdict vẫn CC BY-SA); phần mềm & phông chữ (Alpine.js/Tailwind MIT, Be Vietnam Pro/Noto/Pretendard OFL 1.1). Nội dung khớp `content/LICENSE-DATA.md`.
- Kiểm tra: build ✅ 0 warning · format ✅ · test ✅ 316/316 (Web +7, E2E +2: bấm link footer → trang ghi công; không cuộn ngang ở 320px) · ảnh chụp desktop OK.
- Vấn đề / ghi chú: chưa có link tải dữ liệu dẫn xuất (CC BY-SA không bắt buộc, có thể thêm link tới `content/` trên GitHub khi rà giấy phép ở T7.5).
- Tiếp theo: T2.4

### 2026-11-24 — T2.2a Trang lỗi thân thiện (thêm theo yêu cầu người dùng)

- Lý do: người dùng bấm CTA → `/hangul` gặp trang 404 trống của trình duyệt (mất menu, không có đường về) — nhiều link điều hướng còn 404 tới các giai đoạn sau.
- Đã làm: `Program.cs` thêm `UseStatusCodePagesWithReExecute("/loi/{0}")` qua `UseWhen` (bỏ qua `/api/*` để API sau này trả lỗi dạng JSON). `HomeController.StatusCodePage` (`[Route("/loi/{statusCode:int}")]`, giữ mã gốc; truy cập trực tiếp mã ngoài 400–599 → 404, `no-store`) + `StatusCodeViewModel` + `Views/Home/StatusCode.cshtml` (trong layout: "Không tìm thấy trang — Trang này chưa có hoặc đang được xây dựng…", nút "Về trang chủ"). `Error.cshtml` (500) đổi sang cùng kiểu.
- Kiểm tra: build ✅ 0 warning · format ✅ · test ✅ 307/307 (Web +7: 404 có layout/footer, `/api` không trả HTML, mã trực tiếp, trang có thật vẫn 200; E2E +2: 404 có CSS, CTA → 404 → về trang chủ).
- Tiếp theo: T2.3

### 2026-11-24 — T2.2 Trang chủ

- Đã làm: `Views/Home/Index.cshtml` — hero (tiêu đề, mô tả, CTA "Bắt đầu miễn phí" → `/hangul` theo user flow PRD §6, nút phụ "Xem lộ trình" → `/learn/beginner`, thẻ minh họa 안녕하세요), 3 lợi ích (Hangul từ con số 0 · Giải thích bằng tiếng Việt · Ôn đúng lúc sắp quên), CTA cuối trang. `_Layout` thêm `<meta name="description">` (đặt qua `ViewData["Description"]`). Bỏ khối thử Alpine tạm thời (Alpine vẫn được E2E kiểm qua bộ chuyển theme ở `/styleguide`).
- Kiểm tra: build ✅ 0 warning · format ✅ · test ✅ Web 44/44, E2E 25/25 (CTA mobile full-width & cao ≥ 48px, không cuộn ngang ở 320/390/1280px) · ảnh chụp mobile/desktop OK.
- Vấn đề / ghi chú: AI không được phép tải/chạy `npx lighthouse` → người dùng đo bằng Edge DevTools trên production (2026-11-24, Mobile): **Performance 95 · Accessibility 96 · Best Practices 100 · SEO 100** ✅. Link CTA tới `/hangul` 404 (trang lỗi thân thiện T2.2a) cho tới T3.2.
- Tiếp theo: T2.3

### 2026-11-24 — T2.1 Layout: sidebar, bottom nav, footer ghi công

- Đã làm: `Models/Shared/Navigation.cs` (`MainNavigation.Items` dùng chung: Tổng quan `/dashboard`, Hangul `/hangul`, Bài học `/learn/beginner`, Ôn tập `/review`, Hồ sơ `/profile`; `NavItem.IsActive` so tiền tố theo segment, không phân biệt hoa thường). Partial `_Sidebar` (desktop ≥ 1024px, `lg`), `_BottomNav` (mobile + tablet, 5 cột, chừa `safe-area-inset-bottom`), `_NavIcon` (SVG nội tuyến tự vẽ + chữ 한 cho Hangul, `aria-hidden`), `_Footer` (ghi công *한국어기초사전 © 국립국어원, CC BY-SA 2.0 KR* + link krdict, giấy phép, `/nguon-du-lieu`). `_Layout`: link "Bỏ qua điều hướng", header thương hiệu trên mobile, `aria-current="page"` cho mục đang ở, nội dung chừa chỗ cho bottom nav. Toast nâng lên trên bottom nav tới `lg`. Fixture E2E nhận thêm `viewport`.
- Kiểm tra: build ✅ 0 warning · format ✅ · test ✅ 293/293 (Web +13, E2E +6: hiện/ẩn nav theo mobile/tablet/desktop, footer không bị bottom nav che, không cuộn ngang ở 320px, ghi công hiển thị) · xem ảnh chụp mobile/desktop OK.
- Vấn đề / ghi chú: các link điều hướng (trừ `/`) **chưa có trang** → 404 cho tới T2.3 (`/nguon-du-lieu`), T2.4 (`/dashboard`), T3.2, T4.1, T6.3, T7.1. Chưa có nút đổi sáng/tối trên layout (lưu lựa chọn thuộc T5.3).
- Tiếp theo: T2.2

### 2026-11-24 — T1.8 Khóa `beginner`: 5 bài đầu

- Đã làm: dàn bài được người dùng duyệt trước. `content/grammar/beginner.json` — 8 điểm ngữ pháp tự viết giải thích (-ㅂ니다/-습니다, N은/는, N입니다/입니까, N이에요/예요, N이/가 아니에요, N의, 무슨 N이에요?, N에 thời gian). `content/courses/beginner/course.json` + 5 bài `lessons/`: chào hỏi (14 từ), giới thiệu bản thân (15), nghề nghiệp (14), gia đình (18), thứ trong tuần (10) — **71 từ, toàn bộ đã duyệt**; mỗi bài 7 bài tập tự soạn đủ 5 loại (vị trí đáp án đúng đã xáo tay). Đầu mỗi file có comment "AI soạn — chờ người dùng duyệt". Test `BeginnerCourseDataTests` (dữ liệu thật qua `JsonContentRepository`: validator sạch, 5 bài đúng thứ tự, từ đều `reviewed`, ngữ pháp tồn tại, đủ 5 loại bài tập).
- Kiểm tra: validator ✅ (10 file) · build ✅ 0 warning · test ✅ 258/258 (không tính E2E)
- Vấn đề / ghi chú: ngữ pháp + câu ví dụ + bài tập do AI viết → câu hỏi 10. Nghĩa krdict gặp khi soạn cần người dùng cân nhắc → bổ sung câu hỏi 9.
- Tiếp theo: T2.1

### 2026-11-24 — T1.7 Duyệt nghĩa đợt 1 (150 từ)

- Đã làm: người dùng **quyết định duyệt cả 150 từ bộ chủ đề A với nghĩa krdict nguyên bản** (không sửa nghĩa). AI tạo `data-raw/review/dot-01-duyet-tat-ca.csv` (`duyet = x`, ghi chú `duyệt hàng loạt theo nghĩa krdict (người dùng, 2026-11-24)`) và nhập qua `review-import` → `content/vocab-reviews.json` 150 bản duyệt. File CSV gốc giữ nguyên.
- Kiểm tra: validator ✅ · sau gộp: **150/2.501 từ `reviewed`** (VD 가족 = gia đình, 가수 = ca sĩ, 간호사 = y tá)
- Vấn đề / ghi chú: một số nghĩa krdict hơi văn vẻ/dài so với cách dạy thông thường (VD 안녕히 = "một cách an lành", 경찰 = "(cơ quan) cảnh sát; (viên) cảnh sát") — xem câu hỏi 9.
- Tiếp theo: T1.8

### 2026-11-24 — T1.7 (phần AI) Công cụ duyệt nghĩa CSV

- Đã làm: `KrdictLmfReader` đọc thêm chủ đề tình huống (`subjectCategiory` — dữ liệu gốc viết sai tên, đọc cả 2 cách viết). `tools/Hanbit.ContentImporter/Review/`: `Csv` (RFC 4180 tự viết, ghi UTF-8 BOM, đọc tự nhận `,`/`;`/tab), `ReviewExporter` (chọn từ chưa duyệt theo chủ đề, giữ thứ tự chủ đề, bỏ trùng; CSV có phiên âm RR, từ loại tiếng Việt, Hán tự, nghĩa/định nghĩa krdict, cột trống `nghia_moi`/`dinh_nghia_moi`/`duyet`/`ghi_chu`, link krdict), `ReviewImporter` (gộp vào `vocab-reviews.json`: `x`/`có`/`1`… = duyệt, `loai`/`không`/`0`… = loại, trống = chưa quyết; id lạ/trùng/giá trị không hiểu → báo lỗi theo dòng và **không ghi file**; giữ bản duyệt cũ; file không phải UTF-8 → hướng dẫn lưu "CSV UTF-8"). CLI `review-export` / `review-import` (chạy validator sau khi ghi). Xuất đợt 1: **bộ A = 150 từ** → `data-raw/review/dot-01.csv` (không commit).
- File thay đổi: `tools/Hanbit.ContentImporter/{Krdict/KrdictEntry.cs, Krdict/KrdictLmfReader.cs, Review/*, Program.cs}`, `tests/Hanbit.Tools.Tests/Review/ReviewToolsTests.cs`, `AGENT.md`
- Kiểm tra: build ✅ (0 warning) · format ✅ · test ✅ (Tools 61)
- Tiếp theo: người dùng duyệt CSV → `review-import` → đóng T1.7

### 2026-11-24 — T1.5 hoàn tất: import từ file "사전 전체 내려받기"

- Đã làm: import qua Open API thất bại (E2 — krdict chặn IP khi gọi liên tục, kể cả tuần tự + nghỉ 300 ms qua WARP). Người dùng tải **11 file JSON LMF** (~1 GB, 53.671 mục, 2026-11-19) vào `data-raw/`. Khảo sát cấu trúc LMF bằng script (thuộc tính `feat`, `Lemma` object/mảng có `variant`, `WordForm` object/mảng/vắng, 2.884 mục trùng mã, `Equivalent` 11 ngôn ngữ). Thay phần import qua API bằng `KrdictLmfReader` (đọc phòng thủ) + `KrdictImporter` (lọc cấp + chỉ `단어`, gộp theo mã, báo cáo); **gỡ** parser XML / nguồn HTTP có cache (không dùng nữa); giữ lệnh `probe` tra lẻ API. Chất lượng dữ liệu: bỏ placeholder `(Không có từ tương ứng)` (13 từ; 2 từ chỉ có placeholder → dùng định nghĩa tiếng Việt), bỏ phần nghĩa lặp giữa các sense (272 → 0), giải mã HTML entity (`&apos;`). Fixture test = 7 mục thật trích từ file (phủ các trường hợp đặc biệt). Cập nhật ARCHITECTURE §8, LICENSE-DATA, AGENT.md (`import --input data-raw`).
- **Báo cáo:** 11 file · 56.555 mục quét · 2.545 mục 초급 · loại 44 cụm (구) · **đã nhập 2.501 từ**, 0 từ thiếu nghĩa tiếng Việt · Danh từ 1.401, Động từ 527, Tính từ 168, Phó từ 127, Định từ 74, Danh từ phụ thuộc 53, Số từ 53, Đại từ 38, Thán từ 31, Trợ động từ 9, Phụ tố 8, Không từ loại 8, Trợ tính từ 3, Trợ từ 1. File `content/vocab/krdict-beginner.json` (1,3 MB, mọi từ `reviewed = false`). Validator ✅.
- Kiểm tra: build ✅ (0 warning) · format ✅ · test ✅ (Tools 45 + toàn bộ) · đối chiếu ngẫu nhiên với API (학교 → trường học 學校, 가격 → giá cả, giá 價格) khớp
- Vấn đề / ghi chú: nghĩa đơn vị đếm có phiên âm Latin do krdict ghi (접시 → "jeopsi, đĩa", 층 → "cheung, lớp, tầng") — để người duyệt quyết ở T1.7.
- Tiếp theo: T1.7

### 2026-11-24 — T1.6 RomanizationService

- Đã làm: `Domain/Hangul/HangulSyllable` (tách/ghép âm tiết theo công thức Unicode — dùng lại cho `HangulComposer` T3.3) và `RomanizationService.Romanize(text)` theo **Revised Romanization**: ghi theo cách đọc với biến âm giữa các âm tiết trong một từ — nối âm (kể cả phụ âm cuối kép, ㅎ câm), mũi hóa, ㄹ (ㄴ+ㄹ→ll, ㄹ+ㄴ→ll, ㅁㅇ/ㄱㅂ+ㄹ→ㄴ), bật hơi với ㅎ (cả hai chiều), vòm hóa; không ghi âm căng; biến âm không vượt qua khoảng trắng; ký tự khác giữ nguyên. Giới hạn (ghi trong XML doc): chèn ㄴ, ㄴ+ㄹ đọc ㄴㄴ trong từ ghép (신문로), ngoại lệ danh từ giữ "h" (묵호), 밟-. Importer chưa điền `romanization` (để null) — tính khi hiển thị bằng service.
- File thay đổi: `src/Hanbit.Domain/Hangul/{HangulSyllable.cs, RomanizationService.cs}`, `tests/Hanbit.Domain.Tests/Hangul/RomanizationServiceTests.cs`, `tests/Hanbit.Infrastructure.Tests/Content/HangulDataTests.cs`
- Kiểm tra: build ✅ (0 warning) · format ✅ · test ✅ — **60 từ** theo RR (phần lớn là ví dụ chính thức: 백암 baegam, 종로 jongno, 왕십리 wangsimni, 독립 dongnip, 좋고 joko, 같이 gachi…), câu có dấu câu, 11.172 âm tiết đều ra chữ Latin thường, và **40 ví dụ trong `hangul.json` khớp 100%** với service (đối chiếu chéo dữ liệu viết tay ↔ thuật toán).
- Vấn đề / ghi chú: đã bắt được nguồn gốc warning "không tái hiện" ở T0.5/T0.6: `MSB3101 … file is being used by another process` — VS Code (C# Dev Kit) build song song khóa file `obj/`. Không phải lỗi code; build lại là sạch.

### 2026-11-24 — T1.5 Hanbit.ContentImporter (phần code — chưa chạy import đầy đủ)

- Đã làm: người dùng đăng ký API key krdict, lưu bằng `dotnet user-secrets` (`Krdict:ApiKey`, không vào repo/chat). Xác minh tài liệu Open API + **gọi thử API thật** (lệnh `probe`, che key): `trans_lang=7` = tiếng Việt, `level=level1` = 초급, `start` = số trang, `num` ≤ 100, XML thật (ARCHITECTURE §8); API **không** hỗ trợ từ khóa rỗng/ký tự đại diện → quét 11.172 âm tiết `가…힣` (`method=start`). Xác minh chính sách bản quyền krdict: **CC BY-SA 2.0 KR** (câu hỏi 1–2 đã đóng; `LICENSE-DATA.md`, ARCHITECTURE §9). `tools/Hanbit.ContentImporter`: `KrdictXmlParser` (đọc phòng thủ, lỗi `<error>` → `KrdictApiException`, 010 = hết lượt ngày), `KrdictVocabMapper` (id `kd-<target_code>`, `vi` ≤ 3 nghĩa, `definition_vi`, `hanja` từ `origin`, 15 từ loại, NFC + gộp khoảng trắng, bỏ mục không có nghĩa Việt; ví dụ để trống vì krdict chỉ có ví dụ tiếng Hàn), `KrdictHttpSearchSource` (cache XML thô `data-raw/krdict-cache/`, không cache trang lỗi, không ghi key; tuần tự + nghỉ 300 ms + thử lại 5→120 s), `KrdictImporter` (gộp theo target_code, lọc đúng cấp, sắp xếp ổn định, **từ chối ghi `vocab-reviews.json`**, ghi file tạm rồi đổi tên), CLI `import`/`probe` + chạy validator sau khi ghi + báo cáo số từ. `ContentJson` bỏ trường null khi ghi. Project `tests/Hanbit.Tools.Tests` (fixture XML thật nhỏ, CC BY-SA ghi công trong `Fixtures/README.md`). Package: `Microsoft.Extensions.Configuration.UserSecrets` + `EnvironmentVariables` 10.0.12 (đọc key).
- Chạy thử 3 âm tiết (가, 학, 나): 66 từ 초급, 0 bỏ qua, file hợp lệ. **Chạy đầy đủ thất bại** (E2) — xem "Lỗi đang mở".
- Kiểm tra: build ✅ (0 warning) · format ✅ · test ✅ (Tools 47 + toàn bộ)
- Tiếp theo: chạy lại import khi krdict truy cập được → commit `content/vocab/krdict-beginner.json` + báo cáo số từ → đóng T1.5. Trong lúc chờ: T1.6.

### 2026-11-24 — T1.4 IContentRepository + JsonContentRepository

- Đã làm: `Application/Abstractions/IContentRepository` (Hangul, khóa học, bài học, từ vựng/ngữ pháp theo id — async + `CancellationToken`). `Infrastructure/Content/JsonContentRepository`: đọc bằng `ContentJson.Options`, cache `IMemoryCache` (hết hạn theo `Content:CacheDuration`, null = không hết hạn), **slug kiểm tra regex trước khi ghép đường dẫn** (chặn path traversal), từ vựng = mọi `vocab/*.json` gộp `vocab-reviews.json`. Chốt định dạng `vocab-reviews.json` + `VocabReview`/`VocabReviewMerger` (Domain, hàm thuần) — validator T1.3 giờ kiểm tra file review (id tồn tại, không trùng, trường không rỗng) và tính "đã duyệt" trên dữ liệu sau gộp. `ContentPaths` dùng chung. `AddInfrastructure()` + Web cấu hình `Content` (dev `../../content`, cache 2 giây). `ContentHealthCheck`: `/health` chỉ Healthy khi đọc được `hangul.json`. Docker copy `content/` (kèm `LICENSE-DATA.md`) vào `/app/content`; CI smoke test kiểm tra file trong container. Package mới: `Microsoft.Extensions.Caching.Memory` 10.0.12 (cho `IMemoryCache` — ARCHITECTURE đã định).
- File thay đổi: `src/Hanbit.Domain/Content/VocabReview.cs`, `src/Hanbit.Application/Abstractions/IContentRepository.cs`, `src/Hanbit.Infrastructure/{Content/*, DependencyInjection.cs, Hanbit.Infrastructure.csproj}`, `src/Hanbit.Web/{Program.cs, appsettings*.json, HealthChecks/ContentHealthCheck.cs}`, `Dockerfile`, `.dockerignore`, `.github/workflows/ci.yml`, `docs/ARCHITECTURE.md`, tests
- Kiểm tra: build ✅ (0 warning) · format ✅ · test ✅ (140/140: Domain merger 6, repository 19 gồm cache/hết hạn/path traversal/gộp review, validator review 4, Web: DI đọc `content/` thật = 40 chữ, `/health` 503 khi sai đường dẫn content)
- Tiếp theo: T1.5 (cần người dùng: file dữ liệu tải từ krdict hoặc API key)

### 2026-11-24 — T1.3 Validators + Hanbit.ContentValidator

- Đã làm: package **FluentValidation 12.2.0** (Infrastructure — có trong stack ARCHITECTURE §1). `Infrastructure/Content/Validation/`: validator cho `HangulLetter`, `VocabItem` (+ `SourceRef` URL http(s)), `GrammarPoint`, `Course`, `Lesson` + 5 loại bài tập qua `SetInheritanceValidator` (VD `answer_index` trong khoảng, lựa chọn ≥ 2 & không trùng, `audio_ko` có Hangul, cặp nối không trùng vế), quy tắc chung slug/Hangul/không rỗng, thông báo tiếng Việt. `ContentValidationService`: quét `content/` theo cấu trúc ARCHITECTURE §3, đọc bằng `ContentJson.Options` (lỗi JSON kèm **số dòng**), chạy validator, **kiểm tra chéo** (id trùng giữa file; bài học chỉ dùng từ vựng `reviewed` + ngữ pháp tồn tại; mục lục khóa học ↔ file bài học: thiếu file / file thừa / title, order lệch; slug trùng tên file/thư mục; file JSON lạ; thiếu `hangul.json`), tránh báo lỗi dây chuyền khi file từ vựng/ngữ pháp hỏng. Lỗi dạng `content/<file>: <json path snake_case>: <lý do>`. Tool `tools/Hanbit.ContentValidator` (exit 1 khi có lỗi). CI `build-test` chạy validator trên `content/`. `vocab-reviews.json` được chấp nhận nhưng chưa kiểm tra (định dạng chốt ở T1.4). Áp dụng quyết định câu 7–8: `LICENSE-DATA.md` §2 → giữ mọi quyền.
- File thay đổi: `src/Hanbit.Infrastructure/{Hanbit.Infrastructure.csproj, Content/Validation/*}`, `tools/Hanbit.ContentValidator/*`, `Hanbit.sln`, `.github/workflows/ci.yml`, `content/LICENSE-DATA.md`, `tests/Hanbit.Infrastructure.Tests/Content/Validation/*`
- Kiểm tra: build ✅ (0 warning) · format ✅ · test ✅ (109/109; Infrastructure 49: 18 unit test validator + 15 test service với thư mục tạm, gồm `content/` thật hợp lệ) · chạy tool trên dữ liệu hỏng mẫu → 4 lỗi rõ file/trường, exit 1
- Tiếp theo: T1.4

### 2026-11-24 — T1.2 hangul.json + LICENSE-DATA.md

- Đã làm: `content/hangul.json` — mảng 40 `HangulLetter` (14 phụ âm, 5 phụ âm kép, 10 nguyên âm, 11 nguyên âm ghép): `id` (`c-giyeok`, `dc-ssanggiyeok`, `v-a`, `cv-ae`…), tên chữ tiếng Hàn (chỉ phụ âm), Revised Romanization, gợi ý đọc cho người Việt, 1 từ ví dụ thông dụng (Hangul + RR + nghĩa Việt). `content/LICENSE-DATA.md`: ghi công 한국어기초사전 © 국립국어원 (CC BY-SA, phiên bản `TODO(verify)`), phạm vi áp dụng, dữ liệu tự biên soạn (giấy phép `TODO(owner)`).
- File thay đổi: `content/hangul.json`, `content/LICENSE-DATA.md`, `tests/Hanbit.Infrastructure.Tests/{Content/HangulDataTests.cs, RepoRoot.cs}`
- Kiểm tra: build ✅ (0 warning) · format ✅ · test ✅ (Infrastructure 14/14: đủ 14/5/10/11, tổng 40, id/ký tự không trùng, mỗi ký tự là 1 chữ cái tương thích, phụ âm có tên/nguyên âm không, có gợi ý + ví dụ, **mỗi từ ví dụ thật sự chứa chữ cái đó** — tách âm tiết theo công thức Unicode)
- Vấn đề / ghi chú: dữ liệu tự biên soạn bằng tiếng Hàn → cần người dùng duyệt (câu hỏi 7). File JSON là mảng ở gốc (repository T1.4 đọc `List<HangulLetter>`).
- Tiếp theo: T1.3

### 2026-11-24 — T1.1 Records nội dung + ContentJson

- Đã làm: `src/Hanbit.Domain/Content/`: `Hangul.cs` (`HangulType`, `HangulLetter`, `HangulExample`), `Vocabulary.cs` (`VocabGrade`, `PartOfSpeech` — 15 từ loại theo 품사 krdict, `TODO(verify)` ở T1.5; `SourceRef`, `Example`, `VocabItem`, `GrammarPoint`), `Exercises.cs` (`Exercise` đa hình qua `type`: `multiple_choice`, `listen_choose`, `match_pairs` + `MatchPair`, `reorder`, `type_answer`), `Courses.cs` (`Lesson`, `Course`, `LessonSummary`), `ContentJson.Options` (snake_case tên trường + enum, `RespectNullableAnnotations`, `RespectRequiredConstructorParameters`, `UnmappedMemberHandling.Disallow`, `AllowOutOfOrderMetadataProperties`, comment + dấu phẩy cuối, ghi không escape chữ Hàn/Việt, read-only). Trường tùy chọn đưa xuống cuối record với `= null` (khác thứ tự sketch ARCHITECTURE §5 — tên/kiểu giữ nguyên) để JSON không phải ghi `"audio": null`. ARCHITECTURE §5 thêm bảng cấu trúc JSON 5 loại bài tập.
- File thay đổi: `src/Hanbit.Domain/Content/*.cs`, `tests/Hanbit.Domain.Tests/Content/ContentJsonTests.cs`, `docs/ARCHITECTURE.md`
- Kiểm tra: build ✅ (0 warning) · format ✅ · test ✅ (Domain 17/17: deserialize mọi record + 5 loại bài tập, `type` không đứng đầu, round-trip, lỗi khi thiếu trường / null sai / trường lạ / `type` lạ / enum dạng số)
- Vấn đề / ghi chú: Domain dùng `System.Text.Json` (BCL, không phải package) cho `[JsonPolymorphic]` như ARCHITECTURE đã định; test kiến trúc vẫn xanh.
- Tiếp theo: T1.2

### 2026-11-24 — T0.7 Deploy sớm (hoàn tất trên Render)

- Đã làm: người dùng tạo tài khoản Render (đăng nhập GitHub), cài GitHub App Render, tạo Blueprint `hanbit` từ `render.yaml` (branch `main`) → service web `hanbit` **Live** tại https://hanbit.onrender.com.
- Kiểm tra trên production: `/health` → 200 `Healthy` · `/`, `/styleguide` → 200 (`lang="vi"`) · `/css/app.css` → 200, nén Brotli, link có fingerprint (static web assets đúng ở Production) · Alpine → 200 · đường dẫn lạ → 404 · HSTS có mặt (forwarded headers hoạt động sau proxy) · HTTP → 301 HTTPS. Auto-deploy: kiểm chứng bằng commit của PR này (Render tự deploy sau khi CI xanh — `autoDeployTrigger: checksPass`).
- Tiếp theo: T1.1

### 2026-11-23 — T0.7 Deploy sớm (phần code)

- Đã làm: `/health` (`AddHealthChecks` + `MapHealthChecks`, có sẵn). `Program.cs`: bỏ `UseHttpsRedirection` (Render ép HTTPS ở proxy; health check nội bộ đi HTTP), bật forwarded headers qua `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true`. `Dockerfile` multi-stage: `sdk:10.0.401` (khớp `global.json`; Tailwind CLI linux tự tải + kiểm SHA-256) → `aspnet:10.0` (nhận bản vá runtime), cổng 10000, user không phải root; `.dockerignore`. `render.yaml`: Web Service Docker, plan free, region Singapore, `healthCheckPath: /health`, `autoDeployTrigger: checksPass` (chỉ deploy commit `main` khi CI xanh). CI thêm job `docker`: build image + chạy container (Production) + smoke test `/health`, `/`, `app.css`, Alpine, kiểm tra không chạy root.
- File thay đổi: `Dockerfile`, `.dockerignore`, `render.yaml`, `src/Hanbit.Web/Program.cs`, `.github/workflows/ci.yml`, `tests/Hanbit.Web.Tests/HealthTests.cs`
- Kiểm tra: build ✅ (0 warning) · format ✅ · test ✅ (45/45) · CI `build-test` ✅ + `docker` ✅ (image build + container chạy đúng ở Production)
- Vấn đề / ghi chú: **Docker Desktop trên máy dev không phân giải DNS** (registry Docker Hub & MCR: `no such host`, trong khi Windows phân giải bình thường — nghi Cloudflare WARP) → chưa build được image local; đã kiểm chứng bằng job `docker` trên CI thay thế. Còn chờ: người dùng tạo Blueprint trên Render → AI kiểm tra URL `*.onrender.com` + auto-deploy → đánh dấu T0.7 `[x]`.
- Tiếp theo: hoàn tất T0.7 trên Render, rồi T1.1

### 2026-11-23 — T0.6 UI cơ bản

- Đã làm: token chữ `--success-ink #297C4F`, `--warning-ink #8F6614`, `--xp-ink #90650E` (light; dark = màu gốc) đạt ≥ 4.5:1 — cập nhật DESIGN.md §2 (quyết định câu 4). Tag Helper `<hb-button>` (variant `primary/secondary/outline/ghost`, size `sm/md/lg` — `lg` cao 48px, `href` → `<a>`, `disabled`, `block` full-width mobile; chữ trên nút dùng `--bg` vì chữ trắng trên `--primary` dark chỉ 3.7:1; variant/size sai → exception) và `<ko-text>` (`lang="ko"` + `font-ko` lớn hơn 1 bậc, `display` → `font-hangul text-hangul-display`, `romanization` → span `lang="ko-Latn"` nghiêng, màu phụ). Partial `_Card` (`CardViewModel` + Razor template), `_ProgressBar` (`role="progressbar"`, aria-value*), `_Dialog` (`<dialog>` gốc: khóa focus, Esc/nút/bấm nền để đóng; mở bằng `$dispatch('hb-dialog-open', id)`), `_ToastRegion` trong `_Layout` (`aria-live`, icon cho từng loại). `wwwroot/js/ui.js`: Alpine store `toast` (`show(message, kind, timeoutMs)`, `dismiss`) + component `hbDialog`; export `toast()` cho module khác. `/styleguide` thêm mục Components.
- File thay đổi: `src/Hanbit.Web/{TagHelpers/*, Models/Shared/*, Views/Shared/{_Card,_Dialog,_ProgressBar,_ToastRegion,_Layout}.cshtml, Views/_ViewImports.cshtml, Views/Styleguide/Index.cshtml, Models/Styleguide/StyleguideViewModel.cs, Styles/input.css, wwwroot/js/ui.js}`, `docs/DESIGN.md`, `tests/Hanbit.Web.Tests/{TagHelpers/*, StyleguideTests.cs}`, `tests/Hanbit.E2E/ComponentsTests.cs`
- Kiểm tra: build ✅ (0 warning, `--no-incremental`) · format ✅ · test ✅ (43/43: 17 unit test render Tag Helper; E2E mở/đóng dialog bằng Esc và nút, toast đúng/sai có icon, đóng toast, progress bar aria)
- Vấn đề / ghi chú: (1) Warning lẻ không tái hiện xuất hiện lần 2 (nghi VS Code build song song khóa DLL) — build sạch 0 warning. (2) MVC mặc định mã hóa mọi ký tự ngoài ASCII (`Trang ch&#x1EE7;`) → HTML tiếng Việt/Hàn phình to; đề xuất cấu hình `WebEncoderOptions` cho phép `UnicodeRanges.All` (task riêng / T7.3). Câu hỏi 4–6 đã chốt (xem Quyết định).
- Tiếp theo: T0.7

### 2026-11-23 — T0.5 Design tokens + /styleguide

- Đã làm: `Styles/input.css`: 11 token màu đúng tên/giá trị DESIGN.md §2 (`--bg`, `--ink`…), dark theo `prefers-color-scheme` hoặc ép bằng `<html data-theme="light|dark">`; `@theme inline` map sang Tailwind (`bg-surface`, `text-ink-muted`, `border-border`…) và **tắt bảng màu mặc định** (`--color-*: initial`) → `bg-red-500` không sinh CSS; font `font-sans` (Be Vietnam Pro), `font-ko` (Pretendard → Noto Sans KR), `font-hangul` (Noto Serif KR), `text-hangul-display` (clamp 4–6rem); base: nền/chữ theo token, line-height 1.6/1.2, focus ring `--secondary`. Font: Google Fonts + Pretendard 1.3.9 qua jsDelivr. `wwwroot/js/theme.js` (component Alpine `themeSwitcher`: Hệ thống/Sáng/Tối), `styleguide.js` (`tokenValue` đọc giá trị thực của token). `StyleguideController` (`/styleguide`, noindex) + `StyleguideViewModel`. `_Layout`: section `Head` nạp module **trước** Alpine (để đăng ký component kịp `alpine:init`). E2E fixture `NewPageAsync(colorScheme)` chặn request ra ngoài (font CDN) → test không phụ thuộc mạng.
- File thay đổi: `src/Hanbit.Web/{Styles/input.css, Views/Shared/_Layout.cshtml, Views/Styleguide/Index.cshtml, Views/Home/Index.cshtml, Controllers/StyleguideController.cs, Models/Styleguide/StyleguideViewModel.cs, wwwroot/js/theme.js, wwwroot/js/styleguide.js}`, `tests/Hanbit.Web.Tests/{StyleguideTests.cs, StaticAssetsTests.cs}`, `tests/Hanbit.E2E/{StyleguideTests.cs, WebServerFixture.cs, HomePageTests.cs}`
- Kiểm tra: build ✅ (0 warning, `--no-incremental` Debug + Release) · format ✅ · test ✅ (20/20: nền sáng/tối theo hệ thống, nút chuyển Sáng↔Tối, 3 font, CSS không có màu mặc định)
- Vấn đề / ghi chú: một lần build báo 1 warning không tái hiện được (nghi MSB3026: file DLL bị testhost lần trước giữ) — build lại sạch 0 warning. Lựa chọn sáng/tối **chưa được lưu** giữa các lần tải trang (xem câu hỏi 4–5).
- Tiếp theo: T0.6

### 2026-11-23 — T0.4 Tailwind v4 + Alpine.js

- Đã làm: `src/Hanbit.Web/Tailwind.targets` (import trong csproj): tự tải Tailwind CLI **v4.3.5** standalone đúng OS/CPU (win-x64, linux-x64/arm64, macOS) vào `.tools/tailwindcss/<ver>/` (gitignored), **kiểm SHA-256** theo `sha256sums.txt` của release; build `Styles/input.css` → `wwwroot/css/app.css` trước mỗi build, incremental (bỏ qua khi View/JS/CSS không đổi), luôn `--minify` (chỉ minify ở Release thì bản Debug cũ lọt vào publish do incremental không phân biệt Configuration); đưa `app.css` vào static web assets bằng đường dẫn tương đối. `Styles/input.css`: `source(none)` + chỉ quét `Views/`, `TagHelpers/`, `wwwroot/js/`; `[x-cloak]`. Vendor **Alpine.js 3.17.5** (`wwwroot/lib/alpinejs/alpine.min.js`, ghi phiên bản trong `wwwroot/lib/README.md`), nạp `defer` + `asp-append-version` trong `_Layout`. Trang chủ tạm có demo Tailwind + `x-data` (thay ở T2.2). AGENT.md: sửa lệnh cài Playwright (không có `pwsh`), thêm ghi chú Tailwind/Alpine và lệnh lọc E2E.
- File thay đổi: `src/Hanbit.Web/{Tailwind.targets, Hanbit.Web.csproj, Styles/input.css, Views/Shared/_Layout.cshtml, Views/Home/Index.cshtml, wwwroot/lib/**}`, `tests/Hanbit.Web.Tests/StaticAssetsTests.cs`, `tests/Hanbit.E2E/HomePageTests.cs`, `.gitignore`, `AGENT.md`
- Kiểm tra: build ✅ (0 warning, cả Release từ trạng thái sạch) · format ✅ · test ✅ (11/11: E2E kiểm tra `font-bold` → `font-weight: 700` và click `x-data` hiện panel) · `dotnet publish` có `app.css` đã minify + bản nén `.gz/.br`
- Vấn đề / ghi chú: lỗi tìm thấy trong lúc làm: thêm `app.css` vào `Content` bằng đường dẫn tuyệt đối → không có trong manifest static web assets → Production (`MapStaticAssets`) sẽ trả 404, Development thì vẫn chạy nên khó thấy. Đã sửa + test `EndpointsManifest_BuiltAsset_IsRegisteredForMapStaticAssets` (đã xác nhận test đỏ khi chưa sửa). Dockerfile (T0.7) cần mạng tới github.com để tải CLI lúc build.
- Tiếp theo: T0.5

### 2026-11-23 — T0.3 Project test

- Đã làm: `tests/Hanbit.Domain.Tests`, `Hanbit.Infrastructure.Tests` (test kiến trúc: assembly không tham chiếu sai hướng), `Hanbit.Web.Tests` (`WebApplicationFactory`: `/` trả 200 HTML `lang="vi"`, đường dẫn lạ trả 404), `Hanbit.E2E` (`WebServerFixture`: app chạy Kestrel cổng ngẫu nhiên qua `UseKestrel(0)` của .NET 10 + Chromium dùng chung; test mở trang chủ, kiểm tra title và chữ `한빛` có `lang="ko"`; `[Trait("Category","E2E")]`). Package: xunit 2.9.3 (template), Shouldly 4.3.0, Microsoft.AspNetCore.Mvc.Testing 10.0.12 (khớp runtime 10.0.12 của SDK 10.0.401; bản 11.0 chỉ hỗ trợ net11), Microsoft.Playwright 1.65.1. CI thêm bước cài Chromium (`--with-deps`). `Hanbit.Tools.Tests` để tới T1.3 (khi có tool).
- File thay đổi: `tests/**`, `Hanbit.sln`, `.github/workflows/ci.yml`
- Kiểm tra: build ✅ (0 warning) · format ✅ · test ✅ (5/5)
- Vấn đề / ghi chú: biến môi trường `PLAYWRIGHT_BROWSERS_PATH` **chưa được đặt** ở cấp User (bảng môi trường ghi đã đặt). Chromium đã cài vào `D:\DevCache\ms-playwright` bằng cách đặt biến tạm thời → cần `setx PLAYWRIGHT_BROWSERS_PATH D:\DevCache\ms-playwright` để chạy E2E từ terminal/VS Code. Máy không có `pwsh` (PowerShell 7) → dùng `powershell -File …\playwright.ps1 install chromium`.
- Tiếp theo: T0.4

### 2026-11-23 — T0.2a CI GitHub Actions + auto-merge

- Đã làm: `.github/workflows/ci.yml`, job `build-test` (ubuntu, SDK theo `global.json`: restore → build Release → `dotnet format --verify-no-changes` → test), chạy khi có PR vào `main` và push `main`. Ruleset `main-protection` (người dùng tạo trên UI, vì quyền đổi cài đặt repo không giao cho AI): bắt buộc check `build-test`, chặn force-push và xóa nhánh. Người dùng: chuyển repo sang public (gói Free không có auto-merge/ruleset cho repo private), bật *Allow auto-merge* + *Automatically delete head branches*, đăng nhập `gh` bằng PAT classic (`repo`, `workflow`, `read:org`). Cập nhật quy trình git trong AGENT.md §2.
- File thay đổi: `.github/workflows/ci.yml`, `AGENT.md`, `docs/TASKS.md`, `docs/PROGRESS.md`
- Kiểm tra: build ✅ (0 warning) · format ✅ · CI `build-test` trên PR #3 ✅ (29s). PR #3 merge thủ công vì ruleset tạo sau khi CI đã chạy; từ T0.3 dùng auto-merge.
- Vấn đề / ghi chú: `dotnet test` chưa chạy test nào cho tới T0.3. Ruleset không có bypass → kể cả chủ repo cũng phải đi qua PR. PAT hết hạn sau 90 ngày → tạo lại + `gh auth login`.
- Tiếp theo: T0.3

### 2026-11-23 — T0.2 Cấu hình build chung

- Đã làm: `Directory.Build.props` (net10.0, Nullable, ImplicitUsings, TreatWarningsAsErrors, AnalysisLevel latest, EnforceCodeStyleInBuild) và gỡ các thuộc tính trùng khỏi 4 csproj; `global.json` (SDK 10.0.401, rollForward latestFeature); `.gitignore` (template VisualStudio + `data-raw/`, `wwwroot/css/app.css`); `.editorconfig` (template `dotnet new editorconfig`, nâng lên `warning`: file-scoped namespace IDE0161, interface `I…`, field private `_camelCase`; UTF-8, LF, newline cuối file). Thêm `.gitattributes` (`eol=lf`) để Windows và CI Linux thống nhất line ending, `dotnet format --verify-no-changes` không lệch. Thêm task T0.2a (CI + auto-merge) vào TASKS.md theo đồng ý của người dùng.
- File thay đổi: `Directory.Build.props`, `global.json`, `.gitignore`, `.gitattributes`, `.editorconfig`, `src/*/*.csproj`, `HomeController.cs` (chỉ line ending)
- Kiểm tra: build ✅ (0 warning, `--no-incremental`) · `dotnet format --verify-no-changes` ✅ · test: chưa có project test (T0.3)
- Vấn đề / ghi chú: quy trình git mới: mỗi task một nhánh `NN-type-T##-slug`, AI push, người dùng mở PR và merge (sẽ tự động hóa ở T0.2a).
- Tiếp theo: T0.2a

### 2026-11-23 — T0.1 Tạo solution + 4 project

- Đã làm: `Hanbit.sln` (ép định dạng `.sln` vì SDK 10 mặc định `.slnx`); `Hanbit.Domain`, `Hanbit.Application`, `Hanbit.Infrastructure` (classlib, net10.0); `Hanbit.Web` (`dotnet new mvc --auth None`). Reference: Application → Domain, Infrastructure → Application, Web → Application + Infrastructure (Web là composition root để gọi DI của Infrastructure). Gỡ `wwwroot/lib` (Bootstrap, jQuery, jquery-validation), `_ValidationScriptsPartial`, `_Layout.cshtml.css`, `site.css`, `site.js`, trang Privacy; layout/Index/Error tối giản, tiếng Việt.
- File thay đổi: `Hanbit.sln`, `src/**`
- Kiểm tra: build ✅ (0 warning) · test — chưa có project test (T0.3) · `dotnet run` → `/` trả 200, route lạ trả 404
- Vấn đề / ghi chú: chưa có `.gitignore` (thuộc T0.2) nên commit chỉ stage file nguồn, `bin/`/`obj/` còn untracked.
- Tiếp theo: T0.2

- [X] 2026-11-23 — Cài Docker Desktop (WSL 2, dữ liệu ở D), dọn ổ C (còn trống ~12 GB), chuyển cache NuGet/npm/Playwright sang D.
- [X] 2026-11-23 — Chuyển từ Blazor sang **ASP.NET Core MVC** + Alpine.js. Cập nhật ARCHITECTURE, TASKS, RULES, AGENT, PRD.
- [X] 2026-11-23 — Chốt: tên tạm Hanbit, dữ liệu 한국어기초사전, MVP chế độ khách, deploy Render. Cập nhật PRD, ARCHITECTURE, TASKS, RULES, AGENT.
- [X] 2026-11-23 — Chuyển tài liệu sang stack .NET 10 + Blazor.
- [X] 2026-11-23 — Soạn bộ tài liệu: PRD, ARCHITECTURE, DESIGN, RULES, TASKS, PROGRESS, AGENT.

## 🐞 Lỗi / vấn đề đang mở

| ID | Mô tả                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                | Task liên quan | Trạng thái                       |
| -- | -------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | --------------- | ---------------------------------- |
| E1 | Docker Desktop (WSL 2) không phân giải DNS registry (`lookup …: no such host`), Windows thì bình thường. Nghi Cloudflare WARP. Cách thử: khởi động lại Docker Desktop; tắt WARP; hoặc Docker Desktop → Settings → Docker Engine thêm `"dns": ["1.1.1.1", "8.8.8.8"]`                                                                                                                                                                                                                                                                                                                                                                                            | T0.7            | Mở — CI job `docker` thay thế |
| E2 | 2026-11-24: chạy import với 4 kết nối song song → sau 35 trang, krdict.korean.go.kr **timeout mọi kết nối** từ máy dev (cả trang chủ) — nghi IP bị chặn tạm vì gọi dồn dập. Đã sửa importer: mặc định 1 kết nối, nghỉ 300 ms/request, thử lại 5 lần chờ 5→120 giây. 35 trang đã cache trong `data-raw/krdict-cache/`. Chờ truy cập lại rồi chạy lại (tiếp tục từ cache). Lần 2 (qua Cloudflare WARP, tuần tự + nghỉ 300 ms): bị chặn lại sau ~54 trang → API không khả thi cho import hàng loạt. **Giải quyết:** chuyển sang file "사전 전체 내려받기" (LMF JSON) — import trên máy, không gọi krdict. | T1.5            | Đóng (2026-11-24)                |

## ❓ Câu hỏi / việc cần xác minh

1. ~~Định dạng & mã ngôn ngữ tiếng Việt của krdict API~~ → đã xác minh (T1.5): `trans_lang=7`, chi tiết ARCHITECTURE §8.
2. ~~Điều khoản bản quyền krdict~~ → đã xác minh (2026-11-24): CC BY-SA 2.0 KR, cho phép thương mại, ghi tác giả + cùng giấy phép; đa phương tiện giấy phép riêng (`content/LICENSE-DATA.md`).
3. Ai duyệt nghĩa tiếng Việt (T1.7)? Mặc định: chủ dự án.
4. ~~Tương phản màu~~ → đã chốt: thêm token `-ink` (xem Quyết định).
5. ~~Lưu chế độ sáng/tối ở đâu~~ → đã chốt: qua `progress-store.js` ở T5.3.
6. ~~Font qua CDN hay tự host~~ → đã chốt: trước mắt giữ CDN.
7. ~~Duyệt `content/hangul.json`~~ → đã duyệt (2026-11-24); tinh chỉnh `vi_hint` khi làm trang `/hangul` (T3.2) nếu cần.
8. ~~Giấy phép phần tự biên soạn~~ → đã chốt: giữ mọi quyền.
9. ~~Nghĩa duyệt hàng loạt chưa tự nhiên (T1.7/T1.8)~~ → người dùng chọn làm theo đề xuất (2026-11-24): sửa `vi` trong `vocab-reviews.json` cho 저 (tôi (khiêm nhường); em, con, cháu), 안녕히 (một cách an lành (안녕히 가세요/계세요: tạm biệt)), 다니다 (bỏ lỗi gõ "l"), 나라 (bỏ trùng + dấu chấm), 반갑다 (vui mừng (được gặp)), 경찰 (cảnh sát).
10. ~~Duyệt nội dung AI soạn ở T1.8~~ → người dùng duyệt theo đề xuất (2026-11-24): `grammar/beginner.json` + 5 bài `courses/beginner/lessons/`, comment đầu file đổi thành "người dùng đã duyệt".
11. ~~Lighthouse trang chủ (DoD T2.2)~~ → đã đo (2026-11-24, Mobile, production): 95 · 96 · 100 · 100.
12. ~~Nghe thử phát âm (DoD T3.1)~~ → người dùng trả lời (2026-11-24): giọng trên máy tính khó nghe, không tự nhiên → ưu tiên giọng Natural/Online (Edge SunHi Natural, Google), lỗi mạng thì về giọng cục bộ; phụ âm cơ bản + phụ âm kép đọc **ghép với ㅏ** (ㄱ → 가, ㄲ → 까) thay cho tên chữ. Android/Safari chưa kiểm — giọng TTS vẫn phụ thuộc thiết bị; giải pháp lâu dài: MP3 tạo trước (Backlog).
13. ~~Màu nút đánh giá ôn tập (T6.3)~~ → người dùng chốt (2026-11-24): **giữ 4 màu** ngữ nghĩa (ngoại lệ có chủ đích của quy tắc 1 màu nhấn).
14. ~~Cold start Render free (T7.6)~~ → người dùng chốt (2026-11-24): **UptimeRobot** ping `https://hanbit.onrender.com/health` mỗi 5 phút để instance không ngủ (1 instance chạy liên tục ≈ 744 giờ/tháng, trong hạn mức 750 giờ free của Render — nếu tạo thêm dịch vụ free khác thì hạn mức dùng chung). Người dùng tự tạo monitor.



## 📝 Quyết định đã chốt

| Ngày           | Quyết định                                                                                                                                        | Lý do                                                                                   |
| --------------- | ---------------------------------------------------------------------------------------------------------------------------------------------------- | ---------------------------------------------------------------------------------------- |
| 2026-11-23      | Tên tạm **Hanbit (한빛)**                                                                                                                    |                                                                                          |
| 2026-11-23      | Dữ liệu từ vựng: **한국어기초사전 (국립국어원)**, CC BY-SA, ghi công bắt buộc                                                           | Nguồn chính thống, có tiếng Việt, có cấp độ                                    |
| 2026-11-23      | Chỉ từ đã duyệt (`reviewed`) mới vào bài học                                                                                              | Nghĩa tiếng Việt sơ cấp có thể có lỗi dịch                                     |
| 2026-11-23      | MVP **chế độ khách**, tiến độ lưu **localStorage** + xuất/nhập JSON                                                            | Ra mắt nhanh, không cần DB                                                            |
| 2026-11-23      | **ASP.NET Core MVC** (Controllers + Razor Views) thay cho Blazor                                                                               | Lựa chọn của người dùng; HTTP thuần, không phụ thuộc WebSocket trên Render    |
| 2026-11-23      | Tương tác phía trình duyệt: **Alpine.js** vendored + ES modules, không Node                                                             | Nhẹ, hợp với Razor View                                                               |
| 2026-11-23      | **Server tính toán – trình duyệt lưu trữ**: API stateless `/api/*`, logic ở C# Domain                                                | Chế độ khách lưu localStorage; không viết logic 2 lần                            |
| 2026-11-23      | Đáp án không gửi xuống HTML; chấm qua API                                                                                                     |                                                                                          |
| 2026-11-23      | Deploy **Render** (Docker Web Service), deploy sớm từ T0.7                                                                                   | Phát hiện lỗi môi trường sớm                                                      |
| 2026-11-23      | Tài khoản + PostgreSQL dời sang giai đoạn 8 (P1)                                                                                                |                                                                                          |
| 2026-11-23      | .NET 10                                                                                                                                              | Chuyên môn của người dùng                                                          |
| 2026-11-23      | Tailwind v4 standalone CLI, Tag Helper/Partial/View Component tự viết                                                                              |                                                                                          |
| ~~2026-11-23~~ | ~~Blazor Web App, InteractiveServer, không dùng ProtectedLocalStorage~~                                                                           | Thay bằng MVC                                                                           |
| 2026-11-23      | Kiến trúc Domain / Application / Infrastructure / Web                                                                                              |                                                                                          |
| 2026-11-23      | SRS SM-2 rút gọn, 4 mức đánh giá                                                                                                               |                                                                                          |
| 2026-11-23      | Thêm token chữ `--success-ink`, `--warning-ink`, `--xp-ink`; màu gốc chỉ làm nền/viền/icon                                             | Màu gốc ở light mode không đạt 4.5:1 khi làm chữ (DESIGN.md §8)                 |
| 2026-11-23      | Lưu chế độ sáng/tối qua `progress-store.js` (T5.3) + script `<head>` đặt `data-theme` trước khi vẽ                                  | Giữ RULES §5 (localStorage chỉ qua progress-store.js)                                 |
| 2026-11-23      | Font qua CDN (Google Fonts, jsDelivr) — trước mắt                                                                                                | Nhanh, tự subset tiếng Hàn; mở CSP cho 3 domain ở T7.3                              |
| 2026-11-23      | Mỗi task 1 nhánh `NN-type-T##-slug` → PR → auto-merge khi CI `build-test` xanh; repo public                                                  | Ruleset/auto-merge miễn phí cho repo public                                            |
| 2026-11-24      | Đợt duyệt 1 = bộ chủ đề A (150 từ): 인사하기, 감사하기, 사과하기, 소개하기(자기소개), 개인 정보 교환하기, 소개하기(가족 소개), 요일 표현하기 | Chọn theo chủ đề tình huống của krdict (dữ liệu thật); khớp 5 bài đầu T1.8 |
| 2026-11-24      | `content/hangul.json` đã duyệt (AI biên soạn, người dùng duyệt)                                                                           | Gợi ý đọc chỉ là phụ — người học nghe audio thật                             |
| 2026-11-24      | Nội dung tự biên soạn (`hangul.json`, `grammar/`, `courses/`): **giữ mọi quyền**                                                  | Có thể mở giấy phép sau; CC thì không rút lại được                           |
| 2026-11-24      | Phát âm chữ cái: phụ âm (cơ bản + kép) đọc ghép với ㅏ (ㄱ → 가), nguyên âm đọc với ㅇ câm (ㅏ → 아); `speech.js` ưu tiên giọng Natural/Online/Google, lỗi → giọng cục bộ | Người dùng: giọng máy tính khó nghe; chỉ cần ghép phụ âm với ㅏ (câu hỏi 12) |
| 2026-11-24      | XP theo số câu đúng: bài học 10 + 1/câu đúng, quiz Hangul 5 + 1/câu đúng, ôn thẻ 1/thẻ, học lại vẫn được XP · streak: ngày có ≥ 1 XP (giờ Việt Nam) · mở khóa bài sau khi **hoàn thành** bài trước (không cần điểm) · hoàn thành bài → **mọi từ** thành thẻ SRS (từ sai đến hạn hôm nay, từ đúng ngày mai) | Người dùng chọn phương án đề xuất (giai đoạn 5) |
| 2026-11-24      | SM-2 rút gọn: Again → lặp 0, đến hạn ngay (ôn lại trong phiên), ease −0,20 · Hard 1 → 1 → ×1,2, ease −0,15 · Good 1 → 3 → ×ease · Easy 3 → 6 → ×ease×1,3, ease +0,15 · ease 1,3–5, khoảng ≤ 3650 ngày, đến hạn 00:00 giờ VN | AI chọn theo SM-2 phổ biến (ARCHITECTURE §7 chỉ nêu khung); hằng số trong `Sm2Scheduler` |
| 2026-11-24      | Giai đoạn 7: thêm `Deque.AxeCore.Playwright` (chỉ project E2E) cho T7.4 · giữ domain `hanbit.onrender.com` · "đã thuộc" = thẻ có khoảng ôn ≥ 21 ngày | Người dùng chọn (axe, domain); ngưỡng 21 ngày AI chọn theo Anki "mature" |
| 2026-11-24      | Nút đánh giá ôn tập giữ 4 màu ngữ nghĩa (ngoại lệ DESIGN §2) · chống cold start bằng UptimeRobot ping `/health` mỗi 5 phút (không nâng gói Render) | Người dùng chọn (câu hỏi 13, 14) |
| 2026-11-28      | Nhắc học: **Web Push** + **GitHub Actions cron** + quy tắc **chưa học hôm nay** (giờ tự chọn, mặc định 20:00 VN, tối đa 1 lần/ngày) | Người dùng chọn. Free, không dịch vụ ngoài; Render free ngủ nên phải có lịch bên ngoài đánh thức |
| 2026-11-28      | Tự cài đặt mã hóa Web Push (RFC 8291 `aes128gcm` + RFC 8292 VAPID) thay package `WebPush` | Package dùng bản nháp `aesgcm` → dịch vụ push Apple (iPhone) không nhận; bỏ luôn `Portable.BouncyCastle` đã ngừng phát triển. Kiểm bằng vector RFC 8291 Phụ lục A |
| 2026-12-15      | `content/topics/`: từ vựng theo chủ đề lấy từ file **người dùng tự soạn** — nghĩa của người dùng coi như đã duyệt, không cần ghi nguồn; ôn bằng 4 trò (Flashcard → Ghép cặp tính giờ → Nghe và xếp chữ → Viết), tiến độ tách khỏi SRS | Người dùng yêu cầu và xác nhận (không phải dữ liệu AI tự bịa, không phải giáo trình có bản quyền) |

---

## Mẫu ghi nhật ký

```md
### YYYY-MM-DD — T#.# Tên task
- Đã làm: …
- File thay đổi: …
- Kiểm tra: build ✅ (0 warning) · test ✅
- Vấn đề / ghi chú: …
- Tiếp theo: T#.#
```
