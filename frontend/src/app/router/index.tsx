import { createBrowserRouter } from 'react-router';

import { HomePage } from '@/app/dashboard/HomePage';
import { AppShell } from '@/app/layouts/AppShell';
import { ROUTES } from '@/constants/routes';
import ImportsPage from '@/features/acd/pages/ImportsPage';
import MilestonePage from '@/features/acd/pages/MilestonePage';
import MilestonesPage from '@/features/acd/pages/MilestonesPage';
import TeamDetailPage from '@/features/acd/pages/TeamDetailPage';
import TeamsPage from '@/features/acd/pages/TeamsPage';
import TermDetailPage from '@/features/acd/pages/TermDetailPage';
import TermsPage from '@/features/acd/pages/TermsPage';
import AccountPage from '@/features/auth/pages/AccountPage';
import GoogleCallbackPage from '@/features/auth/pages/GoogleCallbackPage';
import LoginPage from '@/features/auth/pages/LoginPage';
import ResetPasswordPage from '@/features/auth/pages/ResetPasswordPage';
import TeamEvidencePage from '@/features/evd/pages/TeamEvidencePage';
import TeamRepositoryPage from '@/features/evd/pages/TeamRepositoryPage';
import CriteriaHistoryPage from '@/features/fwk/pages/CriteriaHistoryPage';
import FrameworkEditorPage from '@/features/fwk/pages/FrameworkEditorPage';
import FrameworksPage from '@/features/fwk/pages/FrameworksPage';
import { DossierPage } from '@/features/obs/pages/DossierPage';
import { SessionPage } from '@/features/obs/pages/SessionPage';
import SupervisedTeamsPage from '@/features/reg/pages/SupervisedTeamsPage';
import { MyTeamPage, SupervisorTeamPage } from '@/features/reg/pages/TeamScreenPage';
import { MyResultsPage } from '@/features/rpt/pages/MyResultsPage';
import { NotificationsPage } from '@/features/rpt/pages/NotificationsPage';
import { ProgressPage } from '@/features/rpt/pages/ProgressPage';
import { ResearchExportPage } from '@/features/rpt/pages/ResearchExportPage';
import CatalogsPage from '@/features/sch/pages/CatalogsPage';
import LecturerAvailabilityPage from '@/features/sch/pages/LecturerAvailabilityPage';
import MySchedulePage from '@/features/sch/pages/MySchedulePage';
import RoomsPage from '@/features/sch/pages/RoomsPage';
import ScheduleBoardPage from '@/features/sch/pages/ScheduleBoardPage';
import SchedulePage from '@/features/sch/pages/SchedulePage';
import TeamAvailabilityPage from '@/features/sch/pages/TeamAvailabilityPage';
import { CarryOverPage } from '@/features/tri/pages/CarryOverPage';
import AuditPage from '@/features/usr/pages/AuditPage';
import PermissionReportPage from '@/features/usr/pages/PermissionReportPage';
import SettingsPage from '@/features/usr/pages/SettingsPage';
import UserDetailPage from '@/features/usr/pages/UserDetailPage';
import UsersPage from '@/features/usr/pages/UsersPage';

import { registerRoutes } from './landing';
import {
  GuestOnly,
  NotFound,
  PrivacyNoticeRoute,
  RequireRole,
  RequireSession,
} from './route-elements';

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
          {
            path: ROUTES.notifications,
            element: <NotificationsPage />,
            handle: { title: 'Thông báo' },
          },
          // Lớp 1 của SRS §3.1.3 ở phía client — chỉ để không mở màn chắc chắn bị 403; server vẫn kiểm.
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
                handle: { title: 'Thông báo quyền riêng tư' },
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
              { path: ROUTES.pmProgress, element: <ProgressPage />, handle: { title: 'Tiến độ mốc' } },
              { path: ROUTES.pmCarryOver, element: <CarryOverPage />, handle: { title: 'Chuyển sang Council 2' } },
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
                handle: { title: 'Lượt xếp lịch' },
              },
              {
                path: '/pm/schedule/:roundId',
                element: <SchedulePage />,
                handle: { title: 'Lượt xếp lịch' },
              },
              {
                path: '/pm/schedule/board',
                element: <ScheduleBoardPage />,
                handle: { title: 'Bảng xếp lịch' },
              },
              {
                path: '/pm/schedule/:roundId/board',
                element: <ScheduleBoardPage />,
                handle: { title: 'Bảng xếp lịch' },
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
              { path: ROUTES.teamResults, element: <MyResultsPage />, handle: { title: 'Kết quả của tôi' } },
              {
                path: ROUTES.teamAnalytics,
                element: <MyTeamPage screen="analytics" />,
                handle: { title: 'Phân tích đóng góp' },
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
