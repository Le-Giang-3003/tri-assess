import { CircleCheck, Lock } from 'lucide-react';
import { type FormEvent, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router';

import { Missing, Note, Row, StatusTag } from '@/components/common/DataList';
import { InlineConfirm } from '@/components/common/InlineConfirm';
import { Loaded, Page } from '@/components/common/Page';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Section } from '@/components/common/Section';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { ROUTES } from '@/constants/routes';
import { formatCount, formatDate, formatDateTime } from '@/lib/format';
import { cn } from '@/lib/utils';

import {
  useDeleteTerm,
  useOgaComponents,
  useSaveOgaComponents,
  useTerm,
  useUpdateTerm,
} from '../api/acd-api';
import { TermFields } from '../components/TermFields';
import { TERM_MESSAGES, TERM_STATUS_LABEL } from '../labels';
import { readTerm } from '../term-form';
import type { OgaComponentSet, Term } from '../types';

function EditTerm({ term }: { term: Term }) {
  const update = useUpdateTerm(term.id);
  const remove = useDeleteTerm();
  const navigate = useNavigate();
  const submit = (e: FormEvent<HTMLFormElement>) => {
    e.preventDefault();
    const body = readTerm(e.currentTarget);
    if (body.clearBaselineDeadline) delete body.baselineDeadline;
    update.mutate(body);
  };
  return (
    <form onSubmit={submit} className="space-y-4">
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
            onConfirm={() =>
              remove.mutateAsync(term.id).then(() => navigate(ROUTES.pmTerms, { replace: true }))
            }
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

/** SCR-15 (chi tiết) · Một kỳ — FR-ACD-01 (`GET /terms/{id}`), FR-ACD-07; lối sang nhóm, mốc, import của kỳ. */
export default function TermDetailPage() {
  const id = Number(useParams().id);
  const term = useTerm(id);
  const oga = useOgaComponents(id);
  const t = term.data;
  // Các màn PM khác chọn kỳ qua `?term=` (useSelectedTerm).
  const inTerm = (path: string) => `${path}?term=${id}`;

  return (
    <Page
      back={{ to: ROUTES.pmTerms, label: 'Kỳ học & OGA' }}
      title={t ? `${t.code} · ${t.name}` : 'Kỳ học'}
      actions={
        t && (
          <>
            <Button asChild variant="outline" className="h-9 px-3">
              <Link to={inTerm(ROUTES.pmTeams)}>Nhóm</Link>
            </Button>
            <Button asChild variant="outline" className="h-9 px-3">
              <Link to={inTerm(ROUTES.pmMilestones)}>Chuỗi mốc</Link>
            </Button>
            <Button asChild variant="outline" className="h-9 px-3">
              <Link to={inTerm(ROUTES.pmImports)}>Import</Link>
            </Button>
          </>
        )
      }
    >
      <Loaded query={term} rows={8} messages={{ NOT_FOUND: 'Không có kỳ này.' }}>
        {(t) => (
          <div className="grid grid-cols-1 gap-x-10 gap-y-12 xl:grid-cols-12">
            <Section id="info" title="Thông tin" className="xl:col-span-5">
              <dl className="border-border border-t">
                <Row label="Trạng thái">
                  <StatusTag tone={t.status === 'Active' ? 'strong' : 'neutral'}>
                    {TERM_STATUS_LABEL[t.status]}
                  </StatusTag>
                </Row>
                <Row label="Thời gian">
                  <span className="figures">
                    {formatDate(t.startDate)} – {formatDate(t.endDate)}
                  </span>
                </Row>
                <Row label="Hạn chốt baseline">
                  {t.baselineDeadline ? (
                    <span className="figures">{formatDateTime(t.baselineDeadline)}</span>
                  ) : (
                    <Missing>Chưa đặt</Missing>
                  )}
                </Row>
                <Row label="AI">{t.aiEnabled ? 'Bật' : 'Tắt'}</Row>
                <Row label="Nhóm">
                  <span className="figures">{formatCount(t.teamCount)}</span>
                </Row>
                <Row label="Mốc">
                  <span className="figures">{formatCount(t.roundCount)}</span>
                </Row>
                <Row label="Tạo lúc">
                  <span className="figures">{formatDateTime(t.createdAt)}</span>
                </Row>
              </dl>
            </Section>
            <Section id="term-edit" title="Sửa kỳ" className="xl:col-span-7">
              <EditTerm term={t} />
            </Section>
            <Section
              id="oga"
              title="Phần điểm OGA"
              aside="bảy phần theo syllabus"
              className="xl:col-span-12"
            >
              <Loaded query={oga} rows={7}>
                {(set) => (
                  <OgaEditor
                    key={`${set.termId}-${set.components.map((c) => c.id).join()}`}
                    set={set}
                    termId={id}
                  />
                )}
              </Loaded>
            </Section>
          </div>
        )}
      </Loaded>
    </Page>
  );
}
