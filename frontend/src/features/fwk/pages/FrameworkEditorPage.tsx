import { CircleCheck, History, Lock, Plus } from 'lucide-react';
import { type FormEvent, useEffect, useRef, useState } from 'react';
import {
  Link,
  useBeforeUnload,
  useBlocker,
  useLocation,
  useParams,
  useSearchParams,
} from 'react-router';

import { Missing, Note, Row } from '@/components/common/DataList';
import { Field } from '@/components/common/Field';
import { Loaded, Page } from '@/components/common/Page';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Section } from '@/components/common/Section';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { ROUTES } from '@/constants/routes';
import { formatDateTime } from '@/lib/format';
import { formText } from '@/lib/utils';

import { useClaims, useFramework, useScoreComponents, useUpdateFramework } from '../api/fwk-api';
import { fieldError, parseDecimal } from '../claim-form';
import { ClaimDialog } from '../components/ClaimDialog';
import { ClaimEditor } from '../components/ClaimEditor';
import { ClaimLedger } from '../components/ClaimLedger';
import { FrameworkStatusTag } from '../components/FrameworkStatusTag';
import { NewVersionAction } from '../components/NewVersionAction';
import { PublishPanel } from '../components/PublishPanel';
import { ScoreComponentsEditor } from '../components/ScoreComponentsEditor';
import { FRAMEWORK_MILESTONE_TYPE_LABEL, FWK_MESSAGES } from '../labels';
import type { Framework, UpdateFrameworkBody } from '../types';

/** FR-FWK-01 · Tên, căn cứ, ngưỡng điểm tổng. Mã và loại mốc không sửa được. */
function FrameworkInfo({ framework }: { framework: Framework }) {
  const update = useUpdateFramework(framework.id);
  const submit = (e: FormEvent<HTMLFormElement>) => {
    e.preventDefault();
    const f = new FormData(e.currentTarget);
    const name = formText(f, 'name');
    const source = formText(f, 'sourceDocument');
    const body: UpdateFrameworkBody = {
      name: name !== framework.name ? name : undefined,
      // PATCH: `null` là "không đổi", nên gỡ một giá trị phải đi bằng cờ `clear*`.
      sourceDocument: source && source !== framework.sourceDocument ? source : undefined,
      clearSourceDocument: !source && framework.sourceDocument !== null ? true : undefined,
    };
    if (framework.allowsScoreComponents) {
      const threshold = parseDecimal(formText(f, 'passScoreThreshold'));
      if (threshold === null && framework.passScoreThreshold !== null) {
        body.clearPassScoreThreshold = true;
      } else if (threshold !== null && threshold !== framework.passScoreThreshold) {
        body.passScoreThreshold = threshold;
      }
    }
    void update.mutateAsync(body).catch(() => undefined);
  };

  return (
    <form onSubmit={submit} className="flex flex-col gap-4">
      <dl className="border-border border-t">
        <Row label="Mã">
          <span className="figures">
            {framework.code} v{framework.version}
          </span>
        </Row>
        <Row label="Loại mốc">{FRAMEWORK_MILESTONE_TYPE_LABEL[framework.milestoneType]}</Row>
        <Row label="Thay thế">
          {framework.supersedesFrameworkId ? (
            <Link
              to={ROUTES.pmFramework(framework.supersedesFrameworkId)}
              className="underline underline-offset-2 hover:no-underline"
            >
              Phiên bản trước
            </Link>
          ) : (
            <Missing>Bản đầu tiên của mã này</Missing>
          )}
        </Row>
        <Row label="Tạo lúc">
          <span className="figures">{formatDateTime(framework.createdAt)}</span>
        </Row>
      </dl>
      <fieldset
        disabled={!framework.isEditable}
        className="grid min-w-0 grid-cols-1 gap-4 sm:grid-cols-2"
      >
        <Field label="Tên" error={fieldError(update.error, 'name')} className="sm:col-span-2">
          {(a) => (
            <Input
              {...a}
              name="name"
              required
              maxLength={200}
              defaultValue={framework.name}
              className="h-9"
            />
          )}
        </Field>
        <Field
          label="Văn bản căn cứ"
          hint="Xoá trống để gỡ"
          error={fieldError(update.error, 'sourceDocument')}
          // Không có ô ngưỡng điểm bên cạnh thì chiếm cả hàng, khỏi cắt tên văn bản.
          className={framework.allowsScoreComponents ? undefined : 'sm:col-span-2'}
        >
          {(a) => (
            <Input
              {...a}
              name="sourceDocument"
              maxLength={300}
              defaultValue={framework.sourceDocument ?? ''}
              className="h-9"
            />
          )}
        </Field>
        {framework.allowsScoreComponents && (
          <Field
            label="Ngưỡng điểm tổng để Đạt"
            hint="Xoá trống để gỡ"
            error={fieldError(update.error, 'passScoreThreshold')}
          >
            {(a) => (
              <Input
                {...a}
                name="passScoreThreshold"
                type="number"
                step="any"
                min={0}
                inputMode="decimal"
                defaultValue={framework.passScoreThreshold ?? ''}
                className="figures h-9"
              />
            )}
          </Field>
        )}
      </fieldset>
      {update.error && <ProblemNotice error={update.error} messages={FWK_MESSAGES} />}
      {framework.isEditable && (
        <div className="flex flex-wrap items-center gap-2">
          <Button type="submit" variant="default" disabled={update.isPending}>
            Lưu thông tin khung
          </Button>
          {update.isSuccess && !update.isPending && (
            <span className="text-muted-foreground text-xs">Đã lưu.</span>
          )}
        </div>
      )}
    </form>
  );
}

