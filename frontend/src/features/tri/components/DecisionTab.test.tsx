import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { MemoryRouter } from 'react-router';
import { beforeEach, describe, expect, it, vi } from 'vitest';

import { apiRequest } from '@/lib/api-client';

import type { Decision, DecisionStudentOutcome, OutcomeMode } from '../types';
import { DecisionTab } from './DecisionTab';

vi.mock('@/lib/api-client', async (orig) => ({
  ...(await orig<Record<string, unknown>>()),
  apiRequest: vi.fn(),
}));

const student = (
  studentId: number,
  fullName: string,
  extra: Partial<DecisionStudentOutcome> = {},
) =>
  ({
    studentId,
    fullName,
    studentCode: null,
    suggestedOutcome: 'Pass',
    finalOutcome: null,
    effectiveOutcome: null,
    outcomeNote: null,
    reasonClaimCodes: [],
    totalScore: null,
    scoreFormulaVersion: null,
    ...extra,
  }) satisfies DecisionStudentOutcome;

const decision = (extra: Partial<Decision> = {}) =>
  ({
    id: 7,
    status: 'Draft',
    minutes: null,
    suggestedOutcome: 'Pass',
    suggestedOutcomeClaimCodes: [],
    finalOutcome: null,
    outcomeNote: null,
    revisionDueAt: null,
    publishedAt: null,
    rowVersion: 1,
    studentOutcomes: [
      student(1, 'An'),
      student(2, 'Bình', { suggestedOutcome: 'Redo', reasonClaimCodes: ['TC2'] }),
    ],
    approvals: [],
    actionItems: [],
    councilMemberCount: 3,
    ...extra,
  }) as unknown as Decision;

function show(d: Decision, outcomeMode: OutcomeMode = 'ClaimCeiling') {
  vi.mocked(apiRequest).mockImplementation((config) => {
    const url = (config as { url?: string } | undefined)?.url ?? '';
    if (url.endsWith('/decision') || url === '/decisions/7') return Promise.resolve(d);
    if (url.endsWith('/claim-results')) return Promise.resolve([]);
    if (url.endsWith('/triangulation-matrix')) return Promise.resolve({ rows: [] });
    return Promise.resolve({ unsettledMandatoryClaimCodes: [], user: { id: 1 } });
  });
  render(
    <QueryClientProvider
      client={new QueryClient({ defaultOptions: { queries: { retry: false } } })}
    >
      <MemoryRouter>
        <DecisionTab sessionId={3} outcomeMode={outcomeMode} />
      </MemoryRouter>
    </QueryClientProvider>,
  );
}

const saved = () =>
  vi
    .mocked(apiRequest)
    .mock.calls.map(([c]) => c as { method: string; url: string; data?: object })
    .find((c) => c.method === 'PATCH')?.data;

const pick = (label: string, value: string) =>
  fireEvent.change(screen.getByLabelText(label), { target: { value } });

describe('DecisionTab', () => {
  beforeEach(() => vi.mocked(apiRequest).mockReset());

  it('sends an outcome for every student and keeps each one at or below its own ceiling', async () => {
    show(decision());
    fireEvent.change(await screen.findByLabelText('Kết luận'), {
      target: { value: 'RetakeDefense2' },
    });
    fireEvent.change(screen.getByLabelText('Lý do chọn xấu hơn gợi ý'), {
      target: { value: 'Demo thiếu luồng chính' },
    });
    fireEvent.click(screen.getByRole('button', { name: 'Lưu nháp' }));
    await waitFor(() => expect(saved()).toBeDefined());
    expect(saved()).toEqual({
      finalOutcome: 'RetakeDefense2',
      outcomeNote: 'Demo thiếu luồng chính',
      revisionDueAt: null,
      studentOutcomes: [
        // Theo nhóm nên dùng lại lý do của nhóm; người kia đã ở đúng gợi ý của mình nên không cần.
        { studentId: 1, finalOutcome: 'RetakeDefense2', outcomeNote: 'Demo thiếu luồng chính' },
        { studentId: 2, finalOutcome: 'Redo', outcomeNote: null },
      ],
    });
  });

  it('keeps a student outcome the council picked by hand when the team outcome changes', async () => {
    show(decision());
    fireEvent.change(await screen.findByLabelText('Kết luận'), { target: { value: 'Pass' } });
    pick('Kết luận của An', 'Redo');
    pick('Kết luận', 'RetakeDefense2');
    expect(screen.getByLabelText('Kết luận của An')).toHaveValue('Redo');
    // Tốt hơn kết luận của nhóm thì không có trong danh sách chọn (BR-35).
    expect(
      [...screen.getByLabelText<HTMLSelectElement>('Kết luận của An').options].map((o) => o.value),
    ).toEqual(['', 'RetakeDefense2', 'Redo']);
  });

  it('asks for the revision deadline and sends it as UTC', async () => {
    show(decision({ suggestedOutcome: 'PassWithRevisions' }));
    fireEvent.change(await screen.findByLabelText('Kết luận'), {
      target: { value: 'PassWithRevisions' },
    });
    expect(screen.getByText(/Thêm ít nhất một mục bắt buộc/)).toBeInTheDocument();
    pick('Hạn sửa (giờ Việt Nam)', '2027-01-10T17:00');
    fireEvent.click(screen.getByRole('button', { name: 'Lưu nháp' }));
    await waitFor(() => expect(saved()).toBeDefined());
    expect(saved()).toMatchObject({ revisionDueAt: '2027-01-10T10:00:00.000Z' });
  });

  it('does not pick student outcomes at a score-matrix milestone (FR-TRI-13)', async () => {
    show(decision(), 'ScoreMatrix');
    fireEvent.click(await screen.findByRole('button', { name: 'Lưu nháp' }));
    await waitFor(() => expect(saved()).toBeDefined());
    expect(screen.queryByLabelText('Kết luận của An')).not.toBeInTheDocument();
    expect(saved()).not.toHaveProperty('studentOutcomes');
  });
});
