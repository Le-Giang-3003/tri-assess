import { Layers, Search, ShieldCheck } from 'lucide-react';
import type { ReactNode } from 'react';

import { AssessmentTriangle } from './AssessmentTriangle';

/**
 * Layout đăng nhập TriAssess theo chuẩn thiết kế mới:
 * - Nền ấm áp #FFF8F3 với các vệt màu ambient glow organic.
 * - Panel trái: Thương hiệu, Tiêu đề 2 màu nổi bật, Sơ đồ tam giác 3D Internal/External/Industry, và 3 cam kết chân trang.
 * - Panel phải: Thẻ đăng nhập bo tròn mềm mại 32px nền trắng nổi bật với bóng đổ cao cấp.
 */
export function AuthLayout({ children }: { children: ReactNode }) {
  return (
    <div data-palette="legacy" className="relative min-h-svh w-full overflow-hidden bg-[#FFF8F3] lg:h-svh lg:max-h-svh font-sans">
      {/* Vệt màu ambient glow mờ trong nền */}
      <div
        className="pointer-events-none absolute -top-24 -left-24 size-[550px] rounded-full bg-[#FED7AA]/35 blur-[120px]"
        aria-hidden="true"
      />
      <div
        className="pointer-events-none absolute -bottom-24 left-1/3 size-[500px] rounded-full bg-[#FDBA74]/30 blur-[130px]"
        aria-hidden="true"
      />
      <div
        className="pointer-events-none absolute top-1/3 right-10 size-[450px] rounded-full bg-[#FED7AA]/25 blur-[140px]"
        aria-hidden="true"
      />

      <div className="relative z-10 grid min-h-svh w-full lg:h-svh lg:grid-cols-12">
        {/* ================= PANEL TRÁI (HERO / BRAND / TRIANGLE) ================= */}
        <aside className="relative flex flex-col justify-between px-8 py-5 sm:px-12 lg:col-span-7 lg:px-14 xl:px-16 lg:h-full">
          {/* Header: Logo TriAssess */}
          <div className="flex items-center gap-3">
            <div className="flex size-10 shrink-0 items-center justify-center rounded-2xl bg-[#FA6400] shadow-md shadow-orange-500/20">
              <svg viewBox="0 0 48 48" className="size-5.5 text-white" aria-hidden="true">
                <path d="M22.24 4.33 L2.00 40.55 L22.24 28.48 Z" fill="#FFFFFF" />
                <path d="M3.64 43.67 L44.36 43.67 L24.00 31.53 Z" fill="#FFFFFF" opacity="0.85" />
                <path d="M46.00 40.55 L25.76 4.33 L25.76 28.48 Z" fill="#FFFFFF" opacity="0.95" />
              </svg>
            </div>
            <div>
              <span className="block text-xl font-bold leading-tight tracking-tight text-[#0F172A]">
                TriAssess
              </span>
              <span className="block text-xs font-semibold text-[#FA6400]">
                Nền tảng đánh giá đồ án
              </span>
            </div>
          </div>

          {/* Khối nội dung chính giữa: Tiêu đề + Phụ đề + Tam giác */}
          <div className="my-auto py-1 space-y-3">
            <div className="space-y-2 max-w-[540px]">
              <h1 className="font-lexend text-3xl sm:text-[34px] xl:text-[38px] font-semibold leading-[1.22] tracking-normal text-[#0B1B3D]">
                Đánh giá đồ án tốt nghiệp <br />
                <span className="text-[#FE6200]">Kỹ thuật Phần mềm</span>
              </h1>
              <p className="text-xs sm:text-sm font-medium leading-relaxed text-slate-600 max-w-[500px]">
                Đánh giá đa chiều thông qua đối chiếu dữ liệu nội bộ, nhận định từ hội đồng và tiêu chuẩn chuyên môn của ngành.
              </p>
            </div>

            {/* Sơ đồ tam giác đồ họa 3D */}
            <div className="pt-1">
              <AssessmentTriangle />
            </div>
          </div>

          {/* Footer: 3 Cam kết chất lượng chân trang */}
          <div className="flex flex-wrap items-center gap-3 sm:gap-4 text-xs font-medium text-slate-600 pt-2.5 border-t border-orange-200/40">
            <div className="flex items-center gap-2">
              <Layers className="size-4 text-[#FA6400] shrink-0" />
              <span>Đánh giá đa chiều</span>
            </div>
            <span className="h-3 w-px bg-slate-300 hidden sm:block" aria-hidden="true" />
            <div className="flex items-center gap-2">
              <Search className="size-4 text-[#FA6400] shrink-0" />
              <span>Khả năng truy vết</span>
            </div>
            <span className="h-3 w-px bg-slate-300 hidden sm:block" aria-hidden="true" />
            <div className="flex items-center gap-2">
              <ShieldCheck className="size-4 text-[#FA6400] shrink-0" />
              <span>Đảm bảo tính nhất quán</span>
            </div>
          </div>
        </aside>

        {/* ================= PANEL PHẢI (CARD ĐĂNG NHẬP) ================= */}
        <main className="relative flex items-center justify-center px-4 py-6 sm:px-8 lg:col-span-5 lg:px-10 xl:px-12 lg:h-full lg:overflow-y-auto">
          <div className="w-full max-w-[460px]">{children}</div>
        </main>
      </div>
    </div>
  );
}
