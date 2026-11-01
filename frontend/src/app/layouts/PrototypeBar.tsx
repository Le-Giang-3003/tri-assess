import { useQueryClient } from '@tanstack/react-query';
import {
  ClipboardList,
  Crown,
  GraduationCap,
  LayoutDashboard,
  ShieldCheck,
  User,
} from 'lucide-react';
import { NavLink, useNavigate } from 'react-router';

import { ROUTES } from '@/constants/routes';
import { useMe, usePasswordSignIn } from '@/features/auth/api/auth-api';
import { useSession } from '@/stores/session';

interface PersonaOption {
  key: string;
  name: string;
  role: string;
  label: string;
  email: string;
  badge: string;
  icon: typeof ShieldCheck;
}

const PERSONAS: PersonaOption[] = [
  {
    key: 'leader',
    name: 'Đỗ Gia Huy',
    role: 'Student',
    label: 'Leader (FA26SE108)',
    email: 'leader@triassess.local',
    badge: 'Sinh viên · Leader',
    icon: Crown,
  },
  {
    key: 'member',
    name: 'Võ Ngọc Anh',
    role: 'Student',
    label: 'Member (FA26SE108)',
    email: 'member@triassess.local',
    badge: 'Sinh viên · Member',
    icon: User,
  },
  {
    key: 'lecturer',
    name: 'Lê Văn Phúc',
    role: 'Lecturer',
    label: 'GVHD (Lê Văn Phúc)',
    email: 'lecturer@triassess.local',
    badge: 'GVHD chính',
    icon: GraduationCap,
  },
  {
    key: 'pm',
    name: 'Nguyễn Thu Hà',
    role: 'ProgramManager',
    label: 'PM (Nguyễn Thu Hà)',
    email: 'pm@triassess.local',
    badge: 'Chủ nhiệm ngành (PM)',
    icon: ClipboardList,
  },
  {
    key: 'admin',
    name: 'System Administrator',
    role: 'Admin',
    label: 'Admin',
    email: 'admin@triassess.local',
    badge: 'Quản trị hệ thống',
    icon: ShieldCheck,
  },
];

