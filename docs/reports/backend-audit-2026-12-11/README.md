# Ma trận truy vết 98 FR — phụ lục của `../backend-audit-2026-12-11.md`

Một file một module. Tách ra vì 98 dòng × 7 cột trong một bảng vượt ngưỡng mà GitHub còn
render markdown dễ đọc — cùng cách `docs/plans/apidog/waves/*.md` đã làm.

| Module | File | FR | Ngày audit |
| --- | --- | --- | --- |
| AUTH | [auth.md](auth.md) | 6 | 2026-12-11 |
| USR | [usr.md](usr.md) | 6 | 2026-12-11 |
| ACD | [acd.md](acd.md) | 9 | 2026-12-11 |
| REG | [reg.md](reg.md) | 10 | 2026-12-11 |
| FWK | [fwk.md](fwk.md) | 7 | 2026-12-11 |
| SCH | [sch.md](sch.md) | 13 | 2026-12-11 |
| EVD | [evd.md](evd.md) | 8 | 2026-12-11 |
| OBS | [obs.md](obs.md) | 11 | 2026-12-11 |
| ANL | [anl.md](anl.md) | 4 | 2026-12-11 |
| AI | [ai.md](ai.md) | 5 | 2026-12-11 |
| TRI | [tri.md](tri.md) | 14 | 2026-12-11 |
| RPT | [rpt.md](rpt.md) | 5 | 2026-12-11 |

## Nghĩa của từng trạng thái

| Trạng thái | Nghĩa trong bản audit này |
| --- | --- |
| `IMPLEMENTED` | Đã truy vết đủ chuỗi **Controller → Command/Query → Handler → Domain → EF/migration**, và hành vi khớp acceptance criteria của FR. |
| `PARTIALLY_IMPLEMENTED` | Chuỗi có đủ nhưng **một tiêu chí acceptance không được đáp ứng**, hoặc một nhánh của FR không có đường chạy. |
| `NOT_IMPLEMENTED` | Không có đường chạy nào. |
| `PLACEHOLDER` | Có kiểu, có interface, có cột, nhưng giá trị luôn rỗng / luôn `null` / không ai gọi. |
| `NEEDS_VERIFICATION` | Code có vẻ đúng nhưng **không xác minh được bằng đọc tĩnh** — cần chạy thật (E2E trên SQL Server, test thiếu, hoặc phụ thuộc dữ liệu chưa tồn tại). |
| `OUT_OF_SCOPE` | FR ngoài phạm vi backend. |

Cột **Pri** là ưu tiên của phần CÒN THIẾU, không phải ưu tiên của FR: `—` nghĩa là không còn
việc gì. Mã `[Fn]` trong cột *Thiếu / Gap* trỏ tới mục tương ứng ở §5–§7 của file chính; mã
`A1`…`E1` trỏ tới `docs/plans/be-open-issues.md`.
