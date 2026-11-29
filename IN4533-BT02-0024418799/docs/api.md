# Thiết kế REST API — EduHub mini

## 1. Bảng thiết kế các endpoint `registrations`

Tất cả URI sử dụng tiền tố phiên bản `/api/v1`, danh từ số nhiều, chữ thường, không chứa động từ (hành động được thể hiện qua HTTP method và request body).

| Chức năng | Method | URI | Mã thành công | Các mã lỗi có thể gặp |
| :--- | :--- | :--- | :--- | :--- |
| Xem danh sách đăng ký của một khoá học | `GET` | `/api/v1/courses/{courseId}/registrations` | `200 OK` | `400 Bad Request` (ID không hợp lệ), `404 Not Found` (không tìm thấy khoá học) |
| Tạo đăng ký | `POST` | `/api/v1/courses/{courseId}/registrations` | `201 Created` (kèm header `Location`) | `400 Bad Request` (JSON sai cú pháp), `404 Not Found` (không thấy thành viên/khoá học), `409 Conflict` (đăng ký trùng hoặc khoá đã đầy), `422 Unprocessable Content` (dữ liệu không hợp lệ) |
| Xác nhận đăng ký | `PATCH` | `/api/v1/registrations/{id}` | `200 OK` | `400 Bad Request` (JSON/ID không hợp lệ), `404 Not Found` (không tìm thấy phiếu đăng ký), `409 Conflict` (phiếu đã huỷ hoặc xung đột trạng thái), `422 Unprocessable Content` (trạng thái không hợp lệ) |
| Huỷ đăng ký | `DELETE` | `/api/v1/registrations/{id}` | `204 No Content` | `400 Bad Request` (ID không hợp lệ), `404 Not Found` (không tìm thấy phiếu đăng ký), `409 Conflict` (phiếu đã được huỷ trước đó) |

> **Ghi chú thiết kế:**
> - **Xác nhận đăng ký** dùng `PATCH /api/v1/registrations/{id}` với body `{ "status": "confirmed" }` để cập nhật một phần tài nguyên mà không đưa động từ `/confirm` vào URI.
> - **Huỷ đăng ký** dùng `DELETE /api/v1/registrations/{id}` trả về `204 No Content`; ở phía máy chủ cập nhật `status = 'cancelled'` (xoá mềm để giữ lịch sử đăng ký).

---

## 2. JSON Request và Response mẫu cho chức năng tạo đăng ký

### Request mẫu

```http
POST /api/v1/courses/2/registrations HTTP/1.1
Host: localhost:5000
Content-Type: application/json

{
  "memberId": 3
}
```

### Response thành công (`201 Created`)

```http
HTTP/1.1 201 Created
Location: /api/v1/registrations/7
Content-Type: application/json

{
  "id": 7,
  "memberId": 3,
  "courseId": 2,
  "status": "pending"
}
```

### Response lỗi — Trùng đăng ký (`409 Conflict`, Problem Details RFC 9457)

```http
HTTP/1.1 409 Conflict
Content-Type: application/problem+json

{
  "type": "https://eduhub.example/errors/already-registered",
  "title": "Đã đăng ký khoá học này",
  "status": 409,
  "detail": "Thành viên 3 đã có phiếu đăng ký cho khoá học 2."
}
```