/** Bộ nhận định; nhận định đang mở nằm trên URL (`?claim=A1`) để link từ danh sách chặn mở thẳng được. */
function Claims({ framework }: { framework: Framework }) {
  const claims = useClaims(framework.id);
  const [params, setParams] = useSearchParams();
  const [adding, setAdding] = useState(false);

  // Editor nào còn thay đổi chưa lưu (khoá: 'new' hoặc id nhận định). Một Map sống suốt trang chứ
  // không phải state: blocker đọc nó đúng lúc điều hướng, kể cả ngay sau khi editor vừa báo "đã lưu",
  // và báo cáo không làm trang vẽ lại.
  const [dirty] = useState(() => new Map<string, boolean>());
  const reportDirty = (key: string) => (d: boolean) => void dirty.set(key, d);
  const anyDirty = () => [...dirty.values()].some(Boolean);
  const blocker = useBlocker(anyDirty);
  useBeforeUnload((e) => {
    if (anyDirty()) e.preventDefault();
  });
  const blockedRef = useRef<HTMLParagraphElement>(null);
  useEffect(() => {
    if (blocker.state === 'blocked') blockedRef.current?.focus();
  }, [blocker.state]);

  const openCode = params.get('claim');
  const open = (code: string | null) => {
    const next = new URLSearchParams(params);
    if (code) next.set('claim', code);
    else next.delete('claim');
    setParams(next, { replace: true });
  };

  // Đặt trong popup đang mở: popup modal chặn mọi thứ phía sau, để ở trang thì không bấm được.
  const notice = blocker.state === 'blocked' && (
    <div
      role="group"
      aria-label="Thay đổi chưa lưu"
      className="border-border bg-background space-y-3 rounded-md border px-3 py-3"
    >
      <p ref={blockedRef} tabIndex={-1} className="max-w-[64ch] text-sm outline-none">
        Còn nhận định đang sửa mà chưa lưu. Đi tiếp sẽ bỏ các thay đổi đó.
      </p>
      <div className="flex flex-wrap gap-2">
        <Button type="button" variant="destructive" onClick={() => blocker.proceed()}>
          Bỏ thay đổi và đi tiếp
        </Button>
        <Button type="button" variant="outline" onClick={() => blocker.reset()}>
          Ở lại sửa tiếp
        </Button>
      </div>
    </div>
  );

  return (
    <Section
      id="claims"
      title="Nhận định"
      aside={claims.data ? `${claims.data.length} nhận định` : undefined}
      className="xl:col-span-12"
    >
      <div className="space-y-4">
        {framework.isEditable && (
          <Button type="button" variant="create" onClick={() => setAdding(true)}>
            <Plus aria-hidden="true" />
            Thêm nhận định
          </Button>
        )}
        {adding && (
          <ClaimDialog
            title="Thêm nhận định"
            onClose={() => {
              if (!dirty.get('new')) setAdding(false);
            }}
          >
            {notice}
            <ClaimEditor
              framework={framework}
              onDirtyChange={reportDirty('new')}
              onClose={() => setAdding(false)}
              onCreated={(code) => {
                setAdding(false);
                open(code);
              }}
            />
          </ClaimDialog>
        )}
        <Loaded query={claims} rows={8} messages={FWK_MESSAGES}>
          {(list) =>
            list.length === 0 ? (
              <Note>
                Khung chưa có nhận định nào. Khung không có nhận định thì không publish được.
              </Note>
            ) : (
              <ClaimLedger
                framework={framework}
                claims={list}
                openCode={openCode}
                notice={adding ? null : notice}
                onToggle={(code) => open(openCode === code ? null : code)}
                editor={(c) => (
                  <ClaimEditor
                    key={c.id}
                    framework={framework}
                    claim={c}
                    onDirtyChange={reportDirty(String(c.id))}
                    onClose={() => open(null)}
                  />
                )}
              />
            )
          }
        </Loaded>
      </div>
    </Section>
  );
}

