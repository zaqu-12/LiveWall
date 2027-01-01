using System;
using System.IO;

namespace LiveWall.Core.Importing
{
    /// <summary>
    /// Minimal EBML/WebM reader for container metadata that Windows Shell does not expose
    /// for every installed codec combination (for example VP9 WebM on Windows 10).
    /// It reads only the Info and Tracks elements and seeks past all media data.
    /// </summary>
    internal static class WebmMetadataReader
    {
        private const ulong ElementEbml = 0x1A45DFA3;
        private const ulong ElementSegment = 0x18538067;
        private const ulong ElementInfo = 0x1549A966;
        private const ulong ElementTracks = 0x1654AE6B;
        private const ulong ElementTimecodeScale = 0x2AD7B1;
        private const ulong ElementDuration = 0x4489;
        private const ulong ElementTrackEntry = 0xAE;
        private const ulong ElementTrackType = 0x83;
        private const ulong ElementDefaultDuration = 0x23E383;
        private const ulong ElementVideo = 0xE0;
        private const ulong ElementPixelWidth = 0xB0;
        private const ulong ElementPixelHeight = 0xBA;

        public static bool TryRead(
            string filePath,
            out int width,
            out int height,
            out double frameRate,
            out long durationMs)
        {
            width = 0;
            height = 0;
            frameRate = 0;
            durationMs = 0;
            try
            {
                using (var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read, 4096))
                {
                    long end = stream.Length;
                    while (stream.Position < end)
                    {
                        ulong id;
                        ulong size;
                        bool unknownSize;
                        long payload;
                        if (!TryReadElement(stream, out id, out size, out unknownSize, out payload)) return false;
                        long elementEnd = unknownSize ? end : ClampEnd(payload, size, end);
                        if (id == ElementSegment)
                        {
                            return ReadSegment(stream, payload, elementEnd, ref width, ref height, ref frameRate, ref durationMs);
                        }
                        if (!SeekTo(stream, elementEnd)) return false;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLog.Warn("WebM container metadata fallback failed for '" + filePath + "': " + ex.Message);
            }
            return false;
        }

        private static bool ReadSegment(
            Stream stream,
            long start,
            long end,
            ref int width,
            ref int height,
            ref double frameRate,
            ref long durationMs)
        {
            if (!SeekTo(stream, start)) return false;
            bool foundInfo = false;
            bool foundTracks = false;
            while (stream.Position < end)
            {
                ulong id;
                ulong size;
                bool unknownSize;
                long payload;
                if (!TryReadElement(stream, out id, out size, out unknownSize, out payload)) return false;
                long elementEnd = unknownSize ? end : ClampEnd(payload, size, end);
                if (id == ElementInfo)
                {
                    ReadInfo(stream, payload, elementEnd, ref durationMs);
                    foundInfo = true;
                }
                else if (id == ElementTracks)
                {
                    ReadTracks(stream, payload, elementEnd, ref width, ref height, ref frameRate);
                    foundTracks = true;
                }

                if (foundInfo && foundTracks) break;
                if (!SeekTo(stream, elementEnd)) return false;
            }
            return width > 0 && height > 0;
        }

        private static void ReadInfo(Stream stream, long start, long end, ref long durationMs)
        {
            if (!SeekTo(stream, start)) return;
            ulong timecodeScale = 1000000;
            double duration = 0;
            bool hasDuration = false;
            while (stream.Position < end)
            {
                ulong id;
                ulong size;
                bool unknownSize;
                long payload;
                if (!TryReadElement(stream, out id, out size, out unknownSize, out payload)) return;
                long elementEnd = unknownSize ? end : ClampEnd(payload, size, end);
                if (id == ElementTimecodeScale && !unknownSize && size <= 8)
                {
                    ulong value = ReadUnsignedPayload(stream, payload, (int)size);
                    if (value > 0) timecodeScale = value;
                }
                else if (id == ElementDuration && !unknownSize && (size == 4 || size == 8))
                {
                    duration = ReadFloatPayload(stream, payload, (int)size);
                    hasDuration = duration > 0;
                }
                if (!SeekTo(stream, elementEnd)) return;
            }
            if (hasDuration && timecodeScale > 0)
            {
                double milliseconds = duration * timecodeScale / 1000000.0;
                if (milliseconds > 0 && milliseconds < long.MaxValue) durationMs = (long)Math.Round(milliseconds);
            }
        }

        private static void ReadTracks(
            Stream stream,
            long start,
            long end,
            ref int width,
            ref int height,
            ref double frameRate)
        {
            if (!SeekTo(stream, start)) return;
            while (stream.Position < end)
            {
                ulong id;
                ulong size;
                bool unknownSize;
                long payload;
                if (!TryReadElement(stream, out id, out size, out unknownSize, out payload)) return;
                long elementEnd = unknownSize ? end : ClampEnd(payload, size, end);
                if (id == ElementTrackEntry)
                {
                    int trackWidth = 0;
                    int trackHeight = 0;
                    double trackFrameRate = 0;
                    ReadTrackEntry(stream, payload, elementEnd, ref trackWidth, ref trackHeight, ref trackFrameRate);
                    if (trackWidth > 0 && trackHeight > 0)
                    {
                        width = trackWidth;
                        height = trackHeight;
                        frameRate = trackFrameRate;
                        return;
                    }
                }
                if (!SeekTo(stream, elementEnd)) return;
            }
        }

        private static void ReadTrackEntry(
            Stream stream,
            long start,
            long end,
            ref int width,
            ref int height,
            ref double frameRate)
        {
            if (!SeekTo(stream, start)) return;
            ulong trackType = 0;
            ulong defaultDuration = 0;
            int candidateWidth = 0;
            int candidateHeight = 0;
            while (stream.Position < end)
            {
                ulong id;
                ulong size;
                bool unknownSize;
                long payload;
                if (!TryReadElement(stream, out id, out size, out unknownSize, out payload)) return;
                long elementEnd = unknownSize ? end : ClampEnd(payload, size, end);
                if (id == ElementTrackType && !unknownSize && size <= 8)
                {
                    trackType = ReadUnsignedPayload(stream, payload, (int)size);
                }
                else if (id == ElementDefaultDuration && !unknownSize && size <= 8)
                {
                    defaultDuration = ReadUnsignedPayload(stream, payload, (int)size);
                }
                else if (id == ElementVideo && !unknownSize)
                {
                    ReadVideoElement(stream, payload, elementEnd, ref candidateWidth, ref candidateHeight);
                }
                if (!SeekTo(stream, elementEnd)) return;
            }

            // TrackType 1 is video. Some simple WebM files omit TrackType; width/height are
            // still a strong indication of a video track.
            if ((trackType == 1 || trackType == 0) && candidateWidth > 0 && candidateHeight > 0)
            {
                width = candidateWidth;
                height = candidateHeight;
                if (defaultDuration > 0) frameRate = 1000000000.0 / defaultDuration;
            }
        }

        private static void ReadVideoElement(
            Stream stream,
            long start,
            long end,
            ref int width,
            ref int height)
        {
            if (!SeekTo(stream, start)) return;
            while (stream.Position < end)
            {
                ulong id;
                ulong size;
                bool unknownSize;
                long payload;
                if (!TryReadElement(stream, out id, out size, out unknownSize, out payload)) return;
                long elementEnd = unknownSize ? end : ClampEnd(payload, size, end);
                if ((id == ElementPixelWidth || id == ElementPixelHeight) && !unknownSize && size <= 8)
                {
                    int value = (int)Math.Min(int.MaxValue, ReadUnsignedPayload(stream, payload, (int)size));
                    if (id == ElementPixelWidth) width = value;
                    else height = value;
                }
                if (!SeekTo(stream, elementEnd)) return;
            }
        }

        private static bool TryReadElement(
            Stream stream,
            out ulong id,
            out ulong size,
            out bool unknownSize,
            out long payload)
        {
            id = 0;
            size = 0;
            unknownSize = false;
            payload = 0;
            int first = stream.ReadByte();
            if (first < 0) return false;
            int idLength = VintLength((byte)first);
            if (idLength < 1 || idLength > 4) return false;
            id = (ulong)first;
            for (int i = 1; i < idLength; i++)
            {
                int next = stream.ReadByte();
                if (next < 0) return false;
                id = (id << 8) | (uint)next;
            }

            int sizeFirst = stream.ReadByte();
            if (sizeFirst < 0) return false;
            int sizeLength = VintLength((byte)sizeFirst);
            if (sizeLength < 1 || sizeLength > 8) return false;
            int marker = 0x80 >> (sizeLength - 1);
            ulong value = (ulong)(sizeFirst & (marker - 1));
            for (int i = 1; i < sizeLength; i++)
            {
                int next = stream.ReadByte();
                if (next < 0) return false;
                value = (value << 8) | (uint)next;
            }
            int dataBits = 7 * sizeLength;
            ulong unknownMarker = (1UL << dataBits) - 1;
            unknownSize = value == unknownMarker;
            size = value;
            payload = stream.Position;
            return true;
        }

        private static int VintLength(byte first)
        {
            int mask = 0x80;
            for (int length = 1; length <= 8; length++)
            {
                if ((first & mask) != 0) return length;
                mask >>= 1;
            }
            return 0;
        }

        private static ulong ReadUnsignedPayload(Stream stream, long offset, int length)
        {
            if (!SeekTo(stream, offset)) return 0;
            ulong value = 0;
            for (int i = 0; i < length; i++)
            {
                int next = stream.ReadByte();
                if (next < 0) return value;
                value = (value << 8) | (uint)next;
            }
            return value;
        }

        private static double ReadFloatPayload(Stream stream, long offset, int length)
        {
            if (!SeekTo(stream, offset)) return 0;
            byte[] bytes = new byte[length];
            int read = 0;
            while (read < length)
            {
                int count = stream.Read(bytes, read, length - read);
                if (count <= 0) return 0;
                read += count;
            }
            if (length == 4)
            {
                Array.Reverse(bytes);
                return BitConverter.ToSingle(bytes, 0);
            }
            Array.Reverse(bytes);
            return BitConverter.ToDouble(bytes, 0);
        }

        private static long ClampEnd(long payload, ulong size, long end)
        {
            if (size > (ulong)Math.Max(0, end - payload)) return end;
            return payload + (long)size;
        }

        private static bool SeekTo(Stream stream, long position)
        {
            if (position < 0 || position > stream.Length) return false;
            stream.Seek(position, SeekOrigin.Begin);
            return true;
        }
    }
}
