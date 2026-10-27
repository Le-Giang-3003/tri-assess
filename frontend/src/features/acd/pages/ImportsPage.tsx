import { FileUp, Info, LoaderCircle } from 'lucide-react';
import { type FormEvent, useState } from 'react';

import { Note, StatusTag } from '@/components/common/DataList';
import { Loaded, Page } from '@/components/common/Page';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Section } from '@/components/common/Section';
import { Button } from '@/components/ui/button';
import { useMe } from '@/features/auth/api/auth-api';
import { formatCount, formatDateTime } from '@/lib/format';
import { useSession } from '@/stores/session';

import { useImportBatch, useImports, useStartImport } from '../api/acd-api';
import { TermPicker } from '../components/TermPicker';
import { useSelectedTerm } from '../hooks/useSelectedTerm';
import { IMPORT_STATUS_LABEL } from '../labels';
import type { ImportBatch } from '../types';

const KINDS = {
  lecturers: {
    title: 'Giảng viên',
    required: ['email', 'lecturerCode', 'fullName'],
    optional: ['department'],
    note: 'Tạo hoặc cập nhật tài khoản giảng viên của kỳ.',
  },
  teams: {
    title: 'Nhóm và sinh viên',
    required: [
      'projectCode',
      'nameEn',
      'studentEmail',
      'studentCode',
      'studentFullName',
      'isLeader',
    ],
    optional: [
      'nameVi',
      'description',
      'major',
      'cohort',
      'supervisorEmail',
      'secondSupervisorEmail',
    ],
    note: 'Một dòng là một sinh viên; cột của nhóm lặp lại ở mọi dòng của nhóm. isLeader nhận true/false, 1/0, x, có/không.',
  },
} as const;
type Kind = keyof typeof KINDS;

const UPLOAD_MESSAGES = {
  IMPORT_FILE_REQUIRED: 'Chọn một file .xlsx hoặc .csv không rỗng.',
  UNSUPPORTED_MEDIA_TYPE: 'Chỉ nhận file .xlsx hoặc .csv.',
  PAYLOAD_TOO_LARGE: 'File lớn hơn 50 MB.',
};

const KIND_OF: Record<ImportBatch['importType'], string> = {
  LecturerList: 'Giảng viên',
  TeamList: 'Nhóm và sinh viên',
};

