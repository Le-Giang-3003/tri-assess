// Sinh docs/api/endpoint-notes.md từ XML doc comment của controller.
//
//   node docs/api/build-endpoint-notes.mjs
//
// Vì sao cần script này: từ 2026-12-02 Swagger UI KHÔNG còn hiển thị summary/remarks của
// endpoint nữa (SwaggerNotesFilter gỡ chúng đi để danh sách endpoint đọc được bằng mắt).
// Ghi chú vẫn phải sống trong code — checklist PR §5 #2 bắt mọi handler nêu mã FR, và IDE
// tooltip là chỗ người viết code đọc chúng. Script này gom toàn bộ ghi chú đó về một file để
// đối chiếu khi làm, nên hai bên không bao giờ lệch: sửa comment trong code rồi chạy lại là xong.
//
// Chỉ ĐỌC controller. GHI endpoint-notes.md (mục lục) + endpoint-notes/<module>.md (ghi chú
// của từng module). Không chạm swagger, không chạm DB, không chạm docs/api/<module>.md.

import { readFileSync, readdirSync, writeFileSync, mkdirSync, rmSync } from 'node:fs';
import { execFileSync } from 'node:child_process';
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

// ── xuất markdown ──────────────────────────────────────────
//
// HAI TẦNG, không phải một file:
//
//   endpoint-notes.md          — mục lục: số liệu, bảng 40 controller, bảng *Chỗ chưa chuẩn*
//   endpoint-notes/<module>.md — ghi chú của riêng một module, một file mỗi module
//
// Vì sao tách: bản một file lên 128 KB, và người đọc nó bao giờ cũng đang làm ĐÚNG MỘT module —
// 11 phần còn lại chỉ làm trôi thanh cuộn. Tách theo module cũng khớp cách đánh số của `docs/api/`:
// mỗi module đã có một file hợp đồng HTTP, nay có thêm một file ghi chú đứng cạnh nó.
//
// `endpoint-notes.md` GIỮ NGUYÊN TÊN và vẫn là cửa vào: mọi link đã trỏ tới nó (CLAUDE.md,
// docs/api/README.md) không phải sửa.

const anchor = (s) => s.toLowerCase().replace(/[^a-z0-9\s-]/g, '').trim().replace(/\s+/g, '-');
const totalActions = controllers.reduce((n, c) => n + c.actions.length, 0);

// Tên file của một module. `KHÁC` bỏ dấu vì tên file không nên mang ký tự ngoài ASCII.
const moduleFile = (key) => (key === 'KHÁC' ? 'khac' : key.toLowerCase()) + '.md';

// File hợp đồng HTTP tương ứng — chỉ trỏ khi nó có thật, vì `KHÁC` không có.
const contractFile = (key) => (MODULES[key] && key !== 'KHÁC' ? key.toLowerCase() + '.md' : null);

// Ngày lấy từ commit CUỐI cùng chạm vào `Controllers/`, không phải `new Date()`.
//
// Dùng ngày hôm nay thì file sinh ra đổi MỖI NGÀY dù code không đổi một chữ: `git status` bẩn
// vô cớ, và diễn ra cái điều ngược với thứ dòng chữ này muốn nói — rằng ghi chú này đúng tới ngày
// đó. Ngày của commit cuối trả lời đúng câu hỏi “bản trích này ứng với code nào”, và nó giống nhau
// trên mọi máy, mọi lần clone.
function controllersLastChanged() {
  try {
    const d = execFileSync('git', ['log', '-1', '--format=%cs', '--', controllerDir], {
      cwd: repoRoot,
      encoding: 'utf8',
    }).trim();
    if (/^\d{4}-\d{2}-\d{2}$/.test(d)) return d;
  } catch {
    // không có git, hoặc chưa commit lần nào — rơi xuống ngày hôm nay
  }
  return new Date().toISOString().slice(0, 10);
}
const stamp = controllersLastChanged();

