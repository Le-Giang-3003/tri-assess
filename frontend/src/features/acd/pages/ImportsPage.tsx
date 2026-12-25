import {
  Download,
  FileSpreadsheet,
  FileUp,
  GraduationCap,
  LoaderCircle,
  UsersRound,
} from 'lucide-react';
import { type FormEvent, useState } from 'react';

import { ClientPaged } from '@/components/common/ClientPaged';
import { StatusTag } from '@/components/common/DataList';
import { FileField } from '@/components/common/FileField';
import { Hint } from '@/components/common/Hint';
import { Loaded, Page } from '@/components/common/Page';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Section } from '@/components/common/Section';
import { UploadButton } from '@/components/common/UploadButton';
import { Button, buttonVariants } from '@/components/ui/button';
import { MAX_UPLOAD_MB } from '@/constants/limits';
import { useMe } from '@/features/auth/api/auth-api';
import { useUploadProgress } from '@/hooks/useUploadProgress';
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
  const [sent, trackUpload] = useUploadProgress();
  const info = KINDS[kind];
  const submit = (e: FormEvent<HTMLFormElement>) => {
    e.preventDefault();
    const file = new FormData(e.currentTarget).get('file');
    if (!(file instanceof File) || file.size === 0) return;
    void start.mutateAsync({ kind, file, onUploadProgress: trackUpload() }).then(
      (b) => {
        onStarted(b.id);
        (e.target as HTMLFormElement).reset();
      },
      () => undefined,
    );
  };
  return (
    <form onSubmit={submit} className="grid gap-8 py-6 lg:grid-cols-[minmax(0,1fr)_19rem]">
      <div className="min-w-0">
        <p className="text-primary text-xs font-semibold tracking-widest uppercase">Tệp dữ liệu</p>
        <h3 className="mt-1 text-lg font-semibold">Import {info.title.toLowerCase()}</h3>
        <p className="text-muted-foreground mt-1 max-w-[65ch] text-sm leading-6">{info.note}</p>

        <div className="border-border bg-muted/25 mt-5 rounded-xl border p-4 sm:p-5">
          <FileField
            id={`file-${kind}`}
            name="file"
            aria-label={`File ${info.title.toLowerCase()}`}
            hint={`.xlsx hoặc .csv · tối đa ${MAX_UPLOAD_MB} MB`}
            required
            accept=".xlsx,.csv,application/vnd.openxmlformats-officedocument.spreadsheetml.sheet,text/csv"
            className="bg-background h-11"
          />
          <div className="mt-4 flex flex-wrap items-center justify-between gap-3">
            <p className="text-muted-foreground text-xs">Chọn file đã điền dữ liệu để bắt đầu.</p>
            <UploadButton type="submit" pending={start.isPending} sent={sent} className="h-10 px-5">
              <FileUp aria-hidden="true" />
              Bắt đầu import
            </UploadButton>
          </div>
        </div>
        {start.error && (
          <div className="mt-4">
            <ProblemNotice flash error={start.error} messages={UPLOAD_MESSAGES} />
          </div>
        )}
      </div>

      <aside className="border-border border-t pt-6 lg:border-t-0 lg:border-l lg:pt-0 lg:pl-8">
        <FileSpreadsheet className="text-primary size-6" aria-hidden="true" />
        <h3 className="mt-3 text-sm font-semibold">Bắt đầu từ file mẫu</h3>
        <p className="text-muted-foreground mt-1 text-sm leading-6">
          Mẫu đã có đúng tên cột và dòng ví dụ. Thay dữ liệu ví dụ trước khi import thật.
        </p>
        <a
          href={`${import.meta.env.BASE_URL}templates/${info.template}`}
          download={info.template}
          className={buttonVariants({ variant: 'outline', className: 'mt-4' })}
        >
          <Download aria-hidden="true" />
          Tải file Excel mẫu
        </a>
        <details className="border-border mt-6 border-t pt-4 text-sm">
          <summary className="text-foreground hover:text-primary cursor-pointer font-medium">
            Xem cấu trúc file
          </summary>
          <div className="text-muted-foreground mt-3 space-y-2 text-xs leading-5">
            <p>
              <span className="text-foreground font-medium">Bắt buộc:</span>{' '}
              {info.required.join(', ')}
            </p>
            <p>
              <span className="text-foreground font-medium">Tuỳ chọn:</span>{' '}
              {info.optional.join(', ')}
            </p>
          </div>
        </details>
      </aside>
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
  const [kind, setKind] = useState<Kind>('lecturers');
  const [liveByTerm, setLiveByTerm] = useState<Record<number, Partial<Record<Kind, number>>>>({});
  const live = term ? (liveByTerm[term.id] ?? {}) : {};
  const selectedKind = isPm ? kind : 'lecturers';
  const activeBatchId = live[selectedKind];
  const [open, setOpen] = useState<number | null>(null);

  return (
    <Page
      className="acd-workspace"
      title="Import"
      description={
        isPm
          ? 'Nhập giảng viên trước, sau đó nhập nhóm và sinh viên để gắn GVHD.'
          : 'Nhập tài khoản giảng viên từ file Excel hoặc CSV.'
      }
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
                id="import-list"
                title="Nhập dữ liệu"
                aside={`kỳ ${term.code}`}
                className="xl:col-span-12"
              >
                {isPm && (
                  <div>
                    <div
                      role="group"
                      aria-label="Loại danh sách"
                      className="border-border flex gap-3 border-b sm:gap-6"
                    >
                      {(['lecturers', 'teams'] as const).map((option) => {
                        const Icon = option === 'lecturers' ? GraduationCap : UsersRound;
                        return (
                          <button
                            key={option}
                            type="button"
                            aria-label={`Chọn import ${KINDS[option].title}`}
                            aria-pressed={kind === option}
                            onClick={() => setKind(option)}
                            className={`focus-visible:ring-ring -mb-px inline-flex min-h-11 items-center gap-1.5 border-b-2 px-1 text-xs font-medium transition-colors focus-visible:ring-2 focus-visible:outline-none sm:gap-2 sm:text-sm ${kind === option ? 'border-primary text-foreground' : 'text-muted-foreground hover:text-foreground border-transparent'}`}
                          >
                            <Icon className="size-4" aria-hidden="true" />
                            {KINDS[option].title}
                          </button>
                        );
                      })}
                    </div>
                  </div>
                )}
                <Uploader
                  key={`${term.id}-${selectedKind}`}
                  kind={selectedKind}
                  termId={term.id}
                  onStarted={(id) =>
                    setLiveByTerm((previous) => ({
                      ...previous,
                      [term.id]: { ...previous[term.id], [selectedKind]: id },
                    }))
                  }
                />
                {activeBatchId && (
                  <div className="mt-5">
                    <LiveBatch id={activeBatchId} />
                  </div>
                )}
              </Section>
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
