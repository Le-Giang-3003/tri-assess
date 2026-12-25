import { type ComponentType, lazy, Suspense } from 'react';
import { createBrowserRouter } from 'react-router';

import { HomePage } from '@/app/dashboard/HomePage';
import { AppShell } from '@/app/layouts/AppShell';
import { Skeleton } from '@/components/common/Page';
import { ROUTES } from '@/constants/routes';
import { DossierPage } from '@/features/obs/pages/DossierPage';
import { SessionPage } from '@/features/obs/pages/SessionPage';
import { MyTeamPage, SupervisorTeamPage } from '@/features/reg/pages/TeamScreenPage';
import { MyResultsPage } from '@/features/rpt/pages/MyResultsPage';
import { NotificationsPage } from '@/features/rpt/pages/NotificationsPage';
import { ProgressPage } from '@/features/rpt/pages/ProgressPage';
import { ResearchExportPage } from '@/features/rpt/pages/ResearchExportPage';
import { CarryOverPage } from '@/features/tri/pages/CarryOverPage';
import { MatrixPage } from '@/features/tri/pages/MatrixPage';

import { registerRoutes } from './landing';
import {
  GuestOnly,
  NotFound,
  PrivacyNoticeRoute,
  RequireRole,
  RequireSession,
} from './route-elements';

