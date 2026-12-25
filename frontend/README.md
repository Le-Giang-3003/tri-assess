# TriAssess — Frontend

React 18 + TypeScript + Vite. Nói chuyện với `backend/` qua REST `api/v1` và (giai đoạn sau) SignalR.

> **Trạng thái: 43/44 màn đã dựng** (SCR-03 một phần). Router thật ở `src/app/router/`,
> 12 thư mục `features/` khớp 12 module backend, `lib/api-client.ts` đã viết, bộ token của `/DESIGN.md` v2
> đã vào `src/styles/globals.css`.
> **Màn nào xong, màn nào chưa: bảng §7 của `docs/design/frontend-flows.md`** — đó là nơi duy nhất giữ
> trạng thái từng màn, file này không nhắc lại để khỏi lệch.
> **Backend xong 12/12 module.** FE đã theo kịp API ngày 2026-11-23 (ACD 1.1.0, OBS 1.1.0, REG 1.2.0,
> USR 1.2.0, FWK 1.1.0, SCH 1.1.0). Còn thiếu: kênh realtime `FR-OBS-11` (SignalR), SCR-03 dạng 5 mốc.

---

## 1. Chạy lần đầu

```bash
cd frontend
cp .env.example .env.local     # rồi mở ra điền các field có <...>
npm ci                         # cây đã khoá; thêm package thì dùng npm install <tên>
npm run dev                    # http://localhost:5173
```

Backend phải chạy song song (`dotnet run --project src/TriAssess.Api` ở thư mục `backend`), nếu không
mọi request sẽ lỗi mạng.

**Cổng 5173 là cố định, đừng đổi.** `vite.config.ts` đặt `strictPort: true` có chủ ý: backend ghim
origin `http://localhost:5173` ở **một** chỗ — `Frontend:BaseUrl` trong
`appsettings.Development.json` — và cả origin của CORS lẫn allow-list callback của Google đều dẫn
xuất từ đó. Nếu để Vite tự nhảy sang 5174 khi 5173 bị chiếm, Google trả `redirect_uri_mismatch` và
CORS chặn mọi request — mà thông điệp lỗi hiện ra **không hề nhắc tới cổng**, nên sẽ mất rất nhiều
thời gian để lần ra. Thà để Vite báo "port in use" ngay.

Thật sự phải chạy cổng khác thì sửa `Frontend:BaseUrl` cho khớp, rồi thêm URL callback mới vào
_Authorized redirect URIs_ của OAuth client ở Google Cloud Console.

---

## 2. Lệnh hay dùng cho FE

| Lệnh                              | Việc                                         |
| --------------------------------- | -------------------------------------------- |
| `npm run dev`                     | Dev server, HMR                              |
| `npm run build`                   | `tsc -b` rồi `vite build` → `dist/`          |
| `npm run preview`                 | Phục vụ `dist/` để thử bản production        |
| `npm run typecheck`               | Chỉ kiểm kiểu, không build                   |
| `npm run lint` / `lint:fix`       | ESLint                                       |
| `npm run format` / `format:check` | Prettier                                     |
| `npm test`                        | Unit + component test (Vitest), chạy một lần |
| `npm run test:watch`              | Vitest watch mode                            |
| `npm run test:coverage`           | Coverage → `coverage/`                       |
| `npm run e2e`                     | Playwright; tự dựng dev server               |
| `npm run e2e:install`             | Tải Chromium cho Playwright (chạy một lần)   |

**`npm run build` chạy `tsc -b` trước `vite build` có chủ ý.** Vite chỉ _xoá_ type khi transpile, nó
**không** typecheck. Bỏ `tsc -b` thì lỗi kiểu lọt hết vào bundle.

---

## 3. Cấu trúc thư mục

