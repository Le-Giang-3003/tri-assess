import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { fireEvent, render, screen } from '@testing-library/react';
import { createMemoryRouter, RouterProvider } from 'react-router';
import { afterEach, describe, expect, it } from 'vitest';

import { routes } from '@/app/router';
import { useSession } from '@/stores/session';
import type { AccountRole, AuthSession, Me } from '@/types/auth';

import { describeAvailability } from '../availability-summary';
import type { LecturerAvailability, TeamAvailability } from '../types';

function session(roles: AccountRole[]): AuthSession {
  return {
    accessToken: 'a',
    tokenType: 'Bearer',
    expiresIn: 900,
    accessTokenExpiresAt: new Date(Date.now() + 15 * 60_000).toISOString(),
    refreshToken: 'r',
    refreshTokenExpiresAt: new Date(Date.now() + 86_400_000).toISOString(),
    user: { id: 7, email: 'sv@fpt.edu.vn', fullName: 'Sinh viên', roles, isFirstSignIn: false },
    privacyNotice: {
      currentVersion: 1,
      acknowledgedVersion: 1,
      acknowledgementRequired: false,
      researchConsent: false,
      upcoming: null,
    },
  };
}

const term = { id: 1, status: 'Active' };
const round = { id: 5, termId: 1, sequence: 1, name: 'Hội đồng 1.1', status: 'SlotRegistration' };

const slot = (id: number, n: number, on: boolean) => ({
  id,
  timeSlotId: id,
  slotNumber: n,
  startAt: `2026-11-10T0${n}:00:00Z`,
  endAt: `2026-11-10T0${n}:45:00Z`,
  isAvailable: on,
});

const lecturerAvailability: LecturerAvailability = {
  roundId: 5,
  roundName: 'Hội đồng 1.1',
  roundStatus: 'SlotRegistration',
  deadline: '2026-11-08T17:00:00Z',
  isOpen: true,
  selectedCount: 0,
  slots: [slot(1, 1, false), slot(2, 2, false)],
};

const teamAvailability: TeamAvailability = {
  ...lecturerAvailability,
  teamId: 9,
  projectCode: 'FA26SE121',
  requiredSlotCount: 2,
  registeredByStudentId: null,
  registeredAt: null,
};

const me = (isLeader: boolean): Me =>
  ({
    user: { id: 7, email: 'sv@fpt.edu.vn', fullName: 'Sinh viên' },
    roles: ['Student'],
    assignments: {
      teams: [{ teamId: 9, projectCode: 'FA26SE121', termId: 1, isLeader }],
      supervisedTeams: [],
      councilMemberships: [],
    },
  }) as unknown as Me;

function renderAt(path: string, role: AccountRole, seed: (c: QueryClient) => void) {
  useSession.setState({ session: session([role]) });
  const client = new QueryClient({
    defaultOptions: { queries: { retry: false, enabled: false, staleTime: Infinity } },
  });
  seed(client);
  render(
    <QueryClientProvider client={client}>
      <RouterProvider router={createMemoryRouter(routes, { initialEntries: [path] })} />
    </QueryClientProvider>,
  );
}

afterEach(() => useSession.setState({ session: null, endedReason: null }));

