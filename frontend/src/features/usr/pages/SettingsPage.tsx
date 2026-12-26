import { zodResolver } from '@hookform/resolvers/zod';
import { Info, Search } from 'lucide-react';
import { type FormEvent, useState } from 'react';
import { useForm, useWatch } from 'react-hook-form';
import { z } from 'zod';

import { ActionSuccess } from '@/components/common/ActionFeedback';
import { Missing, Note, StatusTag } from '@/components/common/DataList';
import { Checkbox, Field, Select, Textarea } from '@/components/common/Field';
import { InlineConfirm } from '@/components/common/InlineConfirm';
import { NamePlate } from '@/components/common/NamePlate';
import { Loaded, Page } from '@/components/common/Page';
import { Pager } from '@/components/common/Pager';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { ScrollRegion } from '@/components/common/ScrollRegion';
import { Section } from '@/components/common/Section';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { ROLE_LABEL } from '@/constants/roles';
import { TermAiSettingsPanel } from '@/features/ai/components/TermAiSettings';
import { formatCount, formatDateTime } from '@/lib/format';
import { formText } from '@/lib/utils';
import type { AccountRole } from '@/types/auth';

import {
  ACCOUNT_ROLES,
  type AckQuery,
  usePrivacyNoticeAcknowledgements,
  usePrivacyNoticeVersion,
  usePrivacyNoticeVersions,
  usePublishPrivacyNotice,
  useSystemSettings,
  useUpdateSystemSetting,
  useWithdrawPrivacyNotice,
} from '../api/usr-api';
import { NoticeMarkdown } from '../components/NoticeMarkdown';
import type { PrivacyNoticeStatus, PrivacyNoticeVersionSummary, SystemSetting } from '../types';

const STATUS_LABEL: Record<PrivacyNoticeStatus, string> = {
  Current: 'Hiện hành',
  Pending: 'Chờ hiệu lực',
  Superseded: 'Đã bị thay',
  Withdrawn: 'Đã rút',
};

const NOTICE_MESSAGES = {
  PRIVACY_NOTICE_PENDING_EXISTS:
    'Đang có một phiên bản chờ hiệu lực. Rút bản đó trước khi đăng bản mới.',
  PRIVACY_NOTICE_ALREADY_EFFECTIVE: 'Phiên bản này đã hiệu lực nên không rút được.',
};

function Versions({
  versions,
  selected,
  onSelect,
}: {
  versions: PrivacyNoticeVersionSummary[];
  selected: number | null;
  onSelect: (version: number | null) => void;
}) {
  const withdraw = useWithdrawPrivacyNotice();
  return (
    <div className="space-y-4">
      <ScrollRegion label="Danh sách phiên bản">
        <ul className="divide-border divide-y">
          {versions.map((v) => (
            <li
              key={v.version}
              className="grid gap-x-6 gap-y-2 py-3 sm:grid-cols-[5rem_minmax(0,1fr)_auto] sm:items-start"
            >
              <p className="flex items-center gap-2">
                <span className="figures text-base font-semibold">v{v.version}</span>
              </p>
              <div className="min-w-0 space-y-1 text-sm">
                <p className="flex flex-wrap items-center gap-2">
                  <StatusTag tone={v.status === 'Current' ? 'success' : 'neutral'}>
                    {STATUS_LABEL[v.status]}
                  </StatusTag>
                  <span className="figures text-muted-foreground">
                    {v.status === 'Withdrawn' && v.withdrawnAt
                      ? `rút lúc ${formatDateTime(v.withdrawnAt)}`
                      : `hiệu lực ${formatDateTime(v.effectiveAt)}`}
                  </span>
                </p>
                <p className="text-muted-foreground text-xs">
                  Đăng {formatDateTime(v.publishedAt)} bởi{' '}
                  {v.publishedBy?.fullName ?? 'hệ thống (bản cài đặt ban đầu)'} ·{' '}
                  <span className="figures">{formatCount(v.acknowledgedCount)}</span> người đã xác
                  nhận
                </p>
              </div>
              <div className="flex flex-wrap gap-2">
                <Button
                  type="button"
                  variant="outline"
                  aria-expanded={selected === v.version}
                  onClick={() => onSelect(selected === v.version ? null : v.version)}
                >
                  {selected === v.version ? 'Ẩn nội dung' : 'Xem nội dung'}
                </Button>
                {v.status === 'Pending' && (
                  <InlineConfirm
                    variant="destructive"
                    label="Rút bản chờ"
                    confirmLabel={`Rút v${v.version}`}
                    consequence="Bản này sẽ không bao giờ hiệu lực. Người đã xác nhận trước bản này không bị ảnh hưởng."
                    pending={withdraw.isPending}
                    onConfirm={() => withdraw.mutateAsync(v.version)}
                  />
                )}
              </div>
            </li>
          ))}
        </ul>
      </ScrollRegion>
      {withdraw.error && <ProblemNotice flash error={withdraw.error} messages={NOTICE_MESSAGES} />}
    </div>
  );
}

