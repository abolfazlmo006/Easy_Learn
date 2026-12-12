#!/usr/bin/env bash
# Coverage gate for CI.
#
# Parses the Cobertura XML that coverlet writes for every test project and
# fails when a per-assembly (or the gated overall) line rate drops below its
# floor. The floors are a ratchet, not a target: raise them whenever coverage
# improves and they become easy to pass.
#
# EF Core migrations are excluded (they are generated scaffolding), so the
# Infrastructure number describes hand-written code. Assemblies without a
# floor (the UI, PersianTranslation) are printed for information only.
#
# usage: scripts/check-coverage.sh <coverage.cobertura.xml> [more.xml ...]
set -euo pipefail

if [ "$#" -eq 0 ]; then
    echo "usage: $0 <coverage.cobertura.xml> [more.xml ...]" >&2
    exit 2
fi

# assembly=floor (line rate, percent)
FLOORS=(
    "Easy_Learn.Domain=59"
    "Easy_Learn.Application=42"
    "Easy_Learn.Infrastructure=56"
    "Easy_learn.WebApi=46"
)
# Floor for the four gated assemblies combined (the UI and PersianTranslation
# are not gated; the UI alone is ~12k lines and would drown the signal).
OVERALL_FLOOR=48

# Merge every report (one per test project) into assembly -> covered/total.
# A source line seen in several reports counts once and is covered if any
# report hit it. Each tag is put on its own line first so the parser does not
# depend on the XML being pretty-printed.
report="$(sed 's/</\n</g' "$@" | awk '
    /<package name="/ {
        s = $0; sub(/.*<package name="/, "", s); sub(/".*/, "", s); pkg = s
    }
    /<class / {
        file = ""
        if ($0 ~ /filename="/) { s = $0; sub(/.*filename="/, "", s); sub(/".*/, "", s); file = s }
        skip = (file ~ /(^|\/)Migrations\//)
    }
    /<line / && !skip {
        s = $0; sub(/.*number="/, "", s); sub(/".*/, "", s); num = s
        s = $0; sub(/.*hits="/, "", s); sub(/".*/, "", s); hits = s
        key = pkg SUBSEP file SUBSEP num
        seen[key] = 1
        if (hits + 0 > 0) covered[key] = 1
    }
    END {
        for (key in seen) {
            split(key, parts, SUBSEP)
            total[parts[1]]++
            if (key in covered) hit[parts[1]]++
        }
        for (asm in total) printf "%s %d %d\n", asm, hit[asm], total[asm]
    }')"

echo "Line coverage (EF Core migrations excluded):"
printf '%s\n' "$report" | sort | awk '
    { printf "  %-26s %6.2f%% (%s/%s)\n", $1, ($3 ? $2 * 100 / $3 : 0), $2, $3 }'

echo "Gate:"
failed=0
overall_hit=0
overall_total=0

for entry in "${FLOORS[@]}"; do
    asm="${entry%%=*}"
    floor="${entry##*=}"
    row="$(printf '%s\n' "$report" | awk -v a="$asm" '$1 == a { print $2, $3; found = 1 } END { if (!found) exit 1 }')" || {
        echo "  FAIL  $asm: no coverage data (expected an assembly named '$asm')"
        failed=1
        continue
    }
    read -r hit total <<<"$row"
    overall_hit=$((overall_hit + hit))
    overall_total=$((overall_total + total))
    pct="$(awk -v h="$hit" -v t="$total" 'BEGIN { printf "%.2f", t ? h * 100 / t : 0 }')"
    if awk -v p="$pct" -v f="$floor" 'BEGIN { exit !(p + 0 < f + 0) }'; then
        echo "  FAIL  $asm: $pct% < ${floor}% floor"
        failed=1
    else
        echo "  ok    $asm: $pct% >= ${floor}% floor"
    fi
done

overall_pct="$(awk -v h="$overall_hit" -v t="$overall_total" 'BEGIN { printf "%.2f", t ? h * 100 / t : 0 }')"
if awk -v p="$overall_pct" -v f="$OVERALL_FLOOR" 'BEGIN { exit !(p + 0 < f + 0) }'; then
    echo "  FAIL  overall (gated assemblies): $overall_pct% < ${OVERALL_FLOOR}% floor"
    failed=1
else
    echo "  ok    overall (gated assemblies): $overall_pct% >= ${OVERALL_FLOOR}% floor"
fi

if [ "$failed" -ne 0 ]; then
    echo "Coverage gate failed. Floors live in $0 (ratchet them upward, do not lower them to pass)." >&2
    exit 1
fi
