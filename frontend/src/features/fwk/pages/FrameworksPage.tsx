import { Plus, Search } from 'lucide-react';
import { type FormEvent, useState } from 'react';
import { Link, useNavigate, useSearchParams } from 'react-router';

import { Missing, Note } from '@/components/common/DataList';
import { Field, Select } from '@/components/common/Field';
import { Loaded, Page } from '@/components/common/Page';
import { Pager } from '@/components/common/Pager';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { ROUTES } from '@/constants/routes';
import { formatCount, formatShortDateTime } from '@/lib/format';
import { ApiError } from '@/lib/problem-details';
import { formText } from '@/lib/utils';

import { useCreateFramework, useFrameworks } from '../api/fwk-api';
import { fieldError, parseDecimal } from '../claim-form';
import { FrameworkStatusTag } from '../components/FrameworkStatusTag';
import {
  FRAMEWORK_MILESTONE_TYPE_LABEL,
  FRAMEWORK_MILESTONE_TYPES,
  FRAMEWORK_STATUS_LABEL,
  FWK_MESSAGES,
} from '../labels';
import type {
  FrameworkListItem,
  FrameworkQuery,
  FrameworkStatus,
  MilestoneTypeWithFramework,
} from '../types';

const PAGE_SIZE = 25;
const STATUSES = Object.keys(FRAMEWORK_STATUS_LABEL) as FrameworkStatus[];

const SORTS: Array<[string, string]> = [
  ['', 'Theo mã — bản mới nhất trên'],
  ['-publishedAt', 'Publish gần nhất'],
  ['-createdAt', 'Tạo gần nhất'],
  ['code', 'Mã A → Z'],
];

/** Bộ lọc sống trên URL: quay lại từ SCR-18 vẫn giữ đúng chỗ đang tra. */
function readQuery(params: URLSearchParams): FrameworkQuery {
  return {
    q: params.get('q') || undefined,
    milestoneType: (params.get('milestoneType') as MilestoneTypeWithFramework | null) || undefined,
    status: (params.get('status') as FrameworkStatus | null) || undefined,
    sort: params.get('sort') || undefined,
    page: Number(params.get('page')) || 1,
    pageSize: PAGE_SIZE,
  };
}

/** FR-FWK-01 · Khung mới luôn là v1, Nháp, chưa có nhận định nào. */
function CreateFramework({ onCancel }: { onCancel: () => void }) {
  const create = useCreateFramework();
  const navigate = useNavigate();
  const [type, setType] = useState<MilestoneTypeWithFramework>('ScopeReview');
  const defense = type === 'DefenseCommittee';
  const taken =
    create.error instanceof ApiError && create.error.code === 'FRAMEWORK_CODE_VERSION_TAKEN';
  const code = taken ? create.error?.problem.frameworkCode : undefined;
  const takenCode = typeof code === 'string' ? code : '';

  const submit = (e: FormEvent<HTMLFormElement>) => {
    e.preventDefault();
    const f = new FormData(e.currentTarget);
    void create
      .mutateAsync({
        code: formText(f, 'code'),
        milestoneType: type,
        name: formText(f, 'name'),
        sourceDocument: formText(f, 'sourceDocument') || undefined,
        passScoreThreshold: defense
          ? (parseDecimal(formText(f, 'passScoreThreshold')) ?? undefined)
          : undefined,
      })
      .then(
        (fw) => navigate(ROUTES.pmFramework(fw.id)),
        () => undefined,
      );
  };

  return (
    <form
      onSubmit={submit}
      className="border-border mb-10 max-w-3xl space-y-4 rounded-md border p-4"
    >
      <p className="text-sm font-medium">
        Khung mới — phiên bản 1, trạng thái Nháp, chưa có nhận định. Thêm nhận định ở màn soạn.
      </p>
      <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
        <Field
          label="Mã khung"
          hint="Ví dụ SE-DEFENSE-1.2. Lưu chữ hoa; không đổi được sau khi tạo"
          error={
            taken ? FWK_MESSAGES.FRAMEWORK_CODE_VERSION_TAKEN : fieldError(create.error, 'code')
          }
        >
          {(a) => (
            <Input
              {...a}
              name="code"
              required
              maxLength={30}
              pattern="[A-Za-z0-9][A-Za-z0-9.\-]*"
              spellCheck={false}
              className="figures h-9 uppercase"
            />
          )}
        </Field>
        <Field label="Loại mốc" hint="Quyết định bộ luật của cả khung; không đổi được sau khi tạo">
          {(a) => (
            <Select
              {...a}
              value={type}
              onChange={(e) => setType(e.target.value as MilestoneTypeWithFramework)}
            >
              {FRAMEWORK_MILESTONE_TYPES.map((t) => (
                <option key={t} value={t}>
                  {FRAMEWORK_MILESTONE_TYPE_LABEL[t]}
                </option>
              ))}
            </Select>
          )}
        </Field>
        <Field label="Tên" error={fieldError(create.error, 'name')}>
          {(a) => <Input {...a} name="name" required maxLength={200} className="h-9" />}
        </Field>
        <Field label="Văn bản căn cứ" hint='Tuỳ chọn, ví dụ "Syllabus SEP490 ID 14085"'>
          {(a) => <Input {...a} name="sourceDocument" maxLength={300} className="h-9" />}
        </Field>
        {defense && (
          <Field
            label="Ngưỡng điểm tổng để Đạt"
            hint="Chỉ khung Hội đồng bảo vệ; để trống rồi đặt sau cũng được"
            error={fieldError(create.error, 'passScoreThreshold')}
          >
            {(a) => (
              <Input
                {...a}
                name="passScoreThreshold"
                type="number"
                step="any"
                min={0}
                inputMode="decimal"
                className="figures h-9"
              />
            )}
          </Field>
        )}
      </div>
      {taken && (
        <p className="text-sm">
          Muốn đổi tiêu chí của mã đó?{' '}
          <Link
            to={`${ROUTES.pmFrameworks}?q=${encodeURIComponent(takenCode)}`}
            onClick={onCancel}
            className="underline underline-offset-2 hover:no-underline"
          >
            Mở các phiên bản của nó
          </Link>{' '}
          rồi tạo phiên bản mới.
        </p>
      )}
      {create.error && !taken && <ProblemNotice error={create.error} messages={FWK_MESSAGES} />}
      <div className="flex gap-2">
        <Button type="submit" disabled={create.isPending} className="h-9 px-3">
          Tạo khung
        </Button>
        <Button type="button" variant="outline" onClick={onCancel} className="h-9 px-3">
          Huỷ
        </Button>
      </div>
    </form>
  );
}

