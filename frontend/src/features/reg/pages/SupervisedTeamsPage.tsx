import { Note } from '@/components/common/DataList';
import { Loaded, Page } from '@/components/common/Page';
import { useTerms } from '@/features/acd/api/acd-api';
import { useMe } from '@/features/auth/api/auth-api';

import { SupervisedTeamCard } from '../components/SupervisedTeamCard';

/** SCR-32 · Nhóm hướng dẫn — từ `assignments.supervisedTeams` của `/auth/me`. */
export default function SupervisedTeamsPage() {
  const me = useMe();
  const terms = useTerms();
  const termNames = new Map((terms.data ?? []).map((term) => [term.id, term.code]));
  const teams = [...(me.data?.assignments.supervisedTeams ?? [])].sort(
    (a, b) => b.termId - a.termId || a.projectCode.localeCompare(b.projectCode),
  );

  return (
    <Page
      className="reg-workspace"
      title="Nhóm hướng dẫn"
      description="Nhóm bạn là GVHD. Bấm vào một ô trên thẻ để mở phần đó."
    >
      <Loaded query={me} rows={4}>
        {() =>
          teams.length === 0 ? (
            <Note>
              Bạn chưa được phân công hướng dẫn nhóm nào. Program Manager phân công ở màn Nhóm.
            </Note>
          ) : (
            <ul
              aria-label="Danh sách nhóm hướng dẫn"
              className="stagger grid grid-cols-1 items-start gap-4 2xl:grid-cols-2"
            >
              {teams.map((t) => (
                <SupervisedTeamCard
                  key={t.teamId}
                  team={t}
                  termName={termNames.get(t.termId) ?? `#${t.termId}`}
                />
              ))}
            </ul>
          )
        }
      </Loaded>
    </Page>
  );
}
