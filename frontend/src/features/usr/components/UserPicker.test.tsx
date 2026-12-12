import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';

import { UserPicker } from './UserPicker';

const PEOPLE = [
  {
    id: 46,
    fullName: 'Hoàng Hoàng Vy',
    email: 'vy@fpt.edu.vn',
    studentCode: 'SE182117',
    lecturerCode: null,
  },
  {
    id: 62,
    fullName: 'Hoàng Phương Hà',
    email: 'ha@fpt.edu.vn',
    studentCode: 'SE182133',
    lecturerCode: null,
  },
];

// Thay API bằng tìm "chứa" trên danh sách cố định — thứ cần kiểm là hành vi của ô chọn, không phải mạng.
vi.mock('../api/usr-api', () => ({
  useUsers: ({ q = '' }: { q?: string }, enabled: boolean) => ({
    data: enabled
      ? { items: PEOPLE.filter((p) => p.fullName.toLowerCase().includes(q.toLowerCase())) }
      : undefined,
    isPlaceholderData: false,
    isFetching: false,
  }),
  useUser: (id: number) => ({ data: PEOPLE.find((p) => p.id === id) }),
}));

function renderPicker() {
  const { container } = render(
    <form>
      <UserPicker id="who" name="userId" />
    </form>,
  );
  const hidden = () => container.querySelector<HTMLInputElement>('input[name="userId"]')!.value;
  return { hidden };
}

describe('UserPicker', () => {
  it('gõ tên rồi Enter thì chọn gợi ý đầu và gửi id qua ô ẩn', async () => {
    const user = userEvent.setup();
    const { hidden } = renderPicker();

    await user.type(screen.getByRole('combobox'), 'hoàng');
    await screen.findByRole('option', { name: /Hoàng Hoàng Vy/ });
    await user.keyboard('{Enter}');

    expect(hidden()).toBe('46');
    expect(screen.getByText('Hoàng Hoàng Vy')).toBeInTheDocument();
  });

  it('rời ô nhập thì gập danh sách gợi ý lại, quay lại thì mở ra như cũ', async () => {
    const user = userEvent.setup();
    renderPicker();

    await user.type(screen.getByRole('combobox'), 'hoàng');
    await screen.findByRole('option', { name: /Hoàng Hoàng Vy/ });

    await user.tab();
    expect(screen.queryByRole('listbox')).not.toBeInTheDocument();

    await user.click(screen.getByRole('combobox'));
    expect(await screen.findByRole('listbox')).toBeInTheDocument();
  });
  it('gõ thêm rồi Enter ngay thì không chọn theo kết quả cũ', async () => {
    const user = userEvent.setup();
    const { hidden } = renderPicker();

    await user.type(screen.getByRole('combobox'), 'hoàng');
    await screen.findByRole('option', { name: /Hoàng Hoàng Vy/ });
    await user.type(screen.getByRole('combobox'), ' phương{Enter}');
    expect(hidden()).toBe('');

    await screen.findByRole('option', { name: /Hoàng Phương Hà/ });
    expect(screen.getAllByRole('option')).toHaveLength(1);
    await user.keyboard('{Enter}');
    expect(hidden()).toBe('62');
  });
});
