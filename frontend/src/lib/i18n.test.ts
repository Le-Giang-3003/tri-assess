import { createElement } from 'react';
import { renderToStaticMarkup } from 'react-dom/server';
import { afterEach, beforeEach, expect, it, vi } from 'vitest';

beforeEach(() => {
  vi.resetModules();
  vi.doMock('@/locales/en.json', () => ({
    default: { '{0} nhóm': '{0} {0|team|teams}', 'của {0}': 'of {0}' },
  }));
});
afterEach(() => {
  localStorage.clear();
  document.documentElement.lang = 'vi';
});

it('mặc định tiếng Việt, câu giữ nguyên', async () => {
  const { t, language } = await import('./i18n');
  expect(language).toBe('vi');
  expect(t('{0} nhóm', 2)).toBe('2 nhóm');
});

it('tiếng Anh: số ít/số nhiều, câu chưa dịch rơi về tiếng Việt', async () => {
  localStorage.setItem('triassess.language', 'en');
  const { t } = await import('./i18n');
  expect(document.documentElement.lang).toBe('en');
  expect([t('{0} nhóm', 1), t('{0} nhóm', 3), t('Chưa dịch')]).toEqual([
    '1 team',
    '3 teams',
    'Chưa dịch',
  ]);
});

it('câu JSX nhận phần tử và bỏ qua null/false', async () => {
  localStorage.setItem('triassess.language', 'en');
  const { x } = await import('./i18n');
  expect(x('của {0}', false)).toBe('of ');
  expect(renderToStaticMarkup(x('{0} nhóm', createElement('b', null, 1)))).toBe('<b>1</b> team');
  expect(renderToStaticMarkup(x('của {0}', createElement('b', null, 'An')))).toBe('of <b>An</b>');
});
