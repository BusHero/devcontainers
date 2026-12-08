#!/bin/sh

# Adapted from
# https://raw.githubusercontent.com/pandoc/dockerfiles/8fdaeb6e3652438c3b657cc72def1109e42f641f/common/latex/install-texlive.sh

default_version=2026
tlversion=${1:-"$default_version"}
installer_archive=install-tl-unx.tar.gz

if [ "$tlversion" = "$default_version" ]; then
    # mirror.ctan.org redirects each request to a nearby mirror. Resolve it once, so the
    # archive, its checksum and the package repository all come from the same mirror.
    installer_url="$(curl -fsSL -o /dev/null -w '%{url_effective}' \
        https://mirror.ctan.org/systems/texlive/tlnet/)" || exit 1
    installer_url="${installer_url%/}"
    repository="$installer_url"
else
    installer_url="\
ftp://tug.org/historic/systems/texlive/$tlversion/tlnet-final"
    repository="\
ftp://tug.org/historic/systems/texlive/$tlversion/tlnet-final"
fi

wget --no-verbose --tries=3 \
     "$installer_url/$installer_archive" \
     "$installer_url/$installer_archive".sha512 \
     "$installer_url/$installer_archive".sha512.asc \
    || exit 1

# The TeX Live signing key (C78B 82D8 C795 12F7 9CC0 D7C8 0D5E 5D91 06BA B6BC), stored in
# the repository so the build does not depend on a keyserver. From https://tug.org/texlive/files/texlive.asc
gpg --import /root/texlive.asc || exit 5
gpg --verify "$installer_archive".sha512.asc || exit 5
sha512sum -c "$installer_archive".sha512 || exit 5

mkdir -p ./install-tl
tar --strip-components 1 -zvxf "$installer_archive" -C "$PWD/install-tl" \
    || exit 1

./install-tl/install-tl ${repository:+-repository "$repository"} \
                        --profile=/root/texlive.profile

# The installer records the resolved mirror as the package repository. Point tlmgr back at
# the redirector, so later updates in downstream images don't depend on that one mirror.
if [ "$tlversion" = "$default_version" ]; then
    tlmgr option repository https://mirror.ctan.org/systems/texlive/tlnet || exit 1
fi

rm -rf ./install-tl \
   "$installer_archive" \
   "$installer_archive.sha512" \
   "$installer_archive.sha512.asc"
