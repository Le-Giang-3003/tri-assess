import { createElement, Fragment, isValidElement, type ReactNode } from 'react';

export type Language = 'vi' | 'en';

/** Tên viết bằng chính ngôn ngữ đó, để người không đọc được tiếng Việt vẫn tìm ra. */
export const LANGUAGES: Array<{ value: Language; label: string }> = [
  { value: 'vi', label: 'Tiếng Việt' },
  { value: 'en', label: 'English' },
];

const STORAGE_KEY = 'triassess.language';

/** Tiếng Việt là mặc định (SRS C-6); tiếng Anh chỉ khi người dùng tự chọn. */
export const language: Language = localStorage.getItem(STORAGE_KEY) === 'en' ? 'en' : 'vi';
export const locale = language === 'en' ? 'en-GB' : 'vi-VN';
document.documentElement.lang = language;

// Chờ từ điển ngay lúc nạp module: nhãn khai ở hằng số cấp module cũng cần nó.
const dictionary: Record<string, string> =
  language === 'en' ? (await import('@/locales/en.json')).default : {};

/** Nạp lại trang để hằng số cấp module (nhãn, menu, schema) được dựng lại bằng ngôn ngữ mới. */
export function setLanguage(next: Language) {
  if (next === language) return;
  localStorage.setItem(STORAGE_KEY, next);
  window.location.reload();
}

/** `{0}` là tham số thứ nhất; `{0|team|teams}` chọn số ít hay số nhiều theo tham số đó. */
function fill(text: string, args: unknown[]): unknown[] {
  return text.split(/(\{\d+(?:\|[^{}|]*\|[^{}|]*)?\})/).map((part) => {
    const match = /^\{(\d+)(?:\|(.*)\|(.*))?\}$/.exec(part);
    if (!match) return part;
    const value = args[Number(match[1])];
    if (match[2] === undefined) return value;
    // Con số hay được bọc `<span className="figures">` — đọc số ở bên trong.
    const count = isValidElement<{ children?: unknown }>(value) ? value.props.children : value;
    return Number(count) === 1 ? match[2] : match[3];
  });
}

/** Chuỗi thường và template. Lời gọi do `i18n/plugin.ts` sinh ra lúc build — đừng gọi tay. */
export function t(key: string, ...args: unknown[]): string {
  return fill(dictionary[key] ?? key, args)
    .map(String)
    .join('');
}

/** Câu trong JSX: tham số có thể là phần tử, và `null`/`false` không hiện gì. */
export function x(key: string, ...args: ReactNode[]): ReactNode {
  const parts = (fill(dictionary[key] ?? key, args) as ReactNode[]).filter(
    (part) => part != null && typeof part !== 'boolean',
  );
  return parts.some((part) => typeof part === 'object')
    ? createElement(Fragment, null, ...parts)
    : parts.map(String).join('');
}
