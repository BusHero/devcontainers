#!/bin/sh

# Adapted from
# https://raw.githubusercontent.com/pandoc/dockerfiles/8fdaeb6e3652438c3b657cc72def1109e42f641f/common/latex/install-texlive.sh

default_version=2026
tlversion=${1:-"$default_version"}
installer_archive=install-tl-unx.tar.gz

# Downloads the installer, its checksum and the signature from $1; fails if any is missing.
download_installer() {
    rm -f "$installer_archive" "$installer_archive.sha512" "$installer_archive.sha512.asc"
    wget --no-verbose --tries=3 \
         "$1/$installer_archive" \
         "$1/$installer_archive.sha512" \
         "$1/$installer_archive.sha512.asc"
}

if [ "$tlversion" = "$default_version" ]; then
    # mirror.ctan.org redirects each request to a random nearby mirror, and now and then one
    # is broken (a bad TLS certificate chain, an incomplete sync). Ask for a mirror, check
    # that the installer downloads from it, and ask again if not. The archive, its checksum
    # and the packages then all come from the same mirror. MIT is the last resort.
    installer_url=
    attempt=1
    while [ "$attempt" -le 5 ]; do
        mirror="$(curl -fsS -o /dev/null -w '%{redirect_url}' \
            https://mirror.ctan.org/systems/texlive/tlnet/)"
        mirror="${mirror%/}"
        if [ -n "$mirror" ]; then
            echo "Trying mirror $mirror (attempt $attempt)"
            if download_installer "$mirror"; then
                installer_url="$mirror"
                break
            fi
        fi
        attempt=$((attempt + 1))
    done
    if [ -z "$installer_url" ]; then
        installer_url='https://mirrors.mit.edu/CTAN/systems/texlive/tlnet'
        echo "No working mirror from mirror.ctan.org; falling back to $installer_url"
        download_installer "$installer_url" || exit 1
    fi
    repository="$installer_url"
else
    installer_url="\
ftp://tug.org/historic/systems/texlive/$tlversion/tlnet-final"
    repository="$installer_url"
    download_installer "$installer_url" || exit 1
fi

# The TeX Live signing key (C78B 82D8 C795 12F7 9CC0 D7C8 0D5E 5D91 06BA B6BC), stored in
# the repository so the build does not depend on a keyserver. From https://tug.org/texlive/files/texlive.asc
gpg --import /root/texlive.asc || exit 5
gpg --verify "$installer_archive".sha512.asc || exit 5
sha512sum -c "$installer_archive".sha512 || exit 5

mkdir -p ./install-tl
tar --strip-components 1 -zvxf "$installer_archive" -C "$PWD/install-tl" \
    || exit 1

./install-tl/install-tl ${repository:+-repository "$repository"} \
                        --profile=/root/texlive.profile \
    || exit 1

# tlcockpit, a JavaFX GUI for tlmgr that can't run in a container, bundles 2018 versions of
# jackson-databind and logback that account for almost every vulnerability scanners report in
# the medium and full schemes. Remove it in the same layer as the install, so it adds no size.
# --force is needed because collection-binextra depends on it; tlmgr remembers the forced
# removal, so a later tlmgr update --all doesn't install it again.
if tlmgr info --only-installed --data name tlcockpit 2>/dev/null | grep -qx tlcockpit; then
    tlmgr remove --force tlcockpit || exit 1
fi

# tlmgr keeps the mirror the installer used as its package repository. Don't point it at
# mirror.ctan.org: tlmgr refuses a repository older than the installation, and the redirector
# can pick a mirror that lags a few revisions behind this one, which breaks tlmgr install and
# tlmgr update --self in every image built on this one. The install mirror is never older.

rm -rf ./install-tl \
   "$installer_archive" \
   "$installer_archive.sha512" \
   "$installer_archive.sha512.asc"
