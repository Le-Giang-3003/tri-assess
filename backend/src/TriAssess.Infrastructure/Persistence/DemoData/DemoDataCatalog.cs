using System.Globalization;
using System.Text;
using TriAssess.Domain.Registration;

namespace TriAssess.Infrastructure.Persistence.DemoData;

/// <summary>Một giảng viên của bộ dữ liệu UAT. <c>Login</c> là phần trước @ của email và cũng là mã giảng viên.</summary>
internal sealed record DemoLecturer(string Login, string FullName);

/// <summary>Một tính năng của phiếu đăng ký, kèm hai use case thuộc nó.</summary>
internal sealed record DemoFeature(string Title, string Actor, string Priority, string UseCase1, string UseCase2);

/// <summary>Một demo workflow; <c>UseCases</c> là số thứ tự use case (1-based) trong đề tài.</summary>
internal sealed record DemoWorkflowSeed(
    string Title, string Actors, string ExpectedResult, int[] UseCases, int Minutes, bool HasExceptionBranch = false);

/// <summary>Một đề tài đồ án: tên, mô tả, tính năng (mỗi tính năng hai use case) và demo workflow.</summary>
internal sealed record DemoProject(
    string NameEn, string NameVi, string Description, DemoFeature[] Features, DemoWorkflowSeed[] Workflows);

/// <summary>
/// Nội dung tĩnh của bộ dữ liệu UAT — người, đề tài, tính năng, use case, workflow. Tách khỏi
/// <see cref="DemoDataSeeder"/> để phần seeder chỉ còn quan hệ và trạng thái.
/// </summary>
internal static class DemoDataCatalog
{
    public const string EmailDomain = "fpt.edu.vn";

    public static readonly DemoLecturer ProgramManager = new("hoangnt", "Nguyễn Thế Hoàng");
    public static readonly DemoLecturer Admin = new("sonpt", "Phan Thanh Sơn");

    /// <summary>
    /// Thứ tự có nghĩa — seeder dùng chỉ số: [9] bị vô hiệu hoá mà vẫn còn hướng dẫn nhóm
    /// (xung đột của FR-USR-06), [10] chưa xác nhận thông báo xử lý dữ liệu (FR-USR-05).
    /// </summary>
    public static readonly DemoLecturer[] Lecturers =
    [
        new("khoatm", "Trần Minh Khoa"),
        new("halt", "Lê Thị Thu Hà"),
        new("baopq", "Phạm Quốc Bảo"),
        new("landn", "Đỗ Ngọc Lan"),
        new("tungvt", "Võ Thanh Tùng"),
        new("hanhg", "Huỳnh Gia Hân"),
        new("thangbd", "Bùi Đức Thắng"),
        new("thaonp", "Ngô Phương Thảo"),
        new("longdv", "Đặng Văn Long"),
        new("tuanma", "Mai Anh Tuấn"),
        new("linhcm", "Châu Mỹ Linh"),
    ];

    private static readonly string[] FamilyNames =
        ["Nguyễn", "Trần", "Lê", "Phạm", "Hoàng", "Huỳnh", "Phan", "Vũ", "Võ", "Đặng", "Bùi", "Đỗ", "Hồ", "Ngô", "Dương", "Lý"];

    private static readonly string[] MiddleNames =
        ["Văn", "Thị", "Minh", "Hoàng", "Ngọc", "Gia", "Thanh", "Quốc", "Thu", "Đức", "Bảo", "Anh", "Khánh", "Phương"];

    private static readonly string[] GivenNames =
    [
        "An", "Bình", "Châu", "Dũng", "Duy", "Giang", "Hải", "Hiếu", "Huy", "Khang", "Khôi", "Linh", "Long",
        "Mai", "Nam", "Nhi", "Phúc", "Quân", "Quỳnh", "Sơn", "Tâm", "Thảo", "Thịnh", "Trang", "Trí", "Tú",
        "Uyên", "Việt", "Vy", "Yến", "Đạt", "Hân", "Kiên", "Lộc", "My", "Ngân", "Phát", "Tiến", "Tuấn", "Vinh",
        "Hưng", "Ánh", "Bảo", "Cường", "Hà", "Khoa", "Lâm", "Nga", "Oanh", "Thư", "Tín", "Toàn",
    ];

