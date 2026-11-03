import { describe, expect, it } from 'vitest';

import { gitHubUsernameField, newPasswordField } from './validation';

describe('gitHubUsernameField', () => {
  it.each(['a', 'legiang-se184279', 'A1-b2-c3', 'x'.repeat(39)])('nhận %s', (name) => {
    expect(gitHubUsernameField.safeParse(name).success).toBe(true);
  });

  it.each(['', '-abc', 'abc-', 'a--b', 'a_b', 'x'.repeat(40)])('từ chối %s', (name) => {
    expect(gitHubUsernameField.safeParse(name).success).toBe(false);
  });
});

describe('newPasswordField', () => {
  it('cần ≥ 10 ký tự, có cả chữ và số', () => {
    expect(newPasswordField.safeParse('matkhau2026').success).toBe(true);
    expect(newPasswordField.safeParse('ngan1').success).toBe(false);
    expect(newPasswordField.safeParse('chiconchuthoi').success).toBe(false);
    expect(newPasswordField.safeParse('1234567890').success).toBe(false);
  });
});
