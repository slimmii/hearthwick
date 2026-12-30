# The game's video library

`hwvideo` (libhwvideo.so, hwvideo.dll, libhwvideo.dylib) shows and makes the pictures of *Play streamed* (docs/streaming.md). It is one small
C file of the game's own, `hwvideo.c`, on **FFmpeg**'s libavcodec and libavutil (https://ffmpeg.org, version 8.1.4, unchanged), built with only
an H.264 decoder and, for Linux and Windows, the way to an NVIDIA card's encoder. Nothing in it is under the GPL.

FFmpeg is free software under the GNU Lesser General Public License, version 2.1 or later (`COPYING.LGPLv2.1`), and so is this library as a
whole. The game loads it as a library of its own, next to its other files: you may change it, build it yourself and put yours in its place.
All it takes is `hwvideo.c`, `exports.map` and `tools/build_video_lib.sh`, which fetches the sources of FFmpeg (checked by their sha256) and
builds the library for every platform. They go along with every release of the game, as `Hearthwick-video-library-source.zip`.

The results lie in `lib/<platform>` and are in git: run the script when `hwvideo.c` or the version of FFmpeg changes.

| | decoder | encoder |
|---|---|---|
| linux-x64, win-x64 | yes | an NVIDIA card's, through its driver |
| osx-x64, osx-arm64 | yes | no |
