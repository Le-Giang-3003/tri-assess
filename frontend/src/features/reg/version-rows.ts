// Dòng đang sửa của hai trình soạn phiếu (VersionEditors) và cách đổi chúng thành body gửi API.

import type { ChangeInput, FeatureInput } from './api/reg-api';
import type { RegistrationChangeType } from './types';

export const emptyFeature = (): FeatureInput => ({
  code: '',
  title: '',
  actorName: '',
  priority: 'Must',
  isOutOfScope: false,
});

export interface ChangeRow {
  changeType: RegistrationChangeType;
  description: string;
  reasonActionItemId: string;
  reference: string;
}

export const emptyChange = (): ChangeRow => ({
  changeType: 'Modified',
  description: '',
  reasonActionItemId: '',
  reference: '',
});

/** Dòng thiếu cả mã mục cần xử lý lẫn căn cứ — server từ chối cả request, nên chặn trước. */
export const changeMissingReason = (r: ChangeRow) =>
  !(Number(r.reasonActionItemId) > 0) && !r.reference.trim();

export const toChangeInput = (r: ChangeRow): ChangeInput => ({
  changeType: r.changeType,
  description: r.description.trim(),
  reasonActionItemId: Number(r.reasonActionItemId) > 0 ? Number(r.reasonActionItemId) : undefined,
  reference: r.reference.trim() || undefined,
});