```
frontend/
├── e2e/                      Playwright spec (.spec.ts). KHÔNG để file test Vitest ở đây.
├── i18n/                     Plugin Vite thay câu tiếng Việt bằng lời gọi tra từ điển (xem §11)
├── public/                   Asset phục vụ nguyên trạng (favicon, robots.txt). Không qua bundler.
└── src/
    ├── main.tsx              Điểm vào: tạo root, nạp globals.css, gắn <RouterProvider>
    ├── vite-env.d.ts         Khai kiểu cho biến môi trường (xem §6)
    │
    ├── app/                  Khởi tạo app — KHÔNG chứa logic nghiệp vụ
    │   ├── providers/        QueryClientProvider, AuthProvider, ThemeProvider...
    │   ├── router/           Khai báo route, route guard theo role/phân công
    │   └── layouts/          Khung trang dùng chung (sidebar, topbar, breadcrumb)
    │
    ├── features/             MỘT THƯ MỤC MỖI MODULE — khớp 1:1 với backend
    │   ├── auth/             backend đã xong — làm trước
    │   │   ├── api/          Hàm gọi endpoint + queryKeys + hook TanStack Query
    │   │   ├── components/   Component chỉ dùng trong module này
    │   │   ├── hooks/        Hook chỉ dùng trong module này
    │   │   ├── pages/        Component cấp màn hình (gắn vào router)
    │   │   ├── store/        Zustand store của module (nếu cần)
    │   │   └── types/        Type khớp request/response của module
    │   ├── usr/  acd/  reg/  fwk/  sch/  evd/
    │   └── obs/  ai/   anl/  tri/  rpt/
    │
    ├── components/
    │   ├── ui/               shadcn/ui — SINH BỞI CLI, không sửa tay (xem §5)
    │   └── common/           Component dùng chung của app (EmptyState, DataTable, PageHeader...)
    │
    ├── lib/                  Hạ tầng không dính nghiệp vụ
    │                         api-client.ts · problem-details.ts · query-client.ts
    │                         signalr.ts · utils.ts (hàm `cn`, do shadcn tạo)
    ├── hooks/                Hook dùng chung (useDebounce, useMediaQuery...)
    ├── stores/               Zustand store toàn cục (session, theme, sidebar)
    ├── types/                Type dùng chung nhiều module (enum, Problem Details, phân trang)
    ├── constants/            Hằng số: đường dẫn route, mã lỗi, nhãn enum
    ├── config/               Đọc + validate `import.meta.env` (xem §6)
    ├── locales/              en.json — bản dịch tiếng Anh của giao diện (xem §11)
    ├── styles/               globals.css — design token của shadcn, Tailwind v4
    └── test/                 setup.ts của Vitest, test helper, fixture
```

### 3.1 Vì sao chia theo `features/` chứ không theo `components/ hooks/ pages/`

Dự án có **98 function trải 12 module**. Chia theo loại file thì mỗi lần làm một function phải sửa
rải rác 5 thư mục, và không ai nhìn ra được một module gồm những gì. Chia theo module thì **xoá một
module là xoá một thư mục**, và đọc một module là đọc liền mạch _màn hình → hook → lệnh gọi API_.

Đây là bản sao của **vertical slice** mà backend đang dùng (`backend/CLAUDE.md` §2.1): ở backend một thao tác là
một file; ở frontend một module là một thư mục.

### 3.2 Mã module khớp backend

Dùng **đúng** mã ba chữ của SRS làm tên thư mục, không tự dịch sang tiếng Anh dài dòng
(`features/sch/` chứ không `features/scheduling/`). Nhờ vậy `FR-SCH-04` trong tài liệu tra được ra thư
mục code chỉ bằng mắt.

