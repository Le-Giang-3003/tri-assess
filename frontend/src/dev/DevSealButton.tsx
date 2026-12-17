import { Lock, LockOpen } from 'lucide-react';
import { useState } from 'react';

import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Button } from '@/components/ui/button';
import { apiRequest } from '@/lib/api-client';

/**
 * ⚠ DEV-ONLY — KHÔNG thuộc đặc tả. Đóng / mở hạn niêm phong của một bộ minh chứng ngay trên màn
 * hình, để demo không phải chờ job 5 phút (FR-EVD-05). Gỡ cùng bộ công cụ backend:
 * `docs/dev-only-crud-endpoints.md`.
 *
 * Chỉ tồn tại trong bản build DEV: `import.meta.env.DEV` là hằng số lúc build nên bundle
 * production không mang theo một dòng nào của nó. Backend còn một cửa thứ hai —
 * `DevTools:Enabled` tắt thì endpoint trả 404 — nên nút hiện mà không bật công cụ sẽ báo lỗi
 * chứ không im lặng làm gì.
 */
export function DevSealButton(props: { submissionId: number; isSealed: boolean }) {
  if (!import.meta.env.DEV) return null;
  return <DevSealControls {...props} />;
}

function DevSealControls({ submissionId, isSealed }: { submissionId: number; isSealed: boolean }) {
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<unknown>(null);

  // Nạp lại cả trang thay vì invalidate từng query key: niêm phong đổi hồ sơ minh chứng, panel AI
  // và Analytics cùng lúc, và nhờ vậy component này không cần QueryClient của chỗ gọi.
  async function move(minutes: number) {
    setBusy(true);
    setError(null);
    try {
      await apiRequest<unknown>({
        method: 'POST',
        url: `/dev/submissions/${submissionId}/lock-at`,
        params: { minutes },
      });
      window.location.reload();
    } catch (caught) {
      setError(caught);
      setBusy(false);
    }
  }

  return (
    <div className="border-destructive/30 space-y-2 rounded-lg border border-dashed p-3">
      <div className="flex flex-wrap items-center gap-2">
        <span className="text-muted-foreground text-xs font-semibold tracking-wide uppercase">
          ⚠ Dev — hạn niêm phong
        </span>
        <Button
          variant="destructive"
          size="sm"
          disabled={busy || isSealed}
          onClick={() => void move(-1)}
        >
          <Lock aria-hidden="true" />
          Niêm phong ngay
        </Button>
        <Button variant="outline" size="sm" disabled={busy} onClick={() => void move(120)}>
          <LockOpen aria-hidden="true" />
          Mở lại 2 giờ
        </Button>
      </div>
      {error != null && <ProblemNotice error={error} />}
    </div>
  );
}
