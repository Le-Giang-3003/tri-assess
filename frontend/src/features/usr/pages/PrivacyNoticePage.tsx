import { LoaderCircle, LogOut } from 'lucide-react';
import { useState } from 'react';
import { Navigate } from 'react-router';

import { BrandLogo } from '@/components/common/BrandLogo';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { SheetFrame } from '@/components/common/SheetFrame';
import { Button } from '@/components/ui/button';
import { ROUTES } from '@/constants/routes';
import { formatDate } from '@/lib/format';
import { useSession } from '@/stores/session';

import { useAcknowledgePrivacyNotice, useCurrentPrivacyNotice } from '../api/usr-api';
import { NoticeMarkdown } from '../components/NoticeMarkdown';

/**
 * SCR-02 · Màn chặn thông báo xử lý dữ liệu — FR-USR-05, BR-38.
 * Bản tối giản: đọc và xác nhận phiên bản hiện hành, kèm lựa chọn đồng ý nghiên cứu (không bắt buộc).
 * `onSignOut` do router truyền vào — module USR không gọi thẳng module AUTH.
 */
export default function PrivacyNoticePage({ onSignOut }: { onSignOut: () => void }) {
  const notice = useCurrentPrivacyNotice();
  const acknowledge = useAcknowledgePrivacyNotice();
  const required = useSession((s) => s.session?.privacyNotice.acknowledgementRequired);
  const [consent, setConsent] = useState<boolean | null>(null);

  if (required === false) return <Navigate to={ROUTES.home} replace />;

  const data = notice.data;
  const researchConsent = consent ?? data?.researchConsent ?? false;

  return (
    <SheetFrame className="min-h-svh" innerClassName="mx-auto flex max-w-3xl flex-col">
      <div className="border-rule flex items-center justify-between gap-4 border-b px-5 py-4 sm:px-8">
        <BrandLogo className="h-7" />
        <button
          type="button"
          onClick={onSignOut}
          className="border-rule hover:bg-accent inline-flex h-9 items-center gap-2 border px-3 text-sm"
        >
          <LogOut className="size-4" aria-hidden="true" />
          Đăng xuất
        </button>
      </div>

      <div className="flex-1 px-5 py-8 sm:px-8">
        <h1 className="text-2xl font-semibold tracking-tight">Thông báo xử lý dữ liệu</h1>
        {data && (
          <p className="figures text-muted-foreground mt-1 text-sm">
            Phiên bản {data.version} · hiệu lực từ {formatDate(data.effectiveAt)}
          </p>
        )}
        <p className="text-muted-foreground mt-4 max-w-[65ch] text-sm">
          Bạn cần đọc và xác nhận thông báo này trước khi dùng TriAssess. Mỗi khi thông báo có phiên
          bản mới, bạn sẽ được hỏi lại.
        </p>

        <div className="border-rule mt-6 max-w-[70ch] border-t pt-6">
          {notice.error && <ProblemNotice error={notice.error} />}
          {!data && !notice.error && (
            <div className="space-y-3" aria-busy="true">
              {Array.from({ length: 6 }, (_, i) => (
                <span
                  key={i}
                  className="bg-muted block h-3 animate-pulse"
                  style={{ width: `${90 - i * 8}%` }}
                />
              ))}
            </div>
          )}
          {data && <NoticeMarkdown source={data.contentMarkdown} />}
        </div>
      </div>

      {data && (
        <div className="border-rule space-y-4 border-t px-5 py-5 sm:px-8">
          <label className="flex max-w-[65ch] cursor-pointer gap-3 text-sm">
            <input
              type="checkbox"
              checked={researchConsent}
              onChange={(e) => setConsent(e.target.checked)}
              className="accent-foreground mt-0.5 size-4 shrink-0"
            />
            <span>
              <span className="font-medium">
                Tôi đồng ý cho dữ liệu của mình được dùng trong nghiên cứu
              </span>{' '}
              <span className="text-muted-foreground">
                (không bắt buộc — không đồng ý vẫn dùng nền tảng bình thường, đổi ý được ở trang tài
                khoản).
              </span>
            </span>
          </label>
          {acknowledge.error && (
            <ProblemNotice
              error={acknowledge.error}
              messages={{
                NOTICE_VERSION_MISMATCH:
                  'Thông báo vừa có phiên bản mới. Trang đã tải lại — hãy đọc và xác nhận lại.',
              }}
            />
          )}
          <Button
            className="h-10 rounded-none px-5 font-medium"
            disabled={acknowledge.isPending}
            onClick={() =>
              acknowledge.mutate(
                { version: data.version, researchConsent },
                { onError: () => void notice.refetch() },
              )
            }
          >
            {acknowledge.isPending && <LoaderCircle className="animate-spin" aria-hidden="true" />}
            Tôi đã đọc và xác nhận phiên bản {data.version}
          </Button>
        </div>
      )}
    </SheetFrame>
  );
}
