// Kiểm file import của ApiDog theo schema Postman Collection v2.1 — TRƯỚC khi commit.
//
//   node docs/plans/apidog/validate.mjs
//
// Vì sao cần: ApiDog nhập file theo từng FILE, không theo từng request. Một `item` thiếu `name`
// hay một `url` rỗng làm cả file bị từ chối, và thông điệp của ApiDog chỉ nói "import failed" —
// không nói request nào. Script này nói đúng đường dẫn trong cây tới chỗ hỏng.
//
// Chỉ ĐỌC. Thoát khác 0 khi có lỗi, để chạy được trong CI.

import { readFileSync, existsSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const here = dirname(fileURLToPath(import.meta.url));
const collectionPath = join(here, 'TriAssess.apidog_collection.json');
const environmentPath = join(here, 'TriAssess.apidog_environment.json');

const errors = [];
const warnings = [];
const fail = (where, message) => errors.push(`${where}: ${message}`);

// ── 1. JSON parse được ───────────────────────────────────────────────────────────────────────
function load(path, label) {
  if (!existsSync(path)) {
    fail(label, 'không tồn tại — chạy `node docs/plans/apidog/build.mjs` trước');
    return null;
  }
  try {
    return JSON.parse(readFileSync(path, 'utf8'));
  } catch (e) {
    fail(label, `JSON không parse được — ${e.message}`);
    return null;
  }
}

const collection = load(collectionPath, 'collection');
const environment = load(environmentPath, 'environment');

// ── 2. Collection v2.1 — những field ApiDog BẮT BUỘC có ─────────────────────────────────────
const V21 = 'https://schema.getpostman.com/json/collection/v2.1.0/collection.json';

let caseCount = 0;
let folderCount = 0;
const seenIds = new Map();
const seenNames = new Set();

function walk(items, trail) {
  if (!Array.isArray(items)) {
    fail(trail, '`item` phải là mảng');
    return;
  }
  for (const [i, item] of items.entries()) {
    const where = `${trail}[${i}]`;

    if (!item || typeof item !== 'object') {
      fail(where, 'phần tử của `item` phải là object');
      continue;
    }
    if (typeof item.name !== 'string' || !item.name.trim()) {
      fail(where, '`name` thiếu hoặc rỗng — ApiDog từ chối cả file');
      continue;
    }

    const hasChildren = Array.isArray(item.item);
    const hasRequest = item.request !== undefined;

    // v2.1: một item là FOLDER (có `item`) hoặc REQUEST (có `request`) — không bao giờ cả hai.
    if (hasChildren && hasRequest) {
      fail(`${where} "${item.name}"`, 'vừa có `item` vừa có `request` — v2.1 không cho phép');
      continue;
    }
    if (!hasChildren && !hasRequest) {
      fail(`${where} "${item.name}"`, 'không có `item` cũng không có `request`');
      continue;
    }

    if (hasChildren) {
      folderCount += 1;
      walk(item.item, `${where} "${item.name}" → item`);
      continue;
    }

    // ── Request ────────────────────────────────────────────────────────────────────────────
    caseCount += 1;
    const req = item.request;
    const label = `${where} "${item.name}"`;

    if (typeof req !== 'object' || req === null) {
      fail(label, '`request` phải là object (dạng chuỗi rút gọn không mang được auth và body)');
      continue;
    }
    if (!/^(GET|POST|PUT|PATCH|DELETE|HEAD|OPTIONS)$/.test(req.method ?? '')) {
      fail(label, `\`method\` không hợp lệ: ${JSON.stringify(req.method)}`);
    }
    if (typeof req.url !== 'string' || !req.url.startsWith('{{baseUrl}}')) {
      fail(label, '`url` phải là chuỗi bắt đầu bằng `{{baseUrl}}`');
    }
    if (req.header !== undefined && !Array.isArray(req.header)) {
      fail(label, '`header` phải là mảng');
    }
    if (req.auth && !['noauth', 'bearer'].includes(req.auth.type)) {
      fail(label, `\`auth.type\` ngoài dự kiến: ${req.auth.type}`);
    }
    if (req.body && !['raw', 'formdata'].includes(req.body.mode)) {
      fail(label, `\`body.mode\` ngoài dự kiến: ${req.body.mode}`);
    }
    if (req.body?.mode === 'raw') {
      try {
        JSON.parse(req.body.raw);
      } catch (e) {
        fail(label, `body JSON không parse được — ${e.message}`);
      }
    }

    // ── Mã ca phải DUY NHẤT: nó là cách người test tìm một ca trong ApiDog ─────────────────
    const id = item.name.split(' · ')[0];
    if (!/^[A-Z]{2,4}-\d{2}\.[A-Z0-9-]+$/.test(id)) {
      warnings.push(`${label}: mã ca "${id}" không theo dạng \`<endpoint>.<loại>\``);
    }
    if (seenIds.has(id)) fail(label, `mã ca "${id}" trùng với ${seenIds.get(id)}`);
    else seenIds.set(id, label);

    if (seenNames.has(item.name)) {
      warnings.push(`${label}: tên request trùng hệt một request khác — ApiDog vẫn nhập, nhưng khó tìm`);
    }
    seenNames.add(item.name);

    // ── Mỗi ca phải có ít nhất một assertion, nếu không ApiDog luôn báo PASS ──────────────
    const test = (item.event ?? []).find((e) => e.listen === 'test');
    if (!test || !Array.isArray(test.script?.exec) || !test.script.exec.some((l) => l.includes('pm.test('))) {
      fail(label, 'không có assertion `pm.test(...)` — ca này sẽ luôn PASS');
    }
  }
}

if (collection) {
  if (collection.info?.schema !== V21) {
    fail('collection.info.schema', `phải là Collection v2.1 (${V21}), đang là ${JSON.stringify(collection.info?.schema)}`);
  }
  if (typeof collection.info?.name !== 'string' || !collection.info.name.trim()) {
    fail('collection.info.name', 'thiếu hoặc rỗng');
  }

  // Hai script cấp collection là chỗ DUY NHẤT gán token — thiếu một cái là cả bộ gửi token rỗng.
  for (const listen of ['prerequest', 'test']) {
    const ev = (collection.event ?? []).find((e) => e.listen === listen);
    if (!ev || !Array.isArray(ev.script?.exec) || ev.script.exec.length === 0) {
      fail(`collection.event[${listen}]`, 'thiếu script cấp collection — token sẽ không được gán');
    }
  }
  if (collection.auth?.type !== 'bearer') {
    fail('collection.auth', 'phải là `bearer` với `{{token}}` — ca để *Inherit* dựa vào nó');
  }

  // Bộ ApiDog CỐ Ý không khai collection variable: environment là chỗ duy nhất giữ biến, nên
  // không có đường nào để hai scope che nhau.
  if (Array.isArray(collection.variable) && collection.variable.length) {
    fail(
      'collection.variable',
      `có ${collection.variable.length} biến — bộ ApiDog phải để TRỐNG, mọi biến sống trong environment (build.mjs giải thích vì sao)`
    );
  }

  walk(collection.item, 'collection.item');
}

// ── 3. Environment ───────────────────────────────────────────────────────────────────────────
if (environment) {
  if (environment._postman_variable_scope !== 'environment') {
    fail('environment._postman_variable_scope', 'phải là "environment"');
  }
  if (!Array.isArray(environment.values) || !environment.values.length) {
    fail('environment.values', 'phải là mảng không rỗng');
  } else {
    const keys = new Set();
    for (const [i, v] of environment.values.entries()) {
      if (typeof v.key !== 'string' || !v.key.trim()) fail(`environment.values[${i}]`, '`key` thiếu hoặc rỗng');
      else if (keys.has(v.key)) fail(`environment.values[${i}]`, `biến "${v.key}" khai hai lần`);
      else keys.add(v.key);

      if (typeof v.value !== 'string') fail(`environment.values[${i}] "${v.key}"`, '`value` phải là chuỗi');
    }

    // Biến nào collection dùng mà environment không có thì mọi ca dùng nó gửi `{{x}}` nguyên văn.
    const used = new Set();
    const json = JSON.stringify(collection ?? {});
    for (const m of json.matchAll(/\{\{(\w+)\}\}/g)) used.add(m[1]);
    const missing = [...used].filter((k) => !keys.has(k)).sort();
    if (missing.length) {
      fail('environment.values', `collection dùng biến không có trong environment: ${missing.join(', ')}`);
    }
  }
}

// ── Kết quả ──────────────────────────────────────────────────────────────────────────────────
console.log(`collection : ${folderCount} folder · ${caseCount} ca`);
console.log(`environment: ${environment?.values?.length ?? 0} biến`);

if (warnings.length) {
  console.log(`\n── Cảnh báo (${warnings.length}) — nhập được, nhưng nên sửa ──`);
  for (const w of warnings) console.log(`  ! ${w}`);
}

if (errors.length) {
  console.log(`\n── LỖI (${errors.length}) — ApiDog sẽ từ chối file ──`);
  for (const e of errors) console.log(`  ✗ ${e}`);
  process.exitCode = 1;
} else {
  console.log('\n✓ File import hợp lệ theo Postman Collection v2.1 — mở được trong ApiDog.');
}