describe('SCR-30 · lịch rảnh giảng viên', () => {
  it('kỳ chưa có mốc nào: nói rõ thay vì quay Skeleton mãi', () => {
    renderAt('/me/availability', 'Lecturer', (c) => {
      c.setQueryData(['acd', 'terms'], [term]);
      c.setQueryData(['acd', 'rounds', 1], []);
    });
    expect(screen.getByText(/chưa có mốc nào/)).toBeInTheDocument();
    expect(document.querySelector('[aria-busy="true"]')).toBeNull();
  });

  it('không giới hạn số slot: Lưu chỉ bật sau khi người dùng đổi lựa chọn', () => {
    renderAt('/me/availability', 'Lecturer', (c) => {
      c.setQueryData(['acd', 'terms'], [term]);
      c.setQueryData(['acd', 'rounds', 1], [round]);
      c.setQueryData(['sch', 'my-availability', 5], lecturerAvailability);
    });
    const save = screen.getByRole('button', { name: 'Lưu lịch rảnh' });
    expect(save).toBeDisabled();
    fireEvent.click(screen.getAllByRole('button', { name: /^Slot 1/ })[0]!);
    expect(save).toBeEnabled();
  });

  it('ngày ngoài khoảng đăng ký vẫn đủ ô nhưng không bấm được', () => {
    renderAt('/me/availability', 'Lecturer', (c) => {
      c.setQueryData(['acd', 'terms'], [term]);
      c.setQueryData(['acd', 'rounds', 1], [round]);
      c.setQueryData(['sch', 'my-availability', 5], lecturerAvailability);
    });
    // Hai slot cùng nằm ở thứ Ba 10/11: 2 hàng × 7 ngày = 14 ô, 12 ô ngoài khoảng.
    expect(screen.getAllByText('Ngoài khoảng đăng ký')).toHaveLength(12);
    expect(screen.getAllByRole('button', { name: /^Slot \d,/ })).toHaveLength(2);
    expect(screen.getByRole('button', { name: /cả ngày.*09\/11/ })).toBeDisabled();
    expect(screen.getByRole('button', { name: /cả ngày.*10\/11/ })).toBeEnabled();
  });

  it('mốc trải nhiều tuần: lưới lật theo tuần chứ không cuộn hết ngày ra một hàng', () => {
    const acrossWeeks: LecturerAvailability = {
      ...lecturerAvailability,
      slots: [
        { ...slot(1, 1, false), startAt: '2026-11-10T01:00:00Z', endAt: '2026-11-10T03:15:00Z' },
        { ...slot(2, 1, false), startAt: '2026-11-17T01:00:00Z', endAt: '2026-11-17T03:15:00Z' },
      ],
    };
    renderAt('/me/availability', 'Lecturer', (c) => {
      c.setQueryData(['acd', 'terms'], [term]);
      c.setQueryData(['acd', 'rounds', 1], [round]);
      c.setQueryData(['sch', 'my-availability', 5], acrossWeeks);
    });
    const cells = () => screen.getAllByRole('button', { name: /^Slot 1,/ });
    expect(screen.getByText('Tuần 1')).toBeInTheDocument();
    expect(cells()).toHaveLength(1);
    expect(cells()[0]).toHaveAccessibleName(/10\/11/);

    fireEvent.click(screen.getByRole('button', { name: 'Sau' }));
    expect(screen.getByText('Tuần 2')).toBeInTheDocument();
    expect(cells()).toHaveLength(1);
    expect(cells()[0]).toHaveAccessibleName(/17\/11/);
  });
});

describe('SCR-52 · lịch rảnh nhóm', () => {
  const seed = (leader: boolean) => (c: QueryClient) => {
    c.setQueryData(['auth', 'me'], me(leader));
    c.setQueryData(['acd', 'terms'], [term]);
    c.setQueryData(['acd', 'rounds', 1], [round]);
    c.setQueryData(['sch', 'team-availability', 5, 9], teamAvailability);
  };

  it('leader: chỉ lưu được khi khai ĐÚNG requiredSlotCount, ít hay nhiều đều bị chặn (FR-SCH-04)', () => {
    renderAt('/team/availability', 'Student', seed(true));
    const save = screen.getByRole('button', { name: 'Lưu lịch rảnh nhóm' });
    const [a, b] = screen.getAllByRole('button', { name: /^Slot / });
    fireEvent.click(a!);
    expect(save).toBeDisabled(); // 1/2
    fireEvent.click(b!);
    expect(save).toBeEnabled(); // 2/2
  });

  it('thành viên không phải leader: không có nút ghi (lớp 2 của NFR-05)', () => {
    renderAt('/team/availability', 'Student', seed(false));
    expect(screen.queryByRole('button', { name: 'Lưu lịch rảnh nhóm' })).not.toBeInTheDocument();
  });
});

describe('Phân quyền màn SCH (lớp 1 của NFR-05)', () => {
  const denied = /Không có quyền mở màn này/;
  const seed = (c: QueryClient) => {
    c.setQueryData(['acd', 'terms'], [term]);
    c.setQueryData(['acd', 'rounds', 1], [round]);
  };

  it.each([
    ['/pm/rooms', 'Student'],
    ['/pm/rooms', 'Lecturer'],
    ['/pm/schedule', 'Lecturer'],
    ['/pm/schedule/5/board', 'Student'],
    ['/admin/catalogs', 'ProgramManager'],
    ['/cnc/sessions', 'Student'],
  ] as [string, AccountRole][])('%s chặn role %s', (path, role) => {
    renderAt(path, role, seed);
    expect(screen.getByText(denied)).toBeInTheDocument();
  });

  it.each([
    ['/pm/rooms', 'ProgramManager', 'Phòng hội đồng'],
    ['/pm/schedule/5', 'ProgramManager', 'Xếp lịch'],
    ['/pm/schedule/5/board', 'ProgramManager', 'Xếp lịch'],
    ['/admin/catalogs', 'Admin', 'Tag tài liệu & khuôn slot'],
    ['/cnc/sessions', 'Lecturer', 'Lịch của tôi'],
  ] as [string, AccountRole, string][])('%s mở được với %s', (path, role, title) => {
    renderAt(path, role, seed);
    expect(screen.queryByText(denied)).not.toBeInTheDocument();
    expect(screen.getByRole('heading', { name: title })).toBeInTheDocument();
  });
});

