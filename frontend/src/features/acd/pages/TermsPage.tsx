import { CircleCheck, Lock, Plus } from 'lucide-react';
import { type FormEvent, useState } from 'react';

import { Missing, Note, StatusTag } from '@/components/common/DataList';
import { Checkbox, Field, Select } from '@/components/common/Field';
import { InlineConfirm } from '@/components/common/InlineConfirm';
import { Loaded, Page } from '@/components/common/Page';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Section } from '@/components/common/Section';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { formatCount, formatDate, formatDateTime, fromVnInput, toVnInput } from '@/lib/format';
import { cn, formText } from '@/lib/utils';

import {
  type TermBody,
  useCreateTerm,
  useDeleteTerm,
  useOgaComponents,
  useSaveOgaComponents,
  useUpdateTerm,
} from '../api/acd-api';
import { useSelectedTerm } from '../hooks/useSelectedTerm';
import { TERM_STATUS_LABEL } from '../labels';
import type { OgaComponentSet, Term, TermStatus } from '../types';

const TERM_MESSAGES = {
  TERM_CODE_TAKEN: 'Mã kỳ này đã có.',
  BASELINE_DEADLINE_OUTSIDE_TERM: 'Hạn chốt baseline phải nằm trong khoảng ngày của kỳ.',
  TERM_HAS_TEAMS: 'Kỳ đã có nhóm nên không xoá được — đặt trạng thái "Đã đóng" thay vì xoá.',
};

const STATUSES: TermStatus[] = ['Upcoming', 'Active', 'Closed'];

/** Đọc form kỳ thành body: ô trống = không gửi (PATCH: không đổi). */
function readTerm(form: HTMLFormElement): TermBody {
  const f = new FormData(form);
  const get = (k: string) => formText(f, k) || undefined;
  return {
    code: get('code'),
    name: get('name'),
    startDate: get('startDate'),
    endDate: get('endDate'),
    baselineDeadline: fromVnInput(get('baselineDeadline') ?? ''),
    clearBaselineDeadline: f.get('clearBaselineDeadline') === 'on' || undefined,
    status: get('status') as TermStatus | undefined,
  };
}

