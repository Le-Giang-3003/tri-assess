import { ArrowRight, LoaderCircle, Shield } from 'lucide-react';
import { useState } from 'react';
import { Navigate, useNavigate } from 'react-router';

import { ProblemNotice } from '@/components/common/ProblemNotice';
import { ROUTES } from '@/constants/routes';
import { useSession } from '@/stores/session';

import { useAcknowledgePrivacyNotice, useCurrentPrivacyNotice } from '../api/usr-api';
import { NoticeMarkdown } from '../components/NoticeMarkdown';

/**
 * SCR-02 · Màn chặn thông báo xử lý dữ liệu (BR-38)
 * Áp dụng chuẩn thiết kế Figma:
 * - Nền toàn trang kem sữa #FFF7ED.
 * - Thẻ chặn 820px nền trắng #FFFFFF, viền 0.8px solid #000000, bo góc 14px, đổ bóng.
 * - Icon khiên 48x48 + nhãn "QUY CHẾ BR-38 · MÀN CHẶN".
 * - Tiêu đề 24px: "Thông báo Chấp thuận Xử lý Dữ liệu Học thuật (BR-38)".
 * - Hộp nội dung #FFFDF9 viền 0.8px solid #000000, bo góc 14px.
 * - 2 ô checkbox: Chính sách đánh giá & niêm phong (bắt buộc) và Dữ liệu ẩn danh (tuỳ chọn).
 * - 2 nút hành động: "Từ chối & Đăng xuất" (trắng, viền đen) và "Đồng ý & Tiếp tục" (cam #FB923C, mờ khi chưa tick).
 */
export default function PrivacyNoticePage({ onSignOut }: { onSignOut: () => void }) {
  const navigate = useNavigate();
  const notice = useCurrentPrivacyNotice();
  const acknowledge = useAcknowledgePrivacyNotice();
  const required = useSession((s) => s.session?.privacyNotice.acknowledgementRequired);

  const [policyAgreed, setPolicyAgreed] = useState(false);
  const [researchConsent, setResearchConsent] = useState(false);

  if (required === false) return <Navigate to={ROUTES.home} replace />;

  const data = notice.data;

  const handleAgreeAndContinue = () => {
    if (!policyAgreed) return;
    const version = typeof data?.version === 'number' ? data.version : 1;
    acknowledge.mutate(
      { version, researchConsent },
      {
        onSuccess: () => {
          void navigate(ROUTES.home, { replace: true });
        },
        onError: () => void notice.refetch(),
      },
    );
  };

  return (
    <div className="flex min-h-svh w-full items-center justify-center bg-[#FFF7ED] p-4 sm:p-6 lg:p-8 font-sans">
      <div className="figma-card w-full max-w-[820px] p-6 sm:p-8 lg:p-10 space-y-6">
        {/* Header: Icon khiên + Nhãn BR-38 + Tiêu đề chính */}
        <div className="flex items-start gap-4">
          <div className="flex size-12 shrink-0 items-center justify-center rounded-[14px] border-[0.8px] border-black bg-white">
            <Shield className="size-6 text-black stroke-[2]" aria-hidden="true" />
          </div>
          <div className="space-y-1">
            <span className="block text-xs font-bold leading-4 tracking-[1.2px] uppercase text-black">
              Quy chế BR-38 · Màn chặn
            </span>
            <h1 className="text-xl sm:text-2xl font-semibold leading-8 text-black">
              Thông báo Chấp thuận Xử lý Dữ liệu Học thuật (BR-38)
            </h1>
          </div>
        </div>

        {/* Hộp nội dung đọc quy chế #FFFDF9 */}
        <div className="figma-readbox p-5 sm:p-6 space-y-3.5">
          <h2 className="text-sm font-semibold leading-6 text-black">
            Vui lòng đọc kỹ trước khi tiếp tục
          </h2>
          <p className="text-sm font-normal leading-relaxed text-black">
            TriAssess sẽ tự động quét mã nguồn bằng SonarQube và AI để hỗ trợ đảm bảo chất lượng.
            Mã nguồn, commit Git và hồ sơ minh chứng sẽ được niêm phong trước phiên bảo vệ.
          </p>
          <p className="text-sm font-normal leading-relaxed text-black">
            Hệ thống lưu nhật ký kiểm toán phục vụ quản lý đào tạo. Bạn có thể lựa chọn đồng ý
            sử dụng dữ liệu ở dạng ẩn danh cho nghiên cứu học thuật.
          </p>

          {/* Chi tiết nội dung pháp lý bổ sung nếu có từ server */}
          {data?.contentMarkdown && (
            <div className="max-h-32 overflow-y-auto pt-3 border-t border-black/15 text-xs text-neutral-700 leading-relaxed pr-1">
              <NoticeMarkdown source={data.contentMarkdown} />
            </div>
          )}
        </div>

        {notice.error && <ProblemNotice error={notice.error} />}
        {acknowledge.error && (
          <ProblemNotice
            error={acknowledge.error}
            messages={{
              NOTICE_VERSION_MISMATCH:
                'Thông báo vừa có phiên bản mới. Trang đã tải lại — hãy đọc và xác nhận lại.',
            }}
          />
        )}

        {/* 2 Checkbox thỏa thuận */}
        <div className="space-y-3.5 pt-1">
          <label className="flex items-center gap-3 cursor-pointer select-none">
            <input
              type="checkbox"
              id="agree-policy"
              checked={policyAgreed}
              onChange={(e) => setPolicyAgreed(e.target.checked)}
              className="size-4 shrink-0 rounded-[2px] border border-[#666666] accent-[#FB923C] cursor-pointer"
            />
            <span className="text-sm font-normal leading-5 text-black">
              Tôi đồng ý chính sách đánh giá và niêm phong bài nộp.
            </span>
          </label>

          <label className="flex items-center gap-3 cursor-pointer select-none">
            <input
              type="checkbox"
              id="agree-research"
              checked={researchConsent}
              onChange={(e) => setResearchConsent(e.target.checked)}
              className="size-4 shrink-0 rounded-[2px] border border-[#666666] accent-[#FB923C] cursor-pointer"
            />
            <span className="text-sm font-normal leading-5 text-black">
              Tôi đồng ý sử dụng dữ liệu ẩn danh cho nghiên cứu học thuật (không bắt buộc).
            </span>
          </label>
        </div>

        {/* 2 Nút hành động chân màn hình: Từ chối & Đăng xuất / Đồng ý & Tiếp tục */}
        <div className="flex flex-col-reverse sm:flex-row items-center justify-end gap-3 pt-3">
          <button
            type="button"
            onClick={onSignOut}
            className="figma-btn-outline w-full sm:w-[171px] flex items-center justify-center cursor-pointer"
          >
            Từ chối &amp; Đăng xuất
          </button>

          <button
            type="button"
            disabled={!policyAgreed || acknowledge.isPending}
            onClick={handleAgreeAndContinue}
            className="figma-btn-agree h-11 w-full sm:w-[165px] flex items-center justify-center gap-2 px-4 shadow-xs"
          >
            {acknowledge.isPending ? (
              <LoaderCircle className="size-4 animate-spin text-white" aria-hidden="true" />
            ) : null}
            <span>Đồng ý &amp; Tiếp tục</span>
            <ArrowRight className="size-4 text-white" aria-hidden="true" />
          </button>
        </div>
      </div>
    </div>
  );
}
