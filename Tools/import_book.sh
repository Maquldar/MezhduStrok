#!/bin/sh
# Подготовить задачи из СВОЕГО экземпляра Zambak Mechanics (только macOS):
#   sh Tools/import_book.sh ~/Downloads/physics-mechanics-zambak_compress.pdf
set -e
PDF="$1"; OUT="$HOME/MezhduStrokBook"; DIR=$(cd "$(dirname "$0")" && pwd)
[ -f "$PDF" ] || { echo "Укажи путь к PDF книги"; exit 1; }
mkdir -p "$OUT/img"
[ -f "$OUT/ocr.tsv" ] || { swiftc -O "$DIR/ocr.swift" -o "$OUT/ocr.bin"; "$OUT/ocr.bin" "$PDF" "$OUT/ocr.tsv"; }
python3 -I "$DIR/parse_book.py" "$OUT/ocr.tsv" "$OUT"
swiftc -O "$DIR/crop.swift" -o "$OUT/crop.bin"
"$OUT/crop.bin" "$PDF" "$OUT/regions.tsv" "$OUT/img"
echo "Готово: $OUT"
