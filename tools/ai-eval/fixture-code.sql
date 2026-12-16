-- Fixture đo việc đối chiếu use case ↔ code (B1) trên DB eval ĐÃ seed (--practice). CHỈ chạy trên DB eval.
-- Ghi thẳng RepoCommitFiles vì seed không nối repo; không đi qua API/đồng bộ GitHub.
--   team 1: use case tiếng Anh, repo có file cho 10/20  -> B1 phải DƯƠNG
--   team 2: use case tiếng Anh, repo KHÔNG liên quan     -> B1 phải ÂM
--   team 4: use case TIẾNG VIỆT, repo có file cho 10/20  -> B1 phải DƯƠNG (đo khả năng bắc cầu ngôn ngữ)
SET NOCOUNT ON;

DELETE f FROM RepoCommitFiles f JOIN TeamRepositories r ON r.Id = f.RepositoryId WHERE r.Owner = 'eval-fixture';
DELETE c FROM RepoCommits c JOIN TeamRepositories r ON r.Id = c.RepositoryId WHERE r.Owner = 'eval-fixture';
DELETE FROM TeamRepositories WHERE Owner = 'eval-fixture';

DECLARE @en TABLE (n int, name nvarchar(200));
INSERT @en VALUES (1,'Register account'),(2,'Login'),(3,'Logout'),(4,'Reset password'),(5,'Search doctor'),
 (6,'View doctor profile'),(7,'Book appointment'),(8,'Cancel appointment'),(9,'Reschedule appointment'),(10,'View schedule'),
 (11,'Make payment'),(12,'View invoice'),(13,'Upload medical record'),(14,'View medical record'),(15,'Rate doctor'),
 (16,'Send notification'),(17,'Manage clinic'),(18,'Manage staff'),(19,'Generate report'),(20,'Export statistics');

DECLARE @vi TABLE (n int, name nvarchar(200));
INSERT @vi VALUES (1,N'Đăng ký tài khoản'),(2,N'Đăng nhập'),(3,N'Đăng xuất'),(4,N'Đặt lại mật khẩu'),(5,N'Tìm kiếm bác sĩ'),
 (6,N'Xem hồ sơ bác sĩ'),(7,N'Đặt lịch hẹn'),(8,N'Hủy lịch hẹn'),(9,N'Đổi lịch hẹn'),(10,N'Xem lịch khám'),
 (11,N'Thanh toán'),(12,N'Xem hóa đơn'),(13,N'Tải lên hồ sơ bệnh án'),(14,N'Xem hồ sơ bệnh án'),(15,N'Đánh giá bác sĩ'),
 (16,N'Gửi thông báo'),(17,N'Quản lý phòng khám'),(18,N'Quản lý nhân viên'),(19,N'Tạo báo cáo'),(20,N'Xuất thống kê');

UPDATE u SET Name = e.name FROM UseCases u JOIN @en e ON u.Code = 'UC-' + RIGHT('0' + CAST(e.n AS varchar(2)), 2) WHERE u.TeamId IN (1, 2);
UPDATE u SET Name = v.name FROM UseCases u JOIN @vi v ON u.Code = 'UC-' + RIGHT('0' + CAST(v.n AS varchar(2)), 2) WHERE u.TeamId = 4;
UPDATE UseCases SET AiCodeEvidence = 'Unknown', AiRunId = NULL WHERE TeamId IN (1, 2, 4);

DECLARE @student int = (SELECT TOP 1 UserId FROM Students ORDER BY UserId);
DECLARE @now datetime2 = SYSUTCDATETIME();
DECLARE @sha nchar(40) = REPLICATE('a', 40);

DECLARE @files TABLE (team int, path nvarchar(500));
INSERT @files VALUES
 (1,'src/Api/Controllers/AccountController.cs'),(1,'src/Services/RegisterService.cs'),(1,'src/Api/Controllers/AuthController.cs'),
 (1,'src/Services/LoginService.cs'),(1,'src/Services/LogoutHandler.cs'),(1,'src/Services/PasswordResetService.cs'),
 (1,'src/Api/Controllers/DoctorSearchController.cs'),(1,'src/Api/Controllers/DoctorProfileController.cs'),
 (1,'src/Services/AppointmentBookingService.cs'),(1,'src/Services/AppointmentCancelService.cs'),
 (1,'src/Services/AppointmentRescheduleService.cs'),(1,'src/Api/Controllers/ScheduleViewController.cs'),
 (1,'src/Program.cs'),(1,'src/Data/AppDbContext.cs'),(1,'node_modules/lodash/index.js'),(1,'assets/logo.png'),
 (2,'src/Program.cs'),(2,'src/Utils/StringHelper.cs'),(2,'src/Utils/Calculator.cs'),(2,'src/Data/AppDbContext.cs'),
 (2,'src/Models/Product.cs'),(2,'src/Models/Order.cs'),(2,'node_modules/lodash/index.js'),
 (4,'src/Api/Controllers/AccountController.cs'),(4,'src/Services/RegisterService.cs'),(4,'src/Api/Controllers/AuthController.cs'),
 (4,'src/Services/LoginService.cs'),(4,'src/Services/LogoutHandler.cs'),(4,'src/Services/PasswordResetService.cs'),
 (4,'src/Api/Controllers/DoctorSearchController.cs'),(4,'src/Api/Controllers/DoctorProfileController.cs'),
 (4,'src/Services/AppointmentBookingService.cs'),(4,'src/Services/AppointmentCancelService.cs'),
 (4,'src/Services/AppointmentRescheduleService.cs'),(4,'src/Api/Controllers/ScheduleViewController.cs'),
 (4,'src/Program.cs'),(4,'src/Data/AppDbContext.cs');

DECLARE @t int;
DECLARE c CURSOR FOR SELECT DISTINCT team FROM @files;
OPEN c; FETCH NEXT FROM c INTO @t;
WHILE @@FETCH_STATUS = 0
BEGIN
  INSERT TeamRepositories (TeamId, TermId, Provider, Owner, Name, DefaultBranch, IsActive, RegisteredByStudentId, CreatedAt, UpdatedAt, LastSyncedAt)
  SELECT @t, TermId, 'GitHub', 'eval-fixture', 'team-' + CAST(@t AS varchar(2)), 'main', 1, @student, @now, @now, @now FROM Teams WHERE Id = @t;
  DECLARE @repo int = SCOPE_IDENTITY();
  INSERT RepoCommits (RepositoryId, Sha, CommittedAt, Additions, Deletions, IsMerge) VALUES (@repo, @sha, @now, 1, 0, 0);
  INSERT RepoCommitFiles (RepositoryId, Sha, Path) SELECT @repo, @sha, path FROM @files WHERE team = @t;
  FETCH NEXT FROM c INTO @t;
END
CLOSE c; DEALLOCATE c;

SELECT r.TeamId, COUNT(*) files FROM RepoCommitFiles f JOIN TeamRepositories r ON r.Id = f.RepositoryId GROUP BY r.TeamId;
