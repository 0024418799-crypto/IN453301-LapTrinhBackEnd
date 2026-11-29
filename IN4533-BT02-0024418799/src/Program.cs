using Npgsql;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();

var app = builder.Build();

app.UseExceptionHandler();

string GetConnectionString(IConfiguration config)
{
    var connStr = config.GetConnectionString("Default");
    if (string.IsNullOrWhiteSpace(connStr))
    {
        throw new InvalidOperationException(
            "Chưa cấu hình ConnectionStrings:Default. Hãy thiết lập qua 'dotnet user-secrets' hoặc biến môi trường 'ConnectionStrings__Default'.");
    }

    return connStr;
}

static IResult ProblemResponse(int statusCode, string type, string title, string detail) =>
    Results.Problem(
        statusCode: statusCode,
        type: type,
        title: title,
        detail: detail);

// 1. GET /api/v1/courses/{courseId}/registrations — Xem danh sách đăng ký của một khoá học
app.MapGet("/api/v1/courses/{courseId:int}/registrations", async (int courseId, IConfiguration config, CancellationToken ct) =>
{
    if (courseId <= 0)
    {
        return ProblemResponse(
            StatusCodes.Status400BadRequest,
            "https://eduhub.example/errors/invalid-course-id",
            "Mã khoá học không hợp lệ",
            "courseId phải là số nguyên dương.");
    }

    await using var conn = new NpgsqlConnection(GetConnectionString(config));
    await conn.OpenAsync(ct);

    await using (var checkCmd = new NpgsqlCommand("SELECT 1 FROM courses WHERE id = @courseId;", conn))
    {
        checkCmd.Parameters.AddWithValue("courseId", courseId);
        var exists = await checkCmd.ExecuteScalarAsync(ct);
        if (exists is null)
        {
            return ProblemResponse(
                StatusCodes.Status404NotFound,
                "https://eduhub.example/errors/course-not-found",
                "Không tìm thấy khoá học",
                $"Không tồn tại khoá học có mã {courseId}.");
        }
    }

    const string sql = """
        SELECT r.id, r.member_id, m.full_name, m.email, r.course_id, r.status, r.registered_at
        FROM registrations r
        JOIN members m ON m.id = r.member_id
        WHERE r.course_id = @courseId
        ORDER BY r.id;
        """;

    await using var cmd = new NpgsqlCommand(sql, conn);
    cmd.Parameters.AddWithValue("courseId", courseId);

    var registrations = new List<RegistrationDetailDto>();
    await using var reader = await cmd.ExecuteReaderAsync(ct);
    while (await reader.ReadAsync(ct))
    {
        registrations.Add(new RegistrationDetailDto(
            reader.GetInt32(0),
            reader.GetInt32(1),
            reader.GetString(2),
            reader.GetString(3),
            reader.GetInt32(4),
            reader.GetString(5),
            reader.GetFieldValue<DateTimeOffset>(6)));
    }

    return Results.Ok(registrations);
});

