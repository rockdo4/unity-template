#!/usr/bin/env bash
# 공식 유니티 템플릿의 기준 버전과 새 버전을 비교하고, 바뀐 항목이 이 저장소에서
# 어떤 상태인지 보여준다. 저장소 파일은 바꾸지 않는다(결과는 임시 폴더에만 쓴다).
#
# 사용법:
#   diff-template.sh [--editor-version <버전>] [--from-tar <tgz>] [--to-tar <tgz>]
#
#   --editor-version  새 템플릿을 찾을 에디터 버전(기본: ProjectVersion.txt)
#   --from-tar/--to-tar  자동 탐색 대신 쓸 템플릿 압축 파일
set -euo pipefail

skill_dir="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
repo_root="$(cd "$skill_dir/../../.." && pwd)"

die() {
  echo "오류: $*" >&2
  exit 1
}

# Windows 경로(C:\...)를 Git Bash의 tar가 읽을 수 있는 형태로 바꾼다.
to_posix() {
  if command -v cygpath >/dev/null 2>&1; then cygpath -u "$1"; else printf '%s\n' "$1"; fi
}

# Git Bash 전용 경로(/tmp/...)를 다른 도구도 열 수 있는 형태(C:/...)로 바꾼다.
to_display() {
  if command -v cygpath >/dev/null 2>&1; then cygpath -m "$1"; else printf '%s\n' "$1"; fi
}

# 표준 입력 JSON에서 점으로 구분한 키의 값을 읽는다. 없으면 빈 줄.
json_get() {
  node -e '
    const root = JSON.parse(require("fs").readFileSync(0, "utf8"));
    const value = process.argv[1].split(".").reduce((o, k) => o?.[k], root);
    console.log(value ?? "");
  ' "$1"
}

editor_version="$(sed -n 's/^m_EditorVersion: //p' "$repo_root/ProjectSettings/ProjectVersion.txt" | tr -d '\r')"
from_tar=""
to_tar=""
while (($# > 0)); do
  [[ $# -ge 2 ]] || die "$1 옵션에 값이 필요합니다."
  case "$1" in
    --editor-version) editor_version="$2" ;;
    --from-tar) from_tar="$2" ;;
    --to-tar) to_tar="$2" ;;
    *) die "알 수 없는 옵션: $1" ;;
  esac
  shift 2
done

template="$(json_get template <"$skill_dir/baseline.json")"
from_version="$(json_get version <"$skill_dir/baseline.json")"
work_dir="$(mktemp -d "${TMPDIR:-/tmp}/unity-template-diff.XXXXXX")"
bundled_tar=""
remote_tar=""

if [[ -z "$from_tar" || -z "$to_tar" ]]; then
  command -v unity >/dev/null 2>&1 || die "unity CLI가 필요합니다."
  info="$(unity templates info "$template" --editor-version "$editor_version" --format json 2>/dev/null)" ||
    die "$editor_version 에디터에서 $template 정보를 읽지 못했습니다."
  to_version="$(json_get data.version <<<"$info")"
  bundled_tar="$(json_get data.tar <<<"$info")"
  remote_tar="$(json_get data.remoteTar <<<"$info")"
  [[ -n "$to_version" ]] || die "템플릿 버전을 읽지 못했습니다."

  if [[ -z "$to_tar" && "$to_version" == "$from_version" ]]; then
    echo "기준 버전($from_version)이 $editor_version 에디터의 최신 템플릿입니다. 반영할 변경이 없습니다."
    rmdir "$work_dir"
    exit 0
  fi
fi

# 버전에 맞는 압축 파일을 PC에서 찾고, 없으면 유니티 패키지 서버에서 받는다.
find_tar() {
  local version="$1" name="$template-$1.tgz" dir url
  local dirs=()
  [[ -n "$bundled_tar" ]] && dirs+=("$(dirname "$(to_posix "$bundled_tar")")")
  [[ -n "${APPDATA:-}" ]] && dirs+=("$(to_posix "$APPDATA")/UnityHub/Templates")
  dirs+=("$HOME/Library/Application Support/UnityHub/Templates" "$HOME/.config/UnityHub/Templates")
  for dir in "${dirs[@]}"; do
    if [[ -f "$dir/$name" ]]; then
      printf '%s\n' "$dir/$name"
      return
    fi
  done

  url="https://download.packages.unity.com/$template/-/$name"
  [[ "$remote_tar" == *"/$name" ]] && url="$remote_tar"
  echo "PC에 $name 파일이 없어 내려받습니다: $url" >&2
  curl -fsSL --proto '=https' --proto-redir '=https' -o "$work_dir/$name" "$url" ||
    die "$name 파일을 내려받지 못했습니다."
  printf '%s\n' "$work_dir/$name"
}