// ── chỗ chưa chuẩn ──────────────────────────────────────
// Các phép kiểm này đều rút từ checklist PR §5: #2 (mã FR trong summary), #6 (mỗi nguyên nhân lỗi
// một mã riêng — nên remarks phải liệt kê mã lỗi), #7b (ProducesResponseType khai ApiResponse<T>),
// #7c (một controller một file, tên file = tên class).
// Script chỉ BÁO, không sửa: sửa thuộc về PR của người sở hữu endpoint đó.
//
// Mỗi điểm lệch mang theo `module` để file của từng module chỉ hiện phần của mình — chủ sở hữu
// module không phải lọc 12 dòng để tìm dòng của mình.
const deviations = [];
for (const c of controllers) {
  const add = (where, what) => deviations.push({ module: c.module, who: `\`${c.name}\``, where, what });
  if (!c.summary) add('—', 'Controller không có `<summary>` ở cấp lớp');

  // §7c — một controller một file, tên file = tên class. Đây là phép kiểm có ích hơn vẻ ngoài của
  // nó: hai controller nằm chung một file thì người sửa endpoint của controller thứ hai không tìm
  // ra file bằng tên class, và mọi dòng `git log` của hai tài nguyên khác nhau trộn vào một lịch sử.
  if (c.file !== `${c.name}.cs`) {
    add('—', `Khai trong \`${c.file}\` — §7c đòi một controller một file, tên file = tên class`);
  }

  for (const a of c.actions) {
    const where = `\`${a.verb} ${a.path}\``;
    const who = `\`${c.name}.${a.name}\``;
    const addA = (what) => deviations.push({ module: c.module, who, where, what });
    if (!a.summary) addA('Action không có `<summary>`');
    else if (!/FR-[A-Z]{2,4}-\d+/.test(a.summary)) addA('Summary không nêu mã `FR-xxx-nn`');
    if (!a.produces) addA('Không khai `[ProducesResponseType]`');
    else if (a.produces === 1 && a.verb !== 'DELETE') addA('Chỉ khai 1 `[ProducesResponseType]` — thiếu nhánh lỗi');
    if (a.summary && !/Lỗi:/.test(a.remarks)) addA('Remarks không liệt kê mã lỗi (`Lỗi: …`)');
  }
}

const deviationTable = (list) =>
  ['| Vị trí | Endpoint | Điểm lệch |', '| --- | --- | --- |']
    .concat(list.map((d) => `| ${d.who} | ${d.where} | ${d.what} |`))
    .join('\n');

// ── một file mỗi module ───────────────────────────────────

