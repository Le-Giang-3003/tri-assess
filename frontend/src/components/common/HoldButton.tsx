import { type ComponentProps, type KeyboardEvent, useEffect, useRef, useState } from 'react';

import { FillButton } from './FillButton';

const HOLD_MS = 900;
const isPressKey = (e: KeyboardEvent) => e.key === 'Enter' || e.key === ' ';

/**
 * Nút phải GIỮ mới chạy — cho thao tác không lấy lại được. Thả sớm, rê ra ngoài hoặc rời focus là huỷ.
 * Giữ được bằng chuột, chạm, Enter hoặc phím cách. Nhãn phải nói rõ là giữ ("Giữ để khoá").
 */
export function HoldButton({
  onConfirm,
  disabled,
  ...props
}: Omit<ComponentProps<typeof FillButton>, 'fill' | 'fillMs' | 'type' | 'onClick'> & {
  onConfirm: () => void;
}) {
  const [holding, setHolding] = useState(false);
  // Đếm giờ bằng JS, không nghe transitionend: khi người dùng tắt chuyển động, transition chỉ còn
  // 0.01ms và một cú chạm nhẹ sẽ thành xác nhận.
  const timer = useRef<number>();

  const start = () => {
    window.clearTimeout(timer.current);
    setHolding(true);
    timer.current = window.setTimeout(() => {
      setHolding(false);
      onConfirm();
    }, HOLD_MS);
  };
  const cancel = () => {
    window.clearTimeout(timer.current);
    setHolding(false);
  };

  // Bị khoá giữa chừng thì sự kiện thả tay không tới nữa; gỡ khỏi trang cũng phải dừng đồng hồ.
  useEffect(
    () => () => {
      window.clearTimeout(timer.current);
      setHolding(false);
    },
    [disabled],
  );

  return (
    <FillButton
      {...props}
      type="button"
      disabled={disabled}
      fill={holding ? 1 : 0}
      fillMs={holding ? HOLD_MS : 180}
      onPointerDown={(e) => e.button === 0 && start()}
      onPointerUp={cancel}
      onPointerLeave={cancel}
      onPointerCancel={cancel}
      onBlur={cancel}
      onContextMenu={(e) => e.preventDefault()}
      onKeyDown={(e) => {
        if (!isPressKey(e)) return;
        e.preventDefault();
        if (!e.repeat) start();
      }}
      onKeyUp={(e) => {
        if (!isPressKey(e)) return;
        e.preventDefault();
        cancel();
      }}
      // Trình đọc màn hình không giữ nút được: nó bắn thẳng một click không kèm lần nhấn (detail 0).
      onClick={(e) => e.detail === 0 && onConfirm()}
    />
  );
}