// 2. POST /api/v1/courses/{courseId}/registrations — Tạo đăng ký mới
app.MapPost("/api/v1/courses/{courseId:int}/registrations", async (
    int courseId,
    CreateRegistrationRequest request,
    IConfiguration config,
    CancellationToken ct) =>
{
    if (courseId <= 0)
    {
        return ProblemResponse(
            StatusCodes.Status400BadRequest,
            "https://eduhub.example/errors/invalid-course-id",
            "Mã khoá học không hợp lệ",
            "courseId phải là số nguyên dương.");
    }

    if (request.MemberId <= 0)
    {
        return ProblemResponse(
            StatusCodes.Status422UnprocessableEntity,
            "https://eduhub.example/errors/invalid-member-id",
            "Dữ liệu không hợp lệ",
            "memberId phải là số nguyên dương.");
    }

    await using var conn = new NpgsqlConnection(GetConnectionString(config));
    await conn.OpenAsync(ct);
    await using var tx = await conn.BeginTransactionAsync(ct);

    int capacity;
    await using (var courseCmd = new NpgsqlCommand(
        "SELECT capacity FROM courses WHERE id = @courseId FOR UPDATE;", conn, tx))
    {
        courseCmd.Parameters.AddWithValue("courseId", courseId);
        var capObj = await courseCmd.ExecuteScalarAsync(ct);
        if (capObj is null)
        {
            return ProblemResponse(
                StatusCodes.Status404NotFound,
                "https://eduhub.example/errors/course-not-found",
                "Không tìm thấy khoá học",
                $"Không tồn tại khoá học có mã {courseId}.");
        }
        capacity = Convert.ToInt32(capObj);
    }

    await using (var memberCmd = new NpgsqlCommand(
        "SELECT 1 FROM members WHERE id = @memberId;", conn, tx))
    {
        memberCmd.Parameters.AddWithValue("memberId", request.MemberId);
        if (await memberCmd.ExecuteScalarAsync(ct) is null)
        {
            return ProblemResponse(
                StatusCodes.Status404NotFound,
                "https://eduhub.example/errors/member-not-found",
                "Không tìm thấy thành viên",
                $"Không tồn tại thành viên có mã {request.MemberId}.");
        }
    }

    await using (var countCmd = new NpgsqlCommand(
        "SELECT COUNT(*) FROM registrations WHERE course_id = @courseId AND status <> 'cancelled';", conn, tx))
    {
        countCmd.Parameters.AddWithValue("courseId", courseId);
        var activeCount = Convert.ToInt64(await countCmd.ExecuteScalarAsync(ct));
        if (activeCount >= capacity)
        {
            return ProblemResponse(
                StatusCodes.Status409Conflict,
                "https://eduhub.example/errors/course-full",
                "Khoá học đã đủ chỗ",
                $"Khoá học {courseId} đã đạt sĩ số tối đa ({capacity}).");
        }
    }

    const string insertSql = """
        INSERT INTO registrations (member_id, course_id)
        VALUES (@memberId, @courseId)
        RETURNING id, member_id, course_id, status;
        """;

    try
    {
        await using var insertCmd = new NpgsqlCommand(insertSql, conn, tx);
        insertCmd.Parameters.AddWithValue("memberId", request.MemberId);
        insertCmd.Parameters.AddWithValue("courseId", courseId);

        await using var reader = await insertCmd.ExecuteReaderAsync(ct);
        await reader.ReadAsync(ct);

        var created = new RegistrationDto(
            reader.GetInt32(0),
            reader.GetInt32(1),
            reader.GetInt32(2),
            reader.GetString(3));

        await reader.CloseAsync();
        await tx.CommitAsync(ct);

        return Results.Created($"/api/v1/registrations/{created.Id}", created);
    }
    catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
    {
        await tx.RollbackAsync(ct);
        return ProblemResponse(
            StatusCodes.Status409Conflict,
            "https://eduhub.example/errors/already-registered",
            "Đã đăng ký khoá học này",
            $"Thành viên {request.MemberId} đã có phiếu đăng ký cho khoá học {courseId}.");
    }
});

