import { Layers, Search, ShieldCheck } from 'lucide-react';
import type { ReactNode } from 'react';

import { BrandLogo, BrandMark } from '@/components/common/BrandLogo';

import { AssessmentTriangle } from './AssessmentTriangle';

/** Warm Academic login; callback/reset retain the existing default presentation. */
export function AuthLayout({
  children,
  variant = 'default',
}: {
  children: ReactNode;
  variant?: 'default' | 'login';
}) {
  if (variant === 'login') {
    return (
      <div className="login-shell">
        <a className="login-skip" href="#login-content">
          Đến phần đăng nhập
        </a>
        <div className="login-frame">
          <header className="login-brand">
            <BrandLogo className="h-9 w-auto" />
            <span>Nền tảng đánh giá đồ án</span>
          </header>
          <main id="login-content" className="login-main" tabIndex={-1}>
            {children}
          </main>
          <aside className="login-intro" aria-labelledby="login-intro-title">
            <div className="login-intro-copy">
              <p className="login-eyebrow">Đánh giá học thuật · Đối chiếu bằng chứng</p>
              <h2 id="login-intro-title">
                <span className="login-headline">Đánh giá đồ án tốt nghiệp</span>{' '}
                <span className="login-discipline">Kỹ thuật Phần mềm</span>
              </h2>
              <p>
                Đánh giá đa chiều thông qua đối chiếu dữ liệu nội bộ, nhận định từ hội đồng và tiêu
                chuẩn chuyên môn của ngành.
              </p>
            </div>
            <figure className="login-illustration">
              <AssessmentTriangle compact />
              <figcaption>Ba nguồn tham chiếu trong khung đánh giá</figcaption>
            </figure>
            <ul className="login-highlights">
              <li>
                <Layers aria-hidden="true" />
                <span>Đánh giá đa chiều</span>
              </li>
              <li>
                <Search aria-hidden="true" />
                <span>Khả năng truy vết</span>
              </li>
              <li>
                <ShieldCheck aria-hidden="true" />
                <span>Đảm bảo tính nhất quán</span>
              </li>
            </ul>
          </aside>
        </div>
      </div>
    );
  }
  // Nền và chữ phải đi theo chế độ sáng/tối: nội dung bên trong (ô nhập, lỗi, nút) dùng token nên ở
  // chế độ tối chữ là màu sáng — nền cam nhạt cố định sẽ làm chữ gần như mất hẳn (DESIGN.md §14).
  return (
    <div className="dark:bg-canvas relative min-h-svh w-full overflow-hidden bg-[#FFF8F3] font-sans lg:h-svh lg:max-h-svh">
      {/* Vệt màu ambient glow mờ trong nền */}
      <div
        className="pointer-events-none absolute -top-24 -left-24 size-[550px] rounded-full bg-[#FED7AA]/35 blur-[120px] dark:bg-[#7C2D12]/40"
        aria-hidden="true"
      />
      <div
        className="pointer-events-none absolute -bottom-24 left-1/3 size-[500px] rounded-full bg-[#FDBA74]/30 blur-[130px] dark:bg-[#7C2D12]/35"
        aria-hidden="true"
      />
      <div
        className="pointer-events-none absolute top-1/3 right-10 size-[450px] rounded-full bg-[#FED7AA]/25 blur-[140px] dark:bg-[#1E3A5F]/35"
        aria-hidden="true"
      />

      <div className="relative z-10 grid min-h-svh w-full lg:h-svh lg:grid-cols-12">
        {/* ================= PANEL TRÁI (HERO / BRAND / TRIANGLE) ================= */}
        <aside className="relative flex flex-col justify-between px-8 py-5 sm:px-12 lg:col-span-7 lg:h-full lg:px-14 xl:px-16">
          {/* Header: Logo TriAssess */}
          <div className="flex items-center gap-3">
            <div className="flex size-10 shrink-0 items-center justify-center rounded-2xl bg-white shadow-md shadow-orange-500/20 dark:bg-[#111827]">
              <BrandMark className="size-5.5" />
            </div>
            <div>
              <span className="dark:text-foreground block text-xl leading-tight font-bold tracking-tight text-[#0F172A]">
                TriAssess
              </span>
              <span className="block text-xs font-semibold text-[#FA6400]">
                Nền tảng đánh giá đồ án
              </span>
            </div>
          </div>

          {/* Khối nội dung chính giữa: Tiêu đề + Phụ đề + Tam giác */}
          <div className="my-auto space-y-3 py-1">
            <div className="max-w-[540px] space-y-2">
              <h1 className="font-lexend dark:text-foreground text-3xl leading-[1.22] font-semibold tracking-normal text-[#0B1B3D] sm:text-[34px] xl:text-[38px]">
                Đánh giá đồ án tốt nghiệp <br />
                <span className="text-[#FE6200]">Kỹ thuật Phần mềm</span>
              </h1>
              <p className="dark:text-muted-foreground max-w-[500px] text-xs leading-relaxed font-medium text-slate-600 sm:text-sm">
                Đánh giá đa chiều thông qua đối chiếu dữ liệu nội bộ, nhận định từ hội đồng và tiêu
                chuẩn chuyên môn của ngành.
              </p>
            </div>

            {/* Sơ đồ tam giác đồ họa 3D */}
            <div className="pt-1">
              <AssessmentTriangle />
            </div>
          </div>

          {/* Footer: 3 Cam kết chất lượng chân trang */}
          <div className="dark:border-border dark:text-muted-foreground flex flex-wrap items-center gap-3 border-t border-orange-200/40 pt-2.5 text-xs font-medium text-slate-600 sm:gap-4">
            <div className="flex items-center gap-2">
              <Layers className="size-4 shrink-0 text-[#FA6400]" />
              <span>Đánh giá đa chiều</span>
            </div>
            <span
              className="dark:bg-border hidden h-3 w-px bg-slate-300 sm:block"
              aria-hidden="true"
            />
            <div className="flex items-center gap-2">
              <Search className="size-4 shrink-0 text-[#FA6400]" />
              <span>Khả năng truy vết</span>
            </div>
            <span
              className="dark:bg-border hidden h-3 w-px bg-slate-300 sm:block"
              aria-hidden="true"
            />
            <div className="flex items-center gap-2">
              <ShieldCheck className="size-4 shrink-0 text-[#FA6400]" />
              <span>Đảm bảo tính nhất quán</span>
            </div>
          </div>
        </aside>

        {/* ================= PANEL PHẢI (CARD ĐĂNG NHẬP) ================= */}
        <main className="relative flex items-center justify-center px-4 py-6 sm:px-8 lg:col-span-5 lg:h-full lg:overflow-y-auto lg:px-10 xl:px-12">
          <div className="w-full max-w-[460px]">{children}</div>
        </main>
      </div>
    </div>
  );
}
