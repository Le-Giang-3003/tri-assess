import { TriangleAlert } from 'lucide-react';
import { type FormEvent, useState } from 'react';

import { Note } from '@/components/common/DataList';
import { Field } from '@/components/common/Field';
import { ProblemNotice } from '@/components/common/ProblemNotice';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { toApiError } from '@/lib/problem-details';
import { useSession } from '@/stores/session';

import { useUpdateUser } from '../api/usr-api';
import type { UpdateUserBody, UserDetail } from '../types';

const MESSAGES = {
  VALIDATION_FAILED: 'Chưa lưu được — xem lại các ô có chữ đỏ.',
  USER_EMAIL_TAKEN: 'Email này đã thuộc một tài khoản khác.',
  STUDENT_CODE_TAKEN: 'Mã sinh viên này đã thuộc một tài khoản khác.',
  LECTURER_CODE_TAKEN: 'Mã giảng viên này đã thuộc một tài khoản khác.',
  GITHUB_USERNAME_TAKEN: 'GitHub username này đang được một sinh viên khác khai.',
};

/** SCR-11 · Admin sửa email, họ tên và hồ sơ sinh viên / giảng viên — FR-USR-01, `PUT /users/{id}`. */
export function EditAccountForm({
  user,
  onSaved,
  onCancel,
}: {
  user: UserDetail;
  onSaved: () => void;
  onCancel: () => void;
}) {
  const save = useUpdateUser(user.id);
  const isSelf = useSession((s) => s.session?.user.id === user.id);
  const [email, setEmail] = useState(user.email);
  const emailChanged = email.trim().toLowerCase() !== user.email.toLowerCase();
  const errors = save.error ? toApiError(save.error).problem.errors : undefined;

  const submit = (e: FormEvent<HTMLFormElement>) => {
    e.preventDefault();
    const form = new FormData(e.currentTarget);
    const text = (name: keyof UpdateUserBody) => {
      const value = form.get(name);
      return typeof value === 'string' ? value.trim() : '';
    };
    save.mutate(
      {
        email: text('email'),
        fullName: text('fullName'),
        studentCode: text('studentCode') || null,
        major: text('major') || null,
        cohort: text('cohort') || null,
        gitHubUsername: text('gitHubUsername') || null,
        lecturerCode: text('lecturerCode') || null,
        department: text('department') || null,
      },
      { onSuccess: onSaved },
    );
  };

  const input = (
    name: Exclude<keyof UpdateUserBody, 'email'>,
    label: string,
    value: string | null,
    maxLength: number,
    options: { required?: boolean; hint?: string; pattern?: string } = {},
  ) => (
    <Field label={label} hint={options.hint} error={errors?.[name]?.[0]}>
      {(a) => (
        <Input
          {...a}
          name={name}
          defaultValue={value ?? ''}
          maxLength={maxLength}
          required={options.required}
          pattern={options.pattern}
          title={options.pattern && options.hint}
          className="h-9"
        />
      )}
    </Field>
  );

  return (
    <form onSubmit={submit} aria-label="Sửa tài khoản" className="space-y-4">
      <div className="grid grid-cols-1 items-start gap-4 sm:grid-cols-2">
        <Field label="Email" error={errors?.email?.[0]}>
          {(a) => (
            <Input
              {...a}
              name="email"
              type="email"
              value={email}
              onChange={(e) => setEmail(e.target.value)}
              required
              maxLength={256}
              className="h-9"
            />
          )}
        </Field>
        {input('fullName', 'Họ tên', user.fullName, 150, { required: true })}
        {user.student && (
          <>
            {input('studentCode', 'Mã sinh viên', user.student.studentCode, 20, { required: true })}
            {input('major', 'Chuyên ngành', user.student.major, 50)}
            {input('cohort', 'Khoá', user.student.cohort, 10)}
            {input('gitHubUsername', 'GitHub username', user.student.gitHubUsername, 39, {
              // Gỡ hẳn phải kèm lý do (FR-USR-04) nên không để trống được ở đây.
              required: !!user.student.gitHubUsername,
              pattern: '[A-Za-z0-9]+(-[A-Za-z0-9]+)*',
              hint: 'Chữ, số và gạch nối giữa. Muốn gỡ hẳn thì dùng khu GitHub username, có ghi lý do.',
            })}
          </>
        )}
        {user.lecturer && (
          <>
            {input('lecturerCode', 'Mã giảng viên', user.lecturer.lecturerCode, 20, {
              required: true,
            })}
            {input('department', 'Bộ môn', user.lecturer.department, 100)}
          </>
        )}
      </div>

      {emailChanged && (
        <Note icon={TriangleAlert}>
          {isSelf
            ? 'Đây là tài khoản của chính bạn. Lần đăng nhập sau phải dùng email mới, gõ sai là không vào lại được.'
            : 'Đổi email sẽ đăng xuất người này. Lần sau họ phải đăng nhập bằng email mới.'}
        </Note>
      )}
      {save.error && <ProblemNotice flash error={save.error} messages={MESSAGES} />}

      <div className="flex flex-wrap gap-2">
        <Button type="submit" disabled={save.isPending}>
          Lưu thay đổi
        </Button>
        <Button type="button" variant="outline" onClick={onCancel} disabled={save.isPending}>
          Huỷ
        </Button>
      </div>
    </form>
  );
}