function VersionContent({ version }: { version: number }) {
  const detail = usePrivacyNoticeVersion(version);
  return (
    <Loaded query={detail} rows={6}>
      {(d) => (
        <article className="border-border max-w-[70ch] rounded-md border px-5 py-4">
          <NoticeMarkdown source={d.contentMarkdown} />
        </article>
      )}
    </Loaded>
  );
}

// Nhãn, mức trần ký tự và một câu gợi ý đặt trong ô — người soạn thấy ngay phải viết gì chứ không
// phải mở ⓘ ra đọc.
const sections = [
  [
    'dataCollected',
    'Lưu những dữ liệu gì',
    2000,
    'Hồ sơ sinh viên, minh chứng đã nộp, hoạt động repository…',
  ],
  ['purposes', 'Dùng để làm gì', 2000, 'Đánh giá đồ án, thống kê chất lượng, nghiên cứu…'],
  ['retention', 'Lưu bao lâu', 1000, 'Sau khi kỳ đóng, dữ liệu đánh giá còn giữ bao lâu.'],
  [
    'llmDisclosure',
    'Dữ liệu gửi cho nhà cung cấp AI nào',
    2000,
    'Tên nhà cung cấp, và dữ liệu đã lọc những gì trước khi gửi.',
  ],
  ['contact', 'Liên hệ ai', 500, 'Email và bộ phận nhận yêu cầu về dữ liệu cá nhân.'],
] as const;

const text = (max: number) =>
  z.string().trim().min(1, 'Không được để trống.').max(max, `Tối đa ${max} ký tự.`);
const publishSchema = z.object({
  dataCollected: text(2000),
  purposes: text(2000),
  retention: text(1000),
  llmDisclosure: text(2000),
  contact: text(500),
  effectiveAt: z
    .string()
    .refine((v) => !v || Date.parse(`${v}:00+07:00`) > Date.now(), 'Không được ở quá khứ.'),
});
type PublishValues = z.infer<typeof publishSchema>;

