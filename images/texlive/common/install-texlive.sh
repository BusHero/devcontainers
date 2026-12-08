#!/bin/sh

# Adapted from
# https://raw.githubusercontent.com/pandoc/dockerfiles/8fdaeb6e3652438c3b657cc72def1109e42f641f/common/latex/install-texlive.sh

default_version=2026
tlversion=${1:-"$default_version"}
installer_archive=install-tl-unx.tar.gz

texdir="$(awk '$1 == "TEXDIR" { print $2 }' /root/texlive.profile)"

# Prints the mirrors to try, best first. For the current year: two picks of mirror.ctan.org,
# which redirects to a nearby mirror, then Utah and MIT. Mirrors break now and then: a bad TLS
# certificate chain, or a sync in progress where the package list already names files the
# mirror doesn't serve yet. Past years come from the frozen tlnet-final archive on tug.org.
list_mirrors() {
    if [ "$tlversion" = "$default_version" ]; then
        for _ in 1 2; do
            mirror="$(curl -fsS -o /dev/null -w '%{redirect_url}' \
                https://mirror.ctan.org/systems/texlive/tlnet/)" && echo "${mirror%/}"
        done
        echo 'https://ftp.math.utah.edu/pub/ctan/tex-archive/systems/texlive/tlnet'
        echo 'https://mirrors.mit.edu/CTAN/systems/texlive/tlnet'
    else
        echo "ftp://tug.org/historic/systems/texlive/$tlversion/tlnet-final"
    fi | awk 'NF && !seen[$0]++'
}

# Removes what a failed attempt left behind, keeping the bin/default link the Dockerfile made.
clean_up_attempt() {
    rm -rf ./install-tl \
       "$installer_archive" "$installer_archive.sha512" "$installer_archive.sha512.asc"
    if [ -d "$texdir" ]; then
        find "$texdir" -mindepth 1 -maxdepth 1 ! -name bin -exec rm -rf {} +
        find "$texdir/bin" -mindepth 1 -maxdepth 1 ! -name default -exec rm -rf {} +
    fi
}

# Installs TeX Live from mirror $1. Exits the script if the installer's signature is bad, since
# that is not a broken mirror; returns 1 on any other failure, so the next mirror is tried.
install_from() {
    wget --no-verbose --tries=3 \
         "$1/$installer_archive" \
         "$1/$installer_archive.sha512" \
         "$1/$installer_archive.sha512.asc" \
        || return 1
    gpg --verify "$installer_archive.sha512.asc" || exit 5
    # A checksum that doesn't match a correctly signed checksum file is a mirror mid-sync.
    sha512sum -c "$installer_archive.sha512" || return 1

    mkdir -p ./install-tl
    tar --strip-components 1 -zxf "$installer_archive" -C ./install-tl || return 1

    # The installer records this mirror as tlmgr's package repository.
    ./install-tl/install-tl -repository "$1" --profile=/root/texlive.profile
}

# The TeX Live signing key (C78B 82D8 C795 12F7 9CC0 D7C8 0D5E 5D91 06BA B6BC), stored in
# the repository so the build does not depend on a keyserver. From https://tug.org/texlive/files/texlive.asc
gpg --import /root/texlive.asc || exit 5

installed=
for mirror in $(list_mirrors); do
    echo "Installing TeX Live from $mirror"
    if install_from "$mirror"; then
        installed="$mirror"
        break
    fi
    echo "Installing from $mirror failed; trying the next mirror"
    clean_up_attempt
done
if [ -z "$installed" ]; then
    echo "Installing TeX Live failed on every mirror" >&2
    exit 1
fi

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
