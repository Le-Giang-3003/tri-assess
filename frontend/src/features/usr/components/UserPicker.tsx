import { X } from 'lucide-react';
import { type KeyboardEvent, useEffect, useId, useState } from 'react';

import { Input } from '@/components/ui/input';
import { cn } from '@/lib/utils';

import { useUser, useUsers } from '../api/usr-api';

const SUGGESTIONS = 8;

/** Người đang chọn — chỉ biết id khi mở từ link, nên đọc tên qua `GET /users/{id}`. */
function Chosen({ id, onClear }: { id: number; onClear: () => void }) {
  const user = useUser(id);
  return (
    <div className="border-input pop-in flex h-9 items-center gap-2 rounded-lg border px-2.5 text-sm">
      <span className="min-w-0 flex-1 truncate">
        {user.data ? (
          <>
            <span className="font-medium">{user.data.fullName}</span>{' '}
            <span className="text-muted-foreground">{user.data.email}</span>
          </>
        ) : (
          <span className="text-muted-foreground">Đang tải…</span>
        )}
      </span>
      <button
        type="button"
        onClick={onClear}
        aria-label="Bỏ chọn người thực hiện"
        className="text-muted-foreground hover:text-foreground -mr-1 rounded p-1"
      >
        <X className="size-3.5" aria-hidden="true" />
      </button>
    </div>
  );
}

/**
 * Chọn một tài khoản bằng cách gõ tên, email hoặc mã SV/GV rồi chọn trong gợi ý — thay cho ô nhập id.
 * Gửi lên form qua ô ẩn `name`, nên dùng được trong form không điều khiển.
 */
export function UserPicker({
  id,
  name,
  defaultUserId,
  ...aria
}: {
  id: string;
  name: string;
  defaultUserId?: number;
  'aria-invalid'?: boolean;
  'aria-describedby'?: string;
}) {
  const [userId, setUserId] = useState(defaultUserId);
  const [text, setText] = useState('');
  const [q, setQ] = useState('');
  const [active, setActive] = useState(0);
  // Danh sách gợi ý nổi trên nội dung khác (z-20): rời ô nhập mà nó còn mở thì nó che mất phần form
  // bên dưới và không còn cách nào đóng. Chọn bằng chuột dùng `onMouseDown` + `preventDefault` nên
  // blur không bắn — chọn xong vẫn vào được.
  const [focused, setFocused] = useState(false);
  const listId = useId();

  // Chờ người dùng ngừng gõ rồi mới tìm — mỗi phím một request là thừa.
  useEffect(() => {
    const timer = setTimeout(() => setQ(text.trim()), 250);
    return () => clearTimeout(timer);
  }, [text]);

  const users = useUsers({ q, page: 1, pageSize: SUGGESTIONS, sort: 'fullName' }, !!q && !userId);
  // Chỉ cho chọn kết quả của ĐÚNG chữ đang gõ: trong lúc chờ, danh sách cũ còn trên màn và Enter sẽ
  // chọn nhầm người.
  const fresh = !!q && q === text.trim() && !users.isPlaceholderData;
  const options = fresh ? (users.data?.items ?? []) : [];
  const open = focused && !userId && !!text.trim();

  const choose = (index: number) => {
    const picked = options[index];
    if (!picked) return;
    setUserId(picked.id);
    setText('');
    setQ('');
  };
  const onKeyDown = (e: KeyboardEvent<HTMLInputElement>) => {
    if (!open) return;
    if (e.key === 'ArrowDown' || e.key === 'ArrowUp') {
      e.preventDefault();
      const step = e.key === 'ArrowDown' ? 1 : -1;
      setActive((i) => (i + step + options.length) % Math.max(options.length, 1));
    } else if (e.key === 'Enter') {
      // Enter chọn gợi ý chứ không gửi form khi danh sách đang mở.
      e.preventDefault();
      choose(active);
    } else if (e.key === 'Escape') {
      setText('');
    }
  };

  return (
    <div className="relative">
      <input type="hidden" name={name} value={userId ?? ''} />
      {userId ? (
        <Chosen id={userId} onClear={() => setUserId(undefined)} />
      ) : (
        <Input
          id={id}
          {...aria}
          type="search"
          role="combobox"
          aria-expanded={open}
          aria-controls={listId}
          aria-autocomplete="list"
          aria-activedescendant={open && options[active] ? `${listId}-${active}` : undefined}
          autoComplete="off"
          placeholder="Gõ tên, email hoặc mã…"
          value={text}
          onChange={(e) => {
            setText(e.target.value);
            setActive(0);
          }}
          onKeyDown={onKeyDown}
          onFocus={() => setFocused(true)}
          onBlur={() => setFocused(false)}
          className="h-9"
        />
      )}
      {open && (
        <ul
          id={listId}
          role="listbox"
          className="bg-popover text-popover-foreground border-border animate-in fade-in-0 slide-in-from-top-1 absolute z-20 mt-1 max-h-72 w-full overflow-y-auto rounded-lg border p-1 shadow-md dark:shadow-none"
        >
          {options.length === 0 && (
            <li className="text-muted-foreground px-2 py-1.5 text-sm">
              {fresh && !users.isFetching ? 'Không có ai khớp.' : 'Đang tìm…'}
            </li>
          )}
          {options.map((u, i) => (
            <li
              key={u.id}
              id={`${listId}-${i}`}
              role="option"
              aria-selected={i === active}
              // mousedown để chọn trước khi ô nhập mất focus.
              onMouseDown={(e) => {
                e.preventDefault();
                choose(i);
              }}
              onMouseEnter={() => setActive(i)}
              className={cn(
                'cursor-pointer rounded-md px-2 py-1.5 text-sm',
                i === active && 'bg-accent text-accent-foreground',
              )}
            >
              <span className="block truncate font-medium">{u.fullName}</span>
              <span className="text-muted-foreground block truncate text-xs">
                {u.email}
                {(u.studentCode ?? u.lecturerCode) && ` · ${u.studentCode ?? u.lecturerCode}`}
              </span>
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}
