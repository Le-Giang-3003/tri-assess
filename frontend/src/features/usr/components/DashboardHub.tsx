import {
  ArrowRight,
  CheckCircle2,
  FileText,
  Layers,
  Sparkles,
  Users,
} from 'lucide-react';
import { Link } from 'react-router';

import { StatusTag } from '@/components/common/DataList';
import { Page } from '@/components/common/Page';
import { Section } from '@/components/common/Section';
import { Button } from '@/components/ui/button';
import { ROUTES } from '@/constants/routes';
import { useMe } from '@/features/auth/api/auth-api';
import { cn } from '@/lib/utils';
import { useSession } from '@/stores/session';

export function DashboardHub() {
  const session = useSession((s) => s.session);
  const me = useMe();

  const user = me.data?.user ?? session?.user;
  const roles = me.data?.roles ?? session?.user.roles ?? [];
  const currentEmail = (user?.email ?? '').toLowerCase();

  const isLeader =
    currentEmail === 'leader@triassess.local' ||
    (me.data?.assignments?.teams?.some((t) => t.isLeader) ?? false);
  const isLecturer = roles.includes('Lecturer') && !roles.includes('ProgramManager');
  const isPm = roles.includes('ProgramManager');
  const isAdmin = roles.includes('Admin');

  if (isAdmin) {
    return <AdminDashboardHub />;
  }

  if (isPm) {
    return <PmDashboardHub />;
  }

  if (isLecturer) {
    return <LecturerDashboardHub />;
  }

  // Mặc định sinh viên (Leader hoặc Member)
  return <StudentDashboardHub isLeader={isLeader} userFullName={user?.fullName ?? ''} />;
}

/* =========================================================================
   1. STUDENT DASHBOARD (Leader & Member)
   ========================================================================= */
