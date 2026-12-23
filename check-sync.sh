#!/usr/bin/env bash
# check-sync.sh — kiểm bộ digest tiếng Việt trong docs/vi/ còn khớp nguồn tiếng Anh.
#
# Quy ước tên file:
#   Nguồn tiếng Anh : docs/srs/<base>.md          (thêm -v<X.Y> khi tài liệu tự ghi phiên bản)
#   Digest tiếng Việt: docs/vi/<base>.vi.md        (cùng base name, cùng phiên bản)
#
# Mỗi digest khai ba dòng trong bảng đầu file:
#   | Nguồn        | `../srs/<file>.md` |
#   | Phiên bản nguồn | <X.Y>  hoặc  — |
#   | Đồng bộ với  | `<file>.md` · sha256 `<64 hex>` |
#
# Thoát 0 nếu mọi kiểm đều qua, 1 nếu có FAIL.
#
# Cờ:
#   --write-hashes   ghi lại sha256 thật vào từng digest (chạy SAU khi đã đổi tên
#                    và cập nhật xong mọi tham chiếu), rồi kiểm lại.

set -uo pipefail

REPO_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
cd "$REPO_ROOT"

EN_DIR="docs/srs"
VI_DIR="docs/vi"

# docs/archive/ cố ý giữ nhiều phiên bản của cùng một tài liệu (lịch sử đã đóng
# băng, AGENTS.md trỏ thẳng vào các bản cũ), nên kiểm "hai phiên bản" chỉ áp cho
# hai thư mục mà quy ước này cai quản.
VERSION_DIRS=("$EN_DIR" "$VI_DIR")

WRITE_HASHES=0
[[ "${1:-}" == "--write-hashes" ]] && WRITE_HASHES=1

fails=0
notes=0
fail() { printf 'FAIL   %s\n' "$*" >&2; fails=$((fails + 1)); }
note() { printf 'note   %s\n' "$*"; notes=$((notes + 1)); }
ok()   { printf 'ok     %s\n' "$*"; }

# -v<X.Y> ngay trước phần mở rộng, in ra X.Y (rỗng nếu tên không mang phiên bản)
version_from_name() {
  local base="${1##*/}"
  base="${base%.vi.md}"; base="${base%.md}"
  [[ "$base" =~ -v([0-9]+\.[0-9]+)$ ]] && printf '%s' "${BASH_REMATCH[1]}"
}

# base name sau khi bỏ -v<X.Y> và phần mở rộng
base_name() {
  local base="${1##*/}"
  base="${base%.vi.md}"; base="${base%.md}"
  printf '%s' "${base%-v[0-9]*.[0-9]*}"
}

# Phiên bản tài liệu tự ghi bên trong: dòng bảng | Phiên bản | X.Y | hoặc
# | Version | X.Y |, hoặc chú thích <!-- version: X.Y -->. Rỗng = không ghi.
version_in_doc() {
  local f="$1" v
  v="$(grep -m1 -oiE '^\|[[:space:]]*(phiên bản|version)[[:space:]]*\|[[:space:]]*\**[[:space:]]*[0-9]+\.[0-9]+' "$f" 2>/dev/null \
       | grep -oE '[0-9]+\.[0-9]+$')"
  [[ -z "$v" ]] && v="$(grep -m1 -oE '<!--[[:space:]]*version:[[:space:]]*[0-9]+\.[0-9]+' "$f" 2>/dev/null | grep -oE '[0-9]+\.[0-9]+')"
  printf '%s' "$v"
}

field() { # field <file> <tên cột>
  grep -m1 -E "^\|[[:space:]]*$2[[:space:]]*\|" "$1" 2>/dev/null \
    | sed -E 's/^\|[^|]*\|[[:space:]]*//; s/[[:space:]]*\|[[:space:]]*$//'
}

count_field() { grep -cE "^\|[[:space:]]*$2[[:space:]]*\|" "$1" 2>/dev/null || true; }

echo "== check-sync: docs/srs  ->  docs/vi"
echo

[[ -d "$VI_DIR" ]] || { fail "không có thư mục $VI_DIR"; exit 1; }

