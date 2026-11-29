-- sql/03-queries.sql
-- Ba truy vấn thống kê và tra cứu trên dữ liệu EduHub mini

-- (a) Liệt kê họ tên thành viên và tên khoá học của các phiếu có trạng thái 'confirmed', sắp xếp tăng dần theo họ tên thành viên
SELECT m.full_name, c.title
FROM registrations r
JOIN members m ON m.id = r.member_id
JOIN courses c ON c.id = r.course_id
WHERE r.status = 'confirmed'
ORDER BY m.full_name;

-- (b) Đếm số phiếu đăng ký của từng khoá học, kể cả khoá chưa có phiếu nào (dùng LEFT JOIN để không làm mất khoá học có 0 phiếu như INNER JOIN)
SELECT c.id, c.title, COUNT(r.id) AS so_dang_ky
FROM courses c
LEFT JOIN registrations r ON r.course_id = c.id
GROUP BY c.id, c.title
ORDER BY c.id;

-- (c) Tìm các thành viên chưa đăng ký khoá học nào (dùng LEFT JOIN kết hợp kiểm tra khoá bên phải IS NULL)
SELECT m.id, m.full_name, m.email
FROM members m
LEFT JOIN registrations r ON r.member_id = m.id
WHERE r.id IS NULL
ORDER BY m.id;
