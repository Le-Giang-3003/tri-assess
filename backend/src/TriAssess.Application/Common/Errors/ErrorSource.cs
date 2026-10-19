namespace TriAssess.Application.Common.Errors;

/// <summary>
/// Lỗi phát sinh Ở ĐÂU. Serialize thành field <c>source</c> của response lỗi, để frontend và
/// người debug biết ngay nên nhìn vào đâu mà không phải tra mã lỗi.
/// </summary>
/// <remarks>
/// <c>code</c> trả lời "lỗi gì", <c>source</c> trả lời "lỗi ở tầng nào". Hai thứ khác nhau:
/// <c>FORBIDDEN_ASSIGNMENT</c> và <c>FORBIDDEN_ROLE</c> cùng <c>source = Authorization</c>
/// nhưng là hai nguyên nhân khác nhau.
/// </remarks>
public enum ErrorSource
{
    /// <summary>Đầu vào sai hình dạng — body, query, hoặc FluentValidation thất bại.</summary>
    Validation,

    /// <summary>Chưa xác thực, token sai hoặc hết hạn, thông tin đăng nhập không đúng.</summary>
    Authentication,

    /// <summary>Đã xác thực nhưng không đủ quyền — role, phân công, hoặc chưa khoá đánh giá.</summary>
    Authorization,

    /// <summary>Vi phạm một quy tắc nghiệp vụ <c>BR-xx</c>.</summary>
    BusinessRule,

    /// <summary>Tài nguyên không tồn tại, hoặc người gọi không được phép biết nó tồn tại.</summary>
    NotFound,

    /// <summary>Tranh chấp đồng thời, hoặc trạng thái hiện tại không cho phép thao tác.</summary>
    Conflict,

    /// <summary>Vượt hạn mức gọi.</summary>
    RateLimit,

    /// <summary>Dịch vụ ngoài lỗi — Google, GitHub, SonarQube, LLM, SMTP.</summary>
    ExternalService,

    /// <summary>Lỗi không lường trước. Thông điệp nội bộ KHÔNG được lộ ra response.</summary>
    Unexpected,
}
