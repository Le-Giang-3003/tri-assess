import { cleanup, fireEvent, render, screen } from '@testing-library/react';
import { createMemoryRouter, RouterProvider } from 'react-router';
import { afterEach, describe, expect, it, vi } from 'vitest';

import { useUsers } from '../api/usr-api';
import UserDetailPage from './UserDetailPage';
import UsersPage from './UsersPage';

const { createUser } = vi.hoisted(() => ({
  createUser: vi.fn(() => Promise.resolve({ id: 42 })),
}));

vi.mock('../api/usr-api', () => ({
  ACCOUNT_ROLES: ['Admin', 'ProgramManager', 'Lecturer', 'Student'],
  useCreateUser: () => ({ mutateAsync: createUser, isPending: false, error: null }),
  useUsers: vi.fn(() => ({
    data: {
      items: [
        {
          id: 7,
          fullName: 'Demo Admin',
          email: 'admin@example.test',
          roles: ['Admin'],
          isActive: true,
          studentCode: null,
          lecturerCode: null,
          gitHubUsername: null,
          lastLoginAt: null,
        },
      ],
      pagination: { page: 2, pageSize: 25, totalItems: 30, totalPages: 2 },
    },
    error: null,
  })),
  useUser: () => ({ data: undefined, error: null }),
}));

afterEach(() => {
  cleanup();
  vi.clearAllMocks();
});

function setup(search: string) {
  const router = createMemoryRouter(
    [
      { path: '/admin/users', element: <UsersPage /> },
      { path: '/admin/users/:id', element: <UserDetailPage /> },
    ],
    { initialEntries: [`/admin/users${search}`] },
  );
  render(<RouterProvider router={router} />);
  return router;
}

describe('user lookup navigation', () => {
  it('returns from user detail to the same filters and page', async () => {
    const search = '?role=Admin&q=Demo&page=2';
    const router = setup(search);
    fireEvent.click(screen.getAllByRole('link', { name: 'Demo Admin' })[0]!);
    fireEvent.click(await screen.findByRole('link', { name: /Người dùng & role/ }));
    await screen.findByRole('search', { name: 'Lọc người dùng' });
    expect(router.state.location.search).toBe(search);
    expect(screen.getByLabelText('Tìm')).toHaveValue('Demo');
  });

  it('clears filters and resets pagination', () => {
    const router = setup('?role=Admin&q=Demo&page=2');
    fireEvent.click(screen.getByRole('button', { name: 'Xóa bộ lọc và về trang đầu' }));
    expect(router.state.location.search).toBe('');
    expect(screen.getByLabelText('Tìm')).toHaveValue('');
  });

  it('blocks navigation away while the create form has unsaved input', async () => {
    const router = setup('');
    fireEvent.click(screen.getByRole('button', { name: /Thêm người dùng/ }));
    fireEvent.change(screen.getByLabelText('Email'), { target: { value: 'moi@example.test' } });

    fireEvent.click(screen.getAllByRole('link', { name: 'Demo Admin' })[0]!);

    await screen.findByRole('group', { name: 'Thay đổi chưa lưu' });
    expect(router.state.location.pathname).toBe('/admin/users');

    fireEvent.click(screen.getByRole('button', { name: 'Bỏ và đi tiếp' }));
    expect(router.state.location.pathname).toBe('/admin/users/7');
  });

  it('creates the account and goes to its detail page', async () => {
    const router = setup('');
    fireEvent.click(screen.getByRole('button', { name: /Thêm người dùng/ }));
    fireEvent.change(screen.getByLabelText('Email'), { target: { value: 'pm@example.test' } });
    fireEvent.change(screen.getByLabelText('Họ tên'), { target: { value: 'PM Mới' } });
    fireEvent.change(screen.getByLabelText('Mã giảng viên'), { target: { value: 'GV-9' } });

    fireEvent.submit(screen.getByRole('form', { name: 'Tạo tài khoản' }));

    await vi.waitFor(() => expect(router.state.location.pathname).toBe('/admin/users/42'));
    expect(createUser).toHaveBeenCalledWith(
      expect.objectContaining({
        email: 'pm@example.test',
        fullName: 'PM Mới',
        lecturerCode: 'GV-9',
        password: undefined,
        role: undefined,
      }),
    );
  });

  it('does not send malformed URL filters to the API', () => {
    setup('?role=unknown&isActive=invalid&sort=unknown&page=-4');
    expect(useUsers).toHaveBeenLastCalledWith(
      expect.objectContaining({ role: undefined, isActive: undefined, sort: undefined, page: 1 }),
    );
  });
});