/** Kết quả một lần import. `Completed` không có nghĩa mọi dòng đều vào — luôn hiện dòng lỗi. */
function BatchResult({ batch }: { batch: ImportBatch }) {
  const wholeFile = batch.status === 'Failed';
  return (
    <div className="space-y-3">
      <p className="flex flex-wrap items-center gap-2 text-sm">
        <StatusTag tone={batch.status === 'Failed' ? 'alert' : 'neutral'}>
          {IMPORT_STATUS_LABEL[batch.status]}
        </StatusTag>
        <span className="font-medium">{batch.fileName}</span>
        {batch.status === 'Processing' ? (
          <span className="text-muted-foreground inline-flex items-center gap-1.5">
            <LoaderCircle className="size-4 animate-spin" aria-hidden="true" />
            đang đọc file…
          </span>
        ) : (
          <span className="figures text-muted-foreground">
            {formatCount(batch.succeededRows)} / {formatCount(batch.totalRows)} dòng vào được ·{' '}
            <span className={batch.failedRows ? 'text-destructive font-medium' : undefined}>
              {formatCount(batch.failedRows)} lỗi
            </span>
          </span>
        )}
      </p>
      {batch.errors.length > 0 && (
        <div className="-mx-4 overflow-x-auto px-4">
          <table className="w-full min-w-[520px] text-sm">
            <caption className="sr-only">Lỗi theo dòng của file {batch.fileName}</caption>
            <thead>
              <tr className="border-border text-muted-foreground border-b text-left text-xs">
                <th scope="col" className="w-20 py-2 pr-3 text-right font-medium">
                  Dòng
                </th>
                <th scope="col" className="w-52 px-3 py-2 font-medium">
                  Mã lỗi
                </th>
                <th scope="col" className="py-2 pl-3 font-medium">
                  Chi tiết
                </th>
              </tr>
            </thead>
            <tbody>
              {batch.errors.map((e, i) => (
                <tr key={i} className="border-border border-b align-top">
                  <td className="figures py-2 pr-3 text-right">
                    {e.rowNumber === 0 ? 'cả file' : e.rowNumber}
                  </td>
                  <td className="figures px-3 py-2 text-xs">{e.code}</td>
                  <td className="py-2 pl-3">{e.message}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
      {wholeFile && (
        <p className="text-muted-foreground text-xs">
          Không dòng nào được ghi. Sửa file theo lỗi trên rồi import lại.
        </p>
      )}
      {batch.importType === 'TeamList' && batch.failedRows > 0 && !wholeFile && (
        <p className="text-muted-foreground text-xs">
          Luật thành phần nhóm áp cho cả nhóm: một nhóm sai thì mọi dòng của nhóm đó đều báo lỗi. Số
          dòng tính cả dòng tiêu đề, như khi mở Excel.
        </p>
      )}
    </div>
  );
}

function Uploader({
  kind,
  termId,
  onStarted,
}: {
  kind: Kind;
  termId: number;
  onStarted: (id: number) => void;
}) {
  const start = useStartImport(termId);
  const info = KINDS[kind];
  const submit = (e: FormEvent<HTMLFormElement>) => {
    e.preventDefault();
    const file = new FormData(e.currentTarget).get('file');
    if (!(file instanceof File) || file.size === 0) return;
    void start.mutateAsync({ kind, file }).then(
      (b) => {
        onStarted(b.id);
        (e.target as HTMLFormElement).reset();
      },
      () => undefined,
    );
  };
  return (
    <form onSubmit={submit} className="space-y-3">
      <p className="text-muted-foreground max-w-[60ch] text-sm">{info.note}</p>
      <dl className="grid grid-cols-[auto_1fr] gap-x-4 gap-y-1 text-sm">
        <dt className="text-muted-foreground">Cột bắt buộc</dt>
        <dd className="figures text-xs leading-5">{info.required.join(', ')}</dd>
        <dt className="text-muted-foreground">Tuỳ chọn</dt>
        <dd className="figures text-xs leading-5">{info.optional.join(', ')}</dd>
      </dl>
      <div className="flex flex-wrap items-center gap-3">
        <label className="sr-only" htmlFor={`file-${kind}`}>
          File {info.title.toLowerCase()}
        </label>
        <input
          id={`file-${kind}`}
          name="file"
          type="file"
          required
          accept=".xlsx,.csv,application/vnd.openxmlformats-officedocument.spreadsheetml.sheet,text/csv"
          className="file:border-border file:bg-background hover:file:bg-accent max-w-full text-sm file:mr-3 file:h-9 file:rounded-md file:border file:px-3 file:text-sm"
        />
        <Button type="submit" disabled={start.isPending} className="h-9 px-3">
          {start.isPending ? (
            <LoaderCircle className="animate-spin" aria-hidden="true" />
          ) : (
            <FileUp aria-hidden="true" />
          )}
          Import
        </Button>
      </div>
      {start.error && <ProblemNotice error={start.error} messages={UPLOAD_MESSAGES} />}
    </form>
  );
}

function LiveBatch({ id }: { id: number }) {
  const batch = useImportBatch(id);
  return (
    <Loaded query={batch} rows={2}>
      {(b) => <BatchResult batch={b} />}
    </Loaded>
  );
}

/** SCR-20 · Import giảng viên và nhóm — FR-ACD-06 (Admin, PM), FR-ACD-02 (PM). Chạy nền, poll kết quả. */
export default function ImportsPage() {
  const { terms, term, setTerm } = useSelectedTerm();
  const imports = useImports(term?.id);
  const session = useSession((s) => s.session);
  const roles = useMe().data?.roles ?? session?.user.roles ?? [];
  const isPm = roles.includes('ProgramManager');
  const [live, setLive] = useState<Partial<Record<Kind, number>>>({});
  const [open, setOpen] = useState<number | null>(null);

  return (
    <Page
      title="Import"
      description="Import giảng viên trước — file nhóm chỉ gắn GVHD đã có tài khoản. File .xlsx hoặc .csv, tối đa 50 MB; tên cột không phân biệt hoa thường, bỏ qua khoảng trắng, _ và -."
      actions={terms.data && <TermPicker terms={terms.data} term={term} onChange={setTerm} />}
    >
      <Loaded query={terms} rows={4}>
        {() =>
          !term ? (
            <p className="text-muted-foreground text-sm">
              Chưa có kỳ nào — Program Manager tạo kỳ ở màn Kỳ học trước.
            </p>
          ) : (
            <div className="grid grid-cols-1 gap-x-10 gap-y-12 xl:grid-cols-12">
              <Section
                id="lecturers"
                title={`1 · ${KINDS.lecturers.title}`}
                aside={`kỳ ${term.code}`}
                className="xl:col-span-6"
              >
                <Uploader
                  key={term.id}
                  kind="lecturers"
                  termId={term.id}
                  onStarted={(id) => setLive({ ...live, lecturers: id })}
                />
                {live.lecturers && (
                  <div className="mt-5">
                    <LiveBatch id={live.lecturers} />
                  </div>
                )}
              </Section>
              <Section
                id="teams"
                title={`2 · ${KINDS.teams.title}`}
                aside={`kỳ ${term.code}`}
                className="xl:col-span-6"
              >
                {isPm ? (
                  <>
                    <Uploader
                      key={term.id}
                      kind="teams"
                      termId={term.id}
                      onStarted={(id) => setLive({ ...live, teams: id })}
                    />
                    {live.teams && (
                      <div className="mt-5">
                        <LiveBatch id={live.teams} />
                      </div>
                    )}
                  </>
                ) : (
                  <Note icon={Info}>
                    Import nhóm là việc của Program Manager. Admin chỉ import danh sách giảng viên.
                  </Note>
                )}
              </Section>
              <Section
                id="history"
                title="Lịch sử import"
                aside="mới nhất trước"
                className="xl:col-span-12"
              >
                <Loaded query={imports} rows={4}>
                  {(list) =>
                    list.length === 0 ? (
                      <p className="text-muted-foreground text-sm">
                        Kỳ {term.code} chưa có lần import nào.
                      </p>
                    ) : (
                      <ul className="divide-border border-border divide-y border-y">
                        {list.map((b) => (
                          <li key={b.id} className="py-2.5">
                            <div className="flex flex-wrap items-center justify-between gap-x-6 gap-y-2 text-sm">
                              <p className="min-w-0">
                                <span className="font-medium">{KIND_OF[b.importType]}</span>
                                <span className="text-muted-foreground"> · {b.fileName} · </span>
                                <span className="figures text-muted-foreground">
                                  {formatDateTime(b.createdAt)}
                                </span>
                              </p>
                              <div className="flex items-center gap-3">
                                <span className="figures text-muted-foreground text-xs">
                                  {formatCount(b.succeededRows)}/{formatCount(b.totalRows)} ·{' '}
                                  {formatCount(b.failedRows)} lỗi
                                </span>
                                <StatusTag tone={b.status === 'Failed' ? 'alert' : 'neutral'}>
                                  {IMPORT_STATUS_LABEL[b.status]}
                                </StatusTag>
                                <Button
                                  type="button"
                                  variant="outline"
                                  aria-expanded={open === b.id}
                                  onClick={() => setOpen(open === b.id ? null : b.id)}
                                  className="h-8 px-2.5"
                                >
                                  {open === b.id ? 'Ẩn' : 'Chi tiết'}
                                </Button>
                              </div>
                            </div>
                            {open === b.id && (
                              <div className="mt-3">
                                <BatchResult batch={b} />
                              </div>
                            )}
                          </li>
                        ))}
                      </ul>
                    )
                  }
                </Loaded>
              </Section>
            </div>
          )
        }
      </Loaded>
    </Page>
  );
}
