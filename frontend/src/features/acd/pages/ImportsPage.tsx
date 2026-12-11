import { Download, FileUp, LoaderCircle } from 'lucide-react';
import { type FormEvent, useState } from 'react';

import { ClientPaged } from '@/components/common/ClientPaged';
import { StatusTag } from '@/components/common/DataList';
import { FileField } from '@/components/common/FileField';
import { Hint } from '@/components/common/Hint';
import { Loaded, Page } from '@/components/common/Page';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Section } from '@/components/common/Section';
import { Button, buttonVariants } from '@/components/ui/button';
import { MAX_UPLOAD_MB } from '@/constants/limits';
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
    template: 'mau-import-giang-vien.xlsx',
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
    template: 'mau-import-nhom-sinh-vien.xlsx',
    note: 'Một dòng là một sinh viên; cột của nhóm lặp lại ở mọi dòng của nhóm. isLeader nhận true/false, 1/0, x, có/không.',
  },
} as const;
type Kind = keyof typeof KINDS;

const UPLOAD_MESSAGES = {
  IMPORT_FILE_REQUIRED: 'Chọn một file .xlsx hoặc .csv không rỗng.',
  UNSUPPORTED_MEDIA_TYPE: 'Chỉ nhận file .xlsx hoặc .csv.',
  PAYLOAD_TOO_LARGE: `File lớn hơn ${MAX_UPLOAD_MB} MB.`,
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
        <StatusTag
          tone={
            batch.status === 'Failed' ? 'alert' : batch.status === 'Completed' ? 'success' : 'info'
          }
        >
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
        <div
          className="usr-table-scroll"
          role="region"
          aria-label="Bảng dữ liệu, cuộn ngang để xem đầy đủ"
          tabIndex={0}
        >
          <table className="ledger min-w-[520px]">
            <caption className="sr-only">Lỗi theo dòng của file {batch.fileName}</caption>
            <thead>
              <tr className="border-border text-muted-foreground border-b text-left text-xs">
                <th scope="col" className="num w-20">
                  Dòng
                </th>
                <th scope="col" className="w-52">
                  Mã lỗi
                </th>
                <th scope="col">Chi tiết</th>
              </tr>
            </thead>
            <tbody>
              {batch.errors.map((e, i) => (
                <tr key={i} className="border-border border-b align-top">
                  <td className="figures num">{e.rowNumber === 0 ? 'cả file' : e.rowNumber}</td>
                  <td className="figures text-xs">{e.code}</td>
                  <td>{e.message}</td>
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
        <Hint label="Cách tính dòng lỗi">
          Luật thành phần nhóm áp cho cả nhóm: một nhóm sai thì mọi dòng của nhóm đó đều báo lỗi. Số
          dòng tính cả dòng tiêu đề, như khi mở Excel.
        </Hint>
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
      <a
        href={`${import.meta.env.BASE_URL}templates/${info.template}`}
        download={info.template}
        className={buttonVariants({ variant: 'outline' })}
      >
        <Download aria-hidden="true" />
        Tải file Excel mẫu
      </a>
      <p className="text-muted-foreground text-xs">
        File có dữ liệu ví dụ để thử import. Sửa hoặc xoá các dòng ví dụ trước khi dùng dữ liệu
        thật.
      </p>
      <div className="flex flex-wrap items-center gap-3">
        <FileField
          id={`file-${kind}`}
          name="file"
          aria-label={`File ${info.title.toLowerCase()}`}
          hint={`.xlsx hoặc .csv, tối đa ${MAX_UPLOAD_MB} MB`}
          required
          accept=".xlsx,.csv,application/vnd.openxmlformats-officedocument.spreadsheetml.sheet,text/csv"
          className="min-w-0 flex-1 basis-64"
        />
        <Button type="submit" disabled={start.isPending}>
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
  const [liveByTerm, setLiveByTerm] = useState<Record<number, Partial<Record<Kind, number>>>>({});
  const live = term ? (liveByTerm[term.id] ?? {}) : {};
  const [open, setOpen] = useState<number | null>(null);

  return (
    <Page
      className="acd-workspace"
      title="Import"
      description={`${isPm ? 'Import giảng viên trước — file nhóm chỉ gắn GVHD đã có tài khoản. ' : ''}File .xlsx hoặc .csv, tối đa ${MAX_UPLOAD_MB} MB; tên cột không phân biệt hoa thường, bỏ qua khoảng trắng, _ và -.`}
      actions={terms.data && <TermPicker terms={terms.data} term={term} onChange={setTerm} />}
    >
      <Loaded query={terms} rows={4}>
        {() =>
          !term ? (
            <p className="text-muted-foreground text-sm">
              Chưa có kỳ nào — Program Manager tạo kỳ ở màn Kỳ học trước.
            </p>
          ) : (
            <div className="grid grid-cols-1 items-stretch gap-6 xl:grid-cols-12">
              <Section
                id="lecturers"
                title={isPm ? `1 · ${KINDS.lecturers.title}` : KINDS.lecturers.title}
                aside={`kỳ ${term.code}`}
                className={isPm ? 'xl:col-span-6' : 'xl:col-span-12'}
              >
                <Uploader
                  key={term.id}
                  kind="lecturers"
                  termId={term.id}
                  onStarted={(id) =>
                    setLiveByTerm((previous) => ({
                      ...previous,
                      [term.id]: { ...previous[term.id], lecturers: id },
                    }))
                  }
                />
                {live.lecturers && (
                  <div className="mt-5">
                    <LiveBatch id={live.lecturers} />
                  </div>
                )}
              </Section>
              {isPm && (
                <Section
                  id="teams"
                  title={`2 · ${KINDS.teams.title}`}
                  aside={`kỳ ${term.code}`}
                  className="xl:col-span-6"
                >
                  <Uploader
                    key={term.id}
                    kind="teams"
                    termId={term.id}
                    onStarted={(id) =>
                      setLiveByTerm((previous) => ({
                        ...previous,
                        [term.id]: { ...previous[term.id], teams: id },
                      }))
                    }
                  />
                  {live.teams && (
                    <div className="mt-5">
                      <LiveBatch id={live.teams} />
                    </div>
                  )}
                </Section>
              )}
              <Section
                id="history"
                title="Lịch sử import"
                hint="mới nhất trước"
                className="xl:col-span-12"
              >
                <Loaded query={imports} rows={4}>
                  {(list) =>
                    list.length === 0 ? (
                      <p className="text-muted-foreground text-sm">
                        Kỳ {term.code} chưa có lần import nào.
                      </p>
                    ) : (
                      <ClientPaged items={list} initialPageSize={10}>
                        {(rows) => (
                          <ul
                            className="record-scroll divide-border border-border divide-y border-y"
                            aria-label="Lịch sử import"
                            tabIndex={0}
                          >
                            {rows.map((b) => (
                              <li key={b.id} className="py-2.5">
                                <div className="flex flex-wrap items-center justify-between gap-x-6 gap-y-2 text-sm">
                                  <p className="min-w-0">
                                    <span className="font-medium">{KIND_OF[b.importType]}</span>
                                    <span className="text-muted-foreground">
                                      {' '}
                                      · {b.fileName} ·{' '}
                                    </span>
                                    <span className="figures text-muted-foreground">
                                      {formatDateTime(b.createdAt)}
                                    </span>
                                  </p>
                                  <div className="flex items-center gap-3">
                                    <span className="figures text-muted-foreground text-xs">
                                      {formatCount(b.succeededRows)}/{formatCount(b.totalRows)} ·{' '}
                                      {formatCount(b.failedRows)} lỗi
                                    </span>
                                    <StatusTag
                                      tone={
                                        b.status === 'Failed'
                                          ? 'alert'
                                          : b.status === 'Completed'
                                            ? 'success'
                                            : 'info'
                                      }
                                    >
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
                        )}
                      </ClientPaged>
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