| Thư mục          | Module                      | Function | Trạng thái backend                                                                                                |
| ---------------- | --------------------------- | -------- | ----------------------------------------------------------------------------------------------------------------- |
| `features/auth/` | Xác thực                    | 6        | **Xong** — 9 endpoint, API doc §3 có input/output đầy đủ                                                          |
| `features/usr/`  | Người dùng và hệ thống      | 6        | **Xong** — 25 endpoint; `FR-USR-02` ở SCR-14                                                                      |
| `features/acd/`  | Thiết lập học vụ            | 9        | **Xong** — 27 endpoint                                                                                            |
| `features/reg/`  | Phạm vi và truy vết         | 10       | **Xong** — 20 endpoint                                                                                            |
| `features/fwk/`  | Khung đánh giá              | 7        | **Xong** — 17 mục tài liệu (18 action)                                                                            |
| `features/sch/`  | Xếp lịch                    | 13       | **Xong** — 27 endpoint                                                                                            |
| `features/evd/`  | Minh chứng                  | 8        | 7/8 FR xong — 11 endpoint (`EVD-05` là job nền)                                                                   |
| `features/obs/`  | Ghi nhận của các nguồn      | 11       | **Xong** — 20 mục tài liệu (26 action); chưa có SignalR cho `OBS-11`                                              |
| `features/ai/`   | AI Assessment Service       | 5        | **Xong** — 9 endpoint; panel ở SCR-42 (hội đồng) và màn minh chứng của GVHD, công tắc theo kỳ ở `/admin/settings` |
| `features/anl/`  | Analytics Engine            | 4        | **Xong** — 5 endpoint                                                                                             |
| `features/tri/`  | Triangulation và quyết định | 14       | **Xong** — ma trận, quyết định, điểm, mục cần xử lý ở SCR-42; chuyển hạng mục SCR-29                              |
| `features/rpt/`  | Báo cáo                     | 5        | **Xong** — tiến độ SCR-27, xuất SCR-28, thông báo SCR-05, kết quả sinh viên SCR-57/58                             |

Đã dựng thư mục con cho cả 12 module. Module mới thì dựng theo khuôn của `auth/` ở trên.

### 3.3 Ba luật về ranh giới thư mục

| Luật                                                      | Vì sao                                                                                                                                                      |
| --------------------------------------------------------- | ----------------------------------------------------------------------------------------------------------------------------------------------------------- |
| **`features/X` không import từ `features/Y`**             | Hai module phụ thuộc nhau là dấu hiệu thứ dùng chung đó thuộc `components/common/`, `hooks/` hay `types/`. Cross-import là đường ngắn nhất tới import vòng. |
| **`lib/` và `components/ui/` không biết gì về nghiệp vụ** | Không có `if (role === 'Lecturer')` trong `lib/`. Chúng là hạ tầng, phải dùng được ở mọi module.                                                            |
| **`app/` không chứa logic nghiệp vụ**                     | Nó chỉ lắp ghép: provider nào bọc provider nào, route nào trỏ page nào.                                                                                     |

Dùng alias `@/` thay vì leo `../../../` — ESLint chặn việc leo quá một tầng, vì đường dẫn tương đối
dài khiến di chuyển file thành việc sửa 20 chỗ.

---

## 4. Tầng data — TanStack Query + axios + Zustand

Phân vai rõ, đừng trộn:

| Thứ                                          | Giữ ở đâu             | Ví dụ                                                       |
| -------------------------------------------- | --------------------- | ----------------------------------------------------------- |
| **Server state** — dữ liệu thuộc về backend  | TanStack Query        | danh sách nhóm, chi tiết lượt review, ma trận triangulation |
| **Client state** — chỉ tồn tại ở trình duyệt | Zustand (`stores/`)   | session hiện tại, trạng thái sidebar, theme                 |
| **Form state**                               | react-hook-form + zod | mọi form nhập liệu                                          |

**Không copy dữ liệu từ Query sang Zustand.** Đó là nguồn của bug "dữ liệu cũ sau khi mutation" —
cache của Query đã là nguồn sự thật, và nó tự invalidate được.

### 4.1 Những thứ `lib/api-client.ts` phải lo

