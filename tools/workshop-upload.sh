#!/bin/zsh
# Build the mod for each game branch and upload it to the Steam Workshop.
#
#   tools/workshop-upload.sh [--no-upload] [--skip-pck] [--branch live|beta]
#
#   --no-upload  everything but the upload (fills the workspaces, then stops)
#   --skip-pck   reuse the .pck already in the game's mods folder instead of exporting it with MegaDot
#   --branch     only this build (default: all of BRANCHES), e.g. to retry one that failed
#
# The Workshop rejects mods that load DLLs at runtime (https://megacrit.com/sts2-mod-rules/, rule 3), so there is no
# loader here. BRANCHES says what gets uploaded:
#   (live beta)  one build per branch, each as its own Workshop item, titled "(LIVE) ..." and "(BETA) ...". Steam's
#                versions within a single item aren't reliable for this game. Each item is also limited to its branch
#                (minBranch/maxBranch), so the game refuses the wrong one instead of crashing on it.
#   (all)        a single DLL and a single item for every branch, for mods whose code is the same on both.
#
# WORKSHOP_DIR is the mod's ModUploader workspace. Edit the workshop.json (without the prefix in the title) and
# image.png there. With (live beta) the script generates WORKSHOP_DIR/live and WORKSHOP_DIR/beta from them. Each has its
# own mod_id.txt; without one, the upload creates a new item. WORKSHOP_DIR/mod_id.txt is the item from before the
# split, which is now the beta one.
# Settings (env vars, defaults below): MOD_UPLOADER (the ModUploader executable), WORKSHOP_DIR. Steam must be running.
# The same script lives in every mod repo; only MOD_ID, BRANCHES and the default workspace differ.
set -euo pipefail

MOD_ID=StsGunvoltCopen
BRANCHES=(live beta)
MOD_UPLOADER=${MOD_UPLOADER:-"$HOME/Downloads/ModUploader-osx-arm64 2/ModUploader"}
WORKSHOP_DIR=${WORKSHOP_DIR:-$HOME/Downloads/ModUploader-osx-arm64/CopenAndGunvolt}

no_upload=false
skip_pck=false
while (( $# )); do
  case $1 in
    --no-upload) no_upload=true ;;
    --skip-pck) skip_pck=true ;;
    --branch)
      [[ -n ${2:-} && -n ${BRANCHES[(re)$2]:-} ]] || { echo "--branch must be one of: $BRANCHES" >&2; exit 2; }
      BRANCHES=($2)
      shift ;;
    *) echo "Unknown option: $1" >&2; exit 2 ;;
  esac
  shift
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
workspace_for() { [[ $1 == all ]] && print -r -- "$WORKSHOP_DIR" || print -r -- "$WORKSHOP_DIR/$1"; }
item_id() { [[ -f $1/mod_id.txt ]] && tr -d '[:space:]' < "$1/mod_id.txt" || true; }
for branch in $BRANCHES; do
  ws=$(workspace_for $branch)
  mkdir -p "$ws"
  if [[ $branch == beta && ! -f $ws/mod_id.txt && -f $WORKSHOP_DIR/mod_id.txt ]]; then
    cp "$WORKSHOP_DIR/mod_id.txt" "$ws/mod_id.txt"
  fi
  [[ -n $(item_id "$ws") ]] || print -P "%F{yellow}No mod_id.txt in $ws: this upload creates a NEW Workshop item.%f"
done
if [[ -n $(item_id "$WORKSHOP_DIR/live") ]]; then
  for other in "$WORKSHOP_DIR/beta" "$WORKSHOP_DIR"; do
    [[ $(item_id "$WORKSHOP_DIR/live") != $(item_id "$other") ]] || fail "live/mod_id.txt is the beta item's ID (see $other/mod_id.txt). Delete it to create a separate live item."
  done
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

# Page text: by default an update leaves the page's description as it is (and the title too, with a single item).
# A new item always gets them.
send_page=true
if ! $no_upload; then
  read -r "answer?Also update the description on existing Workshop pages? [y/N] " || true
  [[ $answer == [yY]* ]] || send_page=false
fi

# ── Build ──
stage=$(mktemp -d "${TMPDIR:-/tmp}/$MOD_ID-workshop.XXXXXX")
trap 'rm -rf "$stage"' EXIT
mods=$(dotnet msbuild "$MOD_ID.csproj" -getProperty:ModsPath | tail -n1)
pck="$mods$MOD_ID/$MOD_ID.pck"
if $skip_pck; then
  step "Skipping the .pck export (reusing $pck)"
