import { Plus } from 'lucide-react';
import { type FormEvent, useState } from 'react';
import { Link, useNavigate } from 'react-router';

import { ClientPaged } from '@/components/common/ClientPaged';
import { Missing, StatusTag } from '@/components/common/DataList';
import { Loaded, Page } from '@/components/common/Page';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Section } from '@/components/common/Section';
import { Button } from '@/components/ui/button';
import { ROUTES } from '@/constants/routes';
import { formatCount, formatDate, formatDateTime } from '@/lib/format';

import { useCreateTerm, useTerms } from '../api/acd-api';
import { TermFields } from '../components/TermFields';
import { TERM_MESSAGES, TERM_STATUS_LABEL } from '../labels';
import { readTerm } from '../term-form';

function CreateTerm() {
  const create = useCreateTerm();
  const navigate = useNavigate();
  const submit = (e: FormEvent<HTMLFormElement>) => {
    e.preventDefault();
    void create.mutateAsync(readTerm(e.currentTarget)).then(
      (t) => navigate(ROUTES.pmTerm(t.id)),
      () => undefined,
    );
  };
  return (
    <form onSubmit={submit} className="border-border space-y-4 rounded-md border p-4">
      <p className="text-sm font-medium">Kỳ mới — tạo sẵn 7 phần OGA theo syllabus</p>
      <TermFields />
      {create.error && <ProblemNotice flash error={create.error} messages={TERM_MESSAGES} />}
      <Button variant="create" type="submit" disabled={create.isPending}>
        Tạo kỳ
      </Button>
    </form>
  );
}

/** SCR-15 · Kỳ học — FR-ACD-01. Sửa kỳ và phần OGA ở trang chi tiết (TermDetailPage). */
export default function TermsPage() {
  const terms = useTerms();
  const [creating, setCreating] = useState(false);

  return (
    <Page
      className="acd-workspace"
      title="Kỳ học & OGA"
      description="Một kỳ gom nhóm, chuỗi mốc và bảy phần điểm OGA. Hạn chốt baseline đặt ở đây."
      actions={
        <Button
          type="button"
          variant={creating ? 'outline' : 'create'}
          aria-expanded={creating}
          onClick={() => setCreating(!creating)}
        >
          <Plus aria-hidden="true" />
          {creating ? 'Đóng form tạo kỳ' : 'Tạo kỳ'}
        </Button>
      }
    >
      {creating && (
        <div className="mb-10 max-w-2xl">
          <CreateTerm />
        </div>
      )}
      <Loaded query={terms} rows={5}>
        {(list) =>
          list.length === 0 ? (
            <p className="text-muted-foreground text-sm">
              Chưa có kỳ nào. Tạo kỳ đầu tiên để bắt đầu import và dựng chuỗi mốc.
            </p>
          ) : (
            <Section id="terms" title="Các kỳ" aside="mới nhất trước">
              <ClientPaged items={list}>
                {(rows) => (
                  <div
                    className="usr-table-scroll record-scroll"
                    role="region"
                    aria-label="Bảng dữ liệu, cuộn ngang để xem đầy đủ"
                    tabIndex={0}
                  >
                    <table className="ledger min-w-[720px]">
                      <caption className="sr-only">
                        Các kỳ học; mở một kỳ để sửa kỳ và phần OGA
                      </caption>
                      <thead>
                        <tr className="border-border text-muted-foreground border-b text-left text-xs">
                          <th scope="col">Kỳ</th>
                          <th scope="col">Thời gian</th>
                          <th scope="col">Hạn baseline</th>
                          <th scope="col">Trạng thái</th>
                          <th scope="col" className="num">
                            Nhóm
                          </th>
                          <th scope="col" className="num">
                            Mốc
                          </th>
                        </tr>
                      </thead>
                      <tbody>
                        {rows.map((t) => (
                          <tr key={t.id} className="border-border border-b">
                            <td>
                              <Link
                                to={ROUTES.pmTerm(t.id)}
                                className="font-medium underline-offset-2 hover:underline"
                              >
                                <span className="figures">{t.code}</span> · {t.name}
                              </Link>
                            </td>
                            <td className="figures whitespace-nowrap">
                              {formatDate(t.startDate)} – {formatDate(t.endDate)}
                            </td>
                            <td className="figures whitespace-nowrap">
                              {t.baselineDeadline ? (
                                formatDateTime(t.baselineDeadline)
                              ) : (
                                <Missing>Chưa đặt</Missing>
                              )}
                            </td>
                            <td>
                              <StatusTag tone={t.status === 'Active' ? 'success' : 'neutral'}>
                                {TERM_STATUS_LABEL[t.status]}
                              </StatusTag>
                            </td>
                            <td className="figures num">{formatCount(t.teamCount)}</td>
                            <td className="figures num">{formatCount(t.roundCount)}</td>
                          </tr>
                        ))}
                      </tbody>
                    </table>
                  </div>
                )}
              </ClientPaged>
            </Section>
          )
        }
      </Loaded>
    </Page>
  );
}