/** Soạn phiên bản mới: năm mục văn bản (cho phép Markdown), server ghép và đánh số. */
function PublishForm({
  blockedByPending,
}: {
  blockedByPending: PrivacyNoticeVersionSummary | undefined;
}) {
  const publish = usePublishPrivacyNotice();
  const form = useForm<PublishValues>({
    resolver: zodResolver(publishSchema),
    defaultValues: {
      dataCollected: '',
      purposes: '',
      retention: '',
      llmDisclosure: '',
      contact: '',
      effectiveAt: '',
    },
  });
  const values = useWatch({ control: form.control });
  const effectiveAt = values.effectiveAt;

  if (blockedByPending) {
    return (
      <Note dismissible icon={Info}>
        Đang có <span className="figures font-semibold">v{blockedByPending.version}</span> chờ hiệu
        lực từ <span className="figures">{formatDateTime(blockedByPending.effectiveAt)}</span>. Rút
        bản đó ở trên trước khi soạn bản mới.
      </Note>
    );
  }

  const submit = async (values: PublishValues) => {
    await publish.mutateAsync({
      ...values,
      effectiveAt: values.effectiveAt
        ? new Date(`${values.effectiveAt}:00+07:00`).toISOString()
        : undefined,
    });
    form.reset();
  };

  return (
    <form noValidate className="space-y-5" onSubmit={(e) => e.preventDefault()}>
      {/* Hai ô một hàng: xếp dọc cả năm ô làm khu này cao gấp đôi khu bên cạnh. `field-grid` chừa
          sẵn hai dòng cho mỗi hàng nhãn nên nhãn dài không đẩy ô nhập lệch với ô cùng hàng. "Liên
          hệ ai" ngắn hơn hẳn bốn mục kia nên nằm trọn một hàng, không để lỗ ở hàng thứ ba. */}
      <div className="field-grid grid gap-x-6 gap-y-4 lg:grid-cols-2">
        {sections.map(([name, label, max, placeholder]) => (
          <Field
            key={name}
            className={name === 'contact' ? 'lg:col-span-2' : undefined}
            label={label}
            hint="Markdown: đoạn văn, gạch đầu dòng, **đậm**."
            error={form.formState.errors[name]?.message}
          >
            {(a) => (
              <>
                <Textarea
                  {...a}
                  rows={name === 'contact' ? 2 : 4}
                  placeholder={placeholder}
                  maxLength={max}
                  {...form.register(name)}
                />
                <p className="figures text-muted-foreground text-right text-xs">
                  {(values[name] ?? '').length}/{max}
                </p>
              </>
            )}
          </Field>
        ))}
      </div>
      {publish.error && <ProblemNotice flash error={publish.error} messages={NOTICE_MESSAGES} />}
      {publish.isSuccess && (
        <ActionSuccess>
          Đã đăng <span className="figures font-semibold">v{publish.data.version}</span> —{' '}
          {publish.data.status === 'Current'
            ? 'hiệu lực ngay.'
            : `chờ hiệu lực từ ${formatDateTime(publish.data.effectiveAt)}.`}
        </ActionSuccess>
      )}
      {/* Mốc hiệu lực là một lựa chọn của việc đăng, không phải một mục nội dung: để cạnh nút thay
          vì ghép vào lưới ô văn bản, nơi nó lọt giữa những ô cao gấp ba. */}
      <div className="border-border flex flex-wrap items-end justify-between gap-x-6 gap-y-4 border-t pt-4">
        <Field
          label="Hiệu lực từ"
          hint="Đặt ngày sau để người dùng xác nhận trước, không bị chặn đột ngột."
          error={form.formState.errors.effectiveAt?.message}
        >
          {(a) => (
            <>
              <Input
                {...a}
                type="datetime-local"
                className="figures h-9"
                {...form.register('effectiveAt')}
              />
              {/* Trình duyệt vẽ ô này theo locale của máy — có máy ra mm/dd/yyyy — nên nhắc lại
                  mốc đã chọn bằng chữ, đúng thứ tự ngày/tháng và đúng múi giờ. */}
              <p className="text-muted-foreground text-xs">
                {effectiveAt && !Number.isNaN(Date.parse(`${effectiveAt}:00+07:00`))
                  ? `Hiệu lực ${formatDateTime(`${effectiveAt}:00+07:00`)} giờ Việt Nam`
                  : 'Bỏ trống = hiệu lực ngay khi đăng'}
              </p>
            </>
          )}
        </Field>
        <InlineConfirm
          variant="default"
          label="Đăng phiên bản"
          confirmLabel="Đăng phiên bản"
          consequence={
            effectiveAt
              ? 'Bản mới chờ hiệu lực. Từ thời điểm đó, ai chưa xác nhận sẽ bị chặn ở màn thông báo tới khi xác nhận.'
              : 'Bản mới hiệu lực ngay: MỌI người dùng bị chặn ở màn thông báo ở request kế tiếp, tới khi xác nhận lại.'
          }
          pending={publish.isPending}
          onConfirm={() => form.handleSubmit(submit)()}
        />
      </div>
    </form>
  );
}