else
  step "Exporting the .pck with MegaDot (dotnet publish)"
  # The csproj only warns (MSB3073) when the export fails, which would leave the previous .pck in place:
  # treat that as an error, and check that the file was really rewritten.
  touch "$stage/export-start"
  dotnet publish "$MOD_ID.csproj" -c Release -nologo -v:minimal -warnaserror:MSB3073 \
    || fail "Publish or .pck export failed; nothing was uploaded."
  [[ $pck -nt $stage/export-start ]] || fail "The export didn't write a new .pck at $pck; nothing was uploaded."
fi
[[ -f $pck ]] || fail "No .pck at $pck"

# Reference DLLs for a branch: the game install when it's on that branch, otherwise the copies in ci/.
install_dir=$(dotnet msbuild "$MOD_ID.csproj" -getProperty:Sts2DataDir | tail -n1)
install_is_beta=$(dotnet msbuild "$MOD_ID.csproj" -getProperty:Sts2InstallIsBeta | tail -n1)
refs_for() {
  case $1 in
    live) [[ $install_is_beta != true && -f $install_dir/sts2.dll ]] && print -r -- "$install_dir" || print -r -- "$repo/ci/game-refs" ;;
    beta) [[ $install_is_beta == true && -f $install_dir/sts2.dll ]] && print -r -- "$install_dir" || print -r -- "$repo/ci/game-refs-beta" ;;
    all) print -r -- "$repo/ci/game-refs" ;;
  esac
}
# build <branch> <refs> <output folder>. --no-incremental: both branches share the same obj folder.
build() {
  local beta=false
  [[ $1 == beta ]] && beta=true
  dotnet build "$MOD_ID.csproj" -c Release --no-incremental -nologo -v:minimal \
    -p:Sts2Beta=$beta -p:Sts2DataDir="$2" -p:ModsPath="$3/"
}
for branch in $BRANCHES; do
  step "Building the $branch DLL"
  if [[ $branch == all ]]; then
    # Only checks that the same code compiles against the beta; this build is thrown away.
    build all "$repo/ci/game-refs-beta" "$stage/beta-check"
  fi
  build $branch "$(refs_for $branch)" "$stage/$branch"
  for f in "$MOD_ID.dll" "$MOD_ID.json"; do
    [[ -f $stage/$branch/$MOD_ID/$f ]] || fail "The $branch build is missing $f"
  done
  cp -c "$pck" "$stage/$branch/$MOD_ID/"
done

# ── Workspace content + change note ──
# write_config <source> <destination> <branch>: copy a workshop.json with the change note and the title's prefix.
write_config() {
  python3 - "$1" "$2" "$note" "$3" <<'EOF'
import json, sys
source, destination, note, branch = sys.argv[1:]
with open(source, encoding="utf-8-sig") as f:
    data = json.load(f)
data["changeNote"] = note
data.pop("minBranch", None)
data.pop("maxBranch", None)
prefix = {"live": "(LIVE) ", "beta": "(BETA) "}.get(branch, "")
data["title"] = prefix + data["title"]
with open(destination, "w", encoding="utf-8") as f:
    json.dump(data, f, indent=2, ensure_ascii=False)
    f.write("\n")
EOF
}
write_config "$WORKSHOP_DIR/workshop.json" "$WORKSHOP_DIR/workshop.json" all
for branch in $BRANCHES; do
  ws=$(workspace_for $branch)
  step "Updating the $branch workspace"
  mkdir -p "$ws/content"
  if [[ $ws != $WORKSHOP_DIR ]]; then
    write_config "$WORKSHOP_DIR/workshop.json" "$ws/workshop.json" $branch
    cp "$image" "$ws/image.png"
    [[ -d $WORKSHOP_DIR/previews ]] && rsync -a --delete "$WORKSHOP_DIR/previews/" "$ws/previews/"
  fi
  # cp -c clones the files, so the copies take no extra disk space on APFS.
  rm -rf "$ws/content"
  cp -cR "$stage/$branch/$MOD_ID" "$ws/content"
  ls -lh "$ws/content" | tail -n +2
done
print "\nchangeNote:\n$note"

if $no_upload; then
  step "--no-upload: stopping before the upload"
  exit 0
fi

