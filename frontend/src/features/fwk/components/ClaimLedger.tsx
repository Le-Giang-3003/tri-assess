import { Eye, Pencil } from 'lucide-react';
import { type ReactNode, useState } from 'react';

import { Missing, StatusTag } from '@/components/common/DataList';
import { PillarLabel } from '@/components/common/PillarLabel';
import { Button } from '@/components/ui/button';
import { cn } from '@/lib/utils';

import {
  CLAIM_CATEGORY_LABEL,
  COMPARATOR_LABEL,
  CONSEQUENCE_LABEL,
  PILLARS,
  SCOPE_LABEL,
  VALUE_TYPE_LABEL,
} from '../labels';
import type { Claim, Framework } from '../types';
import { ClaimDialog } from './ClaimDialog';

/** Ngưỡng bằng chữ. YesNo / Number thiếu ngưỡng là "chưa chốt" — chặn publish, nên nói to. */
function Threshold({ claim }: { claim: Claim }) {
  if (claim.valueType === 'Level') return <Missing>theo mức</Missing>;
  if (claim.threshold === null) return <StatusTag tone="alert">chưa chốt</StatusTag>;
  return (
    <span className="figures whitespace-nowrap">
      {claim.comparator ? COMPARATOR_LABEL[claim.comparator] : '?'} {claim.threshold}
    </span>
  );
}

/** Ngưỡng và dung sai chung một ô — dung sai 0 thì không nhắc. */
function ThresholdCell({ claim }: { claim: Claim }) {
  return (
    <span className="flex flex-wrap items-baseline gap-x-2">
      <Threshold claim={claim} />
      {claim.tolerance > 0 && (
        <span className="figures text-muted-foreground text-xs whitespace-nowrap">
          dung sai {claim.tolerance}
        </span>
      )}
    </span>
  );
}

/** Không có `onClick` riêng: click (kể cả từ bàn phím) nổi lên thẻ, nên cả thẻ bấm được. */
function EditButton({ claim, open, editable }: { claim: Claim; open: boolean; editable: boolean }) {
  return (
    <Button
      type="button"
      variant="ghost"
      aria-expanded={open}
      title={`${editable ? 'Sửa' : 'Xem'} ${claim.code}`}
      className="h-8 px-2"
    >
      {editable ? <Pencil aria-hidden="true" /> : <Eye aria-hidden="true" />}
      <span className="sr-only">
        {editable ? 'Sửa' : 'Xem'} {claim.code}
      </span>
    </Button>
  );
}

function Fact({ label, children }: { label: string; children: ReactNode }) {
  return (
    <div className="min-w-0">
      <dt className="text-muted-foreground text-xs">{label}</dt>
      <dd className="font-medium">{children}</dd>
    </div>
  );
}

/**
 * Bộ nhận định của một khung — SCR-18, mỗi nhận định một thẻ cùng bố cục. "Đánh giá ở" và "Trần áp
 * lên" đứng cạnh nhau với chữ khác hẳn nhau: nhầm hai ô này là sai nghiệp vụ (docs/api/fwk.md).
 * Khung có thể có vài chục nhận định nên thẻ chỉ giữ phần tóm tắt và lọc được theo loại; bấm vào thẻ
 * mở popup `editor`.
 */
export function ClaimLedger({
  framework,
  claims,
  openCode,
  onToggle,
  editor,
  notice,
}: {
  framework: Framework;
  claims: Claim[];
  openCode: string | null;
  onToggle: (code: string) => void;
  editor: (claim: Claim) => ReactNode;
  /** Hiện đầu popup, ví dụ câu hỏi "chưa lưu". */
  notice?: ReactNode;
}) {
  const [picked, setPicked] = useState<Claim['category'] | null>(null);
  const categories = [...new Set(claims.map((c) => c.category))];
  // Loại đang lọc có thể biến mất sau khi sửa/xoá nhận định — khi đó coi như không lọc.
  const category = picked && categories.includes(picked) ? picked : null;
  const shown = claims.filter((c) => !category || c.category === category);
  const opened = claims.find((c) => c.code === openCode);

  return (
    <div className="space-y-4">
      {categories.length > 1 && (
        <div role="group" aria-label="Lọc theo loại" className="flex flex-wrap gap-2">
          {[null, ...categories].map((k) => (
            <Button
              key={k ?? 'all'}
              type="button"
              size="sm"
              variant={category === k ? 'default' : 'outline'}
              aria-pressed={category === k}
              onClick={() => setPicked(k)}
            >
              {k ? CLAIM_CATEGORY_LABEL[k] : 'Tất cả'} (
              {k ? claims.filter((c) => c.category === k).length : claims.length})
            </Button>
          ))}
        </div>
      )}
      <ul
        aria-label="Nhận định của khung, ba nguồn bằng chứng mỗi nhận định"
        className="stagger grid grid-cols-[repeat(auto-fill,minmax(min(21rem,100%),1fr))] items-start gap-4"
      >
        {shown.map((c) => {
          const open = openCode === c.code;
          return (
            <li
              key={c.id}
              id={`claim-${c.code}`}
              onClick={() => onToggle(c.code)}
              className={cn(
                'lift border-border hover:border-primary flex min-w-0 cursor-pointer scroll-mt-20 flex-col gap-3 rounded-xl border p-4 text-sm transition-colors',
                open && 'border-primary',
              )}
            >
              <div className="flex items-start justify-between gap-3">
                <div className="min-w-0">
                  <p className="font-medium">
                    <span className="figures font-semibold">{c.code}</span> {c.title}
                  </p>
                  <p className="text-muted-foreground mt-0.5 text-xs">
                    {CLAIM_CATEGORY_LABEL[c.category]} · {VALUE_TYPE_LABEL[c.valueType]}
                  </p>
                </div>
                <EditButton claim={c} open={open} editable={framework.isEditable} />
              </div>

              <dl className="bg-surface-subtle grid grid-cols-3 gap-3 rounded-lg px-3 py-2">
                <Fact label="Đánh giá ở">{SCOPE_LABEL[c.scope]}</Fact>
                <Fact label="Trần áp lên">{CONSEQUENCE_LABEL[c.consequenceScope]}</Fact>
                <Fact label="Ngưỡng">
                  <ThresholdCell claim={c} />
                </Fact>
              </dl>

              <div className="flex flex-wrap items-center gap-x-3 gap-y-1 text-xs">
                {c.sources.length === 0 && <StatusTag tone="alert">chưa có nguồn</StatusTag>}
                {c.sources.some((x) => x.origin === 'Derived' && !x.checkKey) && (
                  <StatusTag tone="alert">thiếu khoá đo</StatusTag>
                )}
                {PILLARS.filter((p) => c.sources.some((x) => x.source === p)).map((p) => (
                  <PillarLabel key={p} pillar={p} />
                ))}
                {c.isCritical && <StatusTag tone="warning">Trọng yếu</StatusTag>}
              </div>
            </li>
          );
        })}
      </ul>
      {opened && (
        <ClaimDialog
          title={`${opened.code} · ${opened.title}`}
          onClose={() => onToggle(opened.code)}
        >
          {notice}
          {editor(opened)}
        </ClaimDialog>
      )}
    </div>
  );
}
