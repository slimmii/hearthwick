// The game's own small video library: H.264 pictures to and from memory, on FFmpeg's libavcodec (LGPL 2.1 or later, built by
// tools/build_video_lib.sh with nothing but what is used here; the game loads it as a shared library: Scripts/Stream/VideoLib.cs).
//   * the decoder: one packet in, one picture out, at once (no reordering, a frame's slices on several threads), whatever the
//     size of the pictures; it starts at any keyframe;
//   * the encoder: the graphics card's (NVENC, Linux and Windows builds that have it), RGBA in, a packet out before the call
//     returns, a keyframe whenever one is asked for.
// No call is made for one decoder or encoder from two threads at once. Errors are negative numbers, never a crash.
#include <string.h>
#include <stdlib.h>
#include <libavcodec/avcodec.h>
#include <libavutil/opt.h>
#include <libavutil/imgutils.h>
#include <libavutil/log.h>

#if defined(_WIN32)
#define API __declspec(dllexport)
#else
#define API __attribute__((visibility("default")))
#endif

API int hwv_version(void) { return 1; }

API void hwv_quiet(void) { av_log_set_level(AV_LOG_FATAL); }

// ---- decoder ----

typedef struct { AVCodecContext *c; AVPacket *p; AVFrame *f, *next; int have; } Dec;

API void hwv_dec_close(Dec *d)
{
    if (!d) return;
    avcodec_free_context(&d->c);
    av_packet_free(&d->p);
    av_frame_free(&d->f);
    av_frame_free(&d->next);
    free(d);
}

// config: the avcC record
API Dec *hwv_dec_open(const uint8_t *config, int n, int threads)
{
    const AVCodec *codec = avcodec_find_decoder(AV_CODEC_ID_H264);
    Dec *d = calloc(1, sizeof(Dec));
    if (!codec || !d || n <= 0 || n > 1 << 16) { free(d); return NULL; }
    d->c = avcodec_alloc_context3(codec);
    d->p = av_packet_alloc();
    d->f = av_frame_alloc();
    d->next = av_frame_alloc();
    if (!d->c || !d->p || !d->f || !d->next) { hwv_dec_close(d); return NULL; }
    d->c->extradata = av_mallocz(n + AV_INPUT_BUFFER_PADDING_SIZE);
    if (!d->c->extradata) { hwv_dec_close(d); return NULL; }
    memcpy(d->c->extradata, config, n);
    d->c->extradata_size = n;
    d->c->flags |= AV_CODEC_FLAG_LOW_DELAY;
    d->c->thread_type = FF_THREAD_SLICE;
    d->c->thread_count = threads < 1 ? 1 : threads > 8 ? 8 : threads;
    if (avcodec_open2(d->c, codec, NULL) < 0) { hwv_dec_close(d); return NULL; }
    return d;
}

// 1: a picture is ready (info: width, height, 1 when its colours are BT.601 / 0 for BT.709, 1 when full range); 0: none; < 0: an error
API int hwv_dec_send(Dec *d, const uint8_t *data, int n, int *info)
{
    d->have = 0;
    if (n <= 0 || av_new_packet(d->p, n) < 0) return -1;
    memcpy(d->p->data, data, n);
    int r = avcodec_send_packet(d->c, d->p);
    av_packet_unref(d->p);
    if (r < 0 && r != AVERROR(EAGAIN)) return -2;
    while (avcodec_receive_frame(d->c, d->next) >= 0)   // (the newest, should there ever be two; asked in vain it empties the frame it was given)
    {
        av_frame_unref(d->f);
        av_frame_move_ref(d->f, d->next);
        d->have = 1;
    }
    if (!d->have) { return 0; }
    if (d->f->format != AV_PIX_FMT_YUV420P && d->f->format != AV_PIX_FMT_YUVJ420P) { d->have = 0; return -3; }
    info[0] = d->f->width; info[1] = d->f->height;
    info[2] = d->f->colorspace == AVCOL_SPC_BT470BG || d->f->colorspace == AVCOL_SPC_SMPTE170M;
    info[3] = d->f->color_range == AVCOL_RANGE_JPEG || d->f->format == AV_PIX_FMT_YUVJ420P;
    return 1;
}