1. `baseURL` lấy từ `config/env.ts`, không hard-code.
2. Gắn `Authorization: Bearer {accessToken}`.
3. Gặp `401 TOKEN_EXPIRED` thì gọi `POST /auth/refresh` **một lần**, **xếp hàng** các request đang dở,
   rồi chạy lại. Refresh song song nhiều lần sẽ chạm cơ chế **xoay vòng refresh token** của backend
   (`FR-AUTH-02`) — backend coi token dùng lại là dấu hiệu bị trộm và **thu hồi cả chuỗi**, đẩy người
   dùng ra ngoài. Đây là cái bẫy dễ sập nhất của cả tầng data.
4. Parse **Problem Details (RFC 9457)** và luôn bắt theo field **`code`**, **không bắt theo `title`** —
   `title` đổi theo `Accept-Language`, `code` là hợp đồng (API doc §1.4).
5. Gửi `If-Match` khi PUT/PATCH tài nguyên có `rowVersion`, và `Idempotency-Key` khi POST tạo tài
   nguyên hoặc chạy job (API doc §1.2).

### 4.2 Giờ và múi giờ

API **luôn** trả UTC có hậu tố `Z`; frontend đổi sang **UTC+7** khi hiển thị. `LockAt` là 00:00 UTC+7
của ngày review (`BR-18`), nên giá trị UTC trả về là `17:00Z` của **ngày hôm trước** — **đúng, không
phải lỗi**. Đừng "sửa" bằng cách cộng trừ giờ thủ công ở chỗ nào đó.

### 4.3 Ba mã 403 phải hiển thị khác nhau

Backend tách ba mã tương ứng ba lớp phân quyền (`NFR-05`, API doc §2.1). UI phải nói khác nhau, vì
cách người dùng xử lý khác nhau:

| `code`                           | Nghĩa                                                      | UI nên nói                                        |
| -------------------------------- | ---------------------------------------------------------- | ------------------------------------------------- |
| `FORBIDDEN_ROLE`                 | Sai vai trò tài khoản                                      | "Bạn không có quyền truy cập chức năng này."      |
| `FORBIDDEN_ASSIGNMENT`           | Đúng vai trò, nhưng không được phân công vào nhóm/lượt này | "Bạn không được phân công cho nhóm/lượt này."     |
| `FORBIDDEN_BEFORE_JUDGMENT_LOCK` | `BR-31` — chưa khoá đánh giá nên chưa được xem             | "Nội dung này mở sau khi hội đồng khoá đánh giá." |

Gộp cả ba thành "Không có quyền" là làm người dùng bế tắc mà không biết phải làm gì.

---

## 5. shadcn/ui

Preset `radix-nova` (Radix primitives, icon Lucide, font Geist). Cấu hình ở `components.json`.

```bash
npx shadcn@latest add button dialog table form
```

Component rơi vào `src/components/ui/`. Thư mục đó **sinh bởi CLI** nên đã bị loại khỏi ESLint,
Prettier và coverage — để bản trong repo giống upstream, dễ so khi cập nhật. Cần biến thể riêng thì
**bọc** nó trong `components/common/`, đừng sửa file trong `ui/`.

Design token (màu, bán kính, font) ở `src/styles/globals.css`. Đổi màu thương hiệu thì sửa biến
`--primary`, `--background`... ở đó, **đừng** rải `bg-[#1e40af]` khắp component.

---

## 6. Biến môi trường

Đọc `.env.example` — nó là tài liệu đầy đủ, kể cả quy ước thêm biến mới.

Hai điều quan trọng nhất:

**Mọi biến `VITE_*` đi vào bundle tải về máy người dùng.** Ai mở DevTools cũng đọc được. Chỉ đặt giá
trị công khai: URL, client ID, feature flag. Secret (Google ClientSecret, JWT SigningKey, API key của
LLM) sống ở backend, trong `appsettings.Development.json` (`NFR-08`).

