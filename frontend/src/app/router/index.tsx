import { createBrowserRouter } from 'react-router';

import { AppShell } from '@/app/layouts/AppShell';
import { ROUTES } from '@/constants/routes';
import AccountPage from '@/features/auth/pages/AccountPage';
import GoogleCallbackPage from '@/features/auth/pages/GoogleCallbackPage';
import LoginPage from '@/features/auth/pages/LoginPage';
import ResetPasswordPage from '@/features/auth/pages/ResetPasswordPage';

import {
  GuestOnly,
  HomePage,
  NotFound,
  PrivacyNoticeRoute,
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
          { path: ROUTES.home, element: <HomePage />, handle: { title: 'Bảng vận hành' } },
          {
            path: ROUTES.account,
            element: <AccountPage />,
            handle: { title: 'Tài khoản của tôi' },
          },
          { path: '*', element: <NotFound />, handle: { title: 'Không tìm thấy' } },
        ],
      },
    ],
  },
];

export const router = createBrowserRouter(routes);
