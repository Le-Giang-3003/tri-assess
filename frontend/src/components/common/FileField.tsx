import { FileUp, X } from 'lucide-react';
import { type ComponentProps, useEffect, useRef, useState } from 'react';

import { locale } from '@/lib/i18n';
import { cn } from '@/lib/utils';

const formatSize = (bytes: number) =>
  bytes >= 1024 * 1024
    ? `${(bytes / 1024 / 1024).toLocaleString(locale, { maximumFractionDigits: 1 })} MB`
    : `${Math.max(1, Math.round(bytes / 1024)).toLocaleString(locale)} KB`;

/**
 * Ô chọn file thay cho `<input type="file">` gốc (chữ "Choose File / No file chosen" theo ngôn ngữ trình
 * duyệt). Input thật vẫn nằm trong form nên `FormData` và `form.reset()` chạy như cũ; nút và tên file chỉ là
 * phần hiển thị. `hint` (định dạng, dung lượng tối đa) hiện ngay trong ô khi chưa chọn file. Không có kéo-thả
 * nên viền liền, không viền đứt.
 */
export function FileField({
  className,
  hint,
  onChange,
  ...props
}: Omit<ComponentProps<'input'>, 'type' | 'value'> & { hint?: string }) {
  const ref = useRef<HTMLInputElement>(null);
  const [file, setFile] = useState<File | null>(null);

  // form.reset() không bắn change — nghe sự kiện reset để ô hiển thị về "chưa chọn".
  useEffect(() => {
    const form = ref.current?.form;
    const clear = () => setFile(null);
    form?.addEventListener('reset', clear);
    return () => form?.removeEventListener('reset', clear);
  }, []);

  // Đặt value rỗng rồi bắn change gốc để onChange của chỗ dùng nhận `null` như khi người dùng bỏ chọn.
  const remove = () => {
    const input = ref.current;
    if (!input) return;
    input.value = '';
    input.dispatchEvent(new Event('change', { bubbles: true }));
  };

  return (
    <div
      aria-disabled={props.disabled || undefined}
      className={cn(
        'border-input dark:bg-input/30 has-focus-visible:outline-ring flex h-9 min-w-0 items-center gap-2 rounded-lg border px-1 has-focus-visible:outline-2 has-focus-visible:outline-offset-2',
        'has-aria-invalid:border-destructive aria-disabled:opacity-60',
        className,
      )}
    >
      <input
        {...props}
        ref={ref}
        type="file"
        className="peer sr-only"
        onChange={(e) => {
          setFile(e.target.files?.[0] ?? null);
          onChange?.(e);
        }}
      />
      <label
        htmlFor={props.id}
        className="border-border bg-background hover:bg-muted inline-flex h-7 shrink-0 cursor-pointer items-center gap-1.5 rounded-md border px-2.5 text-sm font-medium peer-disabled:pointer-events-none"
      >
        <FileUp className="size-4" aria-hidden="true" />
        {file ? 'Đổi file' : 'Chọn file'}
      </label>
      <span
        className={cn(
          'min-w-0 flex-1 truncate text-sm',
          file ? 'text-foreground' : 'text-muted-foreground',
        )}
      >
        {file ? (
          <>
            {file.name}{' '}
            <span className="figures text-muted-foreground">· {formatSize(file.size)}</span>
          </>
        ) : (
          <>Chưa chọn file{hint && ` · ${hint}`}</>
        )}
      </span>
      {file && !props.disabled && (
        <button
          type="button"
          onClick={remove}
          aria-label="Bỏ file đã chọn"
          className="text-muted-foreground hover:text-foreground hover:bg-muted inline-flex size-7 shrink-0 items-center justify-center rounded-md"
        >
          <X className="size-4" aria-hidden="true" />
        </button>
      )}
    </div>
  );
}
