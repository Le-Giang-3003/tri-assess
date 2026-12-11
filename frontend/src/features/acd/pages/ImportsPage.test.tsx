import { cleanup, fireEvent, render, screen } from '@testing-library/react';
import { afterEach, expect, it, vi } from 'vitest';

import ImportsPage from './ImportsPage';

const auth = vi.hoisted(() => ({ roles: ['ProgramManager'] as string[] }));

vi.mock('@/features/auth/api/auth-api', () => ({
  useMe: () => ({ data: { roles: auth.roles } }),
}));
vi.mock('@/stores/session', () => ({ useSession: () => null }));
vi.mock('../hooks/useSelectedTerm', () => ({
  useSelectedTerm: () => ({
    terms: { data: [{ id: 1, code: 'FA26' }], error: null, refetch: vi.fn() },
    term: { id: 1, code: 'FA26' },
    setTerm: vi.fn(),
  }),
}));
vi.mock('../components/TermPicker', () => ({ TermPicker: () => null }));
vi.mock('../api/acd-api', () => ({
  useImports: () => ({ data: [], error: null, refetch: vi.fn() }),
  useStartImport: () => ({ isPending: false, error: null, mutateAsync: vi.fn() }),
  useImportBatch: () => ({ data: undefined, error: null, refetch: vi.fn() }),
}));

afterEach(() => {
  cleanup();
  auth.roles = ['ProgramManager'];
});

it('shows one uploader and switches the template with the selected import type for PM', () => {
  render(<ImportsPage />);

  expect(screen.getAllByRole('button', { name: 'Bắt đầu import' })).toHaveLength(1);
  expect(screen.getByRole('link', { name: 'Tải file Excel mẫu' })).toHaveAttribute(
    'href',
    '/templates/mau-import-giang-vien.xlsx',
  );

  fireEvent.click(screen.getByRole('button', { name: 'Chọn import Nhóm và sinh viên' }));
  expect(screen.getAllByRole('button', { name: 'Bắt đầu import' })).toHaveLength(1);
  expect(screen.getByRole('link', { name: 'Tải file Excel mẫu' })).toHaveAttribute(
    'href',
    '/templates/mau-import-nhom-sinh-vien.xlsx',
  );
  fireEvent.click(screen.getByText('Xem cấu trúc file'));
  expect(screen.getByText(/projectCode, nameEn/)).toBeInTheDocument();
});

it('offers only lecturer import to Admin', () => {
  auth.roles = ['Admin'];
  render(<ImportsPage />);

  expect(screen.queryByRole('group', { name: 'Loại danh sách' })).not.toBeInTheDocument();
  expect(screen.getAllByRole('button', { name: 'Bắt đầu import' })).toHaveLength(1);
  expect(screen.getByRole('link', { name: 'Tải file Excel mẫu' })).toHaveAttribute(
    'href',
    '/templates/mau-import-giang-vien.xlsx',
  );
});
