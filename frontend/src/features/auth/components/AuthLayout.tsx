import { CheckCircle2, Shield } from 'lucide-react';
import type { ReactNode } from 'react';

/**
 * Layout đăng nhập TriAssess theo thiết kế Figma của người dùng:
 * - Panel trái (818px / ~55%): Nền kem sữa (#FFF7ED) với logo cam pastel (#FB923C),
 *   tiêu đề 48px, phụ đề "Tam giác hóa Người đánh giá — AI — Phân tích dữ liệu",
 *   và 3 cam kết chất lượng.
 * - Panel phải: Thẻ trắng trung tâm (#FFFFFF, viền 0.8px solid #000000, bo góc 14px).
 */
export function AuthLayout({ children }: { children: ReactNode }) {
  return (
    <div className="grid min-h-svh w-full bg-white lg:grid-cols-12 font-sans">
      {/* Panel trái (Hero/Aside) theo đúng thông số Figma */}
      <aside className="relative flex flex-col justify-between overflow-hidden bg-[#FFF7ED] px-8 py-10 sm:px-12 lg:col-span-7 lg:px-16 lg:py-14 xl:px-20">
        {/* Lớp gradient mờ nhẹ từ Figma */}
        <div
          className="pointer-events-none absolute inset-0 opacity-40"
          style={{
            background:
              'linear-gradient(90deg, rgba(0, 0, 0, 0) 100%, rgba(251, 146, 60, 0.16) 66%, rgba(0, 0, 0, 0) 0%)',
          }}
          aria-hidden="true"
        />

        {/* Nội dung bên trên */}
        <div className="relative z-10 space-y-10">
          {/* Logo TriAssess */}
          <div className="flex items-center gap-3">
            <div className="flex size-10 shrink-0 items-center justify-center rounded-[14px] bg-[#FB923C] shadow-xs">
              {/* Logo tam giác ba mảnh màu trắng */}
              <svg viewBox="0 0 48 48" className="size-6 text-white" aria-hidden="true">
                <path d="M22.24 4.33 L2.00 40.55 L22.24 28.48 Z" fill="#FFFFFF" />
                <path d="M3.64 43.67 L44.36 43.67 L24.00 31.53 Z" fill="#FFFFFF" opacity="0.85" />
                <path d="M46.00 40.55 L25.76 4.33 L25.76 28.48 Z" fill="#FFFFFF" opacity="0.95" />
              </svg>
            </div>
            <div>
              <span className="block text-lg font-bold leading-7 tracking-tight text-black">
                TriAssess
              </span>
              <span className="block text-[9px] font-semibold leading-3.5 tracking-[1.44px] uppercase text-black">
                NỀN TẢNG ĐÁNH GIÁ ĐỒ ÁN
              </span>
            </div>
          </div>

          {/* Nhãn Hệ thống học thuật 4.0 */}
          <div>
            <span className="figma-badge-pill inline-flex items-center px-3.5 py-1 text-[10px] font-bold tracking-[1px] uppercase text-black">
              HỆ THỐNG HỌC THUẬT 4.0
            </span>
          </div>

          {/* Tiêu đề chính 48px và phụ đề */}
          <div className="space-y-4 max-w-[560px]">
            <h1 className="text-3xl sm:text-4xl lg:text-[48px] font-semibold leading-[1.08] tracking-[-1.2px] text-black text-balance">
              Nền tảng Đánh giá Đồ án Tốt nghiệp Kỹ thuật Phần mềm
            </h1>
            <p className="text-base sm:text-lg leading-8 text-black/90">
              Tam giác hóa Người đánh giá — AI — Phân tích dữ liệu
            </p>
          </div>

          {/* 3 Cam kết chất lượng */}
          <ul className="space-y-3 pt-2">
            <li className="flex items-center gap-3">
              <CheckCircle2 className="size-5 shrink-0 text-black stroke-[2]" aria-hidden="true" />
              <span className="text-sm leading-5 text-black">
                Niêm phong bài nộp tự động
              </span>
            </li>
            <li className="flex items-center gap-3">
              <CheckCircle2 className="size-5 shrink-0 text-black stroke-[2]" aria-hidden="true" />
              <span className="text-sm leading-5 text-black">
                Chấm bảo vệ độc lập tránh định kiến
              </span>
            </li>
            <li className="flex items-center gap-3">
              <CheckCircle2 className="size-5 shrink-0 text-black stroke-[2]" aria-hidden="true" />
              <span className="text-sm leading-5 text-black">
                Truy vết mã nguồn GitHub &amp; SonarQube
              </span>
            </li>
          </ul>
        </div>

        {/* Footer bảo vệ dữ liệu */}
        <div className="relative z-10 flex items-center gap-2.5 pt-8 text-xs text-black">
          <Shield className="size-4 shrink-0 stroke-[2]" aria-hidden="true" />
          <span>Dữ liệu được bảo vệ theo tiêu chuẩn nhà trường</span>
        </div>
      </aside>

      {/* Panel phải (Card Đăng nhập) */}
      <main className="relative flex flex-col justify-between bg-white px-6 py-8 sm:px-10 lg:col-span-5 lg:px-12">
        <div className="flex flex-1 items-center justify-center py-6">
          <div className="w-full max-w-[500px]">{children}</div>
        </div>

        {/* Dòng bản quyền chân trang */}
        <div className="text-center text-[11px] text-black/60 py-2">
          TriAssess · Capstone Project Assessment Platform
        </div>
      </main>
    </div>
  );
}
