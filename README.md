<div align="center">

# TriAssess

**A Human–AI–Analytics Triangulation Platform for Software Engineering Capstone Assessment**

Nền tảng hỗ trợ hội đồng đánh giá đồ án tốt nghiệp Kỹ thuật phần mềm ra quyết định
**nhất quán, truy vết được và dựa trên bằng chứng từ nhiều nguồn**.

[![CI](https://github.com/Le-Giang-3003/tri-assess/actions/workflows/ci.yml/badge.svg)](https://github.com/Le-Giang-3003/tri-assess/actions/workflows/ci.yml)
![.NET](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet&logoColor=white)
![React](https://img.shields.io/badge/React-18-61DAFB?logo=react&logoColor=black)
![TypeScript](https://img.shields.io/badge/TypeScript-5.9-3178C6?logo=typescript&logoColor=white)
![SQL Server](https://img.shields.io/badge/SQL%20Server-2022-CC2927?logo=microsoftsqlserver&logoColor=white)
![Tests](https://img.shields.io/badge/tests-1595%20passing-success)

</div>

---

## Vấn đề

Đánh giá đồ án tốt nghiệp (SEP490) hiện dựa gần như hoàn toàn vào **quan sát của hội đồng trong 45 phút**.
Nhóm nói gì cũng khó kiểm chứng, đóng góp thật của từng sinh viên không nhìn thấy được, và hai hội đồng
khác nhau có thể kết luận khác nhau trên cùng một mức chất lượng. Khi cần giải thích *vì sao* một nhóm
trượt, không ai dựng lại được chuỗi bằng chứng.

## Cách tiếp cận — ba trụ bằng chứng

Mọi thứ cần kiểm được mô hình hoá thành một **claim** (nhận định), và mỗi claim được xác minh bởi tối đa
**ba trụ bằng chứng độc lập**:

| Trụ | Nguồn | Ai ghi |
| --- | --- | --- |
| 🟢 **Internal** | Nhóm tự khai, GVHD xác nhận | Sinh viên + giảng viên hướng dẫn |
| 🟣 **External** | Quan sát trực tiếp tại buổi bảo vệ | Hội đồng |
| 🟠 **Industry** | Analytics Engine tất định (Git, CI, chất lượng mã), quy tắc hệ thống, AI | Máy |

Kết quả của một claim là **trạng thái đồng thuận giữa các trụ** cộng phán định đạt/không đạt —
**không phải một điểm trung bình**. Hai nguyên tắc bất di bất dịch:

1. **Con người quyết định.** AI và analytics chỉ đo và gợi ý; giao diện không bao giờ trình bày đầu ra
   của máy như một phán quyết. Hội đồng thậm chí **không được** chọn kết luận tốt hơn mức gợi ý.
2. **Blind-then-reveal.** Bằng chứng Industry bị ẩn khỏi hội đồng cho tới khi họ đã khoá đánh giá của
   chính mình — để số liệu của máy không mồi chài nhận định của con người.

---

## Tính năng chính

- **Quản lý kỳ và chuỗi mốc** — kỳ, mốc (Fall 2026 có 5 mốc), vòng đời mốc với tiền kiểm bốn kết quả
  (`Passed` / `Failed` / `Warning` / `Deferred`).
- **Đăng ký nhóm và đề tài** — nhóm, thành viên, đề tài, use case, workflow phê duyệt của GVHD và phản biện.
- **Khung đánh giá cấu hình được** — nhận định, ngưỡng, dung sai, trọng số, thành phần điểm; khung đã
  `Published` là **chỉ đọc** để kết quả của một kỳ luôn giải thích được bằng bộ ngưỡng đã dùng.
- **Xếp lịch và hội đồng** — đăng ký lịch rảnh của giảng viên, slot, phân công hội đồng (chủ tịch, thư ký,
  phản biện), công bố lịch, thông báo.
- **Thu thập minh chứng** — nộp bài theo mốc, niêm phong (`seal`) không sửa được, đồng bộ repository GitHub
  bằng job nền, kho artifact.
- **Buổi hội đồng** — biên bản, điểm danh, ghi nhận quan sát theo từng nhận định, ký và công bố quyết định.
- **Analytics Engine** — chỉ số tất định từ Git/CI (commit, đóng góp theo người, chất lượng mã), snapshot
  chụp tại thời điểm niêm phong nên số liệu không trôi.
- **Trợ lý AI** — đọc nội dung tài liệu (`.docx` · `.pdf` · `.md`) đối chiếu SRS ↔ sản phẩm, SDD ↔ mã nguồn,
  độ tin cậy của test report; **lọc email và mã sinh viên khỏi prompt** trước khi gửi nhà cung cấp.
  Chọn provider bằng cấu hình: Anthropic Claude hoặc bất kỳ endpoint OpenAI-compatible nào
  (OpenRouter · Groq · DeepSeek · Ollama…).
- **Tam giác hoá (Triangulation)** — thuật toán TRI-2 ở tầng Domain đối chiếu ba trụ, sinh gợi ý kết luận,
  theo dõi hạn sửa, ép các quy tắc niêm phong quyết định.
- **Báo cáo và thông báo** — xuất báo cáo nền, bảng tin kết quả cho sinh viên, audit log cho mọi thay đổi dữ liệu.

---

## Kiến trúc

```
┌──────────────────────────┐        REST api/v1         ┌───────────────────────────────┐
│  Frontend (Vercel)       │  ───────────────────────▶  │  TriAssess.Api (ASP.NET Core) │
│  React 18 · TS · Vite    │  ◀───────────────────────  │  40 controller · 219 action   │
│  Tailwind v4 · shadcn/ui │   envelope JSON            └───────────────┬───────────────┘
└──────────────────────────┘   + RFC 9457 errors                       │
                                                        ┌──────────────▼────────────────┐
                                                        │  Application (CQRS/MediatR)   │
                                                        │  Command · Query · Validator  │
                                                        └──────────────┬────────────────┘
                                                        ┌──────────────▼────────────────┐
                                                        │  Domain (thuần, có test riêng)│
                                                        │  TriangulationAlgorithm …     │
                                                        └──────────────┬────────────────┘
                                                        ┌──────────────▼────────────────┐
                                                        │  Infrastructure               │
                                                        │  EF Core 8 · SQL Server       │
                                                        │  GitHub · LLM · SMTP · Store  │
                                                        └───────────────────────────────┘
```

**Clean Architecture + CQRS.** Domain không biết gì về database; Application nói chuyện qua abstraction;
Infrastructure là chỗ duy nhất chạm thế giới bên ngoài.

**Phân quyền nhiều lớp** (`NFR-05`) — endpoint kiểm cả role lẫn phân công:

| Lớp | Câu hỏi | Mã lỗi |
| --- | --- | --- |
| 1 — Role tài khoản | "Bạn có phải Student không?" | `FORBIDDEN_ROLE` |
| 2 — Phân công | "Bạn có phải leader của **chính nhóm này** không?" | `FORBIDDEN_ASSIGNMENT` |
| 3 — Thời điểm | "Đánh giá của bạn đã khoá chưa?" (blind-then-reveal) | `FORBIDDEN_BEFORE_JUDGMENT_LOCK` |

---

## Công nghệ

| Lớp | Thành phần |
| --- | --- |
| **Backend** | .NET 8 · ASP.NET Core · MediatR · FluentValidation · EF Core 8 · SQL Server |
| **Frontend** | React 18 · TypeScript 5.9 · Vite · Tailwind v4 · shadcn/ui (Radix) · TanStack Query · Zustand · react-hook-form + Zod |
| **Xác thực** | Google OAuth (đường chính) · JWT + refresh token · email/mật khẩu (dự phòng) |
| **Tích hợp** | GitHub REST API · Anthropic Messages API / OpenAI-compatible · SMTP |
| **Kiểm thử** | xUnit (1 245 unit + 350 integration trên SQLite in-memory) · Vitest · Playwright |
| **CI/CD** | GitHub Actions (CI mọi PR) · MonsterASP (API) · Vercel (frontend) |

---

## Bắt đầu

### Yêu cầu

- [.NET SDK 8.0+](https://dotnet.microsoft.com/download)
- [Node.js 22.12+](https://nodejs.org)
- SQL Server (LocalDB là đủ cho máy dev)

### Backend

```bash
cd backend/src/TriAssess.Api
cp appsettings.Example.json appsettings.Development.json
```

Mở `appsettings.Development.json` và điền **năm** giá trị có dấu `<...>`:

| Field | Lấy ở đâu |
| --- | --- |
| `Jwt:SigningKey` | Chuỗi ngẫu nhiên ≥ 32 byte do bạn tự sinh |
| `Google:ClientId`, `Google:ClientSecret` | Google Cloud Console → OAuth client |
| `Seed:FirstAdminEmail` | **Email Google thật của bạn** — xem cảnh báo dưới |
| `ConnectionStrings:Default` | Chỉ sửa nếu không dùng LocalDB |

> [!WARNING]
> `Seed:FirstAdminEmail` **chỉ được đọc một lần**, lúc database chưa có Admin nào. Hệ thống **không có
> tự đăng ký**, nên đây là đường vào duy nhất. Khởi động app khi field còn là placeholder sẽ để lại một
> Admin không ai đăng nhập được — khi đó phải `UPDATE Users SET Email = '<email thật>' WHERE Id = 1`
> hoặc xoá database rồi dựng lại.

```bash
cd backend
dotnet restore
dotnet run --project src/TriAssess.Api     # Swagger ở /swagger
```

### Frontend

```bash
cd frontend
cp .env.example .env.local     # rồi điền các field có <...>
npm ci
npm run dev                    # http://localhost:5173
```

> [!IMPORTANT]
> **Cổng 5173 là cố định** (`strictPort: true` có chủ ý). Backend ghim origin frontend ở đúng một chỗ —
> `Frontend:BaseUrl` — và CORS lẫn allow-list callback của Google đều dẫn xuất từ đó. Để Vite nhảy sang
> 5174 thì Google trả `redirect_uri_mismatch` và CORS chặn mọi request, mà thông điệp lỗi **không hề
> nhắc tới cổng**.

### Dữ liệu mẫu

Repo **không** chứa dữ liệu demo và không được commit dữ liệu thật của sinh viên. Dựng dữ liệu test
trên database trống bằng:

```bash
node tools/seed/seed.mjs       # gọi API, không ghi thẳng DB — xem tools/seed/README.md
```

---

## Cấu trúc repo

```
tri-assess/
├── backend/
│   ├── src/
│   │   ├── TriAssess.Api/             # Controller, middleware, DI, cấu hình
│   │   ├── TriAssess.Application/     # Command · Query · Handler · Validator (CQRS)
│   │   ├── TriAssess.Domain/          # Entity, enum, thuật toán thuần (TRI-2)
│   │   └── TriAssess.Infrastructure/  # EF Core, migration, GitHub, LLM, SMTP, storage
│   └── tests/
│       ├── TriAssess.Application.UnitTests/
│       └── TriAssess.Api.IntegrationTests/
├── frontend/
│   └── src/
│       ├── app/                       # Router, layout, provider
│       ├── features/                  # 12 thư mục khớp 12 module backend
│       └── components/ · lib/ · stores/ · styles/
├── docs/                              # SRS, API contract, SDD, test plan, runbook deploy
├── tools/seed/                        # Script dựng dữ liệu test qua API
└── .github/workflows/                 # CI + deploy staging/production
```

---

## Tài liệu

| Bạn cần | Đọc |
| --- | --- |
| Bản đồ toàn bộ `docs/` | [`docs/README.md`](docs/README.md) |
| Yêu cầu chức năng (98 FR · 12 module), NFR, màn hình | [`docs/srs/`](docs/srs/) — bắt đầu từ `00-index.md` |
| Hợp đồng API cho frontend | [`docs/api/README.md`](docs/api/README.md) rồi `docs/api/<module>.md` |
| Thiết kế database (≈70 bảng), ERD | `docs/reports/Report4_Software_Design_Document.md` §2 |
| Hiểu sâu nghiệp vụ từng module | [`docs/design/module-deep-dive.md`](docs/design/module-deep-dive.md) |
| Flow nhìn từ frontend, 44 màn hình | [`docs/design/frontend-flows.md`](docs/design/frontend-flows.md) |
| Runbook deploy staging / production | [`docs/ops/deployment.md`](docs/ops/deployment.md) |
| Quy ước viết code (điều kiện merge) | [`CLAUDE.md`](CLAUDE.md) · [`backend/CLAUDE.md`](backend/CLAUDE.md) · [`frontend/README.md`](frontend/README.md) |
| Design system v2 · định vị sản phẩm | [`DESIGN.md`](DESIGN.md) · [`PRODUCT.md`](PRODUCT.md) |

---

## Kiểm thử

```bash
# Backend — 1 595 test; integration chạy trên SQLite in-memory nên không cần SQL Server
cd backend
dotnet test

# Frontend
cd frontend
npm run lint && npm run typecheck && npm test
npm run e2e          # Playwright
```

Test tay theo endpoint: bộ **Postman** (`docs/plans/postman/`) và bộ **ApiDog** 1 394 ca
(`docs/plans/apidog/`) — cả hai sinh ra từ cùng một file spec nên hợp đồng HTTP không bao giờ lệch nhau.

---

## Trạng thái

| Phần | Trạng thái |
| --- | --- |
| **Backend** | ✅ 12/12 module (AUTH · USR · ACD · REG · FWK · SCH · EVD · OBS · ANL · AI · TRI · RPT) — 219 action trên 40 controller |
| **Frontend** | 🟡 43/44 màn đã dựng |
| **Test** | ✅ 1 595 test xanh (1 245 unit + 350 integration) |
| **Còn khuyết** | Kênh realtime SignalR của `FR-OBS-11`; hàng đợi gửi lại email; SonarQube chưa nối |

Chi tiết từng FR chưa làm và lý do: [`CLAUDE.md`](CLAUDE.md) §6 ·
[`docs/plans/be-open-issues.md`](docs/plans/be-open-issues.md).

---

## Bảo mật

- **Không commit secret.** `appsettings.Development.json` và `frontend/.env.local` đã nằm trong
  `.gitignore`; hai file `appsettings.Example.json` / `.env.example` là bản mẫu được commit.
- Mọi biến `VITE_*` đi vào bundle JavaScript tải về máy người dùng — chỉ đặt ở đó giá trị công khai.
- Mọi thay đổi dữ liệu đi vào `AuditLogs` (`NFR-13`).
- Prompt gửi cho LLM được lọc email và mã sinh viên trước khi rời hệ thống (`NFR-26`).

---

## Bối cảnh

Đồ án tốt nghiệp **SEP490 — FA26SE121**, chương trình Kỹ thuật phần mềm, Đại học FPT.
Phạm vi được chốt ở phiếu đăng ký v1.2: 98 yêu cầu chức năng trong 12 module, đặc tả tại
`docs/reports/Report3_Software_Requirement_Specification.md`.

Đây là sản phẩm học thuật, chưa có giấy phép mã nguồn mở và chưa chạy trên dữ liệu thật của sinh viên.
