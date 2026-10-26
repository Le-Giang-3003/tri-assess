import type { ReactNode } from 'react';

import { BrandLogo } from '@/components/common/BrandLogo';
import { ThemeMenu } from '@/components/common/ThemeMenu';

import { EvidenceTriangle } from './EvidenceTriangle';

// Ba trụ bằng chứng — màu trụ chỉ xuất hiện ở đây dưới dạng vạch tuyến, luôn kèm tên.
const PILLARS = [
  {
    name: 'Internal',
    line: 'bg-internal',
    note: 'Nhóm tự khai tiến độ và đóng góp, giảng viên hướng dẫn xác nhận.',
  },
  {
    name: 'External',
    line: 'bg-external',
    note: 'Hội đồng quan sát trực tiếp trong buổi đánh giá.',
  },
  {
    name: 'Industry',
    line: 'bg-industry',
    note: 'Analytics Engine, quy tắc hệ thống và AI đọc minh chứng.',
  },
];

/**
 * Bố cục chung của các màn trước khi vào hệ thống (đăng nhập, callback Google, đặt lại mật khẩu):
 * bên trái nói TriAssess làm gì, tam giác hội tụ và ba trụ bằng chứng; bên phải là thao tác.
 * Trên màn hẹp thao tác lên trước để đăng nhập ở ngay đầu trang.
 */
export function AuthLayout({ children }: { children: ReactNode }) {
  return (
    <div className="grid min-h-svh lg:grid-cols-12">
      <aside className="bg-canvas flex flex-col gap-10 px-6 py-10 max-lg:order-last sm:px-10 lg:col-span-7 lg:justify-between lg:px-14 lg:py-12 xl:px-20">
        <BrandLogo className="hidden h-9 self-start lg:block" />

        <div className="space-y-10">
          <div className="space-y-5">
            <p className="max-w-[20ch] text-3xl leading-[1.1] font-semibold tracking-tight text-balance sm:text-4xl xl:text-5xl">
              Đánh giá đồ án tốt nghiệp từ ba nguồn bằng chứng.
            </p>
            <p className="text-muted-foreground max-w-[54ch] text-base leading-relaxed">
              Mỗi nhận định được đối chiếu giữa nhóm, hội đồng và dữ liệu phân tích. TriAssess cho
              thấy chỗ các nguồn đồng thuận và chỗ chúng lệch nhau — con người ra quyết định.
            </p>
          </div>

          {/* Tam giác hội tụ bên trái, danh sách trụ làm chú giải bên phải — cùng nhịp vẽ 0/120/240ms. */}
          <div className="grid items-center gap-8 sm:grid-cols-[minmax(0,17rem)_minmax(0,1fr)] sm:gap-10">
            <EvidenceTriangle className="max-w-[17rem]" />
            <ul className="space-y-5">
              {PILLARS.map((pillar, i) => (
                <li key={pillar.name}>
                  <span
                    aria-hidden="true"
                    className={`line-draw block h-1.5 w-full rounded-full ${pillar.line}`}
                    style={{ animationDelay: `${i * 120}ms` }}
                  />
                  <p className="mt-3 font-semibold">{pillar.name}</p>
                  <p className="text-muted-foreground mt-1 text-sm leading-relaxed">
                    {pillar.note}
                  </p>
                </li>
              ))}
            </ul>
          </div>
        </div>

        <p className="text-muted-foreground text-sm">
          Nền tảng đánh giá đồ án tốt nghiệp · Chương trình Kỹ thuật phần mềm
        </p>
      </aside>

      <main className="bg-background flex flex-col px-6 py-6 sm:px-10 lg:col-span-5 lg:px-12">
        <div className="flex items-center justify-between gap-4">
          <BrandLogo className="h-8 lg:invisible" />
          <ThemeMenu />
        </div>

        <div className="flex flex-1 flex-col justify-center py-10">
          <div className="mx-auto w-full max-w-sm">{children}</div>
        </div>

        <p className="text-muted-foreground mx-auto w-full max-w-sm text-sm leading-relaxed">
          Không có đăng ký tự do — tài khoản đến từ danh sách import của chương trình. Chưa được cấp
          quyền thì liên hệ Program Manager.
        </p>
      </main>
    </div>
  );
}
