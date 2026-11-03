import { describe, expect, it } from 'vitest';

import { readable } from './audit-values';

describe('readable', () => {
  it('mở cột text chứa JSON thành nhãn và giá trị, bỏ trường trống', () => {
    expect(
      readable(
        '{"termId":1,"roundId":null,"teamId":2,"role":"ProgramManager","format":"Xlsx"}',
        'parameters',
      ),
    ).toBe('Kỳ: #1, Nhóm: #2, Role: Program Manager, Định dạng: Excel');
  });

  it('mảng object nối bằng dấu chấm phẩy, boolean thành Có / Không', () => {
    expect(
      readable([
        { code: 'W1', hasExceptionBranch: true },
        { code: 'W2', hasExceptionBranch: false },
      ]),
    ).toBe('Mã: W1, Có nhánh ngoại lệ: Có; Mã: W2, Có nhánh ngoại lệ: Không');
  });

  it('enum có nhãn theo field, id âm là id tạm, chuỗi thường giữ nguyên', () => {
    expect(readable('PermissionReport', 'reportType')).toBe('Báo cáo phân quyền');
    expect(readable(-3, 'TeamId')).toBe('(chưa có id)');
    expect(readable('{không phải json', 'Name')).toBe('{không phải json');
    expect(readable(null)).toBeNull();
  });
});
