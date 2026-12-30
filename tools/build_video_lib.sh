#!/usr/bin/env bash
# Builds the game's video library (Native/video/hwvideo.c on FFmpeg's libavcodec) for every platform the game is exported to,
# into Native/video/lib/<platform>/. The results are in git, so this is only run when hwvideo.c or the FFmpeg version changes.
#   tools/build_video_lib.sh [linux-x64 win-x64 osx-x64 osx-arm64]
# It needs make, perl, a C compiler for nasm, curl and rcodesign (joining and signing are left to tools/export.sh); the
# cross compiler (zig) and the sources are fetched once into WORK (default ~/.cache/hearthwick-video) and checked by sha256.
# FFmpeg is configured without anything under the GPL: an H.264 decoder and, on Linux and Windows, the way to the graphics
# card's encoder (NVENC: the driver's own library, opened when it is there). LGPL 2.1 or later: Native/video/README.md.
set -euo pipefail
ROOT=$(cd "$(dirname "$0")/.." && pwd)
WORK=${WORK:-$HOME/.cache/hearthwick-video}
JOBS=${JOBS:-4}
FF=8.1.4; ZIG=0.16.0; NASM=2.16.03; NVH=12.2.72.0
mkdir -p "$WORK/dl"; cd "$WORK"
get() { # url, file, sha256
    [ -f "dl/$2" ] || curl -fsSL "$1" -o "dl/$2"
    echo "$3  dl/$2" | sha256sum -c --quiet
}
get "https://ffmpeg.org/releases/ffmpeg-$FF.tar.xz" ffmpeg.tar.xz 8155bdaf6640bfcec206d543a152832d1737a225eb64edf7d9e4f912f0f04bac
get "https://ziglang.org/download/$ZIG/zig-x86_64-linux-$ZIG.tar.xz" zig.tar.xz 70e49664a74374b48b51e6f3fdfbf437f6395d42509050588bd49abe52ba3d00
get "https://www.nasm.us/pub/nasm/releasebuilds/$NASM/nasm-$NASM.tar.xz" nasm.tar.xz 1412a1c760bbd05db026b6c0d1657affd6631cd0a63cddb6f73cc6d4aa616148
get "https://github.com/FFmpeg/nv-codec-headers/archive/refs/tags/n$NVH.tar.gz" nvh.tar.gz dbeaec433d93b850714760282f1d0992b1254fc3b5a6cb7d76fc1340a1e47563
[ -d "ffmpeg-$FF" ] || tar xf dl/ffmpeg.tar.xz
[ -d "zig-x86_64-linux-$ZIG" ] || tar xf dl/zig.tar.xz
[ -d "nv-codec-headers-n$NVH" ] || tar xf dl/nvh.tar.gz
if [ ! -x "nasm-$NASM/nasm" ]; then tar xf dl/nasm.tar.xz; (cd "nasm-$NASM" && ./configure > /dev/null && make -j"$JOBS" nasm > /dev/null); fi
make -s -C "nv-codec-headers-n$NVH" PREFIX="$WORK/nvh" install > /dev/null
export PATH="$WORK/nasm-$NASM:$PATH" PKG_CONFIG_LIBDIR="$WORK/nvh/lib/pkgconfig"
export ZIG_GLOBAL_CACHE_DIR="$WORK/zigcache"
ZIGBIN="$WORK/zig-x86_64-linux-$ZIG/zig"