function StudentDashboardHub({
  isLeader,
  userFullName,
}: {
  isLeader: boolean;
  userFullName: string;
}) {
  const members = [
    { name: 'Đỗ Gia Huy', role: 'Leader', oga: '8,4', attend: '92%', ok: true },
    { name: 'Võ Ngọc Anh', role: 'Member', oga: '7,8', attend: '92%', ok: true },
    { name: 'Trần Minh Quân', role: 'Member', oga: '8,1', attend: '95%', ok: true },
    { name: 'Nguyễn Hoàng Long', role: 'Member', oga: '7,5', attend: '88%', ok: true },
    { name: 'Cao Minh Trí', role: 'Member', oga: '5,2', attend: '72%', ok: false, alert: 'Không đạt S2' },
  ];

  return (
    <Page
      title={
        <span className="flex items-center gap-2">
          Bảng vận hành
          <span className="scr figures">SCR-03</span>
        </span>
      }
      description="FA26SE108 · CampusRide — Đi chung xe cho sinh viên · Tình trạng nhóm ở mốc Hội đồng 1.1."
      actions={
        <div className="flex items-center gap-2">
          <span className="figures text-muted-foreground text-xs">Cập nhật lúc 09:30 24/11/2026</span>
          <StatusTag tone="strong">{isLeader ? 'Leader' : 'Member'}</StatusTag>
        </div>
      }
    >
      <div className="grid grid-cols-1 gap-6 lg:grid-cols-12">
        {/* Hội đồng 1.1 · buổi của nhóm hôm nay */}
        <div className="lg:col-span-7">
          <Section
            id="session-card"
            title="Hội đồng 1.1 · buổi của nhóm hôm nay"
            aside="24/11/2026 · P.502"
          >
            <dl className="dl">
              <div>
                <dt>Giờ họp</dt>
                <dd className="figures font-medium">09:30 – 10:15 · 24/11/2026</dd>
              </div>
              <div>
                <dt>Phòng</dt>
                <dd className="figures font-semibold text-primary">P.502 (Tòa Alpha)</dd>
              </div>
              <div>
                <dt>Hội đồng</dt>
                <dd>Phạm Thị Lan (Chủ tịch) · Ngô Quốc Bảo · Vũ Khánh Linh</dd>
              </div>
              <div>
                <dt>Bộ minh chứng</dt>
                <dd className="flex flex-wrap items-center gap-2">
                  <StatusTag tone="strong">Đã niêm phong</StatusTag>
                  <StatusTag tone="alert">Thiếu Report6</StatusTag>
                </dd>
              </div>
              <div>
                <dt>Commit được chấm</dt>
                <dd className="mono text-xs text-muted-foreground">
                  a41c9e2 · main · 23:58 21/11/2026
                </dd>
              </div>
            </dl>

            <div className="note mt-4">
              <Sparkles className="lucide shrink-0" aria-hidden="true" />
              <p className="text-xs">
                Thiếu tài liệu bắt buộc không chặn niêm phong và không chặn buổi hội đồng — hội đồng sẽ đánh giá tiêu chí C1a &quot;Đủ Report 1–6&quot;.
              </p>
            </div>
          </Section>
        </div>

        {/* Việc cần xử lý */}
        <div className="lg:col-span-5">
          <Section
            id="todo-list"
            title={isLeader ? 'Việc của Leader' : 'Việc của nhóm'}
            aside="Hạn chót sắp tới"
          >
            <ul className="list">
              <li className="flex items-start justify-between gap-3">
                <div className="min-w-0">
                  <span className="block font-medium">Đăng ký slot Hội đồng 1.2</span>
                  <span className="text-muted-foreground block text-xs">
                    Đã chọn 1/3 slot bắt buộc · hạn 23:59 28/11/2026
                  </span>
                </div>
                {isLeader ? (
                  <Button variant="outline" size="sm" asChild>
                    <Link to={ROUTES.teamDeclarations}>Đăng ký</Link>
                  </Button>
                ) : (
                  <StatusTag tone="neutral">Chỉ Leader</StatusTag>
                )}
              </li>

              <li className="flex items-start justify-between gap-3">
                <div className="min-w-0">
                  <span className="block font-medium">Phản hồi mục cần xử lý AI-R2-03</span>
                  <span className="text-muted-foreground block text-xs">
                    Bảng đóng góp tuần 6–8 lệch lịch sử commit
                  </span>
                </div>
                <Button variant="outline" size="sm" asChild>
                  <Link to={ROUTES.teamDeclarations}>
                    {isLeader ? 'Phản hồi' : 'Xem'}
                  </Link>
                </Button>
              </li>

              <li className="flex items-start justify-between gap-3">
                <div className="min-w-0">
                  <span className="text-destructive block font-medium">Mục AI-R2-04 bị bác</span>
                  <span className="text-muted-foreground block text-xs">
                    GVHD: mục khai còn chung chung
                  </span>
                </div>
                <StatusTag tone="alert">Bị bác</StatusTag>
              </li>
            </ul>
          </Section>
        </div>

        {/* Điều kiện cá nhân */}
        <div className="lg:col-span-12">
          <Section
            id="eligibility-table"
            title="Điều kiện cá nhân của nhóm (FA26SE108)"
            aside="Tính lại khi OGA hoặc điểm danh đổi"
          >
            <div className="tbl-wrap">
              <table className="ledger">
                <thead>
                  <tr>
                    <th>Sinh viên</th>
                    <th>Vai trò</th>
                    <th className="num">OGA hiện tại</th>
                    <th className="num">Dự họp GVHD</th>
                    <th>Điều kiện mốc HĐ 1.1</th>
                  </tr>
                </thead>
                <tbody>
                  {members.map((m) => {
                    const isMe = userFullName.includes(m.name) || (isLeader && m.role === 'Leader');
                    return (
                      <tr key={m.name} className={isMe ? 'sel' : ''}>
                        <td>
                          <span className="font-medium">{m.name}</span>
                          {isMe && <span className="text-muted-foreground text-xs"> (bạn)</span>}
                        </td>
                        <td>
                          <span className="text-xs text-muted-foreground">{m.role}</span>
                        </td>
                        <td className="num font-semibold">{m.oga}</td>
                        <td className={cn('num font-semibold', !m.ok && 'text-destructive')}>
                          {m.attend}
                        </td>
                        <td>
                          {m.ok ? (
                            <StatusTag tone="strong">Đạt</StatusTag>
                          ) : (
                            <StatusTag tone="alert">{m.alert}</StatusTag>
                          )}
                        </td>
                      </tr>
                    );
                  })}
                </tbody>
              </table>
            </div>

            <p className="text-muted-foreground mt-3 text-xs">
              Mức sàn: OGA ≥ 5,0 và chuyên cần GVHD ≥ 80%. Cao Minh Trí (72%) bị cảnh báo không đủ S2 (trần kết luận: Redo).
            </p>
          </Section>
        </div>

        {/* Lối vào các màn của nhóm */}
        <div className="lg:col-span-12">
          <Section id="quick-links" title="Màn hình sinh viên (FA26SE108)" aside="Thao tác nhanh">
            <div className="grid grid-cols-1 gap-4 sm:grid-cols-3">
              <Link
                to={ROUTES.teamRegistration}
                className="hover:border-primary group flex flex-col justify-between rounded-lg border border-border bg-background p-4 transition-all hover:shadow-xs"
              >
                <div>
                  <div className="flex items-center justify-between">
                    <span className="scr figures">SCR-50</span>
                    <FileText className="text-primary size-5" />
                  </div>
                  <h3 className="mt-2 font-semibold">Phiếu đăng ký đề tài</h3>
                  <p className="text-muted-foreground mt-1 text-xs">
                    Baseline v1.2 đã chốt. Xem danh mục tính năng và Record of Changes.
                  </p>
                </div>
                <span className="text-primary mt-4 inline-flex items-center gap-1 text-xs font-semibold group-hover:translate-x-1 transition-transform">
                  Mở phiếu <ArrowRight className="size-3.5" />
                </span>
              </Link>

              <Link
                to={ROUTES.teamDeclarations}
                className="hover:border-primary group flex flex-col justify-between rounded-lg border border-border bg-background p-4 transition-all hover:shadow-xs"
              >
                <div>
                  <div className="flex items-center justify-between">
                    <span className="scr figures">SCR-51</span>
                    <Layers className="text-primary size-5" />
                  </div>
                  <h3 className="mt-2 font-semibold">Use case & demo</h3>
                  <p className="text-muted-foreground mt-1 text-xs">
                    Sổ 21 use case, 5 demo workflow và bảng phân chia đóng góp tuần 1–8.
                  </p>
                </div>
                <span className="text-primary mt-4 inline-flex items-center gap-1 text-xs font-semibold group-hover:translate-x-1 transition-transform">
                  Xem sổ use case <ArrowRight className="size-3.5" />
                </span>
              </Link>

              <Link
                to={ROUTES.teamTraceability}
                className="hover:border-primary group flex flex-col justify-between rounded-lg border border-border bg-background p-4 transition-all hover:shadow-xs"
              >
                <div>
                  <div className="flex items-center justify-between">
                    <span className="scr figures">SCR-55</span>
                    <CheckCircle2 className="text-primary size-5" />
                  </div>
                  <h3 className="mt-2 font-semibold">Ma trận truy vết</h3>
                  <p className="text-muted-foreground mt-1 text-xs">
                    Truy vết xuyên suốt: Tính năng → Use case → Demo workflow → Kết quả.
                  </p>
                </div>
                <span className="text-primary mt-4 inline-flex items-center gap-1 text-xs font-semibold group-hover:translate-x-1 transition-transform">
                  Mở ma trận <ArrowRight className="size-3.5" />
                </span>
              </Link>
            </div>
          </Section>
        </div>
      </div>
    </Page>
  );
}

