# Kiểm thử API bằng `curl`

> **Lưu ý trên Windows PowerShell:** PowerShell gán `curl` làm bí danh (alias) cho `Invoke-WebRequest`. Khi chạy trực tiếp trong PowerShell, hãy gõ `curl.exe` thay cho `curl` .

---

## 1. Xem danh sách đăng ký của một khoá học (`GET`)

```bash
curl -i http://localhost:5000/api/v1/courses/2/registrations
```

- **Mã trạng thái dự kiến:** `200 OK` (trả về mảng JSON các phiếu đăng ký của khoá học `2`; trả `404 Not Found` nếu `courseId` không tồn tại).

---

## 2. Tạo đăng ký mới (`POST`)

```bash
curl -i -X POST http://localhost:5000/api/v1/courses/3/registrations \
  -H "Content-Type: application/json" \
  -d '{"memberId": 4}'
```

- **Mã trạng thái dự kiến:** `201 Created` (kèm header `Location: /api/v1/registrations/{id}` và JSON phiếu đăng ký mới với `status: "pending"`).
- **Trường hợp gọi lại lần 2 (trùng đăng ký):**

```bash
curl -i -X POST http://localhost:5000/api/v1/courses/3/registrations \
  -H "Content-Type: application/json" \
  -d '{"memberId": 4}'
```

- **Mã trạng thái dự kiến:** `409 Conflict` (`Content-Type: application/problem+json`, theo chuẩn Problem Details RFC 9457).

---

## 3. Xác nhận đăng ký (`PATCH`)

*(Thay `{id}` bằng `id` của phiếu đăng ký vừa tạo hoặc một phiếu đang ở trạng thái `pending`, ví dụ `2`)*

```bash
curl -i -X PATCH http://localhost:5000/api/v1/registrations/2 \
  -H "Content-Type: application/json" \
  -d '{"status": "confirmed"}'
```

- **Mã trạng thái dự kiến:** `200 OK` (trả về JSON phiếu đăng ký sau khi cập nhật `status` thành `"confirmed"`).

---

## 4. Huỷ đăng ký (`DELETE`)

*(Thay `{id}` bằng `id` của phiếu đăng ký muốn huỷ, ví dụ `2`)*

```bash
curl -i -X DELETE http://localhost:5000/api/v1/registrations/2
```

- **Mã trạng thái dự kiến:** `204 No Content` (không có body trả về; trong CSDL, phiếu được chuyển sang trạng thái `'cancelled'`).

---

## Lệnh `curl.exe` tương đương trên Windows PowerShell

```powershell
# 1. GET danh sách đăng ký của khoá học 2
curl.exe -i http://localhost:5000/api/v1/courses/2/registrations

# 2. POST tạo đăng ký mới cho thành viên 4 vào khoá học 3
curl.exe -i -X POST http://localhost:5000/api/v1/courses/3/registrations -H "Content-Type: application/json" -d '{\"memberId\": 4}'

# 3. PATCH xác nhận phiếu đăng ký số 2
curl.exe -i -X PATCH http://localhost:5000/api/v1/registrations/2 -H "Content-Type: application/json" -d '{\"status\": \"confirmed\"}'

# 4. DELETE huỷ phiếu đăng ký số 2
curl.exe -i -X DELETE http://localhost:5000/api/v1/registrations/2
```
