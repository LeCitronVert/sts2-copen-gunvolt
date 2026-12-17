#!/bin/zsh
# Build the universal mod (loader + Live/Beta DLLs + .pck) and upload it to the Steam Workshop.
#
#   tools/workshop-upload.sh [--no-upload] [--skip-pck]
#
#   --no-upload  everything but the upload (fills the workspace's content/ and changeNote, then stops)
#   --skip-pck   reuse the .pck already in the game's mods folder instead of exporting it with MegaDot
#
# Settings (env vars, defaults below): MOD_UPLOADER (the ModUploader executable), WORKSHOP_DIR (this mod's
# ModUploader workspace: workshop.json, image.png, content/, mod_id.txt). Steam must be running.
# The same script lives in every mod repo; only MOD_ID and the default workspace differ.
set -euo pipefail

MOD_ID=StsGunvoltCopen
MOD_UPLOADER=${MOD_UPLOADER:-$HOME/Downloads/ModUploader-osx-arm64/ModUploader}
WORKSHOP_DIR=${WORKSHOP_DIR:-$HOME/Downloads/ModUploader-osx-arm64/CopenAndGunvolt}

no_upload=false
skip_pck=false
for arg in "$@"; do
  case $arg in
    --no-upload) no_upload=true ;;
    --skip-pck) skip_pck=true ;;
    *) echo "Unknown option: $arg" >&2; exit 2 ;;
  esac
done

repo=${0:A:h:h}
cd "$repo"
step() { print -P "\n%B%F{cyan}== $1%f%b"; }
fail() { print -P "%B%F{red}$1%f%b" >&2; exit 1; }

# ── Workspace ──
[[ -x $MOD_UPLOADER ]] || fail "ModUploader not found at $MOD_UPLOADER (set MOD_UPLOADER)"
if [[ ! -f $WORKSHOP_DIR/workshop.json ]]; then
  step "No workspace at $WORKSHOP_DIR: creating one"
  (cd "${MOD_UPLOADER:h}" && "$MOD_UPLOADER" new -w "$WORKSHOP_DIR")
  fail "Fill in $WORKSHOP_DIR/workshop.json and image.png (<1MB), add mod_id.txt if the mod is already on the Workshop, then run this again."
fi
image=$WORKSHOP_DIR/image.png
[[ -f $image ]] || fail "No image.png in $WORKSHOP_DIR"
cmp -s "$image" "${MOD_UPLOADER:h}/template/image.png" && fail "$image is still the template's placeholder: replace it with the mod's Workshop image."
(( $(stat -f %z "$image") < 1048576 )) || fail "$image must be under 1MB"
if [[ ! -f $WORKSHOP_DIR/mod_id.txt ]]; then
  print -P "%F{yellow}No mod_id.txt in the workspace: this upload creates a NEW Workshop item.%f"
fi

# ── Change note (asked first, so the build can run unattended) ──
previous=$(python3 -c 'import json,sys; print(json.load(open(sys.argv[1], encoding="utf-8-sig")).get("changeNote") or "")' "$WORKSHOP_DIR/workshop.json")
step "Change note"
print "Last one: ${previous:-<none>}"
print "Type the new change note; finish with an empty line. Empty right away keeps the last one."
note=""
nl=$'\n'
while IFS= read -r line; do
  [[ -z $line ]] && break
  note+="${note:+$nl}$line"
done
[[ -z $note ]] && note=$previous

# ── Build ──
mods=$(dotnet msbuild "$MOD_ID.csproj" -getProperty:ModsPath | tail -n1)
pck="$mods$MOD_ID/$MOD_ID.pck"
if $skip_pck; then
  step "Skipping the .pck export (reusing $pck)"
else
  step "Exporting the .pck with MegaDot (dotnet publish)"
  dotnet publish "$MOD_ID.csproj" -c Release -nologo -v:minimal
fi
[[ -f $pck ]] || fail "No .pck at $pck"

stage=$(mktemp -d "${TMPDIR:-/tmp}/$MOD_ID-workshop.XXXXXX")
trap 'rm -rf "$stage"' EXIT
step "Building the universal DLLs (live + beta + loader)"
dotnet build "Loader/$MOD_ID.Loader.csproj" -c Release -nologo -v:minimal -p:ModsPath="$stage/"
out="$stage/$MOD_ID"
for f in "$MOD_ID.dll" "$MOD_ID.Live.dll" "$MOD_ID.Beta.dll" "$MOD_ID.json"; do
  [[ -f $out/$f ]] || fail "Universal build is missing $f"
done
cp "$pck" "$out/"

# ── Workspace content + change note ──
step "Updating the workspace"
mkdir -p "$WORKSHOP_DIR/content"
rsync -a --delete --exclude .DS_Store "$out/" "$WORKSHOP_DIR/content/"
python3 - "$WORKSHOP_DIR/workshop.json" "$note" <<'EOF'
import json, sys
path, note = sys.argv[1], sys.argv[2]
with open(path, encoding="utf-8-sig") as f:
    data = json.load(f)
data["changeNote"] = note
with open(path, "w", encoding="utf-8") as f:
    json.dump(data, f, indent=2, ensure_ascii=False)
    f.write("\n")
EOF
ls -lh "$WORKSHOP_DIR/content" | tail -n +2
print "\nchangeNote:\n$note"

if $no_upload; then
  step "--no-upload: stopping before the upload"
  exit 0
fi

# ── Upload ──
title=$(python3 -c 'import json,sys; print(json.load(open(sys.argv[1], encoding="utf-8-sig")).get("title") or "")' "$WORKSHOP_DIR/workshop.json")
print
read -r "answer?Upload '$title' to the Steam Workshop now? [y/N] "
[[ $answer == [yY]* ]] || { print "Not uploaded. The workspace is ready: $WORKSHOP_DIR"; exit 0; }
step "Uploading (Steam must be running)"
# Run from the uploader's folder: it reads steam_appid.txt and libsteam_api.dylib from there
cd "${MOD_UPLOADER:h}"
log=$(mktemp "${TMPDIR:-/tmp}/$MOD_ID-upload.XXXXXX")
set +e
"$MOD_UPLOADER" upload -w "$WORKSHOP_DIR" | tee "$log"
code=${pipestatus[1]}
set -e
# First upload: the uploader only saves the new item's ID once everything succeeded. If it failed after creating
# the item, save the ID anyway, so the next run updates that item instead of creating a duplicate.
if [[ ! -f $WORKSHOP_DIR/mod_id.txt ]]; then
  new_id=$(sed -nE 's/.*with item ID ([0-9]+).*/\1/p' "$log" | head -n1)
  if [[ -n $new_id ]]; then
    print "$new_id" > "$WORKSHOP_DIR/mod_id.txt"
    print -P "%F{yellow}Saved the new Workshop item ID $new_id to mod_id.txt%f"
  fi
fi
rm -f "$log"
(( code == 0 )) || fail "Upload failed (exit $code); see above."