function Acknowledgements({ versions }: { versions: PrivacyNoticeVersionSummary[] }) {
  const [query, setQuery] = useState<AckQuery>({ acknowledged: false, page: 1, pageSize: 20 });
  const acks = usePrivacyNoticeAcknowledgements(query);
  const effective = versions.filter(
    (v) => v.status === 'Current' || v.status === 'Pending' || v.status === 'Superseded',
  );

  const apply = (e: FormEvent<HTMLFormElement>) => {
    e.preventDefault();
    const f = new FormData(e.currentTarget);
    setQuery({
      version: Number(f.get('version')) || undefined,
      acknowledged: f.get('acknowledged') === 'true',
      role: (f.get('role') as AccountRole) || undefined,
      q: formText(f, 'q') || undefined,
      page: 1,
      pageSize: query.pageSize,
    });
  };

  return (
    <div className="space-y-6">
      <form
        onSubmit={apply}
        role="search"
        aria-label="Lọc người xác nhận"
        className="usr-notice-filter usr-filter-panel"
      >
        <div className="usr-notice-filter-fields">
          <Field label="Phiên bản">
            {(a) => (
              <Select {...a} name="version" defaultValue="">
                <option value="">Hiện hành</option>
                {effective.map((v) => (
                  <option key={v.version} value={v.version}>
                    v{v.version} · {STATUS_LABEL[v.status]}
                  </option>
                ))}
              </Select>
            )}
          </Field>
          <Field label="Đã xác nhận?">
            {(a) => (
              <Select {...a} name="acknowledged" defaultValue="false">
                <option value="false">Chưa — đang bị chặn</option>
                <option value="true">Đã xác nhận</option>
              </Select>
            )}
          </Field>
          <Field label="Role">
            {(a) => (
              <Select {...a} name="role" defaultValue="">
                <option value="">Mọi role</option>
                {ACCOUNT_ROLES.map((r) => (
                  <option key={r} value={r}>
                    {ROLE_LABEL[r]}
                  </option>
                ))}
              </Select>
            )}
          </Field>
          <Field label="Tìm người">
            {(a) => (
              <Input {...a} name="q" className="h-9" maxLength={100} placeholder="Tên hoặc email" />
            )}
          </Field>
        </div>
        <div className="usr-filter-actions">
          {/* `outline`: lọc lại một danh sách thì đổi lại được ngay, không cùng cấp với nút đăng
              phiên bản ở khu bên cạnh — thứ chặn mọi người dùng tới khi họ xác nhận. */}
          <Button type="submit" variant="outline">
            <Search aria-hidden="true" />
            Lọc
          </Button>
        </div>
      </form>

      <Loaded query={acks} rows={6}>
        {({ data, pagination }) => (
          <div>
            <p className="text-sm">
              <span className="figures font-semibold">v{data.version}</span>:{' '}
              <span className="figures font-semibold">{formatCount(data.acknowledgedCount)}</span>{' '}
              đã xác nhận ·{' '}
              <span className="figures font-semibold">
                {formatCount(data.notAcknowledgedCount)}
              </span>{' '}
              chưa
              <span className="text-muted-foreground">
                {' '}
                (chỉ tính tài khoản đang hoạt động, không phụ thuộc bộ lọc)
              </span>
            </p>
            {data.items.length === 0 ? (
              <p className="text-muted-foreground border-border mt-4 border-t py-6 text-sm">
                Không có ai khớp bộ lọc.
              </p>
            ) : (
              <ScrollRegion label="Danh sách người xác nhận" className="mt-4">
                <ul className="divide-border divide-y">
                  {data.items.map((item) => (
                    <li
                      key={item.user.id}
                      className="grid gap-1 py-2.5 sm:grid-cols-[minmax(0,1fr)_auto] sm:items-start sm:gap-x-6"
                    >
                      <NamePlate
                        person={item.user}
                        meta={item.user.roles.map((r) => ROLE_LABEL[r]).join(', ')}
                      />
                      <span className="figures text-sm">
                        {item.acknowledgedAt ? (
                          formatDateTime(item.acknowledgedAt)
                        ) : (
                          <Missing>Chưa xác nhận</Missing>
                        )}
                      </span>
                    </li>
                  ))}
                </ul>
              </ScrollRegion>
            )}
            <Pager
              pagination={pagination}
              onPage={(page) => setQuery({ ...query, page })}
              onPageSize={(pageSize) => setQuery({ ...query, page: 1, pageSize })}
            />
          </div>
        )}
      </Loaded>
    </div>
  );
}

/** FR-USR-02 · Mỗi khoá một dòng, widget theo `valueType`; server chuẩn hoá giá trị. */
function SystemSettings() {
  const settings = useSystemSettings();
  return (
    <Loaded query={settings} rows={2}>
      {(list) =>
        list.length === 0 ? (
          <p className="text-muted-foreground text-sm">Danh mục chưa có khoá nào.</p>
        ) : (
          <ScrollRegion label="Danh sách cấu hình hệ thống">
            <ul className="divide-border divide-y">
              {list.map((s) => (
                <SettingRow key={s.key} setting={s} />
              ))}
            </ul>
          </ScrollRegion>
        )
      }
    </Loaded>
  );
}

function SettingRow({ setting }: { setting: SystemSetting }) {
  const update = useUpdateSystemSetting();
  return (
    <li className="py-3">
      {/* key theo giá trị để form nhận bản server vừa chuẩn hoá; mutation ở ngoài nên báo "đã lưu" không mất. */}
      <SettingForm key={setting.value} setting={setting} update={update} />
      {update.isSuccess && <ActionSuccess className="mt-2">Đã lưu cấu hình.</ActionSuccess>}
    </li>
  );
}

