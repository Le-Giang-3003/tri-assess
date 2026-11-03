// Hợp đồng của trang chủ theo role (SCR-03) — mỗi module gắn panel của mình vào dashboard của role
// cần nó. Sổ đăng ký ở `app/dashboard/registry.ts`.

import type { ComponentType } from 'react';

import type { AccountRole } from './auth';

/** Mã module ba chữ của SRS — khớp tên thư mục `features/<mã>`. */
export type ModuleCode =
  'AUTH' | 'USR' | 'ACD' | 'REG' | 'FWK' | 'SCH' | 'EVD' | 'OBS' | 'AI' | 'ANL' | 'TRI' | 'RPT';

/** Số cột panel chiếm trên lưới 12 cột từ `xl`; dưới `xl` mọi panel một cột. */
export type PanelSpan = 4 | 5 | 6 | 7 | 8 | 12;

interface PanelBase {
  /** Duy nhất trong một dashboard — thành `id` của khu, dùng làm neo `#id`. */
  id: string;
  title: string;
  module: ModuleCode;
  /** Mã FR mà panel hiện dữ liệu của nó, ví dụ `['FR-RPT-01']`. */
  functions: string[];
}

/** Panel đã có dữ liệu thật. `Component` tự gọi API của module mình, không nhận props. */
export interface DashboardPanel extends PanelBase {
  /** Ghi chú ngắn bên phải tiêu đề (phạm vi dữ liệu). */
  aside?: string;
  span: PanelSpan;
  Component: ComponentType;
}

/** Panel đã biết sẽ có nhưng module chưa hiện thực — hiện thành một dòng "sẽ gắn" để người dùng biết. */
export interface PlannedPanel extends PanelBase {
  /** Khi module xong, panel này cho thấy gì. */
  description: string;
}

export interface DashboardDef {
  role: AccountRole;
  /** Tên của bảng trong ô chọn khi tài khoản giữ nhiều role. */
  label: string;
  title: string;
  description: string;
  panels: DashboardPanel[];
  planned: PlannedPanel[];
}
