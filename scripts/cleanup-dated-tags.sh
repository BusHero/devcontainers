#!/bin/bash
# Deletes old dated tags of a Docker Hub repository, and the images they leave untagged.
#
# Dated tags look like <name>-<YYYYMMDD>, for example 2026-basic-alpine-20261206. For every <name>
# the newest KEEP tags are kept and the rest are deleted. Tags without a date suffix, such as the
# moving 2026-basic-alpine, are never touched.
#
# Deleting a tag on Docker Hub removes only the name; the image stays stored, untagged. So once
# the tags are gone, the image index behind each deleted tag is deleted too, together with the
# images it lists (the linux/amd64 image and the build attestation), unless a remaining tag still
# points to that index. Docker Hub has no API to list untagged images, so images that were
# already untagged before this run are not found here; delete those in the repository's Image
# Management page.
#
# Usage: cleanup-dated-tags.sh <namespace/repository>
# Environment:
#   KEEP               dated tags to keep per name (default 4)
#   DRY_RUN            "true" to only print what would be deleted (no credentials needed)
#   DOCKERHUB_USERNAME Docker Hub user
#   DOCKERHUB_TOKEN    Docker Hub access token with the Delete permission
set -euo pipefail

repository="${1:?Usage: $0 <namespace/repository>}"
keep="${KEEP:-4}"
dry_run="${DRY_RUN:-false}"
api="https://hub.docker.com/v2"
registry="https://registry-1.docker.io/v2/$repository"
manifest_types="application/vnd.oci.image.index.v1+json,application/vnd.docker.distribution.manifest.list.v2+json,application/vnd.oci.image.manifest.v1+json,application/vnd.docker.distribution.manifest.v2+json"

# Lists every tag of the repository as "<name> <digest>", following the API's pagination.
list_tags() {
    local url="$api/repositories/$repository/tags?page_size=100"
    while [ -n "$url" ] && [ "$url" != "null" ]; do
        local page
        page="$(curl -fsSL "$url")"
        jq -r '.results[] | "\(.name) \(.digest)"' <<<"$page"
        url="$(jq -r '.next' <<<"$page")"
    done
}

# Prints the dated tags beyond the newest $keep of each name.
select_old_tags() {
    { grep -E -- '-[0-9]{8}$' || true; } \
        | jq -R -s -r --argjson keep "$keep" '
            split("\n") | map(select(length > 0))
            | map(capture("^(?<name>.+)-(?<date>[0-9]{8})$") + {tag: .})
            | group_by(.name)[]
            | sort_by(.date) | reverse | .[$keep:][]
            | .tag'
}

# Prints a registry token for the repository: read-only and anonymous for a dry run, with the
# delete permission otherwise.
registry_token() {
    if [ "$dry_run" = "true" ]; then
        curl -fsSL "https://auth.docker.io/token?service=registry.docker.io&scope=repository:$repository:pull"
    else
        curl -fsSL -u "${DOCKERHUB_USERNAME:?}:${DOCKERHUB_TOKEN:?}" \
            "https://auth.docker.io/token?service=registry.docker.io&scope=repository:$repository:pull,push,delete"
    fi | jq -r '.token'
}

# Prints the digests of the images an image index lists; nothing for a single image.
list_children() {
    curl -fsSL -H "Authorization: Bearer $registry_token" -H "Accept: $manifest_types" \
        "$registry/manifests/$1" \
        | jq -r '.manifests[]?.digest'
}

# Deletes one manifest by digest. The registry refuses (403) a manifest that a tag or another
# index still references; that is reported and skipped, not treated as a failure. A tag deleted
# moments ago can still count for a few seconds, so a 403 is retried a few times first.
delete_manifest() {
    local status attempt
    for attempt in 1 2 3 4; do
        status="$(curl -sS -o /dev/null -w '%{http_code}' -X DELETE \
            -H "Authorization: Bearer $registry_token" "$registry/manifests/$1")"
        [ "$status" = "403" ] && [ "$attempt" -lt 4 ] || break
        sleep 5
    done
    case "$status" in
        200 | 202) echo "  deleted $1" ;;
        404) echo "  already gone: $1" ;;
        403) echo "  kept $1: still referenced" ;;
        *) echo "::warning::Deleting $repository@$1 failed with HTTP $status" ;;
    esac
}

all_tags="$(list_tags)"
old_tags="$(cut -d' ' -f1 <<<"$all_tags" | select_old_tags)"

if [ -z "$old_tags" ]; then
    echo "No dated tags beyond the newest $keep per name."
    exit 0
fi

# Index digests that only deleted tags point to; those become untagged once the tags are gone.
orphaned_digests="$(jq -R -s -r --arg old "$old_tags" '
    ($old | split("\n") | map(select(length > 0))) as $old_tags
    | split("\n") | map(select(length > 0) | split(" ") | {tag: .[0], digest: .[1]})
    | (map(select(.tag | IN($old_tags[]) | not) | .digest) | unique) as $kept
    | map(select(.tag | IN($old_tags[])) | .digest) | unique
    | map(select(. != "null" and (IN($kept[]) | not)))[]' <<<"$all_tags")"

echo "Dated tags to delete (keeping the newest $keep per name):"
echo "$old_tags" | sed 's/^/  /'

registry_token="$(registry_token)"

# Collect the images inside each orphaned index now: the index can't be read once it's deleted.
declare -A children
for digest in $orphaned_digests; do
    children[$digest]="$(list_children "$digest")"
done

if [ -n "$orphaned_digests" ]; then
    echo "Image indexes left untagged, to delete with the images they list:"
    for digest in $orphaned_digests; do
        echo "  $digest"
        for child in ${children[$digest]}; do echo "    $child"; done
    done
fi

if [ "$dry_run" = "true" ]; then
    echo "Dry run: nothing deleted."
    exit 0
fi

hub_token="$(jq -n --arg id "${DOCKERHUB_USERNAME:?}" --arg secret "${DOCKERHUB_TOKEN:?}" \
        '{identifier: $id, secret: $secret}' \
    | curl -fsSL -X POST -H 'Content-Type: application/json' -d @- "$api/auth/token" \
    | jq -r '.access_token')"

while read -r tag; do
    echo "Deleting $repository:$tag"
    curl -fsSL -X DELETE -H "Authorization: Bearer $hub_token" \
        "$api/repositories/$repository/tags/$tag/"
done <<<"$old_tags"

# The index goes first: the images it lists stay referenced, and protected, until it's gone.
for digest in $orphaned_digests; do
    echo "Deleting untagged image index $repository@$digest"
    delete_manifest "$digest"
    for child in ${children[$digest]}; do delete_manifest "$child"; done
done
