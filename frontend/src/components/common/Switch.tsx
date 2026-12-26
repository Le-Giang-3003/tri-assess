import { LoaderCircle } from 'lucide-react';
import { Switch as SwitchPrimitive } from 'radix-ui';
import type { ReactNode } from 'react';

import { cn } from '@/lib/utils';

/**
 * Công tắc bật/tắt có hiệu lực NGAY, không qua nút Lưu; ô nằm trong form có nút Lưu thì dùng
 * `Checkbox`. Núm bị ép dẹt khi nhấn rồi mới trượt. Với việc gọi API, `checked` là giá trị server trả:
 * trong lúc chờ (`pending`) núm đứng yên và quay vòng, không báo xong trước khi xong.
 */
export function Switch({
  label,
  checked,
  pending,
  onChange,
  className,
}: {
  /** Tên của thứ được bật, không đổi theo trạng thái: "Cho dùng", không phải "Tắt" / "Bật". */
  label: ReactNode;
  checked: boolean;
  pending?: boolean;
  onChange: (checked: boolean) => void;
  className?: string;
}) {
  return (
    <label
      className={cn(
        'group/switch inline-flex min-h-9 cursor-pointer items-center gap-2 text-sm has-disabled:cursor-wait',
        className,
      )}
    >
      <SwitchPrimitive.Root
        checked={checked}
        disabled={pending}
        onCheckedChange={onChange}
        className="border-input data-[state=checked]:border-primary data-[state=checked]:bg-primary inline-flex h-6 w-10 shrink-0 items-center rounded-full border px-0.5 transition-colors duration-180"
      >
        {/* Viền trong suốt để núm vẫn hiện khi hệ điều hành ép màu (forced colors). */}
        <SwitchPrimitive.Thumb className="bg-input text-background data-[state=checked]:bg-primary-foreground data-[state=checked]:text-primary flex size-4 items-center justify-center rounded-full border border-transparent transition-[translate,scale,background-color] duration-240 ease-(--ease) group-active/switch:scale-x-120 group-active/switch:scale-y-90 data-[state=checked]:translate-x-[1.125rem]">
          {pending && <LoaderCircle className="size-3 animate-spin" aria-hidden="true" />}
        </SwitchPrimitive.Thumb>
      </SwitchPrimitive.Root>
      <span>{label}</span>
    </label>
  );
}
