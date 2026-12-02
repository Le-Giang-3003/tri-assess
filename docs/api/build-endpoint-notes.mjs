// Sinh docs/api/endpoint-notes.md từ XML doc comment của controller.
//
//   node docs/api/build-endpoint-notes.mjs
//
// Vì sao cần script này: từ 2026-12-02 Swagger UI KHÔNG còn hiển thị summary/remarks của
// endpoint nữa (OperationNotesFilter gỡ chúng đi để danh sách endpoint đọc được bằng mắt).
// Ghi chú vẫn phải sống trong code — checklist PR §5 #2 bắt mọi handler nêu mã FR, và IDE
// tooltip là chỗ người viết code đọc chúng. Script này gom toàn bộ ghi chú đó về một file để
// đối chiếu khi làm, nên hai bên không bao giờ lệch: sửa comment trong code rồi chạy lại là xong.
//
// Chỉ ĐỌC controller, chỉ GHI đúng một file endpoint-notes.md. Không chạm swagger, không chạm DB.

import { readFileSync, readdirSync, writeFileSync } from 'node:fs';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const here = dirname(fileURLToPath(import.meta.url));
const repoRoot = resolve(here, '..', '..');
const controllerDir = join(repoRoot, 'backend', 'src', 'TriAssess.Api', 'Controllers');
const outPath = join(here, 'endpoint-notes.md');

// ── gỡ tag XML doc thành markdown ──────────────────────────────────────────

/** Đổi một khối XML doc thành markdown, giữ nguyên chữ của tác giả. */
function xmlToMd(raw) {
  let s = raw;
  s = s.replace(/<para>\s*/g, '\n\n').replace(/\s*<\/para>/g, '');
  s = s.replace(/<c>([\s\S]*?)<\/c>/g, (_, t) => '`' + t.replace(/\s+/g, ' ').trim() + '`');
  s = s.replace(/<b>([\s\S]*?)<\/b>/g, (_, t) => '**' + t.replace(/\s+/g, ' ').trim() + '**');
  s = s.replace(/<i>([\s\S]*?)<\/i>/g, (_, t) => '*' + t.replace(/\s+/g, ' ').trim() + '*');
  s = s.replace(/<see\s+cref="(?:[A-Za-z]:)?([^"]*)"\s*\/>/g, (_, t) => '`' + t.split('.').pop() + '`');
  s = s.replace(/<see\s+cref="(?:[A-Za-z]:)?[^"]*"\s*>([\s\S]*?)<\/see>/g, '$1');
  s = s.replace(/<see\s+langword="([^"]*)"\s*\/>/g, '`$1`');
  s = s.replace(/<paramref\s+name="([^"]*)"\s*\/>/g, '`$1`');
  s = s.replace(/<item>\s*<description>([\s\S]*?)<\/description>\s*<\/item>/g, '\n- $1');
  s = s.replace(/<\/?(?:list|listheader|item|description|term)[^>]*>/g, '\n');
  s = s.replace(/<br\s*\/?>/g, '\n');
  s = s.replace(/<\/?[a-zA-Z][^>]*>/g, '');
  s = s.replace(/&lt;/g, '<').replace(/&gt;/g, '>').replace(/&quot;/g, '"').replace(/&amp;/g, '&');
  // Gộp dòng trong cùng đoạn (XML doc ngắt dòng theo cột 100), giữ ngắt đoạn.
  return s
    .split(/\n{2,}/)
    .map((p) => p.split('\n').map((l) => l.trim()).filter(Boolean).join(' '))
    .filter(Boolean)
    .join('\n\n')
    .trim();
}

/** Lấy mọi lần xuất hiện của một tag cấp cao nhất trong khối doc. */
function tagText(block, name) {
  const re = new RegExp(`<${name}>([\\s\\S]*?)<\\/${name}>`, 'g');
  const out = [];
  let m;
  while ((m = re.exec(block)) !== null) {
    const t = xmlToMd(m[1]);
    if (t) out.push(t);
  }
  return out.join('\n\n');
}

// ── đọc controller ─────────────────────────────────────────────────────────

