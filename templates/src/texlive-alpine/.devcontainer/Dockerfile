ARG scheme=minimal
ARG texliveVersion=2026
FROM bus1hero/texlive:${texliveVersion}-${scheme}-alpine

RUN apk update \
    && apk upgrade \
    && apk --no-cache add \
    git \
    openjdk21

WORKDIR /

# ltex-ls-plus, the language server of the LTeX+ extension. Unpacked to /ltex-ls, the path
# ltex.ltex-ls.path points to in devcontainer.json; the archive's own top folder is
# ltex-ls-plus-<version>. It needs Java 21 or newer.
ARG ltex_version=
ADD https://github.com/ltex-plus/ltex-ls-plus/releases/download/${ltex_version}/ltex-ls-plus-${ltex_version}.tar.gz /ltex-ls-plus.tar.gz
RUN mkdir -p /ltex-ls \
    && tar -xzf /ltex-ls-plus.tar.gz --strip-components 1 -C /ltex-ls \
    && rm /ltex-ls-plus.tar.gz

ENV latexindent_settings_file="mysettings.yaml"
ENV texlive_bin="/opt/texlive/texdir/bin"
ENV LATEXINDENT_CONFIG="${texlive_bin}/config/indentconfig.yaml"
COPY common/mysettings.yaml "${texlive_bin}/config/${latexindent_settings_file}"
RUN echo -e "paths: \n\
    - ${texlive_bin}/config/${latexindent_settings_file}" >> "${LATEXINDENT_CONFIG}"

RUN tlmgr update --self \
    && tlmgr install latexindent \
    && tlmgr install latexmk

COPY common/packages /tmp/packages

RUN cat /tmp/packages | xargs tlmgr install && rm /tmp/packages
