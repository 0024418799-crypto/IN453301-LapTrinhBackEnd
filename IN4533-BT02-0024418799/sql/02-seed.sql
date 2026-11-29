-- sql/02-seed.sql

INSERT INTO members (full_name, email) VALUES
    ('Nguyễn Văn An',  'an@dthu.edu.vn'),
    ('Trần Thị Bình',  'binh@dthu.edu.vn'),
    ('Lê Minh Châu',   'chau@dthu.edu.vn'),
    ('Phạm Quốc Dũng', 'dung@dthu.edu.vn'); -- Thành viên chưa đăng ký khoá nào

INSERT INTO courses (title, capacity) VALUES
    ('Lập trình Back End với .NET', 30),
    ('Cơ sở dữ liệu PostgreSQL',   40),
    ('Thiết kế RESTful API',        25); -- Khoá học chưa có phiếu đăng ký nào

INSERT INTO registrations (member_id, course_id, status) VALUES
    (1, 1, 'confirmed'),
    (1, 2, 'pending'),
    (2, 1, 'confirmed'),
    (2, 2, 'cancelled'),
    (3, 1, 'pending'),
    (3, 2, 'confirmed');