/* =========================================================================
   2. LECTURER DASHBOARD (GVHD)
   ========================================================================= */
function LecturerDashboardHub() {
  return (
    <Page
      title={
        <span className="flex items-center gap-2">
          Bảng vận hành
          <span className="scr figures">SCR-03</span>
        </span>
      }
      description="Giảng viên Lê Văn Phúc · Việc của bạn với 3 nhóm hướng dẫn và các buổi được phân công trong kỳ Fall 2026."
      actions={
        <Button variant="outline" size="sm" asChild>
          <Link to={ROUTES.supTeams}>
            <Users className="mr-1.5 size-4" />
            Xem nhóm hướng dẫn (SCR-32)
          </Link>
        </Button>
      }
    >
      <div className="grid grid-cols-1 gap-6 lg:grid-cols-12">
        {/* Cần xử lý */}
        <div className="lg:col-span-7">
          <Section id="lec-todo" title="Cần xử lý" aside="Ưu tiên cao">
            <ul className="list">
              <li className="flex items-start justify-between gap-3">
                <div className="min-w-0">
                  <span className="text-destructive block font-medium">
                    Cao Minh Trí (FA26SE108) không đủ điều kiện cá nhân
                  </span>
                  <span className="text-muted-foreground block text-xs">
                    S2: dự 72% buổi họp (cần ≥ 80%) · buổi hội đồng 09:30 hôm nay
                  </span>
                </div>
                <Button variant="destructive" size="sm" asChild>
                  <Link to="/sup/teams/108/registration">Xem</Link>
                </Button>
              </li>

              <li className="flex items-start justify-between gap-3">
                <div className="min-w-0">
                  <span className="block font-medium">2 phản hồi mục cần xử lý chờ xác nhận</span>
                  <span className="text-muted-foreground block text-xs">
                    FA26SE108 · Review 2: AI-R2-01, AI-R2-02
                  </span>
                </div>
                <Button variant="outline" size="sm" asChild>
                  <Link to="/sup/teams/108/declarations">Xác nhận</Link>
                </Button>
              </li>

              <li className="flex items-start justify-between gap-3">
                <div className="min-w-0">
                  <span className="block font-medium">4 use case của FA26SE115 chờ xác nhận</span>
                  <span className="text-muted-foreground block text-xs">
                    Sổ use case khoá khi niêm phong Hội đồng 1.1 — 25/11
                  </span>
                </div>
                <Button variant="outline" size="sm" asChild>
                  <Link to="/sup/teams/115/declarations">Xác nhận</Link>
                </Button>
              </li>

              <li className="flex items-start justify-between gap-3">
                <div className="min-w-0">
                  <span className="block font-medium">Khai lịch rảnh Hội đồng 1.2</span>
                  <span className="text-muted-foreground block text-xs">
                    Bạn chưa khai · hạn 23:59 28/11/2026
                  </span>
                </div>
                <StatusTag tone="alert">Chưa khai</StatusTag>
              </li>
            </ul>
          </Section>
        </div>

        {/* Buổi sắp tới */}
        <div className="lg:col-span-5">
          <Section id="lec-sessions" title="Buổi sắp tới" aside="Lịch hội đồng">
            <div className="tbl-wrap">
              <table className="ledger">
                <thead>
                  <tr>
                    <th>Giờ</th>
                    <th>Nhóm</th>
                    <th>Vai của bạn</th>
                    <th>Trạng thái</th>
                  </tr>
                </thead>
                <tbody>
                  <tr>
                    <td>
                      <span className="figures font-medium">09:30</span>
                      <span className="meta figures">24/11</span>
                    </td>
                    <td>
                      <span className="figures font-semibold">FA26SE108</span>
                      <span className="meta">P.502</span>
                    </td>
                    <td>GVHD chính</td>
                    <td>
                      <StatusTag tone="strong">Đang mở</StatusTag>
                    </td>
                  </tr>
                  <tr>
                    <td>
                      <span className="figures font-medium">14:00</span>
                      <span className="meta figures">25/11</span>
                    </td>
                    <td>
                      <span className="figures font-semibold">FA26SE115</span>
                      <span className="meta">P.503</span>
                    </td>
                    <td>Đồng hướng dẫn</td>
                    <td>
                      <StatusTag tone="neutral">Sắp tới</StatusTag>
                    </td>
                  </tr>
                </tbody>
              </table>
            </div>
          </Section>
        </div>

        {/* Nhóm hướng dẫn */}
        <div className="lg:col-span-12">
          <Section id="lec-teams" title="Nhóm hướng dẫn (Fall 2026)" aside="3 nhóm phụ trách">
            <div className="tbl-wrap">
              <table className="ledger">
                <thead>
                  <tr>
                    <th>Nhóm</th>
                    <th>Phiếu</th>
                    <th className="num">UC chờ xác nhận</th>
                    <th>Internal HĐ 1.1</th>
                    <th>Điều kiện cá nhân</th>
                    <th>Cảnh báo sớm</th>
                    <th className="num">Thao tác</th>
                  </tr>
                </thead>
                <tbody>
                  <tr>
                    <td>
                      <span className="font-semibold">FA26SE108</span>
                      <span className="meta">CampusRide · 5 SV</span>
                    </td>
                    <td>
                      <StatusTag tone="strong">Baseline</StatusTag>
                    </td>
                    <td className="num font-semibold text-primary">1</td>
                    <td>
                      <StatusTag tone="strong">Đã niêm phong</StatusTag>
                    </td>
                    <td>
                      <StatusTag tone="alert">1 SV không đạt S2</StatusTag>
                    </td>
                    <td>
                      <span className="text-xs text-muted-foreground">commit_share lệch</span>
                    </td>
                    <td className="num">
                      <div className="inline-flex gap-1.5">
                        <Button variant="outline" size="sm" asChild>
                          <Link to="/sup/teams/108/registration">Phiếu</Link>
                        </Button>
                        <Button variant="outline" size="sm" asChild>
                          <Link to="/sup/teams/108/declarations">Use case</Link>
                        </Button>
                        <Button variant="outline" size="sm" asChild>
                          <Link to="/sup/teams/108/traceability">Truy vết</Link>
                        </Button>
                      </div>
                    </td>
                  </tr>

                  <tr>
                    <td>
                      <span className="font-semibold">FA26SE112</span>
                      <span className="meta">LabBook · 4 SV</span>
                    </td>
                    <td>
                      <StatusTag tone="strong">Baseline</StatusTag>
                    </td>
                    <td className="num">0</td>
                    <td>
                      <StatusTag tone="strong">Đã niêm phong</StatusTag>
                    </td>
                    <td>
                      <StatusTag tone="strong">Đạt</StatusTag>
                    </td>
                    <td>
                      <span className="text-xs text-destructive">9 ngày không commit</span>
                    </td>
                    <td className="num">
                      <div className="inline-flex gap-1.5">
                        <Button variant="outline" size="sm" asChild>
                          <Link to="/sup/teams/112/registration">Phiếu</Link>
                        </Button>
                        <Button variant="outline" size="sm" asChild>
                          <Link to="/sup/teams/112/declarations">Use case</Link>
                        </Button>
                        <Button variant="outline" size="sm" asChild>
                          <Link to="/sup/teams/112/traceability">Truy vết</Link>
                        </Button>
                      </div>
                    </td>
                  </tr>

                  <tr>
                    <td>
                      <span className="font-semibold">FA26SE115</span>
                      <span className="meta">FinPocket · 5 SV · đồng hướng dẫn</span>
                    </td>
                    <td>
                      <StatusTag tone="strong">Baseline</StatusTag>
                    </td>
                    <td className="num font-semibold text-primary">4</td>
                    <td>
                      <StatusTag tone="neutral">Đang ghi</StatusTag>
                    </td>
                    <td>
                      <StatusTag tone="strong">Đạt</StatusTag>
                    </td>
                    <td>
                      <span className="text-xs text-muted-foreground">Không có</span>
                    </td>
                    <td className="num">
                      <div className="inline-flex gap-1.5">
                        <Button variant="outline" size="sm" asChild>
                          <Link to="/sup/teams/115/registration">Phiếu</Link>
                        </Button>
                        <Button variant="outline" size="sm" asChild>
                          <Link to="/sup/teams/115/declarations">Use case</Link>
                        </Button>
                        <Button variant="outline" size="sm" asChild>
                          <Link to="/sup/teams/115/traceability">Truy vết</Link>
                        </Button>
                      </div>
                    </td>
                  </tr>
                </tbody>
              </table>
            </div>
          </Section>
        </div>
      </div>
    </Page>
  );
}

