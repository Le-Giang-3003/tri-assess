"""NFR-17 · Độ phủ dòng của Domain và Application phải đạt ngưỡng.

Dùng: python tools/ci/check-coverage.py <thư mục kết quả của dotnet test --collect> [ngưỡng %]
Coverlet collector chỉ ghi báo cáo Cobertura, không tự chặn theo ngưỡng, nên phần chặn nằm ở đây.
"""

import glob
import sys
import xml.etree.ElementTree as ET

LAYERS = ("TriAssess.Domain", "TriAssess.Application")

results, threshold = sys.argv[1], float(sys.argv[2]) if len(sys.argv) > 2 else 70.0

# Gộp mọi báo cáo theo (file, dòng): một dòng được BẤT KỲ bộ test nào chạy qua là đã phủ.
covered = {layer: {} for layer in LAYERS}
for report in glob.glob(f"{results}/**/coverage.cobertura.xml", recursive=True):
    for package in ET.parse(report).getroot().iter("package"):
        if package.get("name") not in covered:
            continue
        lines = covered[package.get("name")]
        for cls in package.iter("class"):
            for line in cls.iterfind("lines/line"):
                key = (cls.get("filename"), line.get("number"))
                lines[key] = lines.get(key, False) or line.get("hits") != "0"

failed = False
for layer, lines in covered.items():
    percent = 100 * sum(lines.values()) / len(lines) if lines else 0.0
    failed |= percent < threshold
    print(f"{layer}: {percent:.1f}% / {len(lines)} lines (min {threshold:.0f}%)")

sys.exit(1 if failed else 0)
