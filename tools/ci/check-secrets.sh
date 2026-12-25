#!/usr/bin/env bash
# NFR-08 · Đỏ khi có bí mật trong file đang được git theo dõi. Chạy từ bất kỳ đâu trong repo:
#   bash tools/ci/check-secrets.sh
#
# Chỉ in file:dòng, KHÔNG in giá trị: log CI ai cũng đọc được.
#
# shortcut: chỉ quét nội dung hiện tại theo các mẫu dưới đây, không quét lịch sử git. Cần quét lịch sử
# hoặc thêm nhà cung cấp thì thay bằng gitleaks.
set -uo pipefail
cd "$(git rev-parse --show-toplevel)" || exit 2

patterns=(
  'GOCSPX-[A-Za-z0-9_-]{20,}'                                 # Google client secret
  'AIza[0-9A-Za-z_-]{35}'                                     # Google API key
  'sk-(ant-|or-v1-|proj-)?[A-Za-z0-9_-]{32,}'                 # Anthropic, OpenRouter, OpenAI
  'gsk_[A-Za-z0-9]{40,}'                                      # Groq
  'gh[pousr]_[A-Za-z0-9]{36}|github_pat_[A-Za-z0-9_]{50,}'    # GitHub token
  'AKIA[0-9A-Z]{16}'                                          # AWS
  '-----BEGIN ([A-Z]+ )?PRIVATE KEY-----'
  '(Password|Pwd)=[^;<> "'"'"'{$*.…]{4,}'                     # connection string có mật khẩu
  '"SigningKey" *: *"[^"<]{16,}'                              # khoá ký JWT
  'eyJ[A-Za-z0-9_-]{20,}\.eyJ[A-Za-z0-9_-]{20,}\.'            # JWT thật
)

found=0

for pattern in "${patterns[@]}"; do
  hits=$(git grep -InE -e "$pattern" | cut -d: -f1,2)
  [ -z "$hits" ] && continue
  echo "Mẫu bí mật: $pattern"
  echo "$hits" | sed 's/^/  /'
  found=1
done

files=$(git ls-files | grep -iE '\.(pfx|p12|key|pem|publishsettings)$|(^|/)\.env(\.local)?$|appsettings\.(Development|Local|Staging|Production)\.json$|(^|/)secrets\.json$')
if [ -n "$files" ]; then
  echo "File không được commit (AGENTS.md §0.3):"
  echo "$files" | sed 's/^/  /'
  found=1
fi

[ "$found" -eq 0 ] && echo "Không thấy bí mật nào."
exit "$found"
