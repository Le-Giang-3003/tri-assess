import { Note } from '@/components/common/DataList';
import { Page } from '@/components/common/Page';

import { ExportPanel } from '../components/ExportPanel';

/** SCR-28 — bộ dữ liệu nghiên cứu (FR-RPT-05). Nói bốn tính chất của file TRƯỚC khi PM bấm xuất. */
export function ResearchExportPage() {
  return (
    <Page title="Xuất dữ liệu nghiên cứu">
      <div className="space-y-6">
        <Note dismissible>
          <ul className="list-disc space-y-1 pl-4">
            <li>
              Chỉ gồm dữ liệu của người đã đồng ý nghiên cứu: một người chưa đồng ý là bỏ cả dòng.
            </li>
            <li>Số dòng bị bỏ nằm ngay trong file, ở sheet “Loại trừ”.</li>
            <li>Không tên, email, mã sinh viên hay mã nhóm — chỉ có bút danh.</li>
            <li>
              Bút danh sinh lại mỗi lần xuất, nên không ghép được hai lần xuất. Nghiên cứu dọc: xuất
              một lần cho cả phạm vi.
            </li>
          </ul>
        </Note>
        <p className="text-sm">
          Phạm vi: <b>mọi kỳ và mọi mốc</b> — đúng cách cho nghiên cứu dọc.
        </p>
        <ExportPanel type="ResearchDataset" scope={{}} />
      </div>
    </Page>
  );
}
