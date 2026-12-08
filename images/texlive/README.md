# TeX Live on Alpine

[TeX Live](https://tug.org/texlive/) 2026 on Alpine Linux, built for dev containers. Each
TeX Live scheme has its own image, from `minimal` to `full`.

- **Base image:** `dhi.io/devcontainers-base:4-alpine-dev`, the
  [Docker Hardened Images](https://docker.com/products/hardened-images/) dev container base
  on Alpine 3.24.
- **TeX Live:** the native musl binaries (`x86_64-linuxmusl`), installed under
  `/opt/texlive/texdir` and already on `PATH`. Documentation and source files are left out.
- **Platform:** `linux/amd64`.
- **Rebuilt weekly**, so Alpine security fixes and TeX Live package updates reach the images.

Source: [github.com/BusHero/devcontainers](https://github.com/BusHero/devcontainers/tree/main/images/texlive)

## Tags

| Tag | Meaning |
| --- | --- |
| `minimal`, `basic`, `small`, `medium`, `tetex`, `full` | The newest TeX Live year with that scheme |
| `latest` | The newest TeX Live year with scheme `basic` |
| `2026` | TeX Live 2026 with scheme `basic` |
| `2026-<scheme>`, `2026-<scheme>-alpine` | TeX Live 2026 with that scheme; moves with every build |
| `2026-<scheme>-alpine-<YYYYMMDD>` | One build, fixed; the newest four are kept |

Pin a dated tag when you need the same image every time; use a scheme tag to stay current.
The `-alpine.3.20` tags are from an older build and are no longer updated.

See the [TeX Live documentation](https://tug.org/texlive/doc/texlive-en/texlive-en.html#x1-260003.2.2)
for what each scheme contains.

## Usage

Compile a document in the current folder:

```sh
docker run --rm -v "$PWD:/work" -w /work bus1hero/texlive:medium \
    latexmk -pdf main.tex
```

`latexmk` is in `small`, `medium` and `full`. On other schemes, install what you need with
`tlmgr`.

As the base of your own image:

```dockerfile
FROM bus1hero/texlive:small
RUN tlmgr install latexmk biblatex biber
```

In a dev container:

```json
{
  "image": "bus1hero/texlive:medium"
}
```

## What else is included

- `tlmgr`, set to download from the CTAN mirror the image was installed from, which is never
  older than the image, and with package backups turned off to keep derived images small. If
  that mirror is ever unavailable, switch with
  `tlmgr option repository https://mirror.ctan.org/systems/texlive/tlnet`.
- The Perl modules that `latexindent` needs, from Alpine packages. `latexindent` itself is in
  `medium` and `full`; on other schemes, run `tlmgr install latexindent`.
- The `luaotfload` font cache, built during the image build in schemes that include it, so
  LuaLaTeX doesn't build it on first use.
- `/etc/os-release` with `ID=alpine` and `VERSION_ID` unquoted, as on standard Alpine. The
  hardened base quotes them, which stops VS Code from recognizing Alpine in a dev container.
  `/etc/alpine-release`, which the hardened base leaves out, is added too.

`tlcockpit`, the graphical front end for `tlmgr`, is removed: it can't run without a display,
and it bundles old Java libraries with known vulnerabilities. `tlmgr update --all` won't
install it again.

There is no compiler in the image. Add `alpine-sdk` with `apk add` if you need one.

## License

The image build files are under GPL-2.0, see
[LICENSE](https://github.com/BusHero/devcontainers/blob/main/images/texlive/LICENSE). TeX Live
and the Alpine packages keep their own licenses.