describe('SCR-25 · một màn xếp lịch', () => {
  const team = (id: number, status: string) => ({ id, projectCode: `FA26SE10${id}`, status });

  it('nhóm chưa có lượt nằm ở cột "Chưa xếp", nhóm tạm dừng thì không; chỉ rõ việc tiếp theo', () => {
    renderAt('/pm/schedule/5', 'ProgramManager', (c) => {
      c.setQueryData(['acd', 'terms'], [term]);
      c.setQueryData(['acd', 'rounds', 1], [{ ...round, status: 'Scheduling' }]);
      c.setQueryData(['sch', 'time-slots', 5], []);
      c.setQueryData(['sch', 'councils', 5], []);
      c.setQueryData(['acd', 'teams', 1, { page: 1, pageSize: 100 }], {
        items: [team(1, 'Active'), team(2, 'Suspended')],
      });
    });
    expect(screen.getByRole('complementary', { name: 'Nhóm chưa xếp' })).toHaveTextContent(
      'FA26SE101',
    );
    expect(screen.queryByText('FA26SE102')).not.toBeInTheDocument();
    expect(screen.getByText('Chọn ngày review và sinh slot')).toBeInTheDocument();
  });
});

describe('SCR-31 · lọc "Lịch của tôi"', () => {
  const item = (id: number, role: string, status: string) => ({
    reviewSessionId: id,
    role,
    status,
    roundName: `Mốc ${id}`,
    projectCode: 'FA26SE101',
    councilCode: 'C1',
    councilMembers: [],
    roomCode: 'AL-201',
    building: null,
    meetingUrl: null,
    startAt: `2026-11-1${id}T01:00:00Z`,
    endAt: `2026-11-1${id}T02:00:00Z`,
  });

  it('bấm một ô số thì chỉ còn buổi thuộc mục đó', () => {
    renderAt('/me/schedule', 'Student', (c) => {
      c.setQueryData(
        ['sch', 'my-schedule', { includeCancelled: false }],
        [item(1, 'Chair', 'Completed'), item(2, 'Reviewer', 'Scheduled')],
      );
    });
    // Mặc định chỉ buổi còn phải tham gia — buổi đã hoàn thành không lẫn vào danh sách.
    expect(screen.queryByText('Mốc 1')).not.toBeInTheDocument();
    expect(screen.getAllByText('Mốc 2').length).toBeGreaterThan(0);
    fireEvent.click(screen.getByRole('button', { name: /đã hoàn thành/ }));
    expect(screen.getAllByText('Mốc 1').length).toBeGreaterThan(0);
    expect(screen.queryByText('Mốc 2')).not.toBeInTheDocument();
    fireEvent.click(screen.getByRole('button', { name: /tất cả buổi/ }));
    expect(screen.getAllByText('Mốc 1').length).toBeGreaterThan(0);
    expect(screen.getAllByText('Mốc 2').length).toBeGreaterThan(0);
  });

  it('hết buổi sắp tới thì rơi về tất cả, không để trang trống', () => {
    renderAt('/me/schedule', 'Student', (c) => {
      c.setQueryData(
        ['sch', 'my-schedule', { includeCancelled: false }],
        [item(1, 'Chair', 'Completed')],
      );
    });
    expect(screen.getAllByText('Mốc 1').length).toBeGreaterThan(0);
  });
});

describe('describeAvailability', () => {
  const slots = [slot(1, 1, false), slot(2, 2, false), slot(3, 7, false)];

  it('gọi đúng tên: cả ngày, nửa ngày, hoặc đếm slot', () => {
    // slot(n) bắt đầu 0n:00Z — tức 08:00, 09:00 (sáng) và 14:00 (chiều) giờ Việt Nam.
    expect(describeAvailability(slots, new Set())).toEqual([]);
    expect(describeAvailability(slots, new Set([1, 2, 3]))).toEqual(['cả ngày Thứ 3 (10/11)']);
    expect(describeAvailability(slots, new Set([1, 2]))).toEqual(['buổi sáng Thứ 3 (10/11)']);
    expect(describeAvailability(slots, new Set([3]))).toEqual(['buổi chiều Thứ 3 (10/11)']);
    expect(describeAvailability(slots, new Set([1, 3]))).toEqual(['2 slot Thứ 3 (10/11)']);
  });
});
