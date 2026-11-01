import { Checkbox, Field, Select } from '@/components/common/Field';
import { Input } from '@/components/ui/input';
import { toVnInput } from '@/lib/format';

import { TERM_STATUS_LABEL } from '../labels';
import type { Term, TermStatus } from '../types';

const STATUSES: TermStatus[] = ['Upcoming', 'Active', 'Closed'];

/** Ô nhập của kỳ — FR-ACD-01. Không có `term` là form tạo (thêm ô mã kỳ, bắt buộc đủ). */
export function TermFields({ term }: { term?: Term }) {
  return (
    <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
      {!term && (
        <Field label="Mã kỳ" hint="Tối đa 10 chữ và số, ví dụ SP27">
          {(a) => (
            <Input
              {...a}
              name="code"
              required
              maxLength={10}
              pattern="[A-Za-z0-9]+"
              className="figures h-9 uppercase"
            />
          )}
        </Field>
      )}
      <Field label="Tên kỳ" className={term ? 'sm:col-span-2' : undefined}>
        {(a) => (
          <Input
            {...a}
            name="name"
            required={!term}
            maxLength={100}
            defaultValue={term?.name}
            className="h-9"
          />
        )}
      </Field>
      <Field label="Bắt đầu">
        {(a) => (
          <Input
            {...a}
            type="date"
            name="startDate"
            required={!term}
            defaultValue={term?.startDate}
            className="figures h-9"
          />
        )}
      </Field>
      <Field label="Kết thúc">
        {(a) => (
          <Input
            {...a}
            type="date"
            name="endDate"
            required={!term}
            defaultValue={term?.endDate}
            className="figures h-9"
          />
        )}
      </Field>
      <Field
        label="Hạn chốt baseline (giờ Việt Nam)"
        hint="GVHD chỉ chốt baseline phiếu đăng ký trước hạn này"
      >
        {(a) => (
          <Input
            {...a}
            type="datetime-local"
            name="baselineDeadline"
            defaultValue={toVnInput(term?.baselineDeadline)}
            className="figures h-9"
          />
        )}
      </Field>
      <Field label="Trạng thái">
        {(a) => (
          <Select {...a} name="status" defaultValue={term?.status ?? 'Upcoming'}>
            {STATUSES.map((s) => (
              <option key={s} value={s}>
                {TERM_STATUS_LABEL[s]}
              </option>
            ))}
          </Select>
        )}
      </Field>
      {term?.baselineDeadline && (
        <Checkbox
          name="clearBaselineDeadline"
          label="Gỡ hạn chốt baseline"
          className="sm:col-span-2"
        />
      )}
    </div>
  );
}
