# Khuôn tài liệu cho một module

> Copy phần dưới đường kẻ sang `<module>.md` khi endpoint đầu tiên của module được hiện thực.
> **Viết từ code, không viết từ trí nhớ**: request lấy từ `Api/Contracts/*Requests.cs` + validator của
> command/query; response lấy từ DTO; lỗi lấy từ `Application/Common/Errors/*Errors.cs` và `<remarks>` của handler.

**Viết cái gì — và không viết cái gì**

| Viết | Không viết |
| --- | --- |
| Field gửi lên: kiểu, bắt buộc, ràng buộc, mặc định khi bỏ trống | Tên bảng, cột, index, transaction, khoá dòng |
| Field nhận về: kiểu, có `null` không, **frontend dùng nó để làm gì** | Code C#, tên class, tên handler |
| Lỗi **riêng** của endpoint + field phụ + frontend nên làm gì | Lỗi dùng chung (đã ở README §1.4) |
| Quy tắc nghiệp vụ **ảnh hưởng tới giao diện** (khi nào nút bị khoá, khi nào phải hỏi lý do) | Lý do kỹ thuật, tranh luận thiết kế, câu hỏi hội đồng |
| Một ví dụ JSON cho mỗi object chính | Nhiều ví dụ gần giống nhau |

---

# <MÃ> — <Tên module>

| | |
| --- | --- |
| Phiên bản | **1.0.0** · yyyy-MM-dd |
| Trạng thái | ✅ Đã hiện thực — N endpoint, `FR-<MÃ>-xx`… |
| Quy ước chung | [README.md](README.md) — envelope, lỗi dùng chung, phân trang |

<Một đoạn ngắn: module làm gì, ai dùng, quy tắc chung của cả module.>

## Tóm tắt

| Method | Path | Quyền | Việc | Response | Màn hình |
| --- | --- | --- | --- | --- | --- |
| `GET` | `/…` | `any` | … | `200` `ObjectName` | `SCR-xx` |

## Giá trị enum

| Enum | Giá trị |
| --- | --- |

## Object

### `ObjectName`

| Field | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |

## `METHOD /path`

**Quyền** `…` · `FR-…` · *(có phân trang / không phân trang nếu là danh sách)*

**Query** / **Body**

| Field | Kiểu | Bắt buộc | Ràng buộc |
| --- | --- | --- | --- |

**Response `200`** — `ObjectName`

```json
{ }
```

**Lỗi riêng**

| HTTP | `code` | Khi nào | Frontend nên làm gì |
| --- | --- | --- | --- |

## TypeScript

```ts
```

## Lịch sử phiên bản

| Phiên bản | Ngày | Thay đổi | Frontend cần làm |
| --- | --- | --- | --- |
| 1.0.0 | yyyy-MM-dd | Hiện thực N endpoint đầu tiên | Không |
