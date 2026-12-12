namespace TriAssess.Domain.Framework;

/// <summary>
/// Ba mức của nhận định <see cref="ClaimValueTypes.Level"/> — Database Design §0, SRS §3.12.1.
/// </summary>
/// <remarks>
/// Thứ tự trong <see cref="All"/> là từ TỐT xuống XẤU, giống <see cref="CeilingOutcomes"/>, nên
/// quy tắc "mức thấp nhất thắng" của FR-TRI-05 đọc được cả hai danh sách theo cùng một chiều.
/// </remarks>
public static class ClaimLevels
{
    public const string Pass = "Pass";
    public const string NeedsRevision = "NeedsRevision";
    public const string Fail = "Fail";

    /// <summary>Từ TỐT xuống XẤU.</summary>
    public static readonly IReadOnlyList<string> All = [Pass, NeedsRevision, Fail];

    public static bool IsValid(string? value) => value is not null && All.Contains(value);
}

/// <summary>
/// Quy đổi giữa giá trị người ghi nhìn thấy và <c>decimal</c> lưu ở
/// <c>ClaimObservations.Value</c> — Database Design §0.
/// </summary>
/// <remarks>
/// <para>
/// Lý do có MỘT thang số duy nhất: thuật toán đồng thuận TRI-2 (FR-TRI-02) so sánh ba trụ của
/// cùng một nhận định mà không cần biết nhận định đó là <c>Level</c>, <c>YesNo</c> hay
/// <c>Number</c>. Nếu mỗi kiểu lưu một dạng riêng thì thuật toán đó phải rẽ ba nhánh, và ba
/// nhánh sẽ lệch nhau ở phần dung sai.
/// </para>
/// <para>
/// Ở Domain vì đây là ĐỊNH NGHĨA cách mã hoá, không phải ngưỡng cấu hình: đổi nó là đổi nghĩa
/// của mọi dòng quan sát đã lưu, kể cả của kỳ đã đóng. Ngưỡng thật của từng nhận định vẫn là dữ
/// liệu ở <see cref="ClaimDefinition.Threshold"/> (NFR-21).
/// </para>
/// </remarks>
public static class ClaimValueCoding
{
    public const decimal LevelPass = 2m;
    public const decimal LevelNeedsRevision = 1m;
    public const decimal LevelFail = 0m;

    public const decimal Yes = 1m;
    public const decimal No = 0m;

    /// <summary>Tên mức → giá trị số; <c>null</c> khi tên mức không hợp lệ.</summary>
    public static decimal? EncodeLevel(string? level) => level switch
    {
        ClaimLevels.Pass => LevelPass,
        ClaimLevels.NeedsRevision => LevelNeedsRevision,
        ClaimLevels.Fail => LevelFail,
        _ => null,
    };

    /// <summary>
    /// Giá trị số → tên mức. <c>null</c> khi giá trị không phải một trong ba mức — xảy ra được
    /// với dòng <c>Derived</c> mà <c>ClaimSources.PassThreshold</c> chưa khai, nên người gọi phải
    /// chịu được <c>null</c> chứ không ném.
    /// </summary>
    public static string? DecodeLevel(decimal? value) => value switch
    {
        LevelPass => ClaimLevels.Pass,
        LevelNeedsRevision => ClaimLevels.NeedsRevision,
        LevelFail => ClaimLevels.Fail,
        _ => null,
    };

    /// <summary>Giá trị <c>bool</c> → thang chung của <c>YesNo</c>.</summary>
    public static decimal EncodeYesNo(bool value) => value ? Yes : No;

    /// <summary>
    /// Giá trị này có dùng được cho <paramref name="valueType"/> không — phép kiểm mà mọi đường
    /// ghi quan sát phải gọi, vì ràng buộc database không biết kiểu của từng nhận định.
    /// </summary>
    public static bool IsAcceptable(string valueType, decimal value) => valueType switch
    {
        ClaimValueTypes.Level => value == LevelPass || value == LevelNeedsRevision || value == LevelFail,
        ClaimValueTypes.YesNo => value == Yes || value == No,

        // Number: ngưỡng và toán tử của nhận định quyết định đạt hay không, nhưng BẢN THÂN giá trị
        // không bị giới hạn — B2 đếm use case nên 0 và 40 đều là số liệu thật.
        ClaimValueTypes.Number => true,
        _ => false,
    };
}