**Thêm một biến là sửa ba chỗ:** `.env.example` → `src/vite-env.d.ts` → `src/config/env.ts`, rồi nhắc
trong mô tả PR. Thiếu chỗ nào cũng thành một kiểu lỗi khác nhau; `.env.example` giải thích từng kiểu.

---

## 7. Test

| Bộ             | Chạy gì                                                | File ở đâu                                    |
| -------------- | ------------------------------------------------------ | --------------------------------------------- |
| **Vitest**     | Logic thuần, hook, component (jsdom + Testing Library) | `src/**/*.test.ts(x)` — **cạnh file nó test** |
| **Playwright** | Luồng thật qua trình duyệt                             | `e2e/*.spec.ts`                               |

Hai bộ **không được để lẫn thư mục**. `vite.config.ts` đã loại `e2e/**` khỏi Vitest, vì nếu Vitest nạp
một file dùng `@playwright/test` thì nó chết với thông điệp
`Playwright Test did not expect test() to be called here` — đọc vào không hề thấy liên quan tới cấu
hình.

Playwright cần tải Chromium một lần: `npm run e2e:install`.

---

## 8. Quyết định kỹ thuật — và lý do

| Quyết định                               | Lý do                                                                                                                                                                            |
| ---------------------------------------- | -------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| **React `18.3.1`**, không phải 19        | Phiếu đăng ký v1.1 khai "React 18 + TypeScript". AGENTS.md coi phiếu là **căn cứ cao nhất về phạm vi**. Nâng lên 19 thì sửa 3 dòng trong `package.json`.                         |
| **react-router `7.18.4`**, không phải 8  | react-router 8 khai peer `react >=19.2.7`, tức **nâng router là buộc phải nâng React**. Bản 7.18.4 nhận `react >=18`. Mọi package khác trong stack đều nhận cả 18 và 19.         |
| **TypeScript `5.9.3`**, không phải 7     | `typescript-eslint@8.72.0` khai peer `typescript >=4.8.4 <6.1.0`. Dùng TS 7 thì ESLint vỡ, mà cảnh báo peer của npm rất dễ bị bỏ qua. Nâng TS phải nâng kèm `typescript-eslint`. |
| **Version ghim CHÍNH XÁC**, không `^`    | 5 người cài ở 5 thời điểm khác nhau sẽ ra 5 cây dependency khác nhau, và bug "chỉ máy em mới lỗi" rất khó lần. Nâng package là một commit có chủ ý, thấy rõ trong diff.          |
| **ESLint bật rule cần type information** | `recommendedTypeChecked` bắt được `no-floating-promises` — `await` bị quên trong một app đầy request bất đồng bộ là lỗi âm thầm nhất.                                            |
| **`simple-import-sort`**                 | Thứ tự import do lint ép thì diff sạch; để mỗi người một kiểu thì mọi PR đều có nhiễu.                                                                                           |
| **`noUncheckedIndexedAccess: true`**     | `arr[0]` có kiểu `T \| undefined`. Hơi phiền, nhưng đúng — và nó chặn đúng loại crash hay gặp khi render danh sách rỗng.                                                         |

---

## 9. Trước khi mở PR

Checklist của backend ở `AGENTS.md` §5 vẫn áp dụng; riêng frontend thêm:

