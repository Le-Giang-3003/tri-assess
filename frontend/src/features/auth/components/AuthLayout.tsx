import '../pages/login.css';

import { Layers, Search, ShieldCheck } from 'lucide-react';
import type { ReactNode } from 'react';

import { BrandLogo } from '@/components/common/BrandLogo';
import { language, LANGUAGES, setLanguage } from '@/lib/i18n';

import { AssessmentTriangle } from './AssessmentTriangle';
import { SeasonMenu } from './SeasonMenu';

/** Shared presentation for sign-in, recovery and Google callback. */
export function AuthLayout({ children, backdrop }: { children: ReactNode; backdrop?: ReactNode }) {
  return (
    <div className="login-shell">
      {backdrop}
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
      <div className="login-tools">
        {backdrop && <SeasonMenu />}
        <div role="group" aria-label="Ngôn ngữ" className="login-language">
          {LANGUAGES.map(({ value, label }) => (
            <button
              key={value}
              type="button"
              lang={value}
              aria-label={label}
              aria-pressed={value === language}
              onClick={() => setLanguage(value)}
            >
              <span className="login-wide">{label}</span>
              <span className="login-narrow">{value.toUpperCase()}</span>
            </button>
          ))}
        </div>
      </div>
    </div>
  );
}
