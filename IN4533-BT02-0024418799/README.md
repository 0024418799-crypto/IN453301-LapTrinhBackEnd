# IN4533 — Bài tập 02: EduHub mini (PostgreSQL & REST API)

- **Họ và tên:** `Nguyễn Gia Bảo`
- **MSSV:** `0024418799`
- **Học phần:** Lập trình Back End (IN4533)

---

## 1. Cấu trúc thư mục

```text
IN4533-BT02-0024418799/
├── sql/
│   ├── 01-schema.sql      # Tạo 3 bảng members, courses, registrations và ràng buộc
│   ├── 02-seed.sql        # Dữ liệu mẫu (>= 4 thành viên, 3 khoá học, 6 phiếu đăng ký)
│   └── 03-queries.sql     # 3 truy vấn JOIN, GROUP BY, LEFT JOIN + IS NULL
├── docs/
│   ├── api.md             # Bảng thiết kế 4 endpoint & JSON request/response mẫu
│   ├── requests.md        # Các lệnh curl kiểm thử kèm mã trạng thái dự kiến
│   └── images/            # Ảnh chụp màn hình kết nối DB, truy vấn và gọi API
├── src/                   # ASP.NET Core Minimal API kết nối PostgreSQL bằng Npgsql
└── README.md
```

---

## 2. Cài đặt và kết nối PostgreSQL (Mục 1.1)

Dự án sử dụng **PostgreSQL 17** cài đặt trực tiếp trên Windows.

### Các bước cài đặt

1. Tải bộ cài tại [postgresql.org/download/windows](https://www.postgresql.org/download/windows/) (chọn **Download the installer**).
2. Chạy file `.exe` và cài đặt với các tuỳ chọn sau:
   - Giữ nguyên các thành phần mặc định: **PostgreSQL Server**, **pgAdmin 4**, **Command Line Tools**.
   - Đặt mật khẩu cho tài khoản `postgres` (ghi nhớ mật khẩu này, cần dùng ở Bước 4).
   - Giữ cổng mặc định **`5432`**.
3. Sau khi cài xong, tạo database `eduhub`:

   **Dùng SQL Shell (psql):** Mở **SQL Shell (psql)** từ Start Menu, nhấn `Enter` qua các dòng mặc định (`Server`, `Database`, `Port`, `Username`), nhập mật khẩu rồi gõ:
   ```sql
   CREATE DATABASE eduhub;
   \c eduhub
   ```

   **Hoặc dùng pgAdmin 4:** Chuột phải vào **Databases** → **Create** → **Database...** → đặt tên `eduhub` → **Save**.

---

## 3. Chạy các tệp SQL (Mục 1.2 – 1.4)

Chạy lần lượt 3 tệp theo đúng thứ tự sau (dùng pgAdmin 4 hoặc SQL Shell):

### Dùng SQL Shell (psql)

Sau khi kết nối vào database `eduhub`, chạy lần lượt (dùng dấu `/` thay `\` trong đường dẫn):

```sql
SET client_encoding TO 'UTF8';
\i A:/IN453301_BackEnd/IN4533-BT02-0024418799/sql/01-schema.sql
\i A:/IN453301_BackEnd/IN4533-BT02-0024418799/sql/02-seed.sql
\i A:/IN453301_BackEnd/IN4533-BT02-0024418799/sql/03-queries.sql
```

### Dùng pgAdmin 4

Mở **Query Tool** trên database `eduhub`, dùng **File → Open** để mở từng tệp và bấm **Execute (F5)** lần lượt:
1. `sql/01-schema.sql` — tạo 3 bảng và ràng buộc
2. `sql/02-seed.sql` — chèn dữ liệu mẫu
3. `sql/03-queries.sql` — chạy 3 truy vấn thống kê

> Khi chạy `03-queries.sql` trong pgAdmin 4, hãy **bôi đen từng câu `SELECT`** để xem kết quả từng câu a, b, c và chụp ảnh riêng.

**Chụp ảnh màn hình** kết nối thành công và kết quả 3 truy vấn, lưu vào:
- `docs/images/psql-connected.png`
- `docs/images/sql-queries-a.png`
- `docs/images/sql-queries-b.png`
- `docs/images/sql-queries-c.png`

---

## 4. Chạy ứng dụng Minimal API (Mục 3.2)

1. Mở PowerShell, di chuyển vào thư mục `src/`:
   ```powershell
   cd A:\IN453301_BackEnd\IN4533-BT02-0024418799\src
   ```

2. Lưu chuỗi kết nối vào **User Secrets** (lưu ngoài thư mục dự án, không bao giờ bị commit lên GitHub):
   ```powershell
   dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5432;Database=eduhub;Username=postgres;Password=MAT_KHAU"
   ```
   *(Thay `MAT_KHAU` bằng mật khẩu `postgres` bạn đã đặt lúc cài đặt.)*

3. Tải gói Npgsql và chạy API:
   ```powershell
   dotnet restore
   dotnet run
   ```
   Khi thấy dòng `Now listening on: http://localhost:5000` → API đã sẵn sàng. **Giữ nguyên cửa sổ này, không tắt.**

---

## 5. Kiểm thử API bằng curl.exe (Mục 3.1)

Mở **một cửa sổ PowerShell mới** (giữ cửa sổ `dotnet run` vẫn chạy), dán lần lượt các lệnh sau:

```powershell
# 1. Xem danh sách đăng ký khoá học 2 → kỳ vọng: 200 OK
curl.exe -i http://localhost:5000/api/v1/courses/2/registrations

# 2. Tạo đăng ký mới cho thành viên 4 vào khoá 3 → kỳ vọng: 201 Created
curl.exe -i -X POST http://localhost:5000/api/v1/courses/3/registrations -H "Content-Type: application/json" -d '{\"memberId\": 4}'

# 3. Chạy lại lần 2 để kiểm tra trùng đăng ký → kỳ vọng: 409 Conflict
curl.exe -i -X POST http://localhost:5000/api/v1/courses/3/registrations -H "Content-Type: application/json" -d '{\"memberId\": 4}'

# 4. Xác nhận phiếu đăng ký số 2 → kỳ vọng: 200 OK
curl.exe -i -X PATCH http://localhost:5000/api/v1/registrations/2 -H "Content-Type: application/json" -d '{\"status\": \"confirmed\"}'

# 5. Huỷ phiếu đăng ký số 2 → kỳ vọng: 204 No Content
curl.exe -i -X DELETE http://localhost:5000/api/v1/registrations/2
```

**Chụp ảnh màn hình** kết quả các lệnh curl, lưu vào `docs/images/03-api-test.png`.

---

## 6. Ảnh chụp màn hình kiểm chứng (`docs/images/`)

| Tên tệp | Nội dung |
| :--- | :--- |
| `psql-connected.png` | Kết nối PostgreSQL thành công (psql hoặc pgAdmin 4) |
| - `docs/images/psql-connected.png` `docs/images/sql-queries-a.png` `docs/images/sql-queries-b.png` `docs/images/sql-queries-c.png` | Kết quả chạy 3 truy vấn trong `sql/03-queries.sql` |
| - `docs/images/api-test-GET-POST.png` `docs/images/api-test-POST-PATCH-DELETE.png` | Kết quả gọi thử API bằng `curl.exe` hoặc Postman |
