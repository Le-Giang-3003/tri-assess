import type { ReactNode } from 'react';

import { BrandLogo } from '@/components/common/BrandLogo';
import { SheetFrame } from '@/components/common/SheetFrame';
import { ThemeToggle } from '@/components/common/ThemeToggle';

import { SurveyNetwork } from './SurveyNetwork';

const LEGEND = [
  { swatch: 'stroke-internal', label: 'Internal', note: 'nhóm khai, GVHD xác nhận' },
  { swatch: 'stroke-external', label: 'External', note: 'hội đồng quan sát trực tiếp' },
  { swatch: 'stroke-industry', label: 'Industry', note: 'Analytics Engine, quy tắc, AI' },
];

/**
 * Bố cục chung của các màn trước khi vào hệ thống (đăng nhập, callback Google, đặt lại mật khẩu):
 * một tờ đo — sơ đồ lưới tam giác bên trái, ô tiêu đề kẻ ô bên phải chứa thao tác.
 */
export function AuthSheet({ children, misclosed }: { children: ReactNode; misclosed?: boolean }) {
  return (
    <SheetFrame
      className="min-h-svh"
      innerClassName="grid lg:grid-cols-[minmax(0,1.35fr)_minmax(380px,1fr)]"
    >
      {/* Mặt tờ: sơ đồ + chú giải. Trên màn hẹp xuống dưới để thao tác đăng nhập ở ngay đầu. */}
      <div className="survey-grid border-rule relative flex flex-col justify-between gap-6 border-t p-5 max-lg:order-last sm:p-8 lg:border-t-0 lg:border-r lg:p-10">
        <p className="text-muted-foreground max-w-[34ch] text-base leading-snug sm:text-lg">
          <span className="text-foreground font-semibold">Mỗi nhận định, ba nguồn bằng chứng.</span>{' '}
          Hội đồng thấy chỗ các nguồn đồng thuận và chỗ chúng lệch nhau. Con người quyết định.
        </p>

        <SurveyNetwork
          misclosed={misclosed}
          className="mx-auto max-h-[58svh] max-w-[640px] max-lg:max-h-[240px]"
        />

        <dl className="border-rule grid gap-x-6 gap-y-1.5 border-t pt-4 text-xs sm:grid-cols-3">
          {LEGEND.map((item) => (
            <div key={item.label} className="flex items-baseline gap-2">
              <svg viewBox="0 0 24 4" className="h-1 w-6 shrink-0 self-center" aria-hidden="true">
                <line x1="0" y1="2" x2="24" y2="2" className={item.swatch} strokeWidth={2} />
              </svg>
              <dt className="font-semibold">{item.label}</dt>
              <dd className="text-muted-foreground">{item.note}</dd>
            </div>
          ))}
        </dl>
      </div>

      {/* Ô tiêu đề của tờ. */}
      <div className="bg-background flex flex-col">
        <div className="border-rule border-b px-6 py-5 sm:px-8">
          <BrandLogo className="h-9" />
          <p className="text-muted-foreground mt-2 text-xs">
            Nền tảng đánh giá đồ án tốt nghiệp · Chương trình Kỹ thuật phần mềm
          </p>
        </div>

        <div className="flex flex-1 flex-col justify-center px-6 py-8 sm:px-8">{children}</div>

        <div className="border-rule grid grid-cols-[1fr_auto] items-center gap-4 border-t px-6 py-4 sm:px-8">
          <p className="text-muted-foreground text-xs leading-relaxed">
            Không có đăng ký tự do — tài khoản đến từ danh sách import của chương trình. Chưa được
            cấp quyền thì liên hệ Program Manager.
          </p>
          <ThemeToggle />
        </div>
      </div>
    </SheetFrame>
  );
}