# ── Upload ──
title=$(python3 -c 'import json,sys; print(json.load(open(sys.argv[1], encoding="utf-8-sig")).get("title") or "")' "$WORKSHOP_DIR/workshop.json")
print
read -r "answer?Upload '$title' ($BRANCHES) to the Steam Workshop now? [y/N] "
[[ $answer == [yY]* ]] || { print "Not uploaded. Ready in: $WORKSHOP_DIR"; exit 0; }
# Run from the uploader's folder: it reads steam_appid.txt and libsteam_api.dylib from there
cd "${MOD_UPLOADER:h}"
# json_edit <workshop.json> <python statement on `data`>
json_edit() {
  python3 - "$1" "$2" <<'EOF'
import json, sys
path, statement = sys.argv[1:]
with open(path, encoding="utf-8-sig") as f:
    data = json.load(f)
exec(statement)
with open(path, "w", encoding="utf-8") as f:
    json.dump(data, f, indent=2, ensure_ascii=False)
EOF
}
# upload <workspace> <log>: returns the uploader's exit code.
upload() {
  "$MOD_UPLOADER" upload -w "$1" | tee "$2"
  return ${pipestatus[1]}
}
check_ranges=()
# save_new_id <workspace> <log>: the uploader only saves a new item's ID once everything succeeded. Save it even if it
# failed after creating the item, so the next upload updates that item instead of creating a duplicate.
save_new_id() {
  [[ -z $(item_id "$1") ]] || return 0
  local new_id=$(sed -nE 's/.*with item ID ([0-9]+).*/\1/p' "$2" | head -n1)
  [[ -n $new_id ]] || return 0
  print "$new_id" > "$1/mod_id.txt"
  print -P "%F{yellow}Saved the new Workshop item ID $new_id to $1/mod_id.txt%f"
}
for branch in $BRANCHES; do
  ws=$(workspace_for $branch)
  is_new=false
  [[ -n $(item_id "$ws") ]] || is_new=true

  if [[ $branch != all ]]; then
    # Upload with the branch range first. Steam usually saves it but answers too late (k_EResultTimeout), and the
    # uploader then stops before setting the dependencies. The second upload below, of the same files without a range,
    # sets those and keeps the range. The other way round can leave an extra version without a range.
    steam_branch=public
    [[ $branch == beta ]] && steam_branch=public-beta
    step "Uploading $branch for the $steam_branch game branch (Steam must be running, can take 30 seconds)"
    range_dir=$stage/range-$branch
    log=$stage/range-$branch.log
    cp -cR "$ws" "$range_dir"
    json_edit "$range_dir/workshop.json" "data['minBranch'] = data['maxBranch'] = '$steam_branch'"
    if ! $is_new && ! $send_page; then
      json_edit "$range_dir/workshop.json" 'data.pop("description", None)'
    fi
    code=0
    upload "$range_dir" "$log" || code=$?
    save_new_id "$ws" "$log"
    if (( code != 0 )); then
      grep -q k_EResultTimeout "$log" || fail "Uploading $branch failed (exit $code); see above. Any branch before it was uploaded."
      check_ranges+=("https://steamcommunity.com/sharedfiles/filedetails/changelog/$(item_id "$ws")  ->  $steam_branch")
    fi
  fi

  step "Finishing the $branch upload"
  # Upload from a temporary copy, without the page text if it should stay as it is: the uploader leaves missing
  # properties unchanged.
  upload_dir=$stage/workspace-$branch
  cp -cR "$ws" "$upload_dir"
  if ! $is_new && ! $send_page; then
    json_edit "$upload_dir/workshop.json" 'data.pop("description", None)'
    [[ $branch == all ]] && json_edit "$upload_dir/workshop.json" 'data.pop("title", None)'
  fi
  log=$stage/upload-$branch.log
  code=0
  upload "$upload_dir" "$log" || code=$?
  save_new_id "$ws" "$log"
  (( code == 0 )) || fail "Uploading $branch failed (exit $code); see above. Any branch before it was uploaded."
  [[ -n $(item_id "$ws") ]] || fail "Uploaded $branch, but found no item ID: create $ws/mod_id.txt before uploading again."
  # `ModUploader status` finds an upload by this hash (written by ModUploader 0.3.0+).
  [[ -f $upload_dir/uploaded_content.txt ]] && cp "$upload_dir/uploaded_content.txt" "$ws/uploaded_content.txt"
done

if (( $#check_ranges )); then
  step "Uploaded, but Steam didn't confirm the branch range"
  print "It was probably saved. Check that the newest entry says \"Works with game version\" with the right branch:"
  print -rl -- "  "$^check_ranges
fi
step "To see whether it passed the Workshop review (ModUploader 0.3.0+):"
for branch in $BRANCHES; do
  print -r -- "\"$MOD_UPLOADER\" status -w \"$(workspace_for $branch)\""
done
