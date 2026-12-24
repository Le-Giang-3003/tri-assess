import { render, screen } from '@testing-library/react';
import { describe, expect, it } from 'vitest';

import { WeeklyCommitBars } from './WeeklyCommitBars';

const columns = () => screen.getAllByRole('listitem').map((li) => li.textContent);

describe('WeeklyCommitBars', () => {
  it('mỗi cột ghi số commit và ngày thứ Hai đầu tuần, dòng mô tả ghi đủ năm', () => {
    render(
      <WeeklyCommitBars
        title="Số commit theo tuần"
        weeks={[
          { isoWeek: 53, weekStart: '2026-12-28', commitCount: 74 },
          { isoWeek: 1, weekStart: '2027-01-04', commitCount: 6 },
        ]}
      />,
    );
    expect(columns()).toEqual(['74 commit, 28/12', '6 commit, 04/01']);
    expect(
      screen.getByText(/^80 commit .* từ 28\/12\/2026 đến 10\/01\/2027\./),
    ).toBeInTheDocument();
  });

  it('backend cũ chưa trả ngày thì ghi số tuần, không làm hỏng cả màn', () => {
    render(
      <WeeklyCommitBars title="Số commit theo tuần" weeks={[{ isoWeek: 23, commitCount: 25 }]} />,
    );
    expect(columns()).toEqual(['25 commit, Tuần 23']);
  });
});
