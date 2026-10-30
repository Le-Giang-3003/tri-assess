import { Missing, Row, StatusTag } from '@/components/common/DataList';
import { Loaded } from '@/components/common/Page';
import { PanelLink } from '@/components/common/PanelLink';
import { ROUTES } from '@/constants/routes';

import { useMe } from '../api/auth-api';

/**
 * Panel của dashboard Sinh viên (SCR-03) — FR-USR-04, FR-USR-05. Thiếu GitHub username thì
 * Analytics không đo được đóng góp của sinh viên đó, nên nói rõ hệ quả thay vì chỉ ghi "chưa khai".
 */
export function StudentProfilePanel() {
  const me = useMe();
  return (
    <Loaded query={me} rows={3}>
      {(m) => (
        <div className="space-y-4">
          <dl className="border-border border-t">
            <Row label="Mã sinh viên">
              {m.student ? <span className="figures">{m.student.studentCode}</span> : <Missing />}
            </Row>
            <Row label="GitHub username">
              {m.student?.gitHubUsername ? (
                <span className="figures">{m.student.gitHubUsername}</span>
              ) : (
                <span className="space-y-1">
                  <StatusTag tone="alert">Chưa khai</StatusTag>
                  <span className="text-muted-foreground block text-xs">
                    Chưa khai thì commit của bạn không được tính vào phân tích đóng góp của nhóm.
                  </span>
                </span>
              )}
            </Row>
            <Row label="Dùng dữ liệu cho nghiên cứu">
              {m.privacyNotice.researchConsent ? 'Đồng ý' : 'Không đồng ý'}
              <span className="text-muted-foreground block text-xs">
                Không bắt buộc, không chặn việc dùng nền tảng; đổi ý được bất cứ lúc nào.
              </span>
            </Row>
          </dl>
          <PanelLink to={ROUTES.account}>Mở Tài khoản của tôi</PanelLink>
        </div>
      )}
    </Loaded>
  );
}