[[ -n "$from_tar" ]] || from_tar="$(find_tar "$from_version")"
[[ -n "$to_tar" ]] || to_tar="$(find_tar "$to_version")"

mkdir "$work_dir/old" "$work_dir/new"
tar -xzf "$(to_posix "$from_tar")" -C "$work_dir/old"
tar -xzf "$(to_posix "$to_tar")" -C "$work_dir/new"

for side in old new; do
  [[ -d "$work_dir/$side/package/ProjectData~" ]] || die "예상한 템플릿 구조가 아닙니다: package/ProjectData~ 없음"
  rm -rf "$work_dir/$side/package/ProjectData~/Library"
done
old_root="$work_dir/old/package/ProjectData~"
new_root="$work_dir/new/package/ProjectData~"
actual_from="$(json_get version <"$work_dir/old/package/package.json")"
actual_to="$(json_get version <"$work_dir/new/package/package.json")"

[[ "$actual_from" == "$from_version" ]] ||
  die "이전 템플릿이 기준 버전과 다릅니다: 기준 $from_version, 파일 $actual_from"

# 줄바꿈(CRLF/LF) 차이는 무시한다.
same() {
  [[ -f "$1" && -f "$2" ]] && cmp -s <(tr -d '\r' <"$1") <(tr -d '\r' <"$2")
}

echo "$template $actual_from → $actual_to (에디터 $editor_version)"
echo
echo "## 패키지"
node -e '
  const fs = require("fs");
  const read = (p) => JSON.parse(fs.readFileSync(p, "utf8")).dependencies ?? {};
  const [before, after, repo] = process.argv.slice(1).map(read);
  const names = [...new Set([...Object.keys(before), ...Object.keys(after)])].sort();
  const changed = names.filter((n) => before[n] !== after[n]);
  for (const n of changed) {
    const state = repo[n] === after[n] ? "이미 반영" : `저장소 ${repo[n] ?? "없음"}`;
    console.log(`- ${n}: ${before[n] ?? "없음"} → ${after[n] ?? "제거"} (${state})`);
  }
  if (changed.length === 0) console.log("- 변경 없음");
' "$old_root/Packages/manifest.json" "$new_root/Packages/manifest.json" "$repo_root/Packages/manifest.json"

echo
echo "## 파일"
count=0
while IFS= read -r -d '' path; do
  case "$path" in
    ./Packages/manifest.json | ./Packages/packages-lock.json | ./ProjectSettings/ProjectVersion.txt) continue ;;
  esac
  old="$old_root/$path"
  new="$new_root/$path"
  repo="$repo_root/$path"
  same "$old" "$new" && continue
  count=$((count + 1))

  if [[ ! -f "$old" ]]; then
    change="추가"
  elif [[ ! -f "$new" ]]; then
    change="삭제"
  else
    change="변경"
  fi

  if [[ ! -f "$new" && ! -f "$repo" ]] || same "$new" "$repo"; then
    state="이미 반영"
  elif [[ ! -f "$repo" ]]; then
    state="저장소에 없음"
  elif same "$old" "$repo"; then
    state="저장소는 이전 템플릿 그대로"
  else
    state="저장소에서 다르게 바뀜"
  fi
  echo "- [$change] ${path#./} ($state)"
done < <(
  { (cd "$old_root" && find . -type f -print0) && (cd "$new_root" && find . -type f -print0); } | sort -zu
)
((count > 0)) || echo "- 변경 없음"

# diff는 차이가 있으면 1을 반환한다.
(cd "$work_dir" && diff -ruN --strip-trailing-cr "old/package/ProjectData~" "new/package/ProjectData~" >changes.diff) ||
  (($? == 1)) || die "비교에 실패했습니다."

echo
display_dir="$(to_display "$work_dir")"
echo "전체 차이: $display_dir/changes.diff"
echo "공식 변경 기록: $display_dir/new/package/CHANGELOG.md"
echo "비교 폴더(다 쓰면 삭제): $display_dir"
