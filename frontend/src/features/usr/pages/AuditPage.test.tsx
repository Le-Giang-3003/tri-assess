import { cleanup, render, screen } from '@testing-library/react';
import { MemoryRouter } from 'react-router';
import { afterEach, expect, it, vi } from 'vitest';

import { AuditLedger } from '../components/AuditLedger';
import AuditPage from './AuditPage';

vi.mock('../components/AuditLedger', () => ({ AuditLedger: vi.fn(() => null) }));
vi.mock('../components/UserPicker', () => ({ UserPicker: () => null }));
afterEach(() => {
  cleanup();
  vi.clearAllMocks();
});

it.each([
  'from=invalid&to=2026-11-17',
  'from=2026-02-30&to=2026-03-01',
  'from=2026-11-17&to=2026-11-16',
])('keeps invalid date ranges out of the audit query: %s', (search) => {
  render(
    <MemoryRouter initialEntries={[`/admin/audit?${search}`]}>
      <AuditPage />
    </MemoryRouter>,
  );
  expect(screen.getByText('Chỉnh lại khoảng ngày để xem kết quả.')).toBeInTheDocument();
  expect(AuditLedger).not.toHaveBeenCalled();
});