// 3. PATCH /api/v1/registrations/{id} — Xác nhận (hoặc cập nhật trạng thái) đăng ký
app.MapPatch("/api/v1/registrations/{id:int}", async (
    int id,
    UpdateRegistrationStatusRequest request,
    IConfiguration config,
    CancellationToken ct) =>
{
    if (id <= 0)
    {
        return ProblemResponse(
            StatusCodes.Status400BadRequest,
            "https://eduhub.example/errors/invalid-registration-id",
            "Mã phiếu đăng ký không hợp lệ",
            "id phải là số nguyên dương.");
    }

    var normalizedStatus = request.Status?.Trim().ToLowerInvariant();
    if (normalizedStatus is not ("pending" or "confirmed" or "cancelled"))
    {
        return ProblemResponse(
            StatusCodes.Status422UnprocessableEntity,
            "https://eduhub.example/errors/invalid-status",
            "Trạng thái không hợp lệ",
            "status chỉ nhận một trong các giá trị: 'pending', 'confirmed', 'cancelled'.");
    }

    await using var conn = new NpgsqlConnection(GetConnectionString(config));
    await conn.OpenAsync(ct);

    string? currentStatus = null;
    await using (var findCmd = new NpgsqlCommand("SELECT status FROM registrations WHERE id = @id;", conn))
    {
        findCmd.Parameters.AddWithValue("id", id);
        var obj = await findCmd.ExecuteScalarAsync(ct);
        if (obj is null)
        {
            return ProblemResponse(
                StatusCodes.Status404NotFound,
                "https://eduhub.example/errors/registration-not-found",
                "Không tìm thấy phiếu đăng ký",
                $"Không tồn tại phiếu đăng ký có mã {id}.");
        }
        currentStatus = Convert.ToString(obj);
    }

    if (currentStatus == "cancelled" && normalizedStatus == "confirmed")
    {
        return ProblemResponse(
            StatusCodes.Status409Conflict,
            "https://eduhub.example/errors/registration-cancelled",
            "Không thể xác nhận phiếu đã huỷ",
            $"Phiếu đăng ký {id} đã ở trạng thái 'cancelled'.");
    }

    const string updateSql = """
        UPDATE registrations
        SET status = @status
        WHERE id = @id
        RETURNING id, member_id, course_id, status;
        """;

    await using var updateCmd = new NpgsqlCommand(updateSql, conn);
    updateCmd.Parameters.AddWithValue("status", normalizedStatus);
    updateCmd.Parameters.AddWithValue("id", id);

    await using var reader = await updateCmd.ExecuteReaderAsync(ct);
    await reader.ReadAsync(ct);

    var updated = new RegistrationDto(
        reader.GetInt32(0),
        reader.GetInt32(1),
        reader.GetInt32(2),
        reader.GetString(3));

    return Results.Ok(updated);
});

// 4. DELETE /api/v1/registrations/{id} — Huỷ đăng ký
app.MapDelete("/api/v1/registrations/{id:int}", async (int id, IConfiguration config, CancellationToken ct) =>
{
    if (id <= 0)
    {
        return ProblemResponse(
            StatusCodes.Status400BadRequest,
            "https://eduhub.example/errors/invalid-registration-id",
            "Mã phiếu đăng ký không hợp lệ",
            "id phải là số nguyên dương.");
    }

    await using var conn = new NpgsqlConnection(GetConnectionString(config));
    await conn.OpenAsync(ct);

    string? currentStatus = null;
    await using (var findCmd = new NpgsqlCommand("SELECT status FROM registrations WHERE id = @id;", conn))
    {
        findCmd.Parameters.AddWithValue("id", id);
        var obj = await findCmd.ExecuteScalarAsync(ct);
        if (obj is null)
        {
            return ProblemResponse(
                StatusCodes.Status404NotFound,
                "https://eduhub.example/errors/registration-not-found",
                "Không tìm thấy phiếu đăng ký",
                $"Không tồn tại phiếu đăng ký có mã {id}.");
        }
        currentStatus = Convert.ToString(obj);
    }

    if (currentStatus == "cancelled")
    {
        return ProblemResponse(
            StatusCodes.Status409Conflict,
            "https://eduhub.example/errors/already-cancelled",
            "Phiếu đăng ký đã được huỷ trước đó",
            $"Phiếu đăng ký {id} đã ở trạng thái 'cancelled'.");
    }

    await using var cancelCmd = new NpgsqlCommand(
        "UPDATE registrations SET status = 'cancelled' WHERE id = @id;", conn);
    cancelCmd.Parameters.AddWithValue("id", id);
    await cancelCmd.ExecuteNonQueryAsync(ct);

    return Results.NoContent();
});

app.Run();

public record CreateRegistrationRequest(int MemberId);
public record UpdateRegistrationStatusRequest(string Status);
public record RegistrationDto(int Id, int MemberId, int CourseId, string Status);
public record RegistrationDetailDto(
    int Id,
    int MemberId,
    string MemberName,
    string MemberEmail,
    int CourseId,
    string Status,
    DateTimeOffset RegisteredAt);