// Eager modules keep existing synchronous unit fixtures; production loads each screen on demand.
const testPages = import.meta.env.MODE === 'test' ? (await import('./test-pages')).pages : {};
function deferredPage(load: () => Promise<{ default: ComponentType }>, path: string) {
  const Component = import.meta.env.MODE === 'test' ? testPages[path]!.default : lazy(load);
  return function DeferredPage() {
    return (
      <Suspense
        fallback={
          <div className="p-6" role="status" aria-label="Đang tải trang">
            <Skeleton rows={6} />
          </div>
        }
      >
        <Component />
      </Suspense>
    );
  };
}
const ImportsPage = deferredPage(
  () => import('@/features/acd/pages/ImportsPage'),
  '/src/features/acd/pages/ImportsPage.tsx',
);
const MilestonePage = deferredPage(
  () => import('@/features/acd/pages/MilestonePage'),
  '/src/features/acd/pages/MilestonePage.tsx',
);
const MilestonesPage = deferredPage(
  () => import('@/features/acd/pages/MilestonesPage'),
  '/src/features/acd/pages/MilestonesPage.tsx',
);
const TeamDetailPage = deferredPage(
  () => import('@/features/acd/pages/TeamDetailPage'),
  '/src/features/acd/pages/TeamDetailPage.tsx',
);
const TeamsPage = deferredPage(
  () => import('@/features/acd/pages/TeamsPage'),
  '/src/features/acd/pages/TeamsPage.tsx',
);
const TermDetailPage = deferredPage(
  () => import('@/features/acd/pages/TermDetailPage'),
  '/src/features/acd/pages/TermDetailPage.tsx',
);
const TermsPage = deferredPage(
  () => import('@/features/acd/pages/TermsPage'),
  '/src/features/acd/pages/TermsPage.tsx',
);
const AccountPage = deferredPage(
  () => import('@/features/auth/pages/AccountPage'),
  '/src/features/auth/pages/AccountPage.tsx',
);
const GoogleCallbackPage = deferredPage(
  () => import('@/features/auth/pages/GoogleCallbackPage'),
  '/src/features/auth/pages/GoogleCallbackPage.tsx',
);
const LoginPage = deferredPage(
  () => import('@/features/auth/pages/LoginPage'),
  '/src/features/auth/pages/LoginPage.tsx',
);
const ResetPasswordPage = deferredPage(
  () => import('@/features/auth/pages/ResetPasswordPage'),
  '/src/features/auth/pages/ResetPasswordPage.tsx',
);
const TeamEvidencePage = deferredPage(
  () => import('@/features/evd/pages/TeamEvidencePage'),
  '/src/features/evd/pages/TeamEvidencePage.tsx',
);
const TeamRepositoryPage = deferredPage(
  () => import('@/features/evd/pages/TeamRepositoryPage'),
  '/src/features/evd/pages/TeamRepositoryPage.tsx',
);
const CriteriaHistoryPage = deferredPage(
  () => import('@/features/fwk/pages/CriteriaHistoryPage'),
  '/src/features/fwk/pages/CriteriaHistoryPage.tsx',
);
const FrameworkEditorPage = deferredPage(
  () => import('@/features/fwk/pages/FrameworkEditorPage'),
  '/src/features/fwk/pages/FrameworkEditorPage.tsx',
);
const FrameworksPage = deferredPage(
  () => import('@/features/fwk/pages/FrameworksPage'),
  '/src/features/fwk/pages/FrameworksPage.tsx',
);
const SupervisedTeamsPage = deferredPage(
  () => import('@/features/reg/pages/SupervisedTeamsPage'),
  '/src/features/reg/pages/SupervisedTeamsPage.tsx',
);
const CatalogsPage = deferredPage(
  () => import('@/features/sch/pages/CatalogsPage'),
  '/src/features/sch/pages/CatalogsPage.tsx',
);
const LecturerAvailabilityPage = deferredPage(
  () => import('@/features/sch/pages/LecturerAvailabilityPage'),
  '/src/features/sch/pages/LecturerAvailabilityPage.tsx',
);
const MySchedulePage = deferredPage(
  () => import('@/features/sch/pages/MySchedulePage'),
  '/src/features/sch/pages/MySchedulePage.tsx',
);
const RoomsPage = deferredPage(
  () => import('@/features/sch/pages/RoomsPage'),
  '/src/features/sch/pages/RoomsPage.tsx',
);
const SchedulePage = deferredPage(
  () => import('@/features/sch/pages/SchedulePage'),
  '/src/features/sch/pages/SchedulePage.tsx',
);
const TeamAvailabilityPage = deferredPage(
  () => import('@/features/sch/pages/TeamAvailabilityPage'),
  '/src/features/sch/pages/TeamAvailabilityPage.tsx',
);
const AuditPage = deferredPage(
  () => import('@/features/usr/pages/AuditPage'),
  '/src/features/usr/pages/AuditPage.tsx',
);
const PermissionReportPage = deferredPage(
  () => import('@/features/usr/pages/PermissionReportPage'),
  '/src/features/usr/pages/PermissionReportPage.tsx',
);
const SettingsPage = deferredPage(
  () => import('@/features/usr/pages/SettingsPage'),
  '/src/features/usr/pages/SettingsPage.tsx',
);
const UserDetailPage = deferredPage(
  () => import('@/features/usr/pages/UserDetailPage'),
  '/src/features/usr/pages/UserDetailPage.tsx',
);
const UsersPage = deferredPage(
  () => import('@/features/usr/pages/UsersPage'),
  '/src/features/usr/pages/UsersPage.tsx',
);

