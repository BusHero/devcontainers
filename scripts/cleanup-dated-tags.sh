#!/bin/bash
# Deletes old dated tags of a Docker Hub repository.
#
# Dated tags look like <name>-<YYYYMMDD>, for example 2026-basic-alpine-20261206. For every <name>
# the newest KEEP tags are kept and the rest are deleted. Tags without a date suffix, such as the
# moving 2026-basic-alpine, are never touched.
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

# Lists every tag name of the repository, following the API's pagination.
list_tags() {
    local url="$api/repositories/$repository/tags?page_size=100"
    while [ -n "$url" ] && [ "$url" != "null" ]; do
        local page
        page="$(curl -fsSL "$url")"
        jq -r '.results[].name' <<<"$page"
        url="$(jq -r '.next' <<<"$page")"
    done
}

# Prints the dated tags beyond the newest $keep of each name.
select_old_tags() {
    grep -E -- '-[0-9]{8}$' \
        | jq -R -s -r --argjson keep "$keep" '
            split("\n") | map(select(length > 0))
            | map(capture("^(?<name>.+)-(?<date>[0-9]{8})$") + {tag: .})
            | group_by(.name)[]
            | sort_by(.date) | reverse | .[$keep:][]
            | .tag'
}

old_tags="$(list_tags | select_old_tags)"

if [ -z "$old_tags" ]; then
    echo "No dated tags beyond the newest $keep per name."
    exit 0
fi

echo "Dated tags to delete (keeping the newest $keep per name):"
echo "$old_tags" | sed 's/^/  /'

if [ "$dry_run" = "true" ]; then
    echo "Dry run: nothing deleted."
    exit 0
fi

token="$(jq -n --arg id "${DOCKERHUB_USERNAME:?}" --arg secret "${DOCKERHUB_TOKEN:?}" \
        '{identifier: $id, secret: $secret}' \
    | curl -fsSL -X POST -H 'Content-Type: application/json' -d @- "$api/auth/token" \
    | jq -r '.access_token')"

while read -r tag; do
    echo "Deleting $repository:$tag"
    curl -fsSL -X DELETE -H "Authorization: Bearer $token" \
        "$api/repositories/$repository/tags/$tag/"
done <<<"$old_tags"
