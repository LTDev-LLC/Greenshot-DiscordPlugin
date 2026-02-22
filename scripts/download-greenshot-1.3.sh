#!/usr/bin/env bash
set -euo pipefail

# Download the latest Greenshot 1.3.x portable/no-installer zip and copy DLLs into lib/.

if ! command -v gh >/dev/null 2>&1; then
  echo "Error: GitHub CLI ('gh') is required." >&2
  exit 1
fi

if ! command -v unzip >/dev/null 2>&1; then
  echo "Error: 'unzip' is required." >&2
  exit 1
fi

repo_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
lib_dir="$repo_root/lib"

tmp_dir="$(mktemp -d)"
trap 'rm -rf "$tmp_dir"' EXIT

# Pull releases and choose the newest tag matching 1.3.x.
asset_url="$(
  gh api repos/greenshot/greenshot/releases --jq '
    map(select(.tag_name | test("^v?1\\.3\\.")))
    | .[0].assets
    | map(select((.name | test("(PORTABLE|NO-INSTALLER)"; "i")) and (.name | test("\\.zip$"; "i"))))
    | .[0].browser_download_url // empty
  '
)"
if [[ -z "$asset_url" ]]; then
  echo "Error: Could not find a Greenshot 1.3.x portable/no-installer zip asset." >&2
  exit 1
fi

zip_path="$tmp_dir/greenshot.zip"
extract_dir="$tmp_dir/greenshot_extracted"

mkdir -p "$lib_dir" "$extract_dir"

echo "Downloading: $asset_url"
curl -fL "$asset_url" -o "$zip_path"

unzip -q -o "$zip_path" -d "$extract_dir"

copied=0
while IFS= read -r -d '' dll; do
  cp -f "$dll" "$lib_dir/"
  copied=1
done < <(find "$extract_dir" -maxdepth 1 -type f -name '*.dll' -print0)

if [[ "$copied" -eq 0 ]]; then
  echo "Error: No DLL files found in downloaded asset." >&2
  exit 1
fi

echo "Greenshot 1.3.x DLLs copied to: $lib_dir"