function TermFields({ term }: { term?: Term }) {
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

function CreateTerm({ onDone }: { onDone: (term: Term) => void }) {
  const create = useCreateTerm();
  const submit = (e: FormEvent<HTMLFormElement>) => {
    e.preventDefault();
    void create.mutateAsync(readTerm(e.currentTarget)).then(onDone, () => undefined);
  };
  return (
    <form onSubmit={submit} className="border-border space-y-4 rounded-md border p-4">
      <p className="text-sm font-medium">Kỳ mới — tạo sẵn 7 phần OGA theo syllabus</p>
      <TermFields />
      {create.error && <ProblemNotice error={create.error} messages={TERM_MESSAGES} />}
      <Button type="submit" disabled={create.isPending} className="h-9 px-3">
        Tạo kỳ
      </Button>
    </form>
  );
}

function EditTerm({ term }: { term: Term }) {
  const update = useUpdateTerm(term.id);
  const remove = useDeleteTerm();
  const submit = (e: FormEvent<HTMLFormElement>) => {
    e.preventDefault();
    const body = readTerm(e.currentTarget);
    if (body.clearBaselineDeadline) delete body.baselineDeadline;
    update.mutate(body);
  };
  return (
    <form key={term.id} onSubmit={submit} className="space-y-4">
      <TermFields term={term} />
      {update.error && <ProblemNotice error={update.error} messages={TERM_MESSAGES} />}
      {update.isSuccess && <Note icon={CircleCheck}>Đã lưu kỳ {update.data.code}.</Note>}
      <div className="flex flex-wrap gap-2">
        <Button type="submit" disabled={update.isPending} className="h-9 px-3">
          Lưu kỳ
        </Button>
        {term.teamCount === 0 && (
          <InlineConfirm
            label="Xoá kỳ"
            confirmLabel={`Xoá ${term.code}`}
            consequence={`Xoá kỳ ${term.code} cùng chuỗi mốc và phần OGA của nó. Kỳ chưa có nhóm nào nên không mất dữ liệu sinh viên.`}
            pending={remove.isPending}
            onConfirm={() => remove.mutateAsync(term.id)}
          />
        )}
      </div>
      {remove.error && <ProblemNotice error={remove.error} messages={TERM_MESSAGES} />}
    </form>
  );
}

type OgaRow = { reportNo: number; name: string; weightPercent: string; minPartScore: string };

/** FR-ACD-07 · Bảy phần OGA: thay cả bộ, tổng trọng số phải đúng 100 trước khi gửi. */
function OgaEditor({ set, termId }: { set: OgaComponentSet; termId: number }) {
  const save = useSaveOgaComponents(termId);
  const [rows, setRows] = useState<OgaRow[]>(() =>
    set.components.map((c) => ({
      reportNo: c.reportNo,
      name: c.name,
      weightPercent: String(c.weightPercent),
      minPartScore: String(c.minPartScore),
    })),
  );
  const total = rows.reduce((sum, r) => sum + (Number(r.weightPercent) || 0), 0);
  // Tổng thập phân: so trong sai số để 33.33 + 33.33 + 33.34 vẫn là 100.
  const totalOk = Math.abs(total - 100) < 1e-6;
  const edit = (i: number, patch: Partial<OgaRow>) =>
    setRows(rows.map((r, j) => (j === i ? { ...r, ...patch } : r)));

  return (
    <div className="space-y-4">
      {set.isLocked && (
        <Note icon={Lock}>
          Kỳ đã có <span className="figures font-semibold">{formatCount(set.ogaScoreCount)}</span>{' '}
          điểm OGA nên bộ phần điểm bị khoá — sửa sẽ làm sai điểm đã nhập.
        </Note>
      )}
      <div className="-mx-4 overflow-x-auto px-4">
        <table className="w-full min-w-[460px] text-sm">
          <caption className="sr-only">Phần điểm OGA của kỳ</caption>
          <thead>
            <tr className="border-border text-muted-foreground border-b text-left text-xs">
              <th scope="col" className="w-12 py-2 pr-2 font-medium">
                Report
              </th>
              <th scope="col" className="px-2 py-2 font-medium">
                Tên
              </th>
              <th scope="col" className="w-24 px-2 py-2 text-right font-medium">
                Trọng số %
              </th>
              <th scope="col" className="w-24 py-2 pl-2 text-right font-medium">
                Điểm tối thiểu
              </th>
            </tr>
          </thead>
          <tbody>
            {rows.map((r, i) => (
              <tr key={r.reportNo} className="border-border border-b">
                <td className="figures py-1.5 pr-2">{r.reportNo}</td>
                <td className="px-2 py-1.5">
                  <Input
                    aria-label={`Tên phần ${r.reportNo}`}
                    value={r.name}
                    maxLength={100}
                    disabled={set.isLocked}
                    onChange={(e) => edit(i, { name: e.target.value })}
                    className="h-8"
                  />
                </td>
                <td className="px-2 py-1.5">
                  <Input
                    aria-label={`Trọng số phần ${r.reportNo}`}
                    type="number"
                    min={0}
                    max={100}
                    step="any"
                    value={r.weightPercent}
                    disabled={set.isLocked}
                    onChange={(e) => edit(i, { weightPercent: e.target.value })}
                    className="figures h-8 text-right"
                  />
                </td>
                <td className="py-1.5 pl-2">
                  <Input
                    aria-label={`Điểm tối thiểu phần ${r.reportNo}`}
                    type="number"
                    min={0}
                    max={10}
                    step="any"
                    value={r.minPartScore}
                    disabled={set.isLocked}
                    onChange={(e) => edit(i, { minPartScore: e.target.value })}
                    className="figures h-8 text-right"
                  />
                </td>
              </tr>
            ))}
          </tbody>
          <tfoot>
            <tr className="font-semibold">
              <th scope="row" colSpan={2} className="py-2.5 pr-2 text-left">
                Tổng trọng số
              </th>
              <td className={cn('figures px-2 py-2.5 text-right', !totalOk && 'text-destructive')}>
                {total}
              </td>
              <td />
            </tr>
          </tfoot>
        </table>
      </div>
      {!totalOk && !set.isLocked && (
        <p className="text-destructive text-xs">
          Tổng phải đúng 100 — đang lệch {Math.round((total - 100) * 100) / 100}.
        </p>
      )}
      {save.error && (
        <ProblemNotice
          error={save.error}
          messages={{
            OGA_WEIGHT_SUM_INVALID: 'Tổng trọng số khác 100.',
            OGA_COMPONENTS_LOCKED: 'Kỳ đã có điểm OGA nên không sửa được nữa.',
          }}
        />
      )}
      {save.isSuccess && <Note icon={CircleCheck}>Đã lưu bộ phần OGA.</Note>}
      {!set.isLocked && (
        <Button
          type="button"
          disabled={!totalOk || save.isPending || rows.some((r) => !r.name.trim())}
          onClick={() =>
            save.mutate(
              rows.map((r) => ({
                reportNo: r.reportNo,
                name: r.name.trim(),
                weightPercent: Number(r.weightPercent),
                minPartScore: Number(r.minPartScore),
              })),
            )
          }
          className="h-9 px-3"
        >
          Lưu phần OGA
        </Button>
      )}
    </div>
  );
}

/** SCR-15 · Kỳ học & phần OGA — FR-ACD-01, FR-ACD-07. */
export default function TermsPage() {
  const { terms, term, setTerm } = useSelectedTerm();
  const oga = useOgaComponents(term?.id);
  const [creating, setCreating] = useState(false);

  return (
    <Page
      title="Kỳ học & OGA"
      description="Một kỳ gom nhóm, chuỗi mốc và bảy phần điểm OGA. Hạn chốt baseline đặt ở đây; GVHD chốt phiếu đăng ký trước hạn đó."
      actions={
        <Button
          type="button"
          variant="outline"
          aria-expanded={creating}
          onClick={() => setCreating(!creating)}
          className="h-9 px-3"
        >
          <Plus aria-hidden="true" />
          {creating ? 'Đóng form tạo kỳ' : 'Tạo kỳ'}
        </Button>
      }
    >
      {creating && (
        <div className="mb-10 max-w-2xl">
          <CreateTerm
            onDone={(t) => {
              setCreating(false);
              setTerm(t.id);
            }}
          />
        </div>
      )}
      <Loaded query={terms} rows={5}>
        {(list) =>
          list.length === 0 ? (
            <p className="text-muted-foreground text-sm">
              Chưa có kỳ nào. Tạo kỳ đầu tiên để bắt đầu import và dựng chuỗi mốc.
            </p>
          ) : (
            <div className="grid grid-cols-1 gap-x-10 gap-y-12 xl:grid-cols-12">
              <Section id="terms" title="Các kỳ" aside="mới nhất trước" className="xl:col-span-12">
                <div className="-mx-4 overflow-x-auto px-4">
                  <table className="w-full min-w-[720px] text-sm">
                    <caption className="sr-only">Các kỳ học; chọn một kỳ để sửa</caption>
                    <thead>
                      <tr className="border-border text-muted-foreground border-b text-left text-xs">
                        <th scope="col" className="py-2 pr-3 font-medium">
                          Kỳ
                        </th>
                        <th scope="col" className="px-3 py-2 font-medium">
                          Thời gian
                        </th>
                        <th scope="col" className="px-3 py-2 font-medium">
                          Hạn baseline
                        </th>
                        <th scope="col" className="px-3 py-2 font-medium">
                          Trạng thái
                        </th>
                        <th scope="col" className="px-3 py-2 text-right font-medium">
                          Nhóm
                        </th>
                        <th scope="col" className="py-2 pl-3 text-right font-medium">
                          Mốc
                        </th>
                      </tr>
                    </thead>
                    <tbody>
                      {list.map((t) => (
                        <tr
                          key={t.id}
                          aria-current={t.id === term?.id ? 'true' : undefined}
                          className={cn('border-border border-b', t.id === term?.id && 'bg-accent')}
                        >
                          <td className="py-2.5 pr-3">
                            <button
                              type="button"
                              onClick={() => setTerm(t.id)}
                              className="text-left font-medium underline-offset-2 hover:underline"
                            >
                              <span className="figures">{t.code}</span> · {t.name}
                            </button>
                          </td>
                          <td className="figures px-3 py-2.5 whitespace-nowrap">
                            {formatDate(t.startDate)} – {formatDate(t.endDate)}
                          </td>
                          <td className="figures px-3 py-2.5 whitespace-nowrap">
                            {t.baselineDeadline ? (
                              formatDateTime(t.baselineDeadline)
                            ) : (
                              <Missing>Chưa đặt</Missing>
                            )}
                          </td>
                          <td className="px-3 py-2.5">
                            <StatusTag tone={t.status === 'Active' ? 'strong' : 'neutral'}>
                              {TERM_STATUS_LABEL[t.status]}
                            </StatusTag>
                          </td>
                          <td className="figures px-3 py-2.5 text-right">
                            {formatCount(t.teamCount)}
                          </td>
                          <td className="figures py-2.5 pl-3 text-right">
                            {formatCount(t.roundCount)}
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              </Section>
              {term && (
                <>
                  <Section id="term-edit" title={`Sửa kỳ ${term.code}`} className="xl:col-span-6">
                    <EditTerm term={term} />
                  </Section>
                  <Section
                    id="oga"
                    title="Phần điểm OGA"
                    aside={`kỳ ${term.code}`}
                    className="xl:col-span-6"
                  >
                    <Loaded query={oga} rows={7}>
                      {(set) => (
                        <OgaEditor
                          key={`${set.termId}-${set.components.map((c) => c.id).join()}`}
                          set={set}
                          termId={term.id}
                        />
                      )}
                    </Loaded>
                  </Section>
                </>
              )}
            </div>
          )
        }
      </Loaded>
    </Page>
  );
}