export const routes = [
  {
    element: <GuestOnly />,
    children: [
      { path: ROUTES.login, element: <LoginPage /> },
      { path: ROUTES.resetPassword, element: <ResetPasswordPage /> },
    ],
  },
  // Callback không nằm trong GuestOnly: phiên vừa được ghi ngay trong trang này.
  { path: ROUTES.googleCallback, element: <GoogleCallbackPage /> },
  {
    element: <RequireSession />,
    children: [
      { path: ROUTES.privacyNotice, element: <PrivacyNoticeRoute /> },
      {
        element: <AppShell />,
        children: [
          { path: ROUTES.home, element: <HomePage />, handle: { title: 'Trang chủ' } },
          {
            path: ROUTES.account,
            element: <AccountPage />,
            handle: { title: 'Tài khoản của tôi' },
          },
          {
            path: ROUTES.meSchedule,
            element: <MySchedulePage />,
            handle: { title: 'Lịch của tôi' },
          },
          // Lớp 1 của SRS §3.1.3 ở phía client — chỉ để không mở màn chắc chắn bị 403; server vẫn kiểm.
          {
            path: ROUTES.notifications,
            element: <NotificationsPage />,
            handle: { title: 'Thông báo' },
          },
          {
            element: <RequireRole roles={['Admin']} />,
            children: [
              { path: ROUTES.adminUsers, element: <UsersPage />, handle: { title: 'Người dùng' } },
              {
                path: '/admin/users/:id',
                element: <UserDetailPage />,
                handle: { title: 'Chi tiết người dùng' },
              },
              {
                path: ROUTES.adminAudit,
                element: <AuditPage />,
                handle: { title: 'Nhật ký thao tác' },
              },
              {
                path: ROUTES.adminPermissionReport,
                element: <PermissionReportPage />,
                handle: { title: 'Báo cáo phân quyền' },
              },
              {
                path: ROUTES.adminSettings,
                element: <SettingsPage />,
                handle: { title: 'Cài đặt hệ thống' },
              },
              {
                path: ROUTES.adminCatalogs,
                element: <CatalogsPage />,
                handle: { title: 'Tag tài liệu & khuôn slot' },
              },
            ],
          },
          {
            element: <RequireRole roles={['Admin', 'ProgramManager']} />,
            children: [
              {
                path: ROUTES.pmImports,
                element: <ImportsPage />,
                handle: { title: 'Import danh sách' },
              },
            ],
          },
          {
            element: <RequireRole roles={['ProgramManager']} />,
            children: [
              {
                path: ROUTES.pmProgress,
                element: <ProgressPage />,
                handle: { title: 'Tiến độ mốc' },
              },
              {
                path: '/pm/sessions/:sessionId/matrix',
                element: <MatrixPage />,
                handle: { title: 'Ma trận đối chiếu' },
              },
              {
                path: ROUTES.pmCarryOver,
                element: <CarryOverPage />,
                handle: { title: 'Chuyển sang Council 2' },
              },
              {
                path: ROUTES.pmResearchExport,
                element: <ResearchExportPage />,
                handle: { title: 'Dữ liệu nghiên cứu' },
              },
              { path: ROUTES.pmTerms, element: <TermsPage />, handle: { title: 'Kỳ học & OGA' } },
              {
                path: '/pm/terms/:id',
                element: <TermDetailPage />,
                handle: { title: 'Chi tiết kỳ' },
              },
              { path: ROUTES.pmTeams, element: <TeamsPage />, handle: { title: 'Nhóm' } },
              {
                path: '/pm/teams/:id',
                element: <TeamDetailPage />,
                handle: { title: 'Chi tiết nhóm' },
              },
              {
                path: ROUTES.pmMilestones,
                element: <MilestonesPage />,
                handle: { title: 'Chuỗi mốc' },
              },
              {
                path: '/pm/milestones/:id',
                element: <MilestonePage />,
                handle: { title: 'Cấu hình mốc' },
              },
              { path: ROUTES.pmRooms, element: <RoomsPage />, handle: { title: 'Phòng hội đồng' } },
              {
                path: '/pm/schedule',
                element: <SchedulePage />,
                handle: { title: 'Xếp lịch' },
              },
              {
                path: '/pm/schedule/:roundId',
                element: <SchedulePage />,
                handle: { title: 'Xếp lịch' },
              },
              {
                path: '/pm/schedule/board',
                element: <SchedulePage />,
                handle: { title: 'Xếp lịch' },
              },
              {
                path: '/pm/schedule/:roundId/board',
                element: <SchedulePage />,
                handle: { title: 'Xếp lịch' },
              },
              {
                path: ROUTES.pmFrameworks,
                element: <FrameworksPage />,
                handle: { title: 'Khung đánh giá' },
              },
              {
                path: '/pm/frameworks/:id',
                element: <FrameworkEditorPage />,
                handle: { title: 'Soạn khung đánh giá' },
              },
            ],
          },
          {
            element: <RequireRole roles={['Lecturer']} />,
            children: [
              {
                path: '/cnc/sessions/:sessionId/dossier',
                element: <DossierPage />,
                handle: { title: 'Hồ sơ minh chứng' },
              },
              {
                path: '/cnc/sessions/:sessionId',
                element: <SessionPage />,
                handle: { title: 'Phiên hội đồng' },
              },
              {
                path: ROUTES.supTeams,
                element: <SupervisedTeamsPage />,
                handle: { title: 'Nhóm hướng dẫn' },
              },
              // SCR-40: cùng dữ liệu `/me/schedule` với SCR-31, vào từ khu hội đồng.
              {
                path: ROUTES.cncSessions,
                element: <MySchedulePage />,
                handle: { title: 'Buổi hội đồng của tôi' },
              },
              {
                path: '/me/availability',
                element: <LecturerAvailabilityPage />,
                handle: { title: 'Đăng ký lịch rảnh' },
              },
              {
                path: '/me/availability/:roundId',
                element: <LecturerAvailabilityPage />,
                handle: { title: 'Đăng ký lịch rảnh' },
              },
            ],
          },
          {
            element: <RequireRole roles={['Lecturer', 'ProgramManager']} />,
            children: [
              {
                path: '/sup/teams/:teamId/internal',
                element: <SupervisorTeamPage screen="internal" />,
                handle: { title: 'Đánh giá Internal' },
              },
              {
                path: '/sup/teams/:teamId/analytics',
                element: <SupervisorTeamPage screen="analytics" />,
                handle: { title: 'Phân tích đóng góp' },
              },
              {
                path: '/sup/teams/:teamId/registration',
                element: <SupervisorTeamPage screen="registration" />,
                handle: { title: 'Phiếu đăng ký' },
              },
              {
                path: '/sup/teams/:teamId/declarations',
                element: <SupervisorTeamPage screen="declarations" />,
                handle: { title: 'Use case & demo' },
              },
              {
                path: '/sup/teams/:teamId/traceability',
                element: <SupervisorTeamPage screen="traceability" />,
                handle: { title: 'Ma trận truy vết' },
              },
              {
                path: '/sup/teams/:teamId/evidence',
                element: <SupervisorTeamPage screen="evidence" />,
                handle: { title: 'Minh chứng' },
              },
              // SCR-19 chỉ đọc: GVHD và thành viên hội đồng xem bộ tiêu chí họ sắp chấm theo (FR-FWK-07).
              {
                path: '/frameworks/:id/history',
                element: <CriteriaHistoryPage />,
                handle: { title: 'Lịch sử tiêu chí' },
              },
            ],
          },
          {
            element: <RequireRole roles={['Student']} />,
            children: [
              {
                path: ROUTES.teamResults,
                element: <MyResultsPage />,
                handle: { title: 'Kết quả của tôi' },
              },
              {
                path: ROUTES.teamAnalytics,
                element: <MyTeamPage screen="analytics" />,
                handle: { title: 'Phân tích đóng góp' },
              },
              {
                path: ROUTES.teamRegistration,
                element: <MyTeamPage screen="registration" />,
                handle: { title: 'Phiếu đăng ký' },
              },
              {
                path: ROUTES.teamDeclarations,
                element: <MyTeamPage screen="declarations" />,
                handle: { title: 'Use case & demo' },
              },
              {
                path: ROUTES.teamTraceability,
                element: <MyTeamPage screen="traceability" />,
                handle: { title: 'Ma trận truy vết' },
              },
              {
                path: '/team/availability',
                element: <TeamAvailabilityPage />,
                handle: { title: 'Lịch rảnh nhóm' },
              },
              {
                path: '/team/availability/:roundId',
                element: <TeamAvailabilityPage />,
                handle: { title: 'Lịch rảnh nhóm' },
              },
              {
                path: '/team/evidence',
                element: <TeamEvidencePage />,
                handle: { title: 'Nộp minh chứng' },
              },
              {
                path: '/team/evidence/:roundId',
                element: <TeamEvidencePage />,
                handle: { title: 'Nộp minh chứng' },
              },
              {
                path: ROUTES.teamRepository,
                element: <TeamRepositoryPage />,
                handle: { title: 'Repository GitHub' },
              },
            ],
          },
          { path: '*', element: <NotFound />, handle: { title: 'Không tìm thấy' } },
        ],
      },
    ],
  },
];

registerRoutes(routes);

export const router = createBrowserRouter(routes);