/* =========================================================================
   3. PROGRAM MANAGER DASHBOARD (PM)
   ========================================================================= */
function PmDashboardHub() {
  const milestones = [
    { name: 'Đăng ký đề tài', state: 'done', meta: 'Xong 10/09' },
    { name: 'Review 1', state: 'done', meta: 'Xong 08/10' },
    { name: 'Hội đồng 1.1', state: 'now', meta: 'Đang chạy · 20–27/11' },
    { name: 'Review 2', state: 'todo', meta: 'Dự kiến 02/12' },
    { name: 'Hội đồng 1.2', state: 'todo', meta: '07–11/12' },
  ];

  return (
    <Page
      title={
        <span className="flex items-center gap-2">
          Bảng vận hành
          <span className="scr figures">SCR-03</span>
        </span>
      }
      description="Chủ nhiệm ngành Nguyễn Thu Hà · Mốc đang chạy, việc cần xử lý và tiến độ 6 nhóm của kỳ Fall 2026."
      actions={
        <div className="flex gap-2">
          <Button variant="outline" size="sm" asChild>
            <Link to={ROUTES.pmTeams}>Xem nhóm (SCR-21)</Link>
          </Button>
          <Button variant="outline" size="sm" asChild>
            <Link to={ROUTES.pmTerms}>Kỳ học & OGA (SCR-15)</Link>
          </Button>
        </div>
      }
    >
      <div className="grid grid-cols-1 gap-6 lg:grid-cols-12">
        {/* Vòng đời mốc */}
        <div className="lg:col-span-12">
          <Section
            id="pm-ladder"
            title="Hội đồng 1.1 · Đang đánh giá"
            aside="Mốc 3 / 5 · Khung SE-COMMITTEE-1.1 v1"
          >
            <ul className="ladder" style={{ '--n': 5 } as React.CSSProperties}>
              {milestones.map((m, i) => (
                <li
                  key={m.name}
                  className={cn(m.state === 'done' && 'done', m.state === 'now' && 'now')}
                  style={{ '--i': i } as React.CSSProperties}
                >
                  <span className="bar" />
                  <span className="t">{m.name}</span>
                  <span className="s">{m.meta}</span>
                </li>
              ))}
            </ul>
          </Section>
        </div>

        {/* Cần xử lý */}
        <div className="lg:col-span-7">
          <Section id="pm-todo" title="Cần xử lý" aside="Việc của PM">
            <ul className="list">
              <li className="flex items-start justify-between gap-3">
                <div className="min-w-0">
                  <span className="text-destructive block font-medium">
                    Nhóm FA26SE119 chưa có GVHD
                  </span>
                  <span className="text-muted-foreground block text-xs">
                    Không xếp được buổi mà không có GVHD (BR-02 cần biết ai phải tránh)
                  </span>
                </div>
                <Button variant="destructive" size="sm" asChild>
                  <Link to={ROUTES.pmTeams}>Gán GVHD</Link>
                </Button>
              </li>

              <li className="flex items-start justify-between gap-3">
                <div className="min-w-0">
                  <span className="block font-medium">Hội đồng 1.2: 4/6 nhóm đã đăng ký đủ slot</span>
                  <span className="text-muted-foreground block text-xs">
                    Hạn 23:59 28/11/2026 · giảng viên 7/9 đã khai lịch rảnh
                  </span>
                </div>
                <Button variant="outline" size="sm" asChild>
                  <Link to={ROUTES.pmTeams}>Xem tiến độ</Link>
                </Button>
              </li>

              <li className="flex items-start justify-between gap-3">
                <div className="min-w-0">
                  <span className="block font-medium">Lượt xếp lịch #3 chưa áp dụng</span>
                  <span className="text-muted-foreground block text-xs">
                    Hội đồng 1.2 · 6/6 nhóm xếp được, 0 vi phạm chính sách phản biện
                  </span>
                </div>
                <Button variant="outline" size="sm" asChild>
                  <Link to={ROUTES.pmMilestones}>So sánh</Link>
                </Button>
              </li>
            </ul>
          </Section>
        </div>

        {/* Hôm nay */}
        <div className="lg:col-span-5">
          <Section id="pm-today" title="Hôm nay" aside="24/11/2026">
            <div className="tbl-wrap">
              <table className="ledger">
                <thead>
                  <tr>
                    <th>Giờ</th>
                    <th>Nhóm</th>
                    <th>Phòng</th>
                    <th>Trạng thái</th>
                  </tr>
                </thead>
                <tbody>
                  <tr>
                    <td className="figures font-medium">09:30</td>
                    <td>
                      <span className="figures font-semibold">FA26SE108</span>
                    </td>
                    <td className="figures">P.502</td>
                    <td>
                      <StatusTag tone="strong">Đang họp</StatusTag>
                    </td>
                  </tr>
                  <tr>
                    <td className="figures font-medium">10:30</td>
                    <td>
                      <span className="figures font-semibold">FA26SE101</span>
                    </td>
                    <td className="figures">P.502</td>
                    <td>
                      <StatusTag tone="neutral">Đã xếp</StatusTag>
                    </td>
                  </tr>
                </tbody>
              </table>
            </div>
          </Section>
        </div>

        {/* Tiến độ Hội đồng 1.1 */}
        <div className="lg:col-span-12">
          <Section id="pm-progress" title="Tiến độ Hội đồng 1.1" aside="6 nhóm sinh viên">
            <div className="tbl-wrap">
              <table className="ledger">
                <thead>
                  <tr>
                    <th>Nhóm</th>
                    <th className="num">Slot HĐ 1.2</th>
                    <th>Minh chứng HĐ 1.1</th>
                    <th>Buổi</th>
                    <th>Quyết định</th>
                    <th>Hạn chỉnh sửa</th>
                  </tr>
                </thead>
                <tbody>
                  <tr>
                    <td>
                      <span className="figures font-semibold">FA26SE101</span>
                    </td>
                    <td className="num">3/3</td>
                    <td>Đã niêm phong</td>
                    <td>Đã xếp · 10:30 24/11</td>
                    <td>
                      <span className="text-muted-foreground text-xs">Chưa có</span>
                    </td>
                    <td>—</td>
                  </tr>
                  <tr>
                    <td>
                      <span className="figures font-semibold">FA26SE104</span>
                    </td>
                    <td className="num">3/3</td>
                    <td>Đã niêm phong</td>
                    <td>Đã họp 23/11</td>
                    <td>
                      <StatusTag tone="strong">Đã công bố</StatusTag>
                      <span className="meta">Đạt có chỉnh sửa</span>
                    </td>
                    <td className="figures text-xs">01/12 · còn 7 ngày</td>
                  </tr>
                  <tr className="sel">
                    <td>
                      <span className="figures font-semibold">FA26SE108</span>
                    </td>
                    <td className="num text-destructive">1/3</td>
                    <td>
                      <span>Đã niêm phong</span>
                      <span className="meta text-destructive">thiếu Report6</span>
                    </td>
                    <td>Đang họp · P.502</td>
                    <td>
                      <span className="text-xs text-muted-foreground">Đang soạn</span>
                    </td>
                    <td>—</td>
                  </tr>
                  <tr>
                    <td>
                      <span className="figures font-semibold">FA26SE112</span>
                    </td>
                    <td className="num">3/3</td>
                    <td>Đã niêm phong</td>
                    <td>Đã họp 23/11</td>
                    <td>
                      <StatusTag tone="neutral">Chờ duyệt</StatusTag>
                    </td>
                    <td>—</td>
                  </tr>
                  <tr>
                    <td>
                      <span className="figures font-semibold">FA26SE115</span>
                    </td>
                    <td className="num">2/3</td>
                    <td>Đã finalize</td>
                    <td>Đã xếp · 13:00 25/11</td>
                    <td>
                      <span className="text-muted-foreground text-xs">Chưa có</span>
                    </td>
                    <td>—</td>
                  </tr>
                  <tr>
                    <td>
                      <span className="figures font-semibold">FA26SE119</span>
                    </td>
                    <td className="num text-destructive">0/3</td>
                    <td>
                      <span className="text-destructive font-semibold">Chưa nộp</span>
                    </td>
                    <td>Đã xếp · 08:30 26/11</td>
                    <td>
                      <span className="text-muted-foreground text-xs">Chưa có</span>
                    </td>
                    <td>—</td>
                  </tr>
                </tbody>
              </table>
            </div>
          </Section>
        </div>
      </div>
    </Page>
  );
}

