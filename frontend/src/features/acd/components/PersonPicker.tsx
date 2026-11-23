import { useQuery } from '@tanstack/react-query';
import { useEffect, useId, useState } from 'react';

import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { apiRequest } from '@/lib/api-client';

export interface PersonOption {
  id: number;
  fullName: string;
  email: string;
  code: string;
}

/** Inline search keeps suggestions reachable with Tab/Enter and avoids clipping inside panels. */
export function PersonPicker({
  kind,
  label,
  onPick,
  excludeIds = [],
}: {
  kind: 'Student' | 'Lecturer';
  label: string;
  onPick: (person: PersonOption) => void;
  excludeIds?: number[];
}) {
  const id = useId();
  const [text, setText] = useState('');
  const [q, setQ] = useState('');
  useEffect(() => {
    const timer = setTimeout(() => setQ(text.trim()), 250);
    return () => clearTimeout(timer);
  }, [text]);
  const search = useQuery({
    queryKey: ['acd', 'people-lookup', kind, q],
    queryFn: () =>
      apiRequest<PersonOption[]>({ method: 'GET', url: '/people-lookup', params: { q, kind } }),
    enabled: q.length >= 2,
    staleTime: 30_000,
  });
  const fresh = q === text.trim() && q.length >= 2;
  const options = fresh ? (search.data ?? []).filter((p) => !excludeIds.includes(p.id)) : [];
  return (
    <div className="w-full min-w-0 basis-full space-y-2">
      <label htmlFor={id} className="sr-only">
        {label}
      </label>
      <Input
        id={id}
        type="search"
        value={text}
        autoComplete="off"
        placeholder="Tìm họ tên, email hoặc mã (ít nhất 2 ký tự)"
        onChange={(e) => setText(e.target.value)}
        onKeyDown={(e) => {
          if (e.key === 'Enter') e.preventDefault();
          if (e.key === 'Escape') setText('');
        }}
        aria-describedby={`${id}-status`}
      />
      <p id={`${id}-status`} role="status" className="text-muted-foreground text-xs">
        {text.trim().length < 2
          ? 'Gõ để tìm và chọn người.'
          : !fresh || search.isFetching
            ? 'Đang tìm…'
            : search.error
              ? 'Không tải được danh sách.'
              : options.length
                ? `${options.length} kết quả. Chọn một người bên dưới.`
                : 'Không có người phù hợp.'}
      </p>
      {fresh && search.error && (
        <Button type="button" variant="outline" onClick={() => void search.refetch()}>
          Thử lại
        </Button>
      )}
      {options.length > 0 && (
        <ul
          aria-label={`Kết quả ${label}`}
          className="divide-border border-border divide-y rounded-md border"
        >
          {options.map((p) => (
            <li key={p.id}>
              <button
                type="button"
                className="hover:bg-accent focus-visible:bg-accent w-full rounded px-3 py-2 text-left text-sm wrap-anywhere"
                onClick={() => {
                  onPick(p);
                  setText('');
                  setQ('');
                }}
              >
                <span className="block font-medium">
                  {p.fullName} · {p.code}
                </span>
                <span className="text-muted-foreground block text-xs">{p.email}</span>
              </button>
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}
