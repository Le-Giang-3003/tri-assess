import { useState } from 'react';

import { Note } from '@/components/common/DataList';
import { Loaded } from '@/components/common/Page';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Switch } from '@/components/common/Switch';
import { useTerms } from '@/features/acd/api/acd-api';
import { TermPicker } from '@/features/acd/components/TermPicker';

import { useTermAiSettings, useUpdateTermAiSettings } from '../api/ai-api';
import { AI_MESSAGES } from '../labels';

function List({ items }: { items: string[] }) {
  return (
    <ul className="list-disc space-y-1 pl-4">
      {items.map((i) => (
        <li key={i}>{i}</li>
      ))}
    </ul>
  );
}

/** FR-AI-05 — Admin bật/tắt AI theo kỳ. Nói rõ dữ liệu nào ra ngoài TRƯỚC khi bật: đó là quyết định về dữ liệu sinh viên. */
export function TermAiSettingsPanel() {
  const terms = useTerms();
  const [picked, setPicked] = useState<number>();
  const term =
    terms.data?.find((t) => t.id === picked) ??
    terms.data?.find((t) => t.status === 'Active') ??
    terms.data?.[0];
  const settings = useTermAiSettings(term?.id);
  const update = useUpdateTermAiSettings(term?.id ?? 0);

  return (
    <Loaded query={terms} rows={4}>
      {(list) =>
        list.length === 0 ? (
          <Note>Chưa có kỳ học nào. Program Manager tạo kỳ trước khi cấu hình AI.</Note>
        ) : (
          <div className="space-y-4">
            {terms.data && <TermPicker terms={terms.data} term={term} onChange={setPicked} />}
            <Loaded query={settings} messages={AI_MESSAGES}>
              {(s) => (
                <div className="space-y-4 text-sm">
                  <p>
                    AI kỳ {s.termCode}: <b>{s.aiEnabled ? 'Bật' : 'Tắt'}</b> · model{' '}
                    {s.model ?? '—'} · prompt {s.promptVersion}
                  </p>
                  {!s.providerConfigured && (
                    <Note dismissible>
                      Hệ thống chưa khai khoá nhà cung cấp AI nên bật cũng chưa chạy được.
                    </Note>
                  )}
                  <div className="grid gap-6 sm:grid-cols-2">
                    <div>
                      <h3 className="pb-1 font-medium">Dữ liệu gửi ra dịch vụ ngoài</h3>
                      <List items={s.dataSentToProvider} />
                    </div>
                    <div>
                      <h3 className="pb-1 font-medium">Không bao giờ gửi</h3>
                      <List items={s.dataNeverSent} />
                    </div>
                  </div>
                  <Note dismissible>
                    Tắt AI không xoá gì; quan sát Industry do AI cung cấp thành "thiếu bằng chứng" ở
                    các lần tính sau.
                  </Note>
                  <Switch
                    label={`Dùng AI trong kỳ ${s.termCode}`}
                    checked={s.aiEnabled}
                    pending={update.isPending}
                    onChange={(aiEnabled) => update.mutate(aiEnabled)}
                  />
                  {update.error && <ProblemNotice flash error={update.error} messages={AI_MESSAGES} />}
                </div>
              )}
            </Loaded>
          </div>
        )
      }
    </Loaded>
  );
}