/* =========================================================================
   4. ADMIN DASHBOARD
   ========================================================================= */
function AdminDashboardHub() {
  const roles = [
    { role: 'Admin', active: 1, disabled: 0, notLogged: 0 },
    { role: 'Program Manager', active: 1, disabled: 0, notLogged: 0 },
    { role: 'Lecturer', active: 9, disabled: 1, notLogged: 1 },
    { role: 'Student', active: 28, disabled: 0, notLogged: 2 },
  ];

  const auditEvents = [
    { at: '09:40 24/11', who: 'Nguyễn Thu Hà', action: 'Import sinh viên', entity: 'Users #47', diff: '— → FA26SE108' },
    { at: '08:00 24/11', who: 'Hệ thống', action: 'Niêm phong minh chứng', entity: 'Evidence #108', diff: 'Draft → Sealed' },
    { at: '23:58 21/11', who: 'Đỗ Gia Huy', action: 'Finalize hồ sơ', entity: 'Submission #108', diff: 'Nháp → Finalized' },
    { at: '16:20 16/10', who: 'Lê Văn Phúc', action: 'Chốt baseline v1.2', entity: 'RegVersion #108', diff: 'Approved → Baseline' },
  ];

  return (
    <Page
      title={
        <span className="flex items-center gap-2">
          Bảng vận hành
          <span className="scr figures">SCR-03</span>
        </span>
      }
      description="Quản trị hệ thống · Tình trạng tài khoản, thông báo xử lý dữ liệu và thay đổi gần đây của nền tảng."
      actions={
        <div className="flex gap-2">
          <Button variant="outline" size="sm" asChild>
            <Link to={ROUTES.adminUsers}>Người dùng & role (SCR-10)</Link>
          </Button>
          <Button variant="outline" size="sm" asChild>
            <Link to={ROUTES.adminAudit}>Audit log (SCR-13)</Link>
          </Button>
        </div>
      }
    >
      <div className="grid grid-cols-1 gap-6 lg:grid-cols-12">
        {/* Tài khoản theo role */}
        <div className="lg:col-span-7">
          <Section id="admin-accounts" title="Tài khoản theo role" aside="39 hoạt động">
            <div className="tbl-wrap">
              <table className="ledger">
                <thead>
                  <tr>
                    <th>Role</th>
                    <th className="num">Hoạt động</th>
                    <th className="num">Vô hiệu hoá</th>
                    <th className="num">Chưa đăng nhập</th>
                  </tr>
                </thead>
                <tbody>
                  {roles.map((r) => (
                    <tr key={r.role}>
                      <td className="font-medium">{r.role}</td>
                      <td className="num font-semibold">{r.active}</td>
                      <td className="num text-muted-foreground">{r.disabled}</td>
                      <td className="num text-muted-foreground">{r.notLogged}</td>
                    </tr>
                  ))}
                  <tr className="total">
                    <td>Tổng</td>
                    <td className="num font-bold">39</td>
                    <td className="num font-bold">1</td>
                    <td className="num font-bold">3</td>
                  </tr>
                </tbody>
              </table>
            </div>
          </Section>
        </div>

        {/* Thông báo quyền riêng tư */}
        <div className="lg:col-span-5">
          <Section id="admin-privacy" title="Thông báo xử lý dữ liệu" aside="Chưa xác nhận thì bị chặn">
            <p className="text-xl font-semibold">6 người đang bị chặn</p>
            <p className="text-muted-foreground mt-1 text-xs">
              Chưa xác nhận v2, hiệu lực 20/11/2026
            </p>

            <div className="mt-4">
              <div className="ratio" style={{ height: '0.625rem' }}>
                <span style={{ width: '87%', background: 'var(--primary)' }} />
                <span style={{ width: '13%', background: 'var(--destructive)' }} />
              </div>
            </div>

            <p className="figures text-muted-foreground mt-2 text-xs">
              41/47 đã xác nhận · bản nháp v3 chờ đăng
            </p>

            <div className="mt-4">
              <Button variant="outline" size="sm" asChild>
                <Link to={ROUTES.adminSettings}>Xem ai chưa xác nhận</Link>
              </Button>
            </div>
          </Section>
        </div>

        {/* Hoạt động 7 ngày gần nhất */}
        <div className="lg:col-span-12">
          <Section id="admin-audit-recent" title="Hoạt động 7 ngày gần nhất" aside="18/11 – 24/11/2026">
            <div className="tbl-wrap">
              <table className="ledger">
                <thead>
                  <tr>
                    <th>Lúc</th>
                    <th>Ai</th>
                    <th>Thao tác</th>
                    <th>Đối tượng</th>
                    <th>Giá trị cũ → mới</th>
                  </tr>
                </thead>
                <tbody>
                  {auditEvents.map((a, i) => (
                    <tr key={i}>
                      <td className="figures font-medium">{a.at}</td>
                      <td className="font-medium">{a.who}</td>
                      <td>{a.action}</td>
                      <td className="mono text-xs">{a.entity}</td>
                      <td className="text-xs text-muted-foreground">{a.diff}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>

            <div className="mt-4 flex items-center justify-between">
              <span className="text-muted-foreground text-xs">
                Hiển thị 4 sự kiện mới nhất
              </span>
              <Button variant="ghost" size="sm" asChild>
                <Link to={ROUTES.adminAudit}>Xem toàn bộ audit log →</Link>
              </Button>
            </div>
          </Section>
        </div>
      </div>
    </Page>
  );
}