function ScoreMatrix({ frameworkId }: { frameworkId: number }) {
  const set = useScoreComponents(frameworkId);
  return (
    <Section
      id="scores"
      title="Ma trận điểm"
      aside={set.data ? `${set.data.components.length} thành phần` : undefined}
      className="xl:col-span-12"
    >
      <Loaded query={set} rows={4} messages={FWK_MESSAGES}>
        {(s) => <ScoreComponentsEditor set={s} />}
      </Loaded>
    </Section>
  );
}

function Editor({ framework }: { framework: Framework }) {
  const copied = (useLocation().state as { copied?: string } | null)?.copied;
  return (
    <div className="space-y-6">
      {(copied || !framework.isEditable || framework.usedByRoundCount > 0) && (
        <div className="max-w-3xl space-y-3">
          {copied && (
            <Note icon={CircleCheck} dismissible>
              {copied}
            </Note>
          )}
          {!framework.isEditable && (
            <Note icon={Lock} dismissible>
              {framework.status === 'Published' ? 'Đã publish' : 'Đã lưu trữ'}
              {framework.publishedAt && (
                <>
                  {' '}
                  ngày <span className="figures">{formatDateTime(framework.publishedAt)}</span>
                </>
              )}
              {framework.publishedByName && <> bởi {framework.publishedByName}</>} — khung chỉ đọc.
              Muốn đổi tiêu chí, tạo phiên bản mới.
            </Note>
          )}
          {framework.usedByRoundCount > 0 && (
            <Note dismissible>
              Đang được <span className="figures">{framework.usedByRoundCount}</span> mốc dùng — xem
              ở{' '}
              <Link
                to={ROUTES.frameworkHistory(framework.id)}
                className="underline underline-offset-2 hover:no-underline"
              >
                Lịch sử tiêu chí
              </Link>
              .
            </Note>
          )}
          {!framework.isEditable && <NewVersionAction framework={framework} />}
        </div>
      )}
      <div className="grid grid-cols-1 items-stretch gap-6 xl:grid-cols-12">
        <Section id="info" title="Thông tin khung" className="xl:col-span-7">
          <FrameworkInfo key={framework.id} framework={framework} />
        </Section>
        <Section
          id="publish"
          title="Publish"
          hint={framework.status === 'Draft' ? 'cửa một chiều' : undefined}
          className="xl:col-span-5"
        >
          <PublishPanel framework={framework} />
        </Section>
        <Claims framework={framework} />
        {framework.allowsScoreComponents && <ScoreMatrix frameworkId={framework.id} />}
      </div>
    </div>
  );
}

/** SCR-18 · Soạn khung đánh giá — FR-FWK-01…05. */
export default function FrameworkEditorPage() {
  const id = Number(useParams().id);
  const framework = useFramework(id);
  const f = framework.data;
  const state = useLocation().state as { frameworkSearch?: unknown } | null;
  const search = typeof state?.frameworkSearch === 'string' ? state.frameworkSearch : '';

  return (
    <Page
      className="fwk-workspace"
      back={{ to: `${ROUTES.pmFrameworks}${search ? `?${search}` : ''}`, label: 'Khung đánh giá' }}
      title={
        f ? (
          <span className="figures">
            {f.code} v{f.version}
          </span>
        ) : (
          'Khung đánh giá'
        )
      }
      description={
        f && (
          <span className="inline-flex flex-wrap items-center gap-x-2 gap-y-1">
            {f.name} · {FRAMEWORK_MILESTONE_TYPE_LABEL[f.milestoneType]}
            <FrameworkStatusTag status={f.status} />
          </span>
        )
      }
      actions={
        f && (
          <Button asChild variant="outline">
            <Link to={ROUTES.frameworkHistory(f.id)}>
              <History aria-hidden="true" />
              Lịch sử tiêu chí
            </Link>
          </Button>
        )
      }
    >
      <Loaded query={framework} rows={10} messages={FWK_MESSAGES}>
        {(fw) => <Editor key={fw.id} framework={fw} />}
      </Loaded>
    </Page>
  );
}