/** Phần thân của một controller — dùng chung, nên hai tầng không bao giờ lệch cách trình bày. */
function controllerSection(c, push) {
  push(`## ${c.name}`);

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

  // Cấp heading của action là một bậc dưới cái gần nhất ở TRÊN nó: section (h3) nếu controller đã
  // mở section, còn không thì chính controller (h2). Chỉ 4/12 module chia section, và ngay trong số
  // đó có controller mà vài action đứng TRƯỚC section đầu tiên — treo chúng ở h4 là bỏ trống một
  // bậc, mà mục lục tự sinh của GitHub dựng cây theo cấp nên action sẽ tụt sai nhánh.
  let lastSection = null;
  for (const a of c.actions) {
    if (a.section && a.section !== lastSection) {
      push(`### ${a.section}`);
      lastSection = a.section;
    }

    push(`${lastSection ? '####' : '###'} \`${a.verb} ${a.path}\``);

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

const notesDir = join(here, 'endpoint-notes');
mkdirSync(notesDir, { recursive: true });

// Mỗi lần sinh là một lần dựng lại cả thư mục. Một module hết controller (ví dụ `KHÁC` sau khi
// comment trong code được sửa) phải KHÔNG để lại file cũ — file đó sẽ không còn ai nhắc tới từ
// mục lục, nên nó trở thành ghi chú mồ côi không ai biết là đã lạc hậu.
const stale = readdirSync(notesDir).filter((f) => f.endsWith('.md'));

const written = [];

for (const [key, list] of grouped) {
  const out = [];
  const push = (...xs) => out.push(...xs, '');
  const nActions = list.reduce((n, c) => n + c.actions.length, 0);
  const mine = deviations.filter((d) => d.module === key);
  const contract = contractFile(key);

  push(`# Ghi chú endpoint — ${MODULES[key]}`);
  push(
    '> **File này được SINH RA — đừng sửa tay.** Nguồn là XML doc comment của từng action trong',
    '> `backend/src/TriAssess.Api/Controllers/`. Sửa comment trong code rồi sinh lại:',
    '>',
    '> ```powershell',
    '> node docs/api/build-endpoint-notes.mjs',
    '> ```'
  );
  push(
    `**${list.length} controller class · ${nActions} action.** Mục lục cả ${totalActions} action: ` +
    '[`endpoint-notes.md`](../endpoint-notes.md).' +
    (contract
      ? ` Hợp đồng HTTP đầy đủ của module này — request body, response body, mã lỗi, TypeScript interface — ở [\`docs/api/${contract}\`](../${contract}), và **nó đúng khi hai bên lệch**.`
      : '')
  );

  push('| Controller | Route gốc | Action |', '| --- | --- | ---: |');
  out.pop();
  push(
    list
      .map(
        (c) =>
          `| [\`${c.name}\`](#${anchor(c.name)}) | \`${
            c.route ? '/' + c.route.replace(/^\/+/, '') : '— (khai trên từng action)'
          }\` | ${c.actions.length} |`
      )
      .join('\n')
  );

  if (mine.length) {
    push(`## Chỗ chưa chuẩn của module này — ${mine.length} điểm`);
    push('Lệch so với checklist PR §5 (#2 mã FR, #6 mã lỗi riêng, #7b `ProducesResponseType`). **Danh sách việc, không phải lỗi chặn.**');
    push(deviationTable(mine));
  }

  for (const c of list) {
    push('---');
    controllerSection(c, push);
  }

  const file = moduleFile(key);
  writeFileSync(join(notesDir, file), out.join('\n').replace(/\n{3,}/g, '\n\n'), 'utf8');
  written.push({ key, file, classes: list.length, actions: nActions, deviations: mine.length });
}

for (const f of stale) {
  if (!written.some((w) => w.file === f)) {
    rmSync(join(notesDir, f));
    console.log(`  đã xoá ghi chú mồ côi docs/api/endpoint-notes/${f}`);
  }
}

// ── mục lục ───────────────────────────────────────────────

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
  'Swagger UI **không còn hiển thị** ghi chú của endpoint: `SwaggerNotesFilter` gỡ `summary` và',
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
  `Tính tới ${stamp} (commit cuối chạm vào \`Controllers/\`): **${totalActions} action** trên ` +
  `**${controllers.length} controller class** trong ${files.length} file có action ` +
  '(`ApiControllerBase.cs` không khai action nào nên không được đếm).'
);
push(
  '**Ghi chú của từng module nằm ở file riêng** — `docs/api/endpoint-notes/<module>.md`. File này chỉ còn',
  'mục lục và bảng *Chỗ chưa chuẩn*: người đọc ghi chú bao giờ cũng đang làm đúng một module, nên ' +
    `${grouped.length - 1} phần còn lại chỉ làm trôi thanh cuộn.`
);

push('## Mục lục');
const idx = ['| Module | Ghi chú | Hợp đồng HTTP | Class | Action | Chỗ chưa chuẩn |', '| --- | --- | --- | ---: | ---: | ---: |'];
for (const w of written) {
  const contract = contractFile(w.key);
  idx.push(
    `| **${w.key}** | [\`endpoint-notes/${w.file}\`](endpoint-notes/${w.file}) | ` +
    `${contract ? `[\`${contract}\`](${contract})` : '—'} | ${w.classes} | ${w.actions} | ` +
    `${w.deviations || '—'} |`
  );
}
idx.push(`| | | | **${controllers.length}** | **${totalActions}** | **${deviations.length}** |`);
push(idx.join('\n'));

push('### 40 controller class, tra theo tên');
const toc = ['| Module | Controller | Route gốc | Action |', '| --- | --- | --- | ---: |'];
for (const [key, list] of grouped) {
  for (const [i, c] of list.entries()) {
    toc.push(
      `| ${i === 0 ? `**${key}**` : ''} | [\`${c.name}\`](endpoint-notes/${moduleFile(key)}#${anchor(c.name)}) | ` +
      `\`${c.route ? '/' + c.route.replace(/^\/+/, '') : '— (khai trên từng action)'}\` | ${c.actions.length} |`
    );
  }
}
push(toc.join('\n'));

push('## Chỗ chưa chuẩn');
if (deviations.length === 0) {
  push('Không có — mọi action đều có summary nêu mã FR, khai `[ProducesResponseType]` và liệt kê mã lỗi.');
} else {
  push(
    `${deviations.length} điểm lệch so với checklist PR §5 (#2 mã FR, #6 mã lỗi riêng, #7b ` +
    '`ProducesResponseType`). Đây là DANH SÁCH VIỆC, không phải lỗi chặn — script chỉ báo, không sửa. ' +
    'Mỗi dòng còn xuất hiện lại ở file ghi chú của chính module đó, để chủ sở hữu không phải lọc bảng này.'
  );
  push(deviationTable(deviations));
}

writeFileSync(outPath, out.join('\n').replace(/\n{3,}/g, '\n\n'), 'utf8');

console.log(`Đã ghi ${outPath}`);
console.log(`${controllers.length} controller class · ${totalActions} action · ${files.length} file · mốc ${stamp}`);
for (const w of written) {
  console.log(
    `  docs/api/endpoint-notes/${w.file.padEnd(8)} ${w.key.padEnd(5)} ${String(w.classes).padStart(2)} class  ` +
    `${String(w.actions).padStart(3)} action` + (w.deviations ? `  · ${w.deviations} điểm lệch` : '')
  );
}
if (deviations.length) console.log(`\n${deviations.length} điểm lệch checklist §5 — xem mục *Chỗ chưa chuẩn*`);
