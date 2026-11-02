namespace TriAssess.Api.Contracts;

// Hình dạng ĐẦU VÀO của module EVD — docs/api/evd.md. Chúng sống ở tầng Api vì chúng là hợp đồng
// HTTP; command của Application nhận kiểu riêng của nó (CLAUDE.md §2.3).

/// <summary>Query của <c>GET /artifact-types</c>.</summary>
public sealed record ListArtifactTypesRequest
{
    /// <summary>Để trống = <c>false</c>: chỉ tag đang hoạt động.</summary>
    public bool IncludeInactive { get; init; }
}

/// <summary>Body của <c>POST /artifact-types</c>.</summary>
public sealed record CreateArtifactTypeRequest
{
    /// <summary>
    /// Khoá chính tự nhiên, ví dụ <c>Report7</c>. Chỉ chữ, số và <c>. _ -</c> — mã này đi vào TÊN
    /// FILE tải xuống.
    /// </summary>
    public string? Code { get; init; }

    public string? Name { get; init; }

    /// <summary>Để trống = xếp cuối danh mục.</summary>
    public int? SortOrder { get; init; }
}

/// <summary>Body của <c>PATCH /artifact-types/{code}</c>. Field <c>null</c> = KHÔNG ĐỔI.</summary>
public sealed record UpdateArtifactTypeRequest
{
    public string? Name { get; init; }
    public int? SortOrder { get; init; }

    /// <summary><c>false</c> để VÔ HIỆU HOÁ tag. Không có đường xoá (FR-EVD-06).</summary>
    public bool? IsActive { get; init; }
}

/// <summary>
/// Query của <c>GET /submissions/{id}/artifacts</c>.
/// </summary>
public sealed record ListSubmissionArtifactsRequest
{
    /// <summary>
    /// Lọc theo tag. Thứ tự kết quả ĐỔI theo tham số này: bỏ trống thì *mới nhất trước*; có tag
    /// thì *phiên bản cao nhất trước*.
    /// </summary>
    public string? ArtifactTypeCode { get; init; }
}

/// <summary>Body của <c>POST /teams/{id}/repository</c>.</summary>
public sealed record RegisterTeamRepositoryRequest
{
    /// <summary><c>owner/name</c> hoặc <c>https://github.com/owner/name</c>.</summary>
    public string? Repository { get; init; }

    /// <summary>Để trống = dùng nhánh mặc định mà GitHub báo.</summary>
    public string? DefaultBranch { get; init; }
}