| #   | Việc                                                                                                               |
| --- | ------------------------------------------------------------------------------------------------------------------ |
| 1   | `npm run typecheck`, `npm run lint`, `npm test` đều xanh                                                           |
| 2   | `npm run format:check` xanh (hoặc chạy `npm run format` trước)                                                     |
| 3   | Đã đọc đúng `FR-xxx-nn` trong SRS §3.2 **và** SRS §3.1.3 (Screen Authorization) cho màn hình mình làm?             |
| 4   | Màn hình có chặn đúng theo role **và** phân công, không chỉ ẩn nút?                                                |
| 5   | Lỗi hiển thị theo `code`, không theo `title`; ba mã 403 nói khác nhau? (§4.3)                                      |
| 6   | Không hard-code ngưỡng, giờ slot, trọng số — đọc từ API (`NFR-21`)                                                 |
| 7   | Nếu thêm biến môi trường: đã sửa đủ `.env.example` + `vite-env.d.ts` + `config/env.ts`, và đã nhắc trong mô tả PR? |
| 8   | `git status` không có `.env.local`, không có `dist/`, không có `playwright-report/`                                |
| 9   | Thêm hay sửa câu trên giao diện: đã cập nhật `src/locales/en.json`? `npm test` liệt kê câu còn thiếu (§11)         |

---

## 10. Trang chủ theo role — chỗ gắn của mọi module

Trang chủ (`SCR-03`) có **một dashboard cho mỗi role tài khoản**: Admin · Program Manager · Giảng viên ·
Sinh viên. Tài khoản giữ nhiều role chọn bảng bằng tab (`/?view=pm`). Nội dung khai ở **một chỗ**:
`src/app/dashboard/registry.ts`.

Mỗi dashboard có hai danh sách:

|           | Là gì                                                                                                        |
| --------- | ------------------------------------------------------------------------------------------------------------ |
| `panels`  | Panel đã có dữ liệu thật — component nằm trong module của nó, `features/<mã>/components/DashboardPanels.tsx` |
| `planned` | Panel đã biết sẽ có nhưng module chưa xong — hiện thành dòng "Sẽ gắn vào bảng này" kèm mã FR đang chờ        |

**Làm xong một module thì gắn nó vào dashboard** theo ba bước ghi ở đầu `registry.ts`: viết panel trong
module, chuyển dòng `planned` tương ứng sang `panels`, chạy `npm test` (`registry.test.ts` kiểm id trùng
và lưới 12 cột không bị lỗ). Không cần sửa router, `HomePage` hay `RoleDashboard`.

---

## 11. Hai ngôn ngữ — Việt và Anh

Người dùng đổi ở trang đăng nhập hoặc menu tài khoản; lựa chọn nằm ở `localStorage`, mặc định tiếng Việt.

**Viết màn hình thì cứ viết tiếng Việt thẳng trong mã, không bọc `t()`.** Lúc build, `i18n/plugin.ts` tự thay
mỗi câu tiếng Việt bằng lời gọi tra `src/locales/en.json`, khoá là chính câu đó. Việc phải làm khi thêm hay
sửa câu là thêm một dòng vào `en.json`; `npm test` (`i18n/extract.test.ts`) đỏ và in ra đúng khoá còn thiếu.

| Tình huống                           | Khoá và bản dịch trong `en.json`                                                                                          |
| ------------------------------------ | ------------------------------------------------------------------------------------------------------------------------- |
| Câu có biến: `Còn {n} ngày`          | `"Còn {0} ngày": "{0} {0\|day\|days} left"` — `{0\|a\|b}` chọn số ít hay số nhiều (trong JSON viết `\|` là dấu sổ thường) |
| Chữ không dấu: `Xem`, `GVHD`, `Xong` | Plugin **không tự nhận ra** — chỉ dịch khi khoá đã có trong `en.json`, và test không nhắc được                            |
| Một câu, hai nghĩa khác nhau         | Chỉ có một bản dịch cho mỗi câu — viết câu tiếng Việt rõ hơn ở một trong hai chỗ                                          |

Đổi ngôn ngữ thì **trang nạp lại**, vì nhãn khai ở hằng số cấp module chỉ dựng một lần.

**Chưa dịch: chữ do backend trả về** — nội dung thông báo, lỗi theo từng ô của form, chi tiết điều kiện chuyển
mốc, email, file xuất. Riêng thông điệp lỗi, bản tiếng Anh đọc từ `code` (`lib/problem-details.ts`).
