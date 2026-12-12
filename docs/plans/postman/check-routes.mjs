// Đối chiếu route của spec Postman với OpenAPI của bản BE đang chạy.
//
//   node docs/plans/postman/check-routes.mjs [đường-dẫn-swagger.json]
//
// Mặc định đọc docs/notes/swagger.json. Lấy file đó bằng:
//   curl.exe -sk https://localhost:7209/swagger/v1/swagger.json -o docs/notes/swagger.json
//
// Vì sao cần script này: đếm số action bằng grep chỉ nói THIẾU BAO NHIÊU, không nói thiếu CÁI NÀO.
// Script so từng cặp (method, path) nên nói đúng tên route đã xoá, đã đổi path, hay mới thêm.
//
// Chỉ ĐỌC, không ghi gì. Script này KHÔNG phải một phần của build.mjs: build sinh tài liệu từ spec,
// còn đây là phép kiểm chạy khi muốn, vì nó cần một bản BE đang chạy mới có swagger.json mới.

import { readFileSync, readdirSync } from 'node:fs';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const here = dirname(fileURLToPath(import.meta.url));
const repoRoot = resolve(here, '..', '..', '..');
const specDir = join(here, 'spec');

const swaggerPath = process.argv[2]
  ? resolve(process.argv[2])
  : join(repoRoot, 'docs', 'notes', 'swagger.json');

/** Cắt prefix `/api/v1` và tách thành các đoạn — hình dạng để so khớp. */
const segmentsOf = (path) => path.replace(/^\/api\/v1/, '').split('/').filter(Boolean);

/** Đoạn tham số: `{id}` của OpenAPI, `{{termId}}` của biến Postman. */
const isParam = (segment) => segment.startsWith('{');

const swagger = JSON.parse(readFileSync(swaggerPath, 'utf8'));

const swaggerRoutes = [];
for (const [path, operations] of Object.entries(swagger.paths)) {
  for (const method of Object.keys(operations)) {
    swaggerRoutes.push({
      method: method.toUpperCase(),
      segments: segmentsOf(path),
      label: `${method.toUpperCase()} ${path}`,
    });
  }
}

const specRoutes = [];
for (const file of readdirSync(specDir).sort()) {
  if (!file.endsWith('.json')) continue;

  const module = JSON.parse(readFileSync(join(specDir, file), 'utf8'));

  for (const endpoint of module.endpoints) {
    const path = endpoint.path.split('?')[0];

    specRoutes.push({
      id: endpoint.id,
      method: endpoint.method,
      segments: segmentsOf(path),
      label: `${endpoint.method} ${path}`,
    });
  }
}

// Luật so khớp từng đoạn, CỐ Ý KHÔNG đối xứng:
//
//   spec `{{reportId}}`  ↔ swagger `{id}`              ✔ cùng là tham số
//   spec `conflicts`     ↔ swagger `conflicts`         ✔ cùng literal
//   spec `SE-COMMITTEE-1.1` ↔ swagger `{code}`         ✔ spec hay ghi giá trị THẬT
//   spec `{{reportId}}`  ↔ swagger `archive`           ✘ — và phải ✘
//
// Dòng cuối là lý do luật không đối xứng. Cho tham số của spec khớp mọi literal của swagger thì
// `/reports/permission/{{reportId}}` sẽ "phủ" luôn một endpoint MỚI như `/reports/permission/archive`,
// và script im lặng đúng lúc cần nói. Chiều ngược lại thì an toàn: spec ghi giá trị thật ở chỗ
// swagger khai tham số.
function matches(spec, swaggerRoute) {
  if (spec.method !== swaggerRoute.method) return false;
  if (spec.segments.length !== swaggerRoute.segments.length) return false;

  return spec.segments.every((segment, i) => {
    const swaggerSegment = swaggerRoute.segments[i];

    if (isParam(segment)) return isParam(swaggerSegment);

    return isParam(swaggerSegment) || segment.toLowerCase() === swaggerSegment.toLowerCase();
  });
}

// Hai chiều tính ĐỘC LẬP, không ghép cặp một-một: nhiều request của spec được phép trỏ cùng một
// route (`AUTH-01`…`AUTH-05` đều là `POST /auth/login`), nên "đã có người khớp" mới là tiêu chí
// đúng. Ghép cặp greedy từng cái một thì thứ tự file quyết định kết quả, và hai route cùng hình
// dạng — `/reports/permission/conflicts` với `/reports/permission/{id}` — sẽ tranh nhau.
const specOnly = specRoutes
  .filter((spec) => !swaggerRoutes.some((route) => matches(spec, route)))
  .map((spec) => `${spec.id}  ${spec.label}`);

const swaggerOnly = swaggerRoutes
  .filter((route) => !specRoutes.some((spec) => matches(spec, route)))
  .map((route) => route.label);

console.log(`spec:    ${specRoutes.length} request (${specDir})`);
console.log(`swagger: ${swaggerRoutes.length} path    (${swaggerPath})`);

console.log(`\n── SPEC có, SWAGGER không có (${specOnly.length}) — endpoint đã xoá hoặc đổi path ──`);
console.log(specOnly.length ? specOnly.join('\n') : '(không có)');

console.log(`\n── SWAGGER có, SPEC không có (${swaggerOnly.length}) — endpoint mới chưa vào collection ──`);
console.log(swaggerOnly.length ? swaggerOnly.join('\n') : '(không có)');
console.log('\nGET /health không phải action của controller — nó luôn nằm ở danh sách thứ hai.');

// Thoát khác 0 khi có lệch THẬT, để chạy được trong CI. `/health` không tính là lệch.
const realDrift = specOnly.length + swaggerOnly.filter((label) => label !== 'GET /health').length;

process.exitCode = realDrift > 0 ? 1 : 0;
