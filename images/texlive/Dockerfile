FROM dhi.io/devcontainers-base:4-alpine-dev

# Runtime packages. The perl-* packages are the latexindent dependencies, taken from Alpine
# so that no compiler or cpanm is needed. musl-utils provides ldd, which the TeX Live
# installer needs to detect musl and install the x86_64-linuxmusl binaries.
RUN apk upgrade --no-cache \
    && apk add --no-cache \
    curl \
    freetype \
    fontconfig \
    gzip \
    musl-utils \
    perl \
    perl-file-homedir \
    perl-log-dispatch \
    perl-module-pluggable \
    perl-unicode-linebreak \
    perl-yaml-tiny \
    tar \
    wget \
    xz

ARG texlive_bin='/opt/texlive/texdir/bin'
RUN TEXLIVE_ARCH="$(uname -m)-linuxmusl" && \
    mkdir -p ${texlive_bin} && \
    ln -sf "${texlive_bin}/${TEXLIVE_ARCH}" "${texlive_bin}/default"

ENV PATH="${texlive_bin}/default:${PATH}"

WORKDIR /root

COPY common/texlive.profile common/install-texlive.sh common/texlive.asc /root/

# gnupg only verifies the installer, so it is removed in the same layer.
ARG texlive_version=
ARG scheme=
RUN apk add --no-cache --virtual .texlive-install-deps gnupg \
    && echo "selected_scheme scheme-${scheme}" >> /root/texlive.profile \
    && sh /root/install-texlive.sh $texlive_version \
    && apk del .texlive-install-deps \
    && rm -rf /root/texlive.profile /root/install-texlive.sh /root/texlive.asc /root/.gnupg

RUN if command -v luaotfload-tool >/dev/null; then TERM=dumb luaotfload-tool --update; fi \
    && chmod -R o+w /opt/texlive/texdir/texmf-var

COPY LICENSE /LICENSE

# DHI Alpine images write ID="alpine" and VERSION_ID="3.24" in /etc/os-release, quoted, where
# Alpine writes them bare. The VS Code Dev Containers extension reads these values with the
# quotes, doesn't recognize Alpine, and installs its glibc server, whose requirements check then
# fails with "Illegal option -p". Write them bare, as Alpine does. DHI also leaves out
# /etc/alpine-release, which other tools use to detect Alpine.
RUN sed -i -E 's/^(ID|VERSION_ID)="([^"]*)"$/\1=\2/' /etc/os-release \
    && { [ -f /etc/alpine-release ] || \
        (. /etc/os-release && echo "${VERSION_ID}" > /etc/alpine-release); }