    /// <summary>Họ tên thứ <paramref name="i"/> — cố định theo chỉ số, không trùng trong 52 người đầu.</summary>
    public static string StudentName(int i) =>
        $"{FamilyNames[(i * 7) % FamilyNames.Length]} {MiddleNames[(i * 5 + 3) % MiddleNames.Length]} {GivenNames[i % GivenNames.Length]}";

    /// <summary>Email theo kiểu của trường: tên + chữ cái đầu họ, đệm + mã số, không dấu, viết thường.</summary>
    public static string StudentEmail(string fullName, string studentCode)
    {
        var parts = Ascii(fullName).ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var initials = string.Concat(parts[..^1].Select(p => p[0]));
        return $"{parts[^1]}{initials}{studentCode.ToLowerInvariant()}@{EmailDomain}";
    }

    /// <summary>GitHub username đọc được: tên-họ + 3 số cuối của mã sinh viên.</summary>
    public static string GitHubUsername(string fullName, string studentCode)
    {
        var parts = Ascii(fullName).ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return $"{parts[^1]}-{parts[0]}-{studentCode[^3..]}";
    }

    /// <summary>Bỏ dấu tiếng Việt (kể cả đ/Đ) — cho email, username và chữ trong file PDF.</summary>
    public static string Ascii(string text)
    {
        var decomposed = text.Replace('đ', 'd').Replace('Đ', 'D').Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        foreach (var c in decomposed)
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) builder.Append(c);
        return builder.ToString().Normalize(NormalizationForm.FormC);
    }

    private const string Must = FeaturePriorities.Must;
    private const string Should = FeaturePriorities.Should;
    private const string Nice = FeaturePriorities.Nice;

    /// <summary>Tám đề tài của kỳ Fall 2026 — thứ tự khớp mã FA26SE101…108.</summary>
    public static readonly DemoProject[] Fall2026 =
    [
        new("SmartPark – Smart Parking Management System", "Hệ thống quản lý bãi đỗ xe thông minh",
            "Theo dõi chỗ trống theo thời gian thực, đặt chỗ trước và thanh toán không tiền mặt cho bãi đỗ xe của toà nhà văn phòng.",
            [
                new("Quản lý chỗ đỗ theo thời gian thực", "Bảo vệ", Must, "Xem sơ đồ chỗ trống", "Cập nhật trạng thái chỗ đỗ"),
                new("Đặt chỗ trước qua ứng dụng", "Tài xế", Must, "Đặt chỗ trước", "Huỷ đặt chỗ"),
                new("Thanh toán không tiền mặt", "Tài xế", Must, "Thanh toán qua ví điện tử", "Xuất hoá đơn điện tử"),
                new("Nhận diện biển số tại cổng", "Camera cổng", Should, "Ghi nhận xe vào/ra bằng biển số", "Xử lý biển số không đọc được"),
                new("Báo cáo doanh thu theo ca", "Quản lý bãi", Nice, "Xem báo cáo doanh thu ca", "Xuất báo cáo ra Excel"),
            ],
            [
                new("Tài xế đặt chỗ rồi vào bãi", "Tài xế, Camera cổng", "Xe vào đúng chỗ đã đặt, chỗ chuyển sang Đang dùng", [1, 3, 7], 8),
                new("Tài xế ra bãi và thanh toán", "Tài xế, Camera cổng", "Thanh toán thành công, hoá đơn gửi về email", [7, 5, 6], 7),
                new("Bảo vệ xử lý xe không đọc được biển số", "Bảo vệ", "Xe được ghi nhận thủ công, có ảnh chụp đối chiếu", [8, 2], 6, true),
                new("Quản lý xem doanh thu cuối ca", "Quản lý bãi", "Báo cáo khớp tổng giao dịch của ca", [9, 10], 5),
            ]),
        new("MediBook – Online Clinic Appointment Platform", "Nền tảng đặt lịch khám bệnh trực tuyến",
            "Bệnh nhân tìm bác sĩ, đặt và đổi lịch khám; phòng khám quản lý ca làm việc và hồ sơ khám điện tử.",
            [
                new("Tìm bác sĩ theo chuyên khoa", "Bệnh nhân", Must, "Tìm bác sĩ", "Xem lịch trống của bác sĩ"),
                new("Đặt và đổi lịch khám", "Bệnh nhân", Must, "Đặt lịch khám", "Đổi lịch khám"),
                new("Quản lý ca làm việc", "Lễ tân", Must, "Xếp ca bác sĩ", "Check-in bệnh nhân tại quầy"),
                new("Hồ sơ khám bệnh điện tử", "Bác sĩ", Must, "Ghi kết quả khám", "Kê đơn thuốc"),
                new("Nhắc lịch tự động", "Hệ thống", Should, "Gửi nhắc lịch qua email", "Thống kê tỉ lệ bỏ hẹn"),
            ],
            [
                new("Bệnh nhân đặt lịch khám", "Bệnh nhân", "Lịch khám được xác nhận và nhắc trước 24 giờ", [1, 2, 3, 9], 8),
                new("Đổi lịch khi bác sĩ báo nghỉ", "Lễ tân, Bệnh nhân", "Bệnh nhân nhận lịch mới, lịch cũ bị huỷ", [5, 4], 7, true),
                new("Khám và kê đơn", "Bác sĩ, Lễ tân", "Hồ sơ khám có kết quả và đơn thuốc in được", [6, 7, 8], 9),
                new("Lễ tân xếp ca tuần", "Lễ tân", "Ca tuần không trùng giờ giữa các bác sĩ", [5], 5),
            ]),
        new("EventHub – Campus Event Ticketing", "Hệ thống bán vé sự kiện trong trường",
            "Câu lạc bộ tạo sự kiện, sinh viên mua vé, soát vé bằng QR tại cửa và tổng kết sau sự kiện.",
            [
                new("Tạo và duyệt sự kiện", "Câu lạc bộ", Must, "Tạo sự kiện", "Duyệt sự kiện"),
                new("Mua vé trực tuyến", "Sinh viên", Must, "Mua vé", "Hoàn vé"),
                new("Soát vé bằng QR", "Ban tổ chức", Must, "Quét QR tại cửa", "Xử lý vé trùng"),
                new("Chỗ ngồi theo sơ đồ hội trường", "Sinh viên", Should, "Chọn ghế", "Giữ ghế tạm thời"),
                new("Tổng kết sự kiện", "Câu lạc bộ", Nice, "Xem báo cáo bán vé", "Gửi khảo sát sau sự kiện"),
            ],
            [
                new("Câu lạc bộ mở bán sự kiện", "Câu lạc bộ, Phòng CTSV", "Sự kiện được duyệt và hiện trên trang bán vé", [1, 2], 6),
                new("Sinh viên chọn ghế và mua vé", "Sinh viên", "Vé QR gửi về email, ghế bị khoá", [7, 8, 3], 8),
                new("Soát vé tại cửa", "Ban tổ chức", "Vé hợp lệ vào được, vé đã quét bị chặn", [5, 6], 6, true),
                new("Tổng kết sau sự kiện", "Câu lạc bộ", "Báo cáo doanh thu và tỉ lệ tham dự", [9, 10], 5),
            ]),
        new("TutorLink – Freelance Tutor Marketplace", "Sàn kết nối gia sư tự do",
            "Phụ huynh đăng nhu cầu, gia sư ứng tuyển, hai bên chốt lịch học và đánh giá sau mỗi buổi.",
            [
                new("Hồ sơ gia sư đã xác minh", "Gia sư", Must, "Tạo hồ sơ gia sư", "Xác minh bằng cấp"),
                new("Đăng nhu cầu tìm gia sư", "Phụ huynh", Must, "Đăng nhu cầu", "Duyệt ứng viên"),
                new("Lịch học và điểm danh", "Gia sư", Must, "Chốt lịch học", "Điểm danh buổi học"),
                new("Thanh toán theo gói buổi", "Phụ huynh", Should, "Mua gói buổi học", "Hoàn tiền buổi huỷ"),
                new("Đánh giá hai chiều", "Phụ huynh", Nice, "Đánh giá gia sư", "Báo cáo vi phạm"),
            ],
            [
                new("Phụ huynh tìm và chọn gia sư", "Phụ huynh, Gia sư", "Gia sư được chọn nhận thông báo nhận lớp", [3, 4, 5], 9),
                new("Gia sư hoàn tất hồ sơ", "Gia sư, Quản trị viên", "Hồ sơ hiện dấu đã xác minh", [1, 2], 6),
                new("Buổi học bị huỷ và hoàn tiền", "Phụ huynh", "Buổi huỷ được hoàn vào ví", [6, 8], 6, true),
                new("Đánh giá sau buổi học", "Phụ huynh", "Điểm đánh giá cập nhật lên hồ sơ gia sư", [9], 4),
            ]),
        new("StockWise – RFID Warehouse Management", "Quản lý kho hàng bằng RFID",
            "Nhập – xuất – kiểm kê kho bằng thẻ RFID, cảnh báo tồn kho thấp và truy vết lô hàng.",
            [
                new("Nhập kho bằng RFID", "Thủ kho", Must, "Quét lô hàng nhập", "Đối chiếu phiếu nhập"),
                new("Xuất kho theo đơn", "Thủ kho", Must, "Lập phiếu xuất", "Quét xác nhận xuất"),
                new("Kiểm kê định kỳ", "Nhân viên kho", Must, "Kiểm kê theo khu", "Xử lý chênh lệch kiểm kê"),
                new("Cảnh báo tồn kho", "Quản lý kho", Should, "Đặt ngưỡng tồn tối thiểu", "Nhận cảnh báo tồn thấp"),
                new("Truy vết lô hàng", "Quản lý kho", Should, "Tra lịch sử lô", "Xuất báo cáo truy vết"),
            ],
            [
                new("Nhập lô hàng mới", "Thủ kho", "Tồn kho tăng đúng số lượng trên phiếu", [1, 2], 7),
                new("Xuất kho cho đơn hàng", "Thủ kho", "Phiếu xuất hoàn tất, tồn kho giảm tương ứng", [3, 4], 7),
                new("Kiểm kê phát hiện chênh lệch", "Nhân viên kho, Quản lý kho", "Biên bản chênh lệch được duyệt", [5, 6], 8, true),
                new("Truy vết một lô bị lỗi", "Quản lý kho", "Danh sách đơn đã nhận lô lỗi", [9, 10], 6),
                new("Cảnh báo tồn thấp", "Quản lý kho", "Email cảnh báo khi tồn dưới ngưỡng", [7, 8], 4),
            ]),
        new("TableGo – Restaurant POS & Online Ordering", "Hệ thống gọi món và thanh toán cho nhà hàng",
            "Khách gọi món bằng QR tại bàn, bếp nhận đơn theo thời gian thực, thu ngân thanh toán và chia hoá đơn.",
            [
                new("Gọi món bằng QR tại bàn", "Khách hàng", Must, "Xem thực đơn", "Gửi món"),
                new("Màn hình bếp", "Đầu bếp", Must, "Nhận đơn mới", "Báo món đã xong"),
                new("Thanh toán và chia hoá đơn", "Thu ngân", Must, "Thanh toán hoá đơn", "Chia hoá đơn"),
                new("Quản lý thực đơn", "Quản lý", Should, "Cập nhật món", "Tạm ngưng món hết"),
                new("Báo cáo bán hàng", "Quản lý", Nice, "Xem doanh thu theo ngày", "Xem món bán chạy"),
            ],
            [
                new("Khách gọi món tại bàn", "Khách hàng, Đầu bếp", "Đơn hiện ở màn hình bếp trong 3 giây", [1, 2, 3], 7),
                new("Bếp hoàn tất món", "Đầu bếp", "Phục vụ nhận thông báo món đã xong", [3, 4], 5),
                new("Nhóm khách chia hoá đơn", "Thu ngân", "Mỗi người nhận hoá đơn riêng đúng phần", [5, 6], 7, true),
                new("Quản lý tạm ngưng món hết", "Quản lý", "Món hết không còn gọi được", [7, 8], 4),
            ]),
        new("SpeakUp – English Speaking Practice with AI Feedback", "Luyện nói tiếng Anh có phản hồi AI",
            "Người học luyện nói theo chủ đề, nhận chấm phát âm tự động và theo dõi tiến bộ qua từng tuần.",
            [
                new("Bài luyện theo chủ đề", "Người học", Must, "Chọn chủ đề", "Ghi âm câu trả lời"),
                new("Chấm phát âm tự động", "Hệ thống", Must, "Chấm điểm phát âm", "Gợi ý sửa lỗi"),
                new("Lộ trình cá nhân", "Người học", Should, "Làm bài kiểm tra đầu vào", "Xem lộ trình tuần"),
                new("Theo dõi tiến bộ", "Người học", Should, "Xem biểu đồ tiến bộ", "Nhận huy hiệu"),
                new("Quản lý ngân hàng câu hỏi", "Giáo viên", Must, "Thêm câu hỏi", "Duyệt câu hỏi"),
            ],
            [
                new("Người học làm một bài luyện", "Người học", "Điểm phát âm và gợi ý hiện sau 5 giây", [1, 2, 3, 4], 8),
                new("Người mới làm bài đầu vào", "Người học", "Lộ trình 4 tuần được tạo", [5, 6], 6),
                new("Ghi âm lỗi micro", "Người học", "Hệ thống báo lỗi và cho ghi lại", [2], 4, true),
                new("Giáo viên thêm câu hỏi mới", "Giáo viên", "Câu hỏi đã duyệt xuất hiện trong bài luyện", [9, 10], 6),
            ]),
        new("BloodLink – Community Blood Donation Network", "Mạng lưới hiến máu cộng đồng",
            "Kết nối người hiến máu với điểm hiến máu, nhắc lịch hiến lại và phát yêu cầu máu khẩn cấp.",
            [
                new("Đăng ký hiến máu", "Người hiến", Must, "Đăng ký buổi hiến", "Khai sàng lọc sức khoẻ"),
                new("Quản lý điểm hiến máu", "Điều phối viên", Must, "Tạo buổi hiến", "Xác nhận đã hiến"),
                new("Yêu cầu máu khẩn cấp", "Bệnh viện", Must, "Phát yêu cầu khẩn", "Phản hồi yêu cầu"),
                new("Nhắc lịch hiến lại", "Hệ thống", Should, "Tính ngày hiến lại", "Gửi nhắc lịch"),
                new("Sổ hiến máu điện tử", "Người hiến", Nice, "Xem lịch sử hiến", "Tải giấy chứng nhận"),
            ],
            [
                new("Người hiến đăng ký và đi hiến", "Người hiến, Điều phối viên", "Lượt hiến được ghi vào sổ điện tử", [1, 2, 4, 9], 8),
                new("Bệnh viện phát yêu cầu khẩn", "Bệnh viện, Người hiến", "Người hiến phù hợp nhận thông báo trong 1 phút", [5, 6], 7),
                new("Người hiến không đạt sàng lọc", "Người hiến", "Đăng ký bị từ chối kèm lý do", [2], 4, true),
                new("Nhắc lịch hiến lại", "Hệ thống", "Email nhắc gửi đúng 84 ngày sau lần hiến", [7, 8], 4),
            ]),
    ];

    /// <summary>Ba đề tài của kỳ Summer 2026 đã đóng — chỉ cần tên.</summary>
    public static readonly (string NameEn, string NameVi)[] Summer2026 =
    [
        ("LibraFlow – Library Circulation System", "Hệ thống mượn trả sách thư viện"),
        ("GreenRide – Campus Bike Sharing", "Dịch vụ chia sẻ xe đạp trong khuôn viên"),
        ("FitTrack – Gym Membership Management", "Quản lý hội viên phòng gym"),
    ];
}
