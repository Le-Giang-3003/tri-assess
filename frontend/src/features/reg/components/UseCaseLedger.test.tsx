import { fireEvent, render, screen } from '@testing-library/react';
import { beforeEach, expect, it, vi } from 'vitest';

import { UseCaseLedger } from './UseCaseLedger';

const { patch, matrix } = vi.hoisted(() => ({
  patch: vi.fn(() => Promise.resolve()),
  matrix: { current: {} },
}));

const useCase = {
  id: 5,
  code: 'UC-01',
  name: 'Nộp minh chứng',
  // Dòng của phiên bản phiếu CŨ; bản mới có cùng mã nhưng id 21.
  featureId: 11,
  featureCode: 'FR-01',
  registeredInReport3: true,
  transactionCount: 4,
  teamStatus: 'InProgress',
  changeNote: null,
  supervisorConfirmedAt: null,
  demoResult: 'NotDemoed',
  aiCodeEvidence: 'Unknown',
  workflowCount: 1,
};

vi.mock('../api/reg-api', () => ({
  useUseCases: () => ({ data: [useCase], isSuccess: true }),
  useConfirmUseCases: () => ({}),
  useCreateUseCase: () => ({}),
  usePatchUseCase: () => ({ mutateAsync: patch }),
  useTraceability: () => matrix.current,
}));

const loaded = {
  isSuccess: true,
  data: { features: [{ featureId: 21, code: 'FR-01', title: 'Sinh viên nộp minh chứng' }] },
};

function ledger() {
  return <UseCaseLedger teamId={1} canWrite canConfirm={false} />;
}

beforeEach(() => patch.mockClear());

it('giữ tính năng theo mã khi phiếu đã có phiên bản mới, kể cả khi danh sách tải sau', () => {
  matrix.current = { isSuccess: false };
  const view = render(ledger());
  fireEvent.click(screen.getByRole('button', { name: /Sửa/ }));

  matrix.current = loaded;
  view.rerender(ledger());

  expect(screen.getByLabelText(/Tính năng của phiếu/)).toHaveValue('21');
  fireEvent.click(screen.getByRole('button', { name: 'Lưu use case' }));
  expect(patch).toHaveBeenCalledWith(
    expect.objectContaining({ id: 5, featureId: 21, clearFeature: undefined }),
  );
});

it('lưu khi danh sách tính năng chưa tải thì không gỡ liên kết', () => {
  matrix.current = { isSuccess: false };
  render(ledger());
  fireEvent.click(screen.getByRole('button', { name: /Sửa/ }));
  fireEvent.click(screen.getByRole('button', { name: 'Lưu use case' }));
  expect(patch).toHaveBeenCalledWith(expect.objectContaining({ clearFeature: undefined }));
});