const HTTP = /^\[Http(Get|Post|Put|Patch|Delete|Head|Options)(?:\(\s*"([^"]*)"[^)]*\))?/;
const ROUTE = /^\[Route\(\s*"([^"]*)"\s*\)\]$/;
const CLASS = /^\s*(?:public|internal)\s+(?:sealed\s+)?(?:abstract\s+)?(?:partial\s+)?class\s+(\w+)/;
const AUTHZ = /^\[Authorize(?:\(|\])/;
const ANON = /^\[AllowAnonymous\]$/;
const SECTION = /^\s*\/\/\s*[─\-=]{2,}\s*(.+?)\s*[─\-=]{2,}\s*$/;
const SIGNATURE = /^\s*(?:public|internal)\s+(?:static\s+)?(?:async\s+)?[\w<>,\[\]\?\s\.]+?\s(\w+)\s*\(/;

/** Attribute có thể trải nhiều dòng — gom tới khi cân ngoặc. */
function balanced(s) {
  let depth = 0;
  let inString = false;
  for (const ch of s) {
    if (ch === '"') inString = !inString;
    else if (!inString && (ch === '(' || ch === '[')) depth++;
    else if (!inString && (ch === ')' || ch === ']')) depth--;
  }
  return depth <= 0;
}

/** Ghép `[Route]` của lớp với path của `[Http*]`. */
function joinRoute(base, rel) {
  if (rel.startsWith('/')) return rel;
  const b = (base ?? '').replace(/^\/+|\/+$/g, '');
  const r = rel.replace(/^\/+/, '');
  if (!b) return '/' + r;
  return r ? `/${b}/${r}` : `/${b}`;
}

/** Rút danh sách role khỏi `[Authorize(Roles = ...)]`. */
function rolesOf(attr) {
  const m = attr.match(/Roles\s*=\s*([\s\S]+?)\s*\)\]$/);
  if (!m) return 'đã đăng nhập';
  return m[1]
    .replace(/RoleNames\./g, '')
    .replace(/[$"{}]/g, '')
    .replace(/\s*\+\s*/g, ',')
    .replace(/\s*,\s*/g, ', ')
    .trim();
}

const files = readdirSync(controllerDir)
  .filter((f) => f.endsWith('.cs') && f !== 'ApiControllerBase.cs')
  .sort();

const controllers = [];

for (const file of files) {
  const lines = readFileSync(join(controllerDir, file), 'utf8').split(/\r?\n/);
  let doc = [];
  let attrs = [];
  let pendingRoute = null;
  let current = null;
  let section = null;

  for (let i = 0; i < lines.length; i++) {
    const line = lines[i];

    if (/^\s*\/\/\//.test(line)) {
      if (attrs.length) { doc = []; attrs = []; }
      doc.push(line.replace(/^\s*\/\/\/\s?/, ''));
      continue;
    }

    const sec = line.match(SECTION);
    if (sec) { section = sec[1].trim(); doc = []; attrs = []; continue; }

    if (line.trim() === '') { if (!attrs.length) doc = []; continue; }
    if (/^\s*\/\//.test(line)) continue;

    if (/^\s*\[/.test(line)) {
      let attr = line.trim();
      while (!balanced(attr) && i + 1 < lines.length) attr += ' ' + lines[++i].trim();
      attrs.push(attr);
      const r = attr.match(ROUTE);
      if (r) pendingRoute = r[1];
      continue;
    }

    const cls = line.match(CLASS);
    if (cls) {
      const block = doc.join('\n');
      current = {
        file,
        name: cls[1],
        route: pendingRoute ?? '',
        summary: tagText(block, 'summary'),
        remarks: tagText(block, 'remarks'),
        roles: attrs.filter((a) => AUTHZ.test(a)).map(rolesOf),
        anonymous: attrs.some((a) => ANON.test(a)),
        actions: [],
      };
      controllers.push(current);
      pendingRoute = null;
      section = null;
      doc = [];
      attrs = [];
      continue;
    }

    // Chữ ký có thể trải hai dòng khi kiểu trả về quá dài (ví dụ
    // `public async Task<ActionResult<ApiResponse<IReadOnlyList<T>>>>` rồi xuống dòng mới tới tên
    // method). Gom tới khi gặp ngoặc mở; dừng ở `;` hoặc `{` để không nuốt field và property.
    let sigLine = line;
    let sigEnd = i;
    while (
      /^\s*(?:public|internal)\s/.test(line) &&
      !/[(;{]/.test(sigLine) &&
      sigEnd + 1 < lines.length
    ) {
      sigLine += ' ' + lines[++sigEnd].trim();
    }

    const sig = sigLine.match(SIGNATURE);
    if (sig && current) {
      i = sigEnd;
      const http = attrs.map((a) => a.match(HTTP)).find(Boolean);
      if (http) {
        const block = doc.join('\n');
        current.actions.push({
          section,
          verb: http[1].toUpperCase(),
          path: joinRoute(current.route, http[2] ?? ''),
          name: sig[1],
          summary: tagText(block, 'summary'),
          remarks: tagText(block, 'remarks'),
          anonymous: attrs.some((a) => ANON.test(a)),
          roles: attrs.filter((a) => AUTHZ.test(a)).map(rolesOf),
          produces: attrs.filter((a) => /^\[ProducesResponseType/.test(a)).length,
        });
      }
      doc = [];
      attrs = [];
      continue;
    }

    doc = [];
    attrs = [];
  }
}

// ── gom theo module ────────────────────────────────────────────────────────

const MODULES = {
  AUTH: 'AUTH · Xác thực và phiên đăng nhập',
  USR: 'USR · Người dùng, hồ sơ, cấu hình hệ thống',
  ACD: 'ACD · Kỳ học, lớp, nhóm, mốc',
  REG: 'REG · Đăng ký đề tài và use case',
  FWK: 'FWK · Khung đánh giá',
  SCH: 'SCH · Xếp lịch hội đồng',
  EVD: 'EVD · Minh chứng và bài nộp',
  OBS: 'OBS · Ghi nhận quan sát và biên bản',
  ANL: 'ANL · Phân tích repository',
  AI: 'AI · Kiểm tra bằng mô hình ngôn ngữ',
  TRI: 'TRI · Tam giác hoá và quyết định',
  RPT: 'RPT · Báo cáo và thông báo',
  KHÁC: 'KHÁC · chưa gán được module',
};

function moduleOf(controller) {
  const head = controller.summary.match(/^([A-Z]{2,4})\s*·/);
  if (head && MODULES[head[1]]) return head[1];
  const hits = {};
  const text = JSON.stringify(controller);
  for (const m of text.matchAll(/FR-([A-Z]{2,4})-\d+/g)) hits[m[1]] = (hits[m[1]] ?? 0) + 1;
  const best = Object.entries(hits).sort((a, b) => b[1] - a[1])[0];
  return best && MODULES[best[0]] ? best[0] : 'KHÁC';
}

for (const c of controllers) c.module = moduleOf(c);

const grouped = Object.keys(MODULES)
  .map((key) => [
    key,
    controllers
      .filter((c) => c.module === key)
      .sort((a, b) => a.route.localeCompare(b.route) || a.name.localeCompare(b.name)),
  ])
  .filter(([, list]) => list.length > 0);

// ── xuất markdown ──────────────────────────────────────────────────────────

const anchor = (s) => s.toLowerCase().replace(/[^a-z0-9\s-]/g, '').trim().replace(/\s+/g, '-');
const totalActions = controllers.reduce((n, c) => n + c.actions.length, 0);
const today = new Date().toISOString().slice(0, 10);

const out = [];
const push = (...xs) => out.push(...xs, '');

push('# Ghi chú endpoint — bản trích từ code');
push(
  '> **File này được SINH RA — đừng sửa tay.** Nguồn là XML doc comment của từng action trong',
  '> `backend/src/TriAssess.Api/Controllers/`. Sửa comment trong code rồi sinh lại:',
  '>',
  '> ```powershell',
  '> node docs/api/build-endpoint-notes.mjs',
  '> ```'
);
push(
  'Swagger UI **không còn hiển thị** ghi chú của endpoint: `OperationNotesFilter` gỡ `summary` và',
  '`description` khỏi mọi operation để danh sách endpoint đọc được bằng mắt. Ghi chú vẫn sống trong',
  'code (IDE tooltip, và checklist PR §5 #2 vẫn bắt mọi handler nêu mã FR), và được gom về đây để',
  'đối chiếu khi làm. Muốn xem lại ghi chú ngay trên Swagger thì đặt `Swagger:ShowOperationNotes` = `true`.'
);
push(
  '**File này KHÔNG phải hợp đồng HTTP.** Request body, response body, mã lỗi đầy đủ và TypeScript',
  'interface vẫn ở `docs/api/<module>.md`; khi hai bên lệch thì file module đúng, vì nó được cập nhật',
  'từ code trong cùng PR (checklist §5 #12). Ở đây chỉ có ghi chú ngắn kèm ràng buộc phân quyền.'
);
push(
  `Tính tới ${today}: **${totalActions} action** trên **${controllers.length} controller class** ` +
  `trong ${files.length} file.`
);

push('## Mục lục');
const toc = ['| Module | Controller | Route gốc | Action |', '| --- | --- | --- | ---: |'];
for (const [key, list] of grouped) {
  for (const [idx, c] of list.entries()) {
    toc.push(
      `| ${idx === 0 ? `**${key}**` : ''} | [\`${c.name}\`](#${anchor(c.name)}) | ` +
      `\`${c.route ? '/' + c.route.replace(/^\/+/, '') : '— (khai trên từng action)'}\` | ${c.actions.length} |`
    );
  }
}
push(toc.join('\n'));

// ── chỗ chưa chuẩn ─────────────────────────────────────────────────────────
// Bốn phép kiểm này đều rút từ checklist PR §5: #2 (mã FR trong summary), #6 (mỗi nguyên nhân lỗi
// một mã riêng — nên remarks phải liệt kê mã lỗi), #7b (ProducesResponseType khai ApiResponse<T>).
// Script chỉ BÁO, không sửa: sửa thuộc về PR của người sở hữu endpoint đó.
const deviations = [];
for (const c of controllers) {
  if (!c.summary) {
    deviations.push([`\`${c.name}\``, '—', 'Controller không có `<summary>` ở cấp lớp']);
  }
  for (const a of c.actions) {
    const where = `\`${a.verb} ${a.path}\``;
    const who = `\`${c.name}.${a.name}\``;
    if (!a.summary) deviations.push([who, where, 'Action không có `<summary>`']);
    else if (!/FR-[A-Z]{2,4}-\d+/.test(a.summary)) deviations.push([who, where, 'Summary không nêu mã `FR-xxx-nn`']);
    if (!a.produces) deviations.push([who, where, 'Không khai `[ProducesResponseType]`']);
    else if (a.produces === 1 && a.verb !== 'DELETE') {
      deviations.push([who, where, 'Chỉ khai 1 `[ProducesResponseType]` — thiếu nhánh lỗi']);
    }
    if (a.summary && !/Lỗi:/.test(a.remarks)) deviations.push([who, where, 'Remarks không liệt kê mã lỗi (`Lỗi: …`)']);
  }
}

push('## Chỗ chưa chuẩn');
if (deviations.length === 0) {
  push('Không có — mọi action đều có summary nêu mã FR, khai `[ProducesResponseType]` và liệt kê mã lỗi.');
} else {
  push(
    `${deviations.length} điểm lệch so với checklist PR §5 (#2 mã FR, #6 mã lỗi riêng, #7b ` +
    '`ProducesResponseType`). Đây là DANH SÁCH VIỆC, không phải lỗi chặn — script chỉ báo, không sửa.'
  );
  const rows = ['| Vị trí | Endpoint | Điểm lệch |', '| --- | --- | --- |'];
  for (const [who, where, what] of deviations) rows.push(`| ${who} | ${where} | ${what} |`);
  push(rows.join('\n'));
}

for (const [key, list] of grouped) {
  push('---');
  push(`## ${MODULES[key]}`);

  for (const c of list) {
    push(`### ${c.name}`);

    const meta = [
      `\`${c.route ? '/' + c.route.replace(/^\/+/, '') : '— route khai trên từng action'}\``,
      `\`${c.file}\``,
      `${c.actions.length} action`,
    ];
    if (c.anonymous) meta.push('lớp 1: **ẩn danh**');
    else if (c.roles.length) meta.push(`lớp 1: ${c.roles.map((r) => `\`${r}\``).join(' + ')}`);
    push(meta.join(' · '));

    if (c.summary) push(c.summary);
    if (c.remarks) push(c.remarks);

    let lastSection = null;
    for (const a of c.actions) {
      if (a.section && a.section !== lastSection) {
        push(`#### ${a.section}`);
        lastSection = a.section;
      }

      push(`##### \`${a.verb} ${a.path}\``);

      const roles = a.anonymous
        ? '**ẩn danh**'
        : a.roles.length
          ? a.roles.map((r) => `\`${r}\``).join(' + ')
          : 'kế thừa lớp controller';
      push(`*Action* \`${a.name}\` · *Quyền* ${roles}`);

      if (a.summary) push(a.summary);
      if (a.remarks) push(a.remarks);
    }
  }
}

writeFileSync(outPath, out.join('\n').replace(/\n{3,}/g, '\n\n'), 'utf8');

console.log(`Đã ghi ${outPath}`);
console.log(`${controllers.length} controller class · ${totalActions} action · ${files.length} file`);
for (const [key, list] of grouped) {
  const n = list.reduce((acc, c) => acc + c.actions.length, 0);
  console.log(`  ${key.padEnd(5)} ${String(list.length).padStart(2)} class  ${String(n).padStart(3)} action`);
}
