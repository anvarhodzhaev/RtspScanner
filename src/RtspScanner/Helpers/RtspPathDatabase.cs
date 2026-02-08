namespace RtspScanner.Helpers;

public static class RtspPathDatabase
{
    public static readonly string[] CommonPaths =
    [
        "/",
        "/live",
        "/stream",
        "/stream1",
        "/stream2",
        "/cam",
        "/cam1",
        "/h264",
        "/h264/ch1/main/av_stream",
        "/h264/ch1/sub/av_stream",
        "/Streaming/Channels/101",
        "/Streaming/Channels/102",
        "/cam/realmonitor?channel=1&subtype=0",
        "/cam/realmonitor?channel=1&subtype=1",
        "/live/ch00_1",
        "/live/ch00_0",
        "/onvif1",
        "/onvif2",
        "/MediaInput/h264",
        "/video1",
        "/video.mp4",
        "/media/video1",
        "/0",
        "/1",
        "/ch0_0.h264",
        "/live.sdp",
        "/media.amp",
        "/mpeg4/media.amp",
    ];
}
