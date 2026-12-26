import { cleanup, fireEvent, render, screen } from '@testing-library/react';
import { MemoryRouter } from 'react-router';
import { afterEach, describe, expect, it, vi } from 'vitest';

import { useSession } from '@/stores/session';
import type { AuthSession } from '@/types/auth';

import type { UserDetail } from '../types';
import { PasswordReset } from './PasswordReset';

const { mutateAsync, state } = vi.hoisted(() => ({
  mutateAsync: vi.fn(() => Promise.resolve()),
  state: { data: undefined as { temporaryPassword: string } | undefined },
}));

vi.mock('../api/usr-api', () => ({
  useResetUserPassword: () => ({ mutateAsync, isPending: false, error: null, data: state.data }),
}));

afterEach(() => {
  cleanup();
  vi.clearAllMocks();
  state.data = undefined;
  useSession.setState({ session: null });
});

const setup = () =>
  render(
    <MemoryRouter>
      <PasswordReset user={{ id: 7, fullName: 'Người Quên' } as UserDetail} />
    </MemoryRouter>,
  );

describe('PasswordReset', () => {
  it('asks before resetting', () => {
    setup();
    fireEvent.click(screen.getByRole('button', { name: 'Cấp lại mật khẩu' }));
    expect(mutateAsync).not.toHaveBeenCalled();
    fireEvent.click(screen.getByRole('button', { name: 'Cấp mật khẩu mới' }));
    expect(mutateAsync).toHaveBeenCalledOnce();
  });

  it('shows the new password returned by the server', () => {
    state.data = { temporaryPassword: 'AbcdEfgh2345' };
    setup();
    expect(screen.getByText('AbcdEfgh2345')).toBeInTheDocument();
  });

  it('sends the admin to their own account page for their own password', () => {
    useSession.setState({ session: { user: { id: 7 } } as AuthSession });
    setup();
    expect(screen.queryByRole('button')).toBeNull();
    expect(screen.getByRole('link', { name: 'Tài khoản của tôi' })).toHaveAttribute(
      'href',
      '/account',
    );
  });
});