function Count({ value, empty }: { value: number; empty?: boolean }) {
  return empty ? <Missing>—</Missing> : <span className="figures">{formatCount(value)}</span>;
}

function PublishedAt({ value }: { value: string | null }) {
  return value ? (
    <span className="figures whitespace-nowrap">{formatShortDateTime(value)}</span>
  ) : (
    <Missing>Chưa publish</Missing>
  );
}

function FrameworkLink({ f }: { f: FrameworkListItem }) {
  return (
    <Link
      to={ROUTES.pmFramework(f.id)}
      className="figures font-medium whitespace-nowrap underline-offset-2 hover:underline"
    >
      {f.code} v{f.version}
    </Link>
  );
}

/** SCR-17 · Khung đánh giá — FR-FWK-01, 04, 05. Mở một khung để soạn (SCR-18). */
export default function FrameworksPage() {
  const [params, setParams] = useSearchParams();
  const query = readQuery(params);
  const frameworks = useFrameworks(query);
  const [adding, setAdding] = useState(false);
  const filtered = !!(query.q || query.milestoneType || query.status);

  const apply = (e: FormEvent<HTMLFormElement>) => {
    e.preventDefault();
    const next = new URLSearchParams();
    for (const [key, value] of new FormData(e.currentTarget)) {
      if (typeof value === 'string' && value.trim()) next.set(key, value.trim());
    }
    setParams(next);
  };
  const goPage = (page: number) => {
    const next = new URLSearchParams(params);
    next.set('page', String(page));
    setParams(next);
  };

  return (
    <Page
      title="Khung đánh giá"
      description="Mỗi khung là một phiên bản bất biến của bộ tiêu chí cho một loại mốc. Đã publish thì chỉ đọc; đổi tiêu chí bằng cách tạo phiên bản mới."
      actions={
        <Button
          type="button"
          variant="outline"
          aria-expanded={adding}
          onClick={() => setAdding(!adding)}
          className="h-9 px-3"
        >
          <Plus aria-hidden="true" />
          Tạo khung
        </Button>
      }
    >
      {adding && <CreateFramework onCancel={() => setAdding(false)} />}

      <form
        key={params.toString()}
        onSubmit={apply}
        role="search"
        aria-label="Lọc khung đánh giá"
        className="grid grid-cols-1 gap-3 sm:grid-cols-3 xl:grid-cols-[minmax(0,2fr)_repeat(2,minmax(0,1fr))_minmax(0,1.5fr)_auto] xl:items-end"
      >
        <Field label="Tìm" className="sm:col-span-3 xl:col-span-1">
          {(a) => (
            <Input
              {...a}
              name="q"
              defaultValue={query.q}
              maxLength={100}
              placeholder="Mã hoặc tên khung"
              className="h-9"
            />
          )}
        </Field>
        <Field label="Loại mốc">
          {(a) => (
            <Select {...a} name="milestoneType" defaultValue={query.milestoneType ?? ''}>
              <option value="">Mọi loại mốc</option>
              {FRAMEWORK_MILESTONE_TYPES.map((t) => (
                <option key={t} value={t}>
                  {FRAMEWORK_MILESTONE_TYPE_LABEL[t]}
                </option>
              ))}
            </Select>
          )}
        </Field>
        <Field label="Trạng thái">
          {(a) => (
            <Select {...a} name="status" defaultValue={query.status ?? ''}>
              <option value="">Mọi trạng thái</option>
              {STATUSES.map((s) => (
                <option key={s} value={s}>
                  {FRAMEWORK_STATUS_LABEL[s]}
                </option>
              ))}
            </Select>
          )}
        </Field>
        <Field label="Sắp xếp">
          {(a) => (
            <Select {...a} name="sort" defaultValue={query.sort ?? ''}>
              {SORTS.map(([value, label]) => (
                <option key={value} value={value}>
                  {label}
                </option>
              ))}
            </Select>
          )}
        </Field>
        <Button type="submit" variant="outline" className="h-9 px-3 sm:col-span-3 sm:justify-self-start xl:col-span-1">
          <Search aria-hidden="true" />
          Lọc
        </Button>
      </form>

      <div className="mt-8">
        <Loaded query={frameworks} rows={8} messages={FWK_MESSAGES}>
          {({ items, pagination }) =>
            items.length === 0 ? (
              filtered ? (
                <p className="text-muted-foreground border-border border-t py-6 text-sm">
                  Không có khung nào khớp bộ lọc.
                </p>
              ) : (
                <Note>
                  Chưa có khung nào. Hệ thống thường có sẵn ba khung Nháp của Fall 2026 (Review 1,
                  Review 2, Hội đồng 1.1); khung Hội đồng bảo vệ thì tạo bằng nút &ldquo;Tạo
                  khung&rdquo;.
                </Note>
              )
            ) : (
              <>
                {/* Dưới sm: danh sách hai tầng — bảng tám cột không vừa 360px (NFR-16). */}
                <ul className="divide-border border-border divide-y border-y sm:hidden">
                  {items.map((f) => (
                    <li key={f.id} className="space-y-1 py-2.5 text-sm">
                      <p className="flex flex-wrap items-center gap-2">
                        <FrameworkLink f={f} />
                        <FrameworkStatusTag status={f.status} />
                      </p>
                      <p>{f.name}</p>
                      <p className="text-muted-foreground text-xs">
                        {FRAMEWORK_MILESTONE_TYPE_LABEL[f.milestoneType]} ·{' '}
                        <span className="figures">{f.claimCount}</span> nhận định ·{' '}
                        <span className="figures">{f.usedByRoundCount}</span> mốc dùng
                      </p>
                      <Link
                        to={ROUTES.frameworkHistory(f.id)}
                        className="text-xs underline underline-offset-2 hover:no-underline"
                      >
                        Lịch sử
                      </Link>
                    </li>
                  ))}
                </ul>
                <div className="-mx-4 hidden overflow-x-auto px-4 sm:block">
                  <table className="w-full min-w-[880px] text-sm">
                    <caption className="sr-only">Khung đánh giá khớp bộ lọc</caption>
                    <thead>
                      <tr className="border-border text-muted-foreground border-b text-left text-xs">
                        <th scope="col" className="py-2 pr-3 font-medium">
                          Khung
                        </th>
                        <th scope="col" className="w-[32%] px-3 py-2 font-medium">
                          Tên
                        </th>
                        <th scope="col" className="px-3 py-2 text-right font-medium">
                          Nhận định
                        </th>
                        <th scope="col" className="px-3 py-2 text-right font-medium">
                          Thành phần điểm
                        </th>
                        <th scope="col" className="px-3 py-2 text-right font-medium">
                          Mốc dùng
                        </th>
                        <th scope="col" className="px-3 py-2 font-medium">
                          Trạng thái
                        </th>
                        <th scope="col" className="px-3 py-2 font-medium">
                          Publish lúc
                        </th>
                        <th scope="col" className="py-2 pl-3">
                          <span className="sr-only">Lịch sử</span>
                        </th>
                      </tr>
                    </thead>
                    <tbody>
                      {items.map((f) => (
                        <tr
                          key={f.id}
                          className="border-border hover:bg-accent/60 border-b align-top"
                        >
                          <td className="py-2.5 pr-3">
                            <FrameworkLink f={f} />
                          </td>
                          <td className="max-w-0 px-3 py-2.5">
                            <span className="block truncate" title={f.name}>
                              {f.name}
                            </span>
                            <span className="text-muted-foreground block text-xs">
                              {FRAMEWORK_MILESTONE_TYPE_LABEL[f.milestoneType]}
                            </span>
                          </td>
                          <td className="px-3 py-2.5 text-right">
                            <Count value={f.claimCount} />
                          </td>
                          <td className="px-3 py-2.5 text-right">
                            <Count
                              value={f.scoreComponentCount}
                              empty={f.milestoneType !== 'DefenseCommittee'}
                            />
                          </td>
                          <td className="px-3 py-2.5 text-right">
                            <Count value={f.usedByRoundCount} />
                          </td>
                          <td className="px-3 py-2.5">
                            <FrameworkStatusTag status={f.status} />
                          </td>
                          <td className="px-3 py-2.5">
                            <PublishedAt value={f.publishedAt} />
                          </td>
                          <td className="py-2.5 pl-3 text-right">
                            <Link
                              to={ROUTES.frameworkHistory(f.id)}
                              className="underline-offset-2 hover:underline"
                            >
                              Lịch sử
                            </Link>
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
                <Pager pagination={pagination} onPage={goPage} />
              </>
            )
          }
        </Loaded>
      </div>
    </Page>
  );
}