export function PrototypeBar() {
  const session = useSession((s) => s.session);
  const me = useMe();
  const passwordSignIn = usePasswordSignIn();
  const queryClient = useQueryClient();
  const navigate = useNavigate();

  const currentEmail = (me.data?.user.email ?? session?.user?.email ?? '').toLowerCase();
  const isLeader =
    currentEmail === 'leader@triassess.local' ||
    (me.data?.assignments?.teams?.some((t) => t.isLeader) ?? false);

  // Xác định persona hiện tại
  const currentPersona =
    PERSONAS.find((p) => {
      if (p.key === 'leader') return currentEmail === p.email || (p.role === 'Student' && isLeader);
      if (p.key === 'member') return currentEmail === p.email || (p.role === 'Student' && !isLeader);
      return currentEmail === p.email;
    }) ?? null;

  const handleSwitch = async (p: PersonaOption) => {
    if (passwordSignIn.isPending) return;
    try {
      await passwordSignIn.mutateAsync({
        email: p.email,
        password: 'AdminPassword123!',
      });
      await queryClient.invalidateQueries();
      // Nếu đang ở màn restricted của role khác, chuyển về trang chủ
      void navigate(ROUTES.home);
    } catch (err) {
      console.error('Không thể chuyển role', err);
    }
  };

  return (
    <aside className="protobar" aria-label="Thanh chuyển đổi vai trò thử nghiệm">
      <span className="lbl font-medium">Vai trò thử nghiệm:</span>
      <div className="seg" role="group" aria-label="Chọn tài khoản theo role">
        {PERSONAS.map((p) => {
          const isSelected = currentPersona?.key === p.key;
          const Icon = p.icon;
          return (
            <button
              key={p.key}
              type="button"
              aria-pressed={isSelected}
              disabled={passwordSignIn.isPending}
              onClick={() => void handleSwitch(p)}
              title={`${p.name} (${p.email}) — ${p.badge}`}
              className="inline-flex items-center gap-1.5 transition-colors"
            >
              <Icon className="size-3.5 shrink-0" aria-hidden="true" />
              <span>{p.label}</span>
            </button>
          );
        })}
      </div>

      <span className="sep" aria-hidden="true" />

      {/* Lối tắt nhanh vào các màn chính theo role hiện tại */}
      <div className="inline-flex items-center gap-2">
        <NavLink
          to={ROUTES.home}
          className={({ isActive }) =>
            `inline-flex items-center gap-1 ${isActive ? 'text-primary font-semibold' : ''}`
          }
        >
          <LayoutDashboard className="size-3.5" aria-hidden="true" />
          <span>Bảng vận hành</span>
        </NavLink>

        {currentPersona?.role === 'Student' && (
          <>
            <span>·</span>
            <NavLink
              to={ROUTES.teamRegistration}
              className={({ isActive }) =>
                `hover:text-primary ${isActive ? 'text-primary font-semibold' : ''}`
              }
            >
              Phiếu đăng ký (SCR-50)
            </NavLink>
            <span>·</span>
            <NavLink
              to={ROUTES.teamDeclarations}
              className={({ isActive }) =>
                `hover:text-primary ${isActive ? 'text-primary font-semibold' : ''}`
              }
            >
              Use case & demo (SCR-51)
            </NavLink>
            <span>·</span>
            <NavLink
              to={ROUTES.teamTraceability}
              className={({ isActive }) =>
                `hover:text-primary ${isActive ? 'text-primary font-semibold' : ''}`
              }
            >
              Truy vết (SCR-55)
            </NavLink>
          </>
        )}

        {currentPersona?.role === 'Lecturer' && (
          <>
            <span>·</span>
            <NavLink
              to={ROUTES.supTeams}
              className={({ isActive }) =>
                `hover:text-primary ${isActive ? 'text-primary font-semibold' : ''}`
              }
            >
              Nhóm hướng dẫn (SCR-32)
            </NavLink>
          </>
        )}

        {currentPersona?.role === 'ProgramManager' && (
          <>
            <span>·</span>
            <NavLink
              to={ROUTES.pmTeams}
              className={({ isActive }) =>
                `hover:text-primary ${isActive ? 'text-primary font-semibold' : ''}`
              }
            >
              Nhóm (SCR-21)
            </NavLink>
            <span>·</span>
            <NavLink
              to={ROUTES.pmTerms}
              className={({ isActive }) =>
                `hover:text-primary ${isActive ? 'text-primary font-semibold' : ''}`
              }
            >
              Kỳ học & OGA (SCR-15)
            </NavLink>
            <span>·</span>
            <NavLink
              to={ROUTES.pmImports}
              className={({ isActive }) =>
                `hover:text-primary ${isActive ? 'text-primary font-semibold' : ''}`
              }
            >
              Import danh sách (SCR-20)
            </NavLink>
          </>
        )}

        {currentPersona?.role === 'Admin' && (
          <>
            <span>·</span>
            <NavLink
              to={ROUTES.adminUsers}
              className={({ isActive }) =>
                `hover:text-primary ${isActive ? 'text-primary font-semibold' : ''}`
              }
            >
              Người dùng (SCR-10)
            </NavLink>
            <span>·</span>
            <NavLink
              to={ROUTES.adminSettings}
              className={({ isActive }) =>
                `hover:text-primary ${isActive ? 'text-primary font-semibold' : ''}`
              }
            >
              Quyền riêng tư (SCR-14)
            </NavLink>
            <span>·</span>
            <NavLink
              to={ROUTES.adminAudit}
              className={({ isActive }) =>
                `hover:text-primary ${isActive ? 'text-primary font-semibold' : ''}`
              }
            >
              Audit log (SCR-13)
            </NavLink>
          </>
        )}
      </div>

      <div className="grow" />

      {passwordSignIn.isPending && (
        <span className="figures text-primary animate-pulse text-xs font-semibold">
          Đang chuyển vai trò...
        </span>
      )}
    </aside>
  );
}
