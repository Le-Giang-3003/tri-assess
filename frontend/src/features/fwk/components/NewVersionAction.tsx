import { CopyPlus } from 'lucide-react';
import { useState } from 'react';
import { Link, useNavigate } from 'react-router';

import { Field } from '@/components/common/Field';
import { InlineConfirm } from '@/components/common/InlineConfirm';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Input } from '@/components/ui/input';
import { ROUTES } from '@/constants/routes';
import { ApiError } from '@/lib/problem-details';

import { useCreateFrameworkVersion } from '../api/fwk-api';
import { FWK_MESSAGES } from '../labels';
import type { Framework } from '../types';

/**
 * Tạo phiên bản mới — FR-FWK-05, đường duy nhất để đổi tiêu chí sau khi publish. Sao chép sâu mọi
 * nhận định, nguồn, neo tiêu chuẩn và thành phần điểm; mở ngay bản nháp vừa tạo, kèm số đã chép.
 */
export function NewVersionAction({ framework }: { framework: Framework }) {
  const create = useCreateFrameworkVersion(framework.id);
  const navigate = useNavigate();
  const [name, setName] = useState('');
  const [sourceDocument, setSourceDocument] = useState('');
  const draftExists =
    create.error instanceof ApiError && create.error.code === 'FRAMEWORK_DRAFT_VERSION_EXISTS'
      ? create.error.problem
      : null;

  return (
    <div className="w-full space-y-3 sm:w-auto">
      <InlineConfirm
        variant="create"
        label={
          <>
            <CopyPlus aria-hidden="true" />
            Tạo phiên bản mới
          </>
        }
        confirmLabel={`Tạo v${framework.version + 1}`}
        consequence={`Sao chép toàn bộ ${framework.code} v${framework.version} thành một bản nháp mới để sửa. Bản này giữ nguyên, quyết định đã dùng nó vẫn giải thích được.`}
        pending={create.isPending}
        onConfirm={() =>
          create
            .mutateAsync({
              name: name.trim() || undefined,
              sourceDocument: sourceDocument.trim() || undefined,
            })
            .then((r) =>
              navigate(ROUTES.pmFramework(r.framework.id), {
                state: {
                  copied: `Đã tạo v${r.framework.version}: chép ${r.copiedClaimCount} nhận định, ${r.copiedSourceCount} nguồn, ${r.copiedStandardRefCount} neo tiêu chuẩn, ${r.copiedScoreComponentCount} thành phần điểm.`,
                },
              }),
            )
        }
      >
        <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
          <Field label="Tên mới" hint="Để trống = giữ tên hiện tại">
            {(a) => (
              <Input
                {...a}
                maxLength={200}
                value={name}
                onChange={(e) => setName(e.target.value)}
                className="h-9"
              />
            )}
          </Field>
          <Field label="Văn bản căn cứ mới" hint="Để trống = giữ như bản hiện tại">
            {(a) => (
              <Input
                {...a}
                maxLength={300}
                value={sourceDocument}
                onChange={(e) => setSourceDocument(e.target.value)}
                className="h-9"
              />
            )}
          </Field>
        </div>
      </InlineConfirm>
      {create.error && (
        <ProblemNotice
          flash
          error={create.error}
          messages={
            draftExists
              ? {
                  FRAMEWORK_DRAFT_VERSION_EXISTS: (
                    <>
                      Mã này đã có bản nháp{' '}
                      <span className="figures">
                        v
                        {typeof draftExists.draftVersion === 'number'
                          ? draftExists.draftVersion
                          : '?'}
                      </span>{' '}
                      — sửa bản đó thay vì tạo thêm.{' '}
                      <Link
                        to={`${ROUTES.pmFrameworks}?q=${encodeURIComponent(framework.code)}`}
                        className="underline underline-offset-2 hover:no-underline"
                      >
                        Mở danh sách phiên bản
                      </Link>
                    </>
                  ),
                }
              : FWK_MESSAGES
          }
        />
      )}
    </div>
  );
}
