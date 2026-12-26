import { render, screen } from '@testing-library/react';
import { describe, expect, it } from 'vitest';

import { WeeklyCommitChart } from './WeeklyCommitChart';

const points = () => screen.getAllByRole('listitem').map((li) => li.textContent);

describe('WeeklyCommitChart', () => {
  it('mỗi điểm ghi số commit, số thứ tự tuần và ngày đầu cuối; tuần trống hiện số 0', () => {
    render(
      <WeeklyCommitChart
        weeks={[
          { isoWeek: 26, weekStart: '2025-06-23', commitCount: 6 },
          { isoWeek: 28, weekStart: '2025-07-07', commitCount: 12 },
        ]}
      />,
    );
    expect(points()).toEqual([
      '6 commit, Tuần 1, 23–29/6',
      '0 commit, Tuần 2, 30/6–6/7',
      '12 commit, Tuần 3, 7–13/7',
    ]);
    expect(
      screen.getByText(
        'Nhiều nhất là 12 commit ở tuần 3 (7–13/7), bằng 66,7% tổng số 18 commit. Có 1 tuần không có commit nào.',
      ),
    ).toBeInTheDocument();
    expect(screen.getByText('Trung bình6/tuần')).toBeInTheDocument();
    expect(screen.getByText(/Tuần 1 bắt đầu ngày 23\/06\/2025\./)).toBeInTheDocument();
  });

  it('nhiều tuần cùng cao nhất thì kể đủ và nói rõ là mỗi tuần', () => {
    render(
      <WeeklyCommitChart
        weeks={[
          { isoWeek: 23, weekStart: '2025-06-02', commitCount: 5 },
          { isoWeek: 24, weekStart: '2025-06-09', commitCount: 5 },
        ]}
      />,
    );
    expect(
      screen.getByText(
        'Nhiều nhất là 5 commit một tuần (tuần 1, 2), mỗi tuần bằng 50% tổng số 10 commit.',
      ),
    ).toBeInTheDocument();
  });

  it('backend cũ chưa trả ngày thì chỉ ghi số tuần, không làm hỏng cả màn', () => {
    render(<WeeklyCommitChart weeks={[{ isoWeek: 23, commitCount: 25 }]} />);
    expect(points()).toEqual(['25 commit, Tuần 1, ']);
  });
});
