import { describe, expect, it } from 'vitest';

import { gitHubUsernameField, newPasswordField, passwordHint } from './validation';

describe('gitHubUsernameField', () => {
  it.each(['a', 'legiang-se184279', 'A1-b2-c3', 'x'.repeat(39)])('nhận %s', (name) => {
    expect(gitHubUsernameField.safeParse(name).success).toBe(true);
  });

  it.each(['', '-abc', 'abc-', 'a--b', 'a_b', 'x'.repeat(40)])('từ chối %s', (name) => {
    expect(gitHubUsernameField.safeParse(name).success).toBe(false);
  });
});

describe('newPasswordField', () => {
  it('cần đủ minLength ký tự, có cả chữ và số', () => {
    const field = newPasswordField(10);
    expect(field.safeParse('matkhau2026').success).toBe(true);
    expect(field.safeParse('ngan1').success).toBe(false);
    expect(field.safeParse('chiconchuthoi').success).toBe(false);
    expect(field.safeParse('1234567890').success).toBe(false);
  });

  it('theo ngưỡng được truyền vào, không có ngưỡng ngầm', () => {
    expect(newPasswordField(6).safeParse('abc123').success).toBe(true);
    expect(newPasswordField(12).safeParse('matkhau2026').success).toBe(false);
  });

  it('chưa có chính sách thì chỉ kiểm chữ và số, độ dài để server kiểm', () => {
    expect(newPasswordField().safeParse('a1').success).toBe(true);
    expect(newPasswordField().safeParse('chiconchu').success).toBe(false);
  });
});

describe('passwordHint', () => {
  it('nêu đúng ngưỡng khi biết', () => {
    expect(passwordHint(8)).toContain('8 ký tự');
    expect(passwordHint()).not.toMatch(/\d/);
  });
});