// the picture's planes, without gaps: Y (w x h), U and V (half of each, rounded up)
API int hwv_dec_copy(Dec *d, uint8_t *y, int ny, uint8_t *u, int nu, uint8_t *v, int nv)
{
    if (!d->have) return -1;
    int w = d->f->width, h = d->f->height, cw = (w + 1) / 2, ch = (h + 1) / 2;
    if (ny < w * h || nu < cw * ch || nv < cw * ch) return -2;
    av_image_copy_plane(y, w, d->f->data[0], d->f->linesize[0], w, h);
    av_image_copy_plane(u, cw, d->f->data[1], d->f->linesize[1], cw, ch);
    av_image_copy_plane(v, cw, d->f->data[2], d->f->linesize[2], cw, ch);
    return 0;
}

// ---- encoder ----

typedef struct { AVCodecContext *c; AVPacket *p; AVFrame *f; int64_t n; } Enc;

API void hwv_enc_close(Enc *e)
{
    if (!e) return;
    avcodec_free_context(&e->c);
    av_packet_free(&e->p);
    av_frame_free(&e->f);
    free(e);
}

API Enc *hwv_enc_open(int w, int h, int fps, int kbps, int gop)
{
#ifdef HWV_NVENC
    const AVCodec *codec = avcodec_find_encoder_by_name("h264_nvenc");
    if (!codec || w < 64 || h < 64 || (w & 1) || (h & 1) || fps < 1) return NULL;
    Enc *e = calloc(1, sizeof(Enc));
    if (!e) return NULL;
    e->c = avcodec_alloc_context3(codec);
    e->p = av_packet_alloc();
    e->f = av_frame_alloc();
    if (!e->c || !e->p || !e->f) { hwv_enc_close(e); return NULL; }
    AVCodecContext *c = e->c;
    c->width = w; c->height = h;
    c->pix_fmt = AV_PIX_FMT_RGB0;
    c->time_base = (AVRational){ 1, fps };
    c->framerate = (AVRational){ fps, 1 };
    c->bit_rate = c->rc_max_rate = (int64_t)kbps * 1000;
    c->rc_buffer_size = (int)((int64_t)kbps * 1000 * 4 / fps);   // four frames' worth: a keyframe is sharp enough, and soon there
    c->gop_size = gop;
    c->max_b_frames = 0;
    c->slices = 4;                                                // for the decoder's threads
    c->flags |= AV_CODEC_FLAG_GLOBAL_HEADER;
    av_opt_set(c->priv_data, "preset", "p4", 0);
    av_opt_set(c->priv_data, "tune", "ull", 0);
    av_opt_set(c->priv_data, "profile", "high", 0);
    av_opt_set(c->priv_data, "rc", "cbr", 0);
    av_opt_set_int(c->priv_data, "zerolatency", 1, 0);
    av_opt_set_int(c->priv_data, "delay", 0, 0);
    av_opt_set_int(c->priv_data, "spatial-aq", 1, 0);
    av_opt_set_int(c->priv_data, "forced-idr", 1, 0);
    if (avcodec_open2(c, codec, NULL) < 0) { hwv_enc_close(e); return NULL; }
    e->f->format = c->pix_fmt; e->f->width = w; e->f->height = h;
    if (av_frame_get_buffer(e->f, 0) < 0) { hwv_enc_close(e); return NULL; }
    return e;
#else
    (void)w; (void)h; (void)fps; (void)kbps; (void)gop;
    return NULL;
#endif
}

// SPS and PPS (Annex B); how many bytes, or < 0
API int hwv_enc_config(Enc *e, uint8_t *dst, int cap)
{
    int n = e->c->extradata_size;
    if (n > cap) return -1;
    memcpy(dst, e->c->extradata, n);
    return n;
}

// rgba: rows of `stride` bytes. How many bytes of packet (Annex B) went into dst, 0 for none, < 0 for an error; key[0]: a keyframe
API int hwv_enc_frame(Enc *e, const uint8_t *rgba, int stride, int force_key, uint8_t *dst, int cap, int *key)
{
    if (av_frame_make_writable(e->f) < 0) return -1;
    av_image_copy_plane(e->f->data[0], e->f->linesize[0], rgba, stride, e->c->width * 4, e->c->height);
    e->f->pts = e->n++;
    e->f->pict_type = force_key ? AV_PICTURE_TYPE_I : AV_PICTURE_TYPE_NONE;
    if (avcodec_send_frame(e->c, e->f) < 0) return -2;
    int n = 0;
    key[0] = 0;
    while (avcodec_receive_packet(e->c, e->p) >= 0)
    {
        if (n + e->p->size > cap) { av_packet_unref(e->p); return -3; }
        memcpy(dst + n, e->p->data, e->p->size);
        n += e->p->size;
        if (e->p->flags & AV_PKT_FLAG_KEY) key[0] = 1;
        av_packet_unref(e->p);
    }
    return n;
}