function SettingForm({
  setting,
  update,
}: {
  setting: SystemSetting;
  update: ReturnType<typeof useUpdateSystemSetting>;
}) {
  const [value, setValue] = useState(setting.value);
  const dirty = value !== setting.value;

  const submit = (e: FormEvent) => {
    e.preventDefault();
    update.mutate({ key: setting.key, value: value.trim() });
  };

  return (
    <form
      noValidate
      onSubmit={submit}
      className="grid gap-x-4 gap-y-2 sm:grid-cols-[minmax(0,1fr)_16rem_auto] sm:items-start"
    >
      <div className="min-w-0 space-y-1">
        <p className="figures text-sm font-medium">{setting.key}</p>
        <p className="text-muted-foreground text-xs">{setting.description}</p>
        <p className="text-muted-foreground text-xs">
          {setting.isStored && setting.updatedAt
            ? `Sửa lần cuối ${formatDateTime(setting.updatedAt)}`
            : 'Đang dùng giá trị mặc định'}
        </p>
      </div>
      {setting.valueType === 'Boolean' ? (
        <Checkbox
          label="Bật"
          checked={value.toLowerCase() === 'true'}
          onChange={(e) => setValue(e.target.checked ? 'true' : 'false')}
          className="sm:pt-1"
        />
      ) : (
        <Input
          aria-label={`Giá trị ${setting.key}`}
          type={setting.valueType === 'Integer' ? 'number' : 'text'}
          step={setting.valueType === 'Integer' ? 1 : undefined}
          value={value}
          required={setting.isRequired}
          onChange={(e) => setValue(e.target.value)}
          className={setting.valueType === 'Integer' ? 'figures' : undefined}
        />
      )}
      <Button type="submit" variant="default" disabled={!dirty || update.isPending}>
        {update.isPending ? 'Đang lưu…' : 'Lưu'}
      </Button>
      {update.error && (
        <div className="sm:col-span-3">
          <ProblemNotice
            flash
            error={update.error}
            messages={{
              SETTING_VALUE_INVALID: `Giá trị không đúng dạng ${setting.valueType}.`,
              SETTING_NOT_FOUND: 'Khoá này không còn trong danh mục — tải lại trang.',
            }}
          />
        </div>
      )}
    </form>
  );
}

/**
 * SCR-14 · Cài đặt hệ thống — phần thông báo xử lý dữ liệu (FR-USR-05): lịch sử phiên bản, soạn
 * bản mới, ai chưa xác nhận; công tắc AI theo kỳ (AI-05) và danh mục cấu hình hệ thống (USR-02).
 */
export default function SettingsPage() {
  const versions = usePrivacyNoticeVersions();
  const [selected, setSelected] = useState<number | null>(null);

  return (
    <Page
      className="usr-workspace"
      title="Cài đặt hệ thống"
      description="Thông báo xử lý dữ liệu. Ai chưa xác nhận phiên bản hiện hành sẽ bị chặn cho tới khi xác nhận."
    >
      <Loaded query={versions} rows={6}>
        {(list) => (
          <div className="grid grid-cols-1 items-stretch gap-6 xl:grid-cols-12">
            <Section
              id="versions"
              title="Phiên bản"
              hint="mới nhất trước"
              className="xl:col-span-12"
            >
              <Versions versions={list} selected={selected} onSelect={setSelected} />
              {selected !== null && (
                <div className="mt-6">
                  <p className="text-muted-foreground pb-2 text-xs">
                    Nội dung v{selected}, đúng như người dùng đọc
                  </p>
                  <VersionContent version={selected} />
                </div>
              )}
            </Section>
            <Section id="publish" title="Đăng phiên bản mới" className="xl:col-span-6">
              <PublishForm blockedByPending={list.find((v) => v.status === 'Pending')} />
            </Section>
            <Section id="acks" title="Ai đã / chưa xác nhận" className="xl:col-span-6">
              <Acknowledgements versions={list} />
            </Section>
            <Section id="ai" title="AI theo kỳ" className="xl:col-span-12">
              <TermAiSettingsPanel />
            </Section>
            <Section
              id="system"
              title="Cấu hình hệ thống"
              hint="Danh mục khoá đóng, chỉ sửa giá trị"
              className="xl:col-span-12"
            >
              <SystemSettings />
            </Section>
          </div>
        )}
      </Loaded>
    </Page>
  );
}
