import { LoaderCircle, LogOut } from 'lucide-react';
import { useState } from 'react';
import { Navigate, useNavigate } from 'react-router';

import { BrandLogo } from '@/components/common/BrandLogo';
import { ProblemNotice, RetryButton } from '@/components/common/ProblemNotice';
import { Button } from '@/components/ui/button';
import { ROUTES } from '@/constants/routes';
import { formatDate } from '@/lib/format';
import { useSession } from '@/stores/session';

import { useAcknowledgePrivacyNotice, useCurrentPrivacyNotice } from '../api/usr-api';
import { NoticeMarkdown } from '../components/NoticeMarkdown';

/**
 * SCR-02 · Màn chặn thông báo xử lý dữ liệu — FR-USR-05, BR-38.
 * Nội dung pháp lý chỉ lấy từ server, đọc ở cột rộng một mạch (không cuộn lồng). Hai ô đồng ý và nút
 * xác nhận chỉ hiện SAU khi nội dung đã tải: nội dung tải muộn không thể đẩy ô đồng ý nghiên cứu vào chỗ
 * người dùng định bấm, và không bao giờ xác nhận một phiên bản người dùng chưa thấy.
 * `onSignOut` do router truyền vào — module USR không gọi thẳng module AUTH.
 */
export default function PrivacyNoticePage({ onSignOut }: { onSignOut: () => void }) {
  const navigate = useNavigate();
  const notice = useCurrentPrivacyNotice();
  const acknowledge = useAcknowledgePrivacyNotice();
  const required = useSession((s) => s.session?.privacyNotice.acknowledgementRequired);

  const [agreedVersion, setAgreedVersion] = useState<number | null>(null);
  const [consent, setConsent] = useState<boolean | null>(null);

  if (required === false) return <Navigate to={ROUTES.home} replace />;

  const data = notice.data;
  const policyAgreed = data !== undefined && agreedVersion === data.version;
  const researchConsent = consent ?? data?.researchConsent ?? false;

  return (
    <div className="bg-canvas min-h-svh px-4 py-6 sm:px-8 sm:py-10">
      <div className="mx-auto max-w-3xl">
        <div className="flex items-center justify-between gap-4">
          <BrandLogo className="h-7" />
          <Button variant="outline" onClick={onSignOut}>
            <LogOut aria-hidden="true" />
            Đăng xuất
          </Button>
        </div>

        <main className="section mt-6 sm:p-8">
          <header>
            <h1 className="text-2xl font-semibold tracking-tight sm:text-3xl">
              Thông báo xử lý dữ liệu
            </h1>
            {data && (
              <p className="aside figures">
                Phiên bản {data.version} · hiệu lực từ {formatDate(data.effectiveAt)}
              </p>
            )}
          </header>
          <p className="text-muted-foreground mt-3 max-w-[65ch]">
            Bạn cần đọc và xác nhận thông báo này trước khi dùng TriAssess. Khi thông báo có phiên
            bản mới, bạn sẽ được hỏi lại.
          </p>

          <div className="border-border mt-6 border-t pt-6">
            {notice.error ? (
              <ProblemNotice
                error={notice.error}
                // Câu mặc định của backend chỉ dẫn đường POST và mã FR — vô nghĩa với người đang
                // bị chặn ở cửa này, và họ cũng không phải người sửa được.
                messages={{
                  PRIVACY_NOTICE_NOT_CONFIGURED:
                    'Hệ thống chưa có thông báo xử lý dữ liệu nào đang hiệu lực. Admin cần đăng một phiên bản trước khi bạn xác nhận được.',
                }}
                action={<RetryButton onRetry={() => void notice.refetch()} what="tải thông báo" />}
              />
            ) : data ? (
              <div className="notice-doc">
                <NoticeMarkdown source={data.contentMarkdown} />
              </div>
            ) : (
              <div className="space-y-3" aria-busy="true" aria-label="Đang tải thông báo">
                {Array.from({ length: 8 }, (_, i) => (
                  <span
                    key={i}
                    className="bg-muted block h-3 animate-pulse rounded-sm"
                    style={{ width: `${92 - (i % 4) * 9}%` }}
                  />
                ))}
              </div>
            )}
          </div>

          {data && (
            <form
              className="border-border mt-8 space-y-5 border-t pt-6"
              onSubmit={(e) => {
                e.preventDefault();
                if (!policyAgreed || acknowledge.isPending) return;
                acknowledge.mutate(
                  { version: data.version, researchConsent },
                  {
                    onSuccess: () => void navigate(ROUTES.home, { replace: true }),
                    onError: () => void notice.refetch(),
                  },
                );
              }}
            >
              <fieldset className="space-y-4" disabled={acknowledge.isPending}>
                <legend className="sr-only">Xác nhận phiên bản {data.version}</legend>
                <label className="flex max-w-[65ch] cursor-pointer gap-3">
                  <input
                    type="checkbox"
                    required
                    checked={policyAgreed}
                    onChange={(e) => setAgreedVersion(e.target.checked ? data.version : null)}
                    className="mt-0.5 size-4 shrink-0"
                  />
                  <span>
                    <span className="font-medium">
                      Tôi đã đọc và đồng ý thông báo xử lý dữ liệu phiên bản {data.version}
                    </span>{' '}
                    <span className="text-muted-foreground">(bắt buộc để dùng TriAssess)</span>
                  </span>
                </label>
                <label className="flex max-w-[65ch] cursor-pointer gap-3">
                  <input
                    type="checkbox"
                    checked={researchConsent}
                    onChange={(e) => setConsent(e.target.checked)}
                    className="mt-0.5 size-4 shrink-0"
                  />
                  <span>
                    <span className="font-medium">
                      Tôi đồng ý cho dữ liệu của mình được dùng ẩn danh trong nghiên cứu
                    </span>{' '}
                    <span className="text-muted-foreground">
                      (không bắt buộc — không đồng ý vẫn dùng bình thường, đổi ý được ở trang Tài
                      khoản)
                    </span>
                  </span>
                </label>
              </fieldset>

              {acknowledge.error && (
                <ProblemNotice
                  flash
                  error={acknowledge.error}
                  messages={{
                    NOTICE_VERSION_MISMATCH:
                      'Thông báo vừa có phiên bản mới. Trang đã tải lại — hãy đọc và xác nhận lại.',
                  }}
                />
              )}

              <Button
                type="submit"
                className="h-10 px-5"
                disabled={!policyAgreed || acknowledge.isPending}
              >
                {acknowledge.isPending && (
                  <LoaderCircle className="animate-spin" aria-hidden="true" />
                )}
                Xác nhận và tiếp tục
              </Button>
            </form>
          )}
        </main>
      </div>
    </div>
  );
}