shopt -s nullglob
digests=("$VI_DIR"/*.vi.md)
shopt -u nullglob
[[ ${#digests[@]} -gt 0 ]] || fail "$VI_DIR không có digest nào (*.vi.md)"

for d in "${digests[@]}"; do
  name="${d##*/}"
  dbase="$(base_name "$d")"
  dver="$(version_from_name "$d")"

  # --- (3) digest phải có ĐÚNG MỘT nguồn tiếng Anh ---
  n_src="$(count_field "$d" 'Nguồn')"
  if [[ "$n_src" -eq 0 ]]; then
    fail "$name — không khai dòng | Nguồn |"
    continue
  elif [[ "$n_src" -gt 1 ]]; then
    fail "$name — khai $n_src dòng | Nguồn |, mỗi digest chỉ được một nguồn"
    continue
  fi

  raw_src="$(field "$d" 'Nguồn')"
  src_rel="$(printf '%s' "$raw_src" | grep -oE '`[^`]+`' | head -1 | tr -d '`')"
  src="$EN_DIR/${src_rel##*/}"

  # nguồn tiếng Anh khớp base name: phải có đúng một, tìm trong docs/ trừ docs/vi
  mapfile -t matches < <(find docs -type f -name "$dbase.md" -o -type f -name "$dbase-v[0-9]*.md" 2>/dev/null \
                         | grep -v "^$VI_DIR/" | sort)
  if [[ ${#matches[@]} -eq 0 ]]; then
    fail "$name — không có nguồn tiếng Anh nào mang base name '$dbase'"
    continue
  elif [[ ${#matches[@]} -gt 1 ]]; then
    fail "$name — có ${#matches[@]} nguồn tiếng Anh mang base name '$dbase': ${matches[*]}"
    continue
  fi
  en="${matches[0]}"

  if [[ "$src_rel" != "" && "${src##*/}" != "${en##*/}" ]]; then
    fail "$name — dòng | Nguồn | trỏ '$src_rel' nhưng nguồn thật là '${en##*/}'"
    continue
  fi

  # --- (2) phiên bản phải khớp ở cả ba chỗ ---
  ever="$(version_from_name "$en")"
  dover="$(version_in_doc "$en")"

  if [[ -n "$dover" ]]; then
    [[ "$ever" == "$dover" ]] || fail "$name — tên nguồn '${en##*/}' ghi v${ever:-<không có>} nhưng trong tài liệu ghi v$dover"
    [[ "$dver" == "$dover" ]] || fail "$name — tên digest ghi v${dver:-<không có>} nhưng tài liệu nguồn ghi v$dover"
  else
    note "${en##*/} — tài liệu không ghi số phiên bản bên trong; giữ nguyên tên, không tự đặt phiên bản"
    [[ "$dver" == "$ever" ]] || fail "$name — tên digest ghi v${dver:-<không có>} nhưng tên nguồn ghi v${ever:-<không có>}"
  fi

  # --- hash: digest còn khớp nội dung nguồn ---
  actual="$(sha256sum "$en" | cut -d' ' -f1)"
  recorded="$(field "$d" 'Đồng bộ với' | grep -oE '[0-9a-f]{64}' | head -1)"

  if [[ "$WRITE_HASHES" -eq 1 ]]; then
    if [[ "$recorded" != "$actual" ]]; then
      if [[ -n "$recorded" ]]; then
        sed -i "s/$recorded/$actual/" "$d"
      else
        sed -i -E "s@^(\|[[:space:]]*Đồng bộ với[[:space:]]*\|.*)\|[[:space:]]*\$@\1|@" "$d"
        fail "$name — dòng | Đồng bộ với | chưa có chỗ ghi sha256, sửa tay"
        continue
      fi
      ok "$name — đã ghi lại sha256"
      recorded="$actual"
    fi
  fi

  if [[ -z "$recorded" ]]; then
    fail "$name — dòng | Đồng bộ với | không ghi sha256 của nguồn"
  elif [[ "$recorded" != "$actual" ]]; then
    fail "$name — nguồn '${en##*/}' đã đổi: sha256 thật ${actual:0:12}…, digest ghi ${recorded:0:12}… — viết lại digest rồi chạy --write-hashes"
  else
    ok "$name <- ${en##*/}"
  fi
done

# --- (3b) nguồn tiếng Anh nào chưa có digest ---
for en in "$EN_DIR"/*.md; do
  [[ "${en##*/}" == "00-index.md" ]] && continue   # mục lục tiếng Việt, không phải nguồn
  b="$(base_name "$en")"; v="$(version_from_name "$en")"
  want="$VI_DIR/$b${v:+-v$v}.vi.md"
  [[ -f "$want" ]] || fail "${en##*/} — chưa có digest ${want##*/}"
done

# --- (4) hai phiên bản của cùng một tài liệu trong cùng thư mục ---
for dir in "${VERSION_DIRS[@]}"; do
  [[ -d "$dir" ]] || continue
  declare -A seen=()
  for f in "$dir"/*.md; do
    [[ -e "$f" ]] || continue
    b="$(base_name "$f")"
    if [[ -n "${seen[$b]:-}" ]]; then
      fail "$dir — còn hai phiên bản của cùng tài liệu '$b': ${seen[$b]##*/} và ${f##*/}"
    else
      seen[$b]="$f"
    fi
  done
  unset seen
done

echo
printf '%s\n' "----"
if [[ "$fails" -eq 0 ]]; then
  echo "check-sync: PASS ($notes ghi chú)"
  exit 0
fi
echo "check-sync: $fails FAIL ($notes ghi chú)"
exit 1