build() { # platform
    local p=$1 target arch os out extra=() link=() cflags=()
    local dec=(--enable-decoder=h264)
    local nv=(--enable-ffnvcodec --enable-nvenc --enable-encoder=h264_nvenc)
    case $p in
        linux-x64) target=x86_64-linux-gnu.2.28 arch=x86_64 os=linux out=libhwvideo.so
            extra=("${nv[@]}"); cflags=(-DHWV_NVENC); link=(-Wl,-Bsymbolic -Wl,--version-script="$ROOT/Native/video/exports.map" -lm -lpthread -ldl);;
        win-x64) target=x86_64-windows-gnu arch=x86_64 os=mingw32 out=hwvideo.dll
            extra=("${nv[@]}" --enable-w32threads); cflags=(-DHWV_NVENC); link=(-lbcrypt -lole32 -luser32);;
        osx-x64) target=x86_64-macos.10.15 arch=x86_64 os=darwin out=libhwvideo.dylib; link=(-Wl,-headerpad,0x2000);;   # (room for a signature)
        osx-arm64) target=aarch64-macos.11.0 arch=aarch64 os=darwin out=libhwvideo.dylib; link=(-Wl,-headerpad,0x2000);;   # (room for a signature)
        *) echo "unknown platform $p"; return 1;;
    esac
    local b="$WORK/build/$p"
    # (what FFmpeg makes is kept: a change of hwvideo.c only links anew; FRESH=1 builds all of it again)
    [ "${FRESH:-0}" = 1 ] && rm -rf "$b"
    mkdir -p "$b/bin"
    # (zig's linker knows none of these, which FFmpeg gives to every link; they are the default or only matter to programs)
    cat > "$b/bin/cc" <<CC
#!/bin/bash
a=()
for x in "\$@"; do case "\$x" in -Wl,-dynamic,*|-Wl,--pic-executable*|-Wl,--image-base*|-Wl,--nxcompat*) ;; *) a+=("\$x");; esac; done
exec "$ZIGBIN" cc -target $target "\${a[@]}"
CC
    printf '#!/bin/sh\nexec "%s" ar "$@"\n' "$ZIGBIN" > "$b/bin/ar"
    printf '#!/bin/sh\nexec "%s" ranlib "$@"\n' "$ZIGBIN" > "$b/bin/ranlib"
    # (FFmpeg asks nm whether names begin with an underscore, which they do on macOS; the one here cannot read those files)
    printf '#!/bin/sh\necho "0000 T _ff_extern"\n' > "$b/bin/nm"
    chmod +x "$b"/bin/*
    local nm=nm; [ "$os" = darwin ] && nm="$b/bin/nm"
    cd "$b"
    if [ ! -f "$b/built" ]; then
    "$WORK/ffmpeg-$FF/configure" --enable-cross-compile --cc="$b/bin/cc" --host-cc=cc --ar="$b/bin/ar" --ranlib="$b/bin/ranlib" --nm="$nm" --strip=true \
        --arch="$arch" --target-os="$os" --pkg-config=pkg-config --enable-pic --enable-static --disable-shared --disable-autodetect \
        --disable-everything --disable-programs --disable-doc --disable-avdevice --disable-avformat --disable-avfilter --disable-swscale \
        --disable-swresample --disable-network --disable-debug --extra-cflags="-fvisibility=hidden" \
        "${dec[@]}" "${extra[@]}" > configure.log 2>&1 || { tail -5 configure.log; tail -15 ffbuild/config.log; return 1; }
    sed -i 's/^#define HAVE_SYSCTL 1/#define HAVE_SYSCTL 0/' config.h   # (found in the C library, but its header is long gone)
    make -j"$JOBS" libavcodec/libavcodec.a libavutil/libavutil.a > make.log 2>&1 || { grep -E "error|Error" make.log | head -20; return 1; }
    touch "$b/built"
    fi
    mkdir -p "$ROOT/Native/video/lib/$p"
    "$b/bin/cc" -shared -O2 -s -fvisibility=hidden "${cflags[@]}" -I"$WORK/ffmpeg-$FF" -I"$b" "$ROOT/Native/video/hwvideo.c" \
        libavcodec/libavcodec.a libavutil/libavutil.a "${link[@]}" -o "$out" > link.log 2>&1 || { head -20 link.log; return 1; }
    cp "$out" "$ROOT/Native/video/lib/$p/$out"
    ls -la "$ROOT/Native/video/lib/$p/$out"
}

LIST=("$@"); [ ${#LIST[@]} -gt 0 ] || LIST=(linux-x64 win-x64 osx-x64 osx-arm64)
pids=()
for p in "${LIST[@]}"; do (build "$p" 2>&1 | sed "s/^/[$p] /"; exit "${PIPESTATUS[0]}") & pids+=($!); done
bad=0
for i in "${pids[@]}"; do wait "$i" || bad=1; done
exit $bad
