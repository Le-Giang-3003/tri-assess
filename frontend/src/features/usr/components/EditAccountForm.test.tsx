import { cleanup, fireEvent, render, screen } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';

import type { UserDetail } from '../types';
import { EditAccountForm } from './EditAccountForm';

const { mutate } = vi.hoisted(() => ({ mutate: vi.fn() }));

vi.mock('../api/usr-api', () => ({
  useUpdateUser: () => ({ mutate, isPending: false, error: null }),
}));

afterEach(() => {
  cleanup();
  vi.clearAllMocks();
});

const student = {
  id: 7,
  email: 'sv@example.test',
  fullName: 'Tên Cũ',
  student: { studentCode: 'SE1', major: 'SE', cohort: null, gitHubUsername: null },
  lecturer: null,
} as UserDetail;

describe('EditAccountForm', () => {
  it('sends every field, blank optional ones as null', () => {
    render(<EditAccountForm user={student} onSaved={vi.fn()} onCancel={vi.fn()} />);
    expect(screen.queryByLabelText('Mã giảng viên')).toBeNull();
    fireEvent.change(screen.getByLabelText('Họ tên'), { target: { value: ' Tên Mới ' } });
    fireEvent.change(screen.getByLabelText('Mã sinh viên'), { target: { value: 'SE2' } });
    fireEvent.change(screen.getByLabelText('Chuyên ngành'), { target: { value: '' } });
    fireEvent.submit(screen.getByRole('form', { name: 'Sửa tài khoản' }));

    expect(mutate).toHaveBeenCalledWith(
      {
        email: 'sv@example.test',
        fullName: 'Tên Mới',
        studentCode: 'SE2',
        major: null,
        cohort: null,
        gitHubUsername: null,
        lecturerCode: null,
        department: null,
      },
      expect.anything(),
    );
  });

  it('warns about the sign-out only when the email really changes', () => {
    render(<EditAccountForm user={student} onSaved={vi.fn()} onCancel={vi.fn()} />);
    const email = screen.getByLabelText('Email');
    fireEvent.change(email, { target: { value: 'SV@example.test' } });
    expect(screen.queryByText(/Đổi email sẽ đăng xuất/)).toBeNull();
    fireEvent.change(email, { target: { value: 'moi@example.test' } });
    expect(screen.getByText(/Đổi email sẽ đăng xuất/)).toBeInTheDocument();
  });
});
