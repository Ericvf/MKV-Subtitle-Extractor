using System;
using System.Buffers;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;

namespace Fex.Matroska
{
    public class Matroska
    {
        private void AnalyzeMatroskaBlock(FileStream stream, Subtitle subtitle, int trackNumber, long clusterTimeCode)
        {
            long matroskaVariableSizeUnsignedInt = 0L;
            byte b = (byte)stream.ReadByte();
            if (b == 0xa1)
            {
                b = (byte)stream.ReadByte();
                int matroskaVariableIntLength = GetMatroskaVariableIntLength(b);
                long matroskaDataSize = GetMatroskaDataSize(stream, matroskaVariableIntLength, b);
                long offset = stream.Position + matroskaDataSize;
                b = (byte)stream.ReadByte();
                int num6 = GetMatroskaVariableIntLength(b);
                long num7 = GetMatroskaDataSize(stream, num6, b);
                short num8 = GetInt16(stream);
                byte num9 = (byte)stream.ReadByte();
                byte num10 = 0;
                switch ((num9 & 6))
                {
                    case 2:
                        num10 = (byte)stream.ReadByte();
                        num10 = (byte)(num10 + 1);
                        break;
                    case 4:
                        num10 = (byte)stream.ReadByte();
                        num10 = (byte)(num10 + 1);
                        stream.Seek(num10, SeekOrigin.Current);
                        break;
                    case 6:
                        num10 = (byte)stream.ReadByte();
                        num10 = (byte)(num10 + 1);
                        break;
                }

                bool isRequestedTrack = num7 == trackNumber;
                string text = string.Empty;
                if (isRequestedTrack && stream.Position < offset)
                {
                    text = GetMatroskaString(stream, offset - stream.Position);
                }
                stream.Seek(offset, SeekOrigin.Begin);
                b = (byte)stream.ReadByte();
                if (b == 0x9b)
                {
                    b = (byte)stream.ReadByte();
                    matroskaVariableIntLength = GetMatroskaVariableIntLength(b);
                    matroskaDataSize = GetMatroskaDataSize(stream, matroskaVariableIntLength, b);
                    matroskaVariableSizeUnsignedInt = GetMatroskaVariableSizeUnsignedInt(stream, matroskaDataSize);
                }
                if (isRequestedTrack)
                {
                    subtitle.Paragraphs.Add(new Paragraph(text, (double)(num8 + clusterTimeCode), (double)((num8 + clusterTimeCode) + matroskaVariableSizeUnsignedInt)));
                }
            }
        }

        private void AnalyzeMatroskaCluster(FileStream stream, Subtitle subtitle, int trackNumber)
        {
            bool flag = false;
            long clusterTimeCode = 0L;
            while ((stream.Position < stream.Length) && !flag)
            {
                uint matroskaClusterId = GetMatroskaClusterId(stream);
                if (matroskaClusterId == 0)
                {
                    flag = true;
                }
                else
                {
                    long num5;
                    byte b = (byte)stream.ReadByte();
                    int matroskaVariableIntLength = GetMatroskaVariableIntLength(b);
                    long matroskaDataSize = GetMatroskaDataSize(stream, matroskaVariableIntLength, b);
                    switch (matroskaClusterId)
                    {
                        case 0xe7:
                            num5 = stream.Position + matroskaDataSize;
                            clusterTimeCode = GetMatroskaVariableSizeUnsignedInt(stream, matroskaDataSize);
                            stream.Seek(num5, SeekOrigin.Begin);
                            continue;
                        case 160:
                            num5 = stream.Position + matroskaDataSize;
                            AnalyzeMatroskaBlock(stream, subtitle, trackNumber, clusterTimeCode);
                            stream.Seek(num5, SeekOrigin.Begin);
                            continue;
                    }
                    stream.Seek(matroskaDataSize, SeekOrigin.Current);
                }
            }
        }

        private void AnalyzeMatroskaSegmentInformation(FileStream stream, long endPosition)
        {
            bool flag = false;
            long num6 = 0L;
            double num7 = 0.0;
            while ((stream.Position < stream.Length) && !flag)
            {
                uint matroskaSegmentId = GetMatroskaSegmentInfoId(stream);
                if (matroskaSegmentId == 0)
                {
                    flag = true;
                }
                else
                {
                    long num5;
                    byte b = (byte)stream.ReadByte();
                    int matroskaVariableIntLength = GetMatroskaVariableIntLength(b);
                    long matroskaDataSize = GetMatroskaDataSize(stream, matroskaVariableIntLength, b);
                    switch (matroskaSegmentId)
                    {
                        case 0x2ad7b1:
                            num5 = stream.Position + matroskaDataSize;
                            b = (byte)stream.ReadByte();
                            num6 = GetMatroskaDataSize(stream, matroskaDataSize, b);
                            stream.Seek(num5, SeekOrigin.Begin);
                            continue;
                        case 0x4489:
                            num5 = stream.Position + matroskaDataSize;
                            num7 = matroskaDataSize == 4L ? GetFloat32(stream) : GetFloat64(stream);
                            stream.Seek(num5, SeekOrigin.Begin);
                            continue;
                    }
                    stream.Seek(matroskaDataSize, SeekOrigin.Current);
                }
            }
            //if ((num6 > 0L) && (num7 > 0.0))
            //{
            //    this._durationInMilliseconds = (num7 / ((double)num6)) * 1000000.0;
            //}
            //else if (num7 > 0.0)
            //{
            //    this._durationInMilliseconds = num7;
            //}
        }

        private void AnalyzeMatroskaTrackEntry(FileStream stream, List<MatroskaSubtitleInfo> subtitleList)
        {
            bool flag = false;
            long num5 = 0L;
            bool flag2 = false;
            bool flag3 = false;
            long num7 = 0L;
            string matroskaString = string.Empty;
            string str2 = string.Empty;
            string str3 = string.Empty;
            string str4 = string.Empty;
            string str5 = string.Empty;
            string str6 = string.Empty;
            while ((stream.Position < stream.Length) && !flag)
            {
                uint matroskaTrackEntryId = GetMatroskaTrackEntryId(stream);
                if (matroskaTrackEntryId == 0)
                {
                    flag = true;
                }
                else
                {
                    long num6;
                    byte b = (byte)stream.ReadByte();
                    int matroskaVariableIntLength = GetMatroskaVariableIntLength(b);
                    long matroskaDataSize = GetMatroskaDataSize(stream, matroskaVariableIntLength, b);
                    switch (matroskaTrackEntryId)
                    {
                        case 0x23e383:
                            num6 = stream.Position + matroskaDataSize;
                            b = (byte)stream.ReadByte();
                            num5 = GetMatroskaDataSize(stream, matroskaDataSize, b);
                            stream.Seek(num6, SeekOrigin.Begin);
                            continue;
                        case 0xe0:
                            num6 = stream.Position + matroskaDataSize;
                            this.AnalyzeMatroskaTrackVideo(stream, num6);
                            stream.Seek(num6, SeekOrigin.Begin);
                            flag2 = true;
                            continue;
                        case 0xd7:
                            num6 = stream.Position + matroskaDataSize;
                            if (matroskaDataSize == 1L)
                            {
                                num7 = (byte)stream.ReadByte();
                            }
                            stream.Seek(num6, SeekOrigin.Begin);
                            continue;
                        case 0x536e:
                            num6 = stream.Position + matroskaDataSize;
                            matroskaString = GetMatroskaString(stream, matroskaDataSize);
                            stream.Seek(num6, SeekOrigin.Begin);
                            continue;
                        case 0x22b59c:
                            num6 = stream.Position + matroskaDataSize;
                            str2 = GetMatroskaString(stream, matroskaDataSize);
                            stream.Seek(num6, SeekOrigin.Begin);
                            continue;
                        case 0x22b59d:
                            num6 = stream.Position + matroskaDataSize;
                            str6 = GetMatroskaString(stream, matroskaDataSize);
                            stream.Seek(num6, SeekOrigin.Begin);
                            continue;
                        case 0x86:
                            num6 = stream.Position + matroskaDataSize;
                            str3 = GetMatroskaString(stream, matroskaDataSize);
                            stream.Seek(num6, SeekOrigin.Begin);
                            continue;
                        case 0x83:
                            num6 = stream.Position + matroskaDataSize;
                            if (matroskaDataSize == 1L && (byte)stream.ReadByte() == 0x11)
                            {
                                flag3 = true;
                            }
                            stream.Seek(num6, SeekOrigin.Begin);
                            continue;
                        case 0x63a2:
                            num6 = stream.Position + matroskaDataSize;
                            str4 = GetMatroskaString(stream, matroskaDataSize);
                            if (str4.Length > 20)
                            {
                                str5 = str4.Substring(0x10, 4);
                            }
                            stream.Seek(num6, SeekOrigin.Begin);
                            continue;
                    }
                    stream.Seek(matroskaDataSize, SeekOrigin.Current);
                }
            }
            if (flag2)
            {
                //if (num5 > 0L)
                //{
                //    this._frameRate = 1.0 / (((double)num5) / 1000000000.0);
                //}
                //this._videoCodecId = str3 + " " + str5.Trim();
            }
            else if (flag3)
            {
                MatroskaSubtitleInfo item = new MatroskaSubtitleInfo();
                item.Name = string.IsNullOrWhiteSpace(matroskaString)
                    ? (num7 > 0 ? string.Format("Subtitle {0}", num7) : "Subtitle")
                    : matroskaString.Trim();
                item.TrackNumber = (int)num7;
                item.CodecId = string.IsNullOrWhiteSpace(str3) ? "Unknown" : str3.Trim();
                item.Language = !string.IsNullOrWhiteSpace(str6)
                    ? str6.Trim()
                    : (!string.IsNullOrWhiteSpace(str2) ? str2.Trim() : "eng");
                item.CodecPrivate = str4;
                subtitleList.Add(item);
            }
        }

        private void AnalyzeMatroskaTracks(FileStream stream, List<MatroskaSubtitleInfo> subtitleList)
        {
            bool flag = false;
            while ((stream.Position < stream.Length) && !flag)
            {
                uint matroskaTracksId = GetMatroskaTracksId(stream);
                if (matroskaTracksId == 0)
                {
                    flag = true;
                }
                else
                {
                    byte b = (byte)stream.ReadByte();
                    int matroskaVariableIntLength = GetMatroskaVariableIntLength(b);
                    long matroskaDataSize = GetMatroskaDataSize(stream, matroskaVariableIntLength, b);
                    if (matroskaTracksId == 0xae)
                    {
                        long offset = stream.Position + matroskaDataSize;
                        this.AnalyzeMatroskaTrackEntry(stream, subtitleList);
                        stream.Seek(offset, SeekOrigin.Begin);
                        continue;
                    }
                    stream.Seek(matroskaDataSize, SeekOrigin.Current);
                }
            }
        }

        private void AnalyzeMatroskaTrackVideo(FileStream stream, long endPosition)
        {
            bool flag = false;
            while ((stream.Position < stream.Length) && !flag)
            {
                uint matroskaTrackVideoId = GetMatroskaTrackVideoId(stream);
                if (matroskaTrackVideoId == 0)
                {
                    flag = true;
                }
                else
                {
                    long num5;
                    byte b = (byte)stream.ReadByte();
                    int matroskaVariableIntLength = GetMatroskaVariableIntLength(b);
                    long matroskaDataSize = GetMatroskaDataSize(stream, matroskaVariableIntLength, b);
                    switch (matroskaTrackVideoId)
                    {
                        case 0xb0:
                            num5 = stream.Position + matroskaDataSize;
                            b = (byte)stream.ReadByte();
                            matroskaDataSize = GetMatroskaDataSize(stream, matroskaDataSize, b);
                            //this._pixelWidth = (int)matroskaDataSize;
                            stream.Seek(num5, SeekOrigin.Begin);
                            continue;
                        case 0xba:
                            num5 = stream.Position + matroskaDataSize;
                            b = (byte)stream.ReadByte();
                            matroskaDataSize = GetMatroskaDataSize(stream, matroskaDataSize, b);
                            //this._pixelHeight = (int)matroskaDataSize;
                            stream.Seek(num5, SeekOrigin.Begin);
                            continue;
                    }
                    stream.Seek(matroskaDataSize, SeekOrigin.Current);
                }
            }
        }

        private static double GetFloat32(FileStream stream)
        {
            Span<byte> value = stackalloc byte[sizeof(uint)];
            stream.ReadExactly(value);
            return BitConverter.Int32BitsToSingle(BinaryPrimitives.ReadInt32BigEndian(value));
        }

        private static double GetFloat64(FileStream stream)
        {
            Span<byte> value = stackalloc byte[sizeof(ulong)];
            stream.ReadExactly(value);
            return BitConverter.Int64BitsToDouble(BinaryPrimitives.ReadInt64BigEndian(value));
        }

        private static short GetInt16(FileStream stream)
        {
            Span<byte> value = stackalloc byte[sizeof(short)];
            stream.ReadExactly(value);
            return BinaryPrimitives.ReadInt16BigEndian(value);
        }

        private static uint GetUInt32(FileStream stream, byte firstByte)
        {
            Span<byte> value = stackalloc byte[sizeof(uint)];
            value[0] = firstByte;
            stream.ReadExactly(value.Slice(1));
            return BinaryPrimitives.ReadUInt32BigEndian(value);
        }

        private static uint GetMatroskaClusterId(FileStream stream)
        {
            int firstByte = stream.ReadByte();
            if (firstByte < 0) return 0;

            uint id = (uint)firstByte;

            if (id is 0xE7 or 0xA7 or 0xAB or 0xA0 or 0xA1 or 0xA2 or 0xA6 or 0xEE or
                      0xA5 or 0x9B or 0xFA or 0xFB or 0xFD or 0xA4 or 0x8E or 0xCC or
                      0xCD or 0xCB or 0xCE or 0xCF or 0xA3)
            {
                return id;
            }

            int secondByte = stream.ReadByte();
            if (secondByte < 0) return 0;

            id = (id << 8) | (uint)secondByte;

            return id is 0x5854 or 0x58D7 or 0x75A1 ? id : 0;
        }

        private static long GetMatroskaDataSize(FileStream stream, long sizeOfSize, byte firstByte)
        {
            if (sizeOfSize < 1L || sizeOfSize > 8L)
            {
                return 0L;
            }

            int width = (int)sizeOfSize;
            Span<byte> value = stackalloc byte[sizeof(ulong)];
            value.Clear();
            value[sizeof(ulong) - width] = (byte)(firstByte & (0xff >> width));
            if (width > 1)
            {
                stream.ReadExactly(value.Slice(sizeof(ulong) - width + 1, width - 1));
            }

            return (long)BinaryPrimitives.ReadUInt64BigEndian(value);
        }

        private static uint GetMatroskaId(FileStream stream)
        {
            int firstByte = stream.ReadByte();
            if (firstByte < 0) return 0;

            if (firstByte is 0xEC or 0xBF)
            {
                return (uint)firstByte;
            }

            uint id = GetUInt32(stream, (byte)firstByte);

            return id is 0x1A45DFA3 // EBML
                      or 0x18538067 // Segment
                      or 0x114D9B74 // SeekHead
                      or 0x1549A966 // Info
                      or 0x1654AE6B // Tracks
                      or 0x1F43B675 // Cluster
                      or 0x1C53BB6B // Cues
                      or 0x1941A469 // Attachments
                      or 0x1043A770 // Chapters
                      or 0x1254C367 // Tags
                ? id
                : 0;
        }

        private static uint GetMatroskaSegmentInfoId(FileStream stream)
        {
            int firstByte = stream.ReadByte();
            if (firstByte < 0) return 0;

            if (firstByte is 0xEC or 0xBF)
            {
                return (uint)firstByte;
            }

            int secondByte = stream.ReadByte();
            if (secondByte < 0) return 0;

            uint id = ((uint)firstByte << 8) | (uint)secondByte;

            if (id is 0x73A4 // SegmentUUID
                   or 0x7384 // SegmentFilename
                   or 0x4444 // SegmentFamily
                   or 0x6924 // ChapterTranslate
                   or 0x69FC // ChapterTranslateEditionUID
                   or 0x69BF // ChapterTranslateCodec
                   or 0x69A5 // ChapterTranslateID
                   or 0x4489 // Duration
                   or 0x4461 // DateUTC
                   or 0x7BA9 // Title
                   or 0x4D80 // MuxingApp
                   or 0x5741) // WritingApp
            {
                return id;
            }

            int thirdByte = stream.ReadByte();
            if (thirdByte < 0) return 0;

            id = (id << 8) | (uint)thirdByte;

            return id is 0x3CB923 // PrevUUID
                      or 0x3C83AB // PrevFilename
                      or 0x3EB923 // NextUUID
                      or 0x3E83BB // NextFilename
                      or 0x2AD7B1 // TimestampScale
                ? id
                : 0;
        }

        private static string GetMatroskaString(FileStream stream, long size)
        {
            if (size <= 0L || size > int.MaxValue)
            {
                return string.Empty;
            }

            int length = (int)size;
            if (length <= 256)
            {
                Span<byte> buffer = stackalloc byte[length];
                Span<byte> remaining = buffer;
                ReadMatroskaBytes(stream, ref remaining);
                return Encoding.UTF8.GetString(buffer.Slice(0, length - remaining.Length));
            }

            byte[] rentedBuffer = ArrayPool<byte>.Shared.Rent(length);
            try
            {
                Span<byte> buffer = rentedBuffer.AsSpan(0, length);
                Span<byte> remaining = buffer;
                ReadMatroskaBytes(stream, ref remaining);
                return Encoding.UTF8.GetString(buffer.Slice(0, length - remaining.Length));
            }
            finally
            {
                ArrayPool<byte>.Shared.Return(rentedBuffer);
            }
        }

        private static uint GetMatroskaTrackEntryId(FileStream stream)
        {
            int firstByte = stream.ReadByte();
            if (firstByte < 0) return 0;

            uint id = (uint)firstByte;

            if (id is 0xEC // Void
                   or 0xBF // CRC-32
                   or 0xD7 // TrackNumber
                   or 0x83 // TrackType
                   or 0xB9 // FlagEnabled
                   or 0x88 // FlagDefault
                   or 0x9C // FlagLacing
                   or 0x4F // TrackTimecodeScale
                   or 0xAA // CodecDecodeAll (was 170)
                   or 0xE0 // Video
                   or 0xE1 // Audio
                   or 0x86) // CodecID
            {
                return id;
            }

            int secondByte = stream.ReadByte();
            if (secondByte < 0) return 0;

            id = (id << 8) | (uint)secondByte;

            if (id is 0x73C5 // TrackUID
                   or 0x55AA // FlagForced
                   or 0x6DE7 // MinCache
                   or 0x6DF8 // MaxCache
                   or 0x55EE // MaxBlockAdditionID
                   or 0x63A2 // CodecPrivate
                   or 0x7446 // AttachmentLink
                   or 0x6D80 // ContentEncodings
                   or 0x537F // TrackOffset
                   or 0x6FAB // TrackOverlay
                   or 0x536E // Name
                   or 0x6624 // TrackTranslate
                   or 0x66FC // TrackTranslateEditionUID
                   or 0x66BF // TrackTranslateCodec
                   or 0x66A5) // TrackTranslateTrackID
            {
                return id;
            }

            int thirdByte = stream.ReadByte();
            if (thirdByte < 0) return 0;

            id = (id << 8) | (uint)thirdByte;

            return id is 0x23E383 // DefaultDuration
                      or 0x22B59C // Language
                      or 0x22B59D // LanguageBCP47
                      or 0x258688 // CodecName
                      or 0x23314F // TrackTimestampScale
                ? id
                : 0;
        }

        private static uint GetMatroskaTracksId(FileStream stream) => stream.ReadByte() switch
        {
            0xAE => 0xAE, // TrackEntry
            0xEC => 0xEC, // Void
            0xBF => 0xBF, // CRC-32
            _ => 0
        };

        private static uint GetMatroskaTrackVideoId(FileStream stream)
        {
            int firstByte = stream.ReadByte();
            if (firstByte < 0) return 0;

            uint id = (uint)firstByte;

            if (id is 0xEC // Void
                   or 0xBF // CRC-32
                   or 0xB0 // PixelWidth
                   or 0xBA // PixelHeight
                   or 0x9A) // FlagInterlaced
            {
                return id;
            }

            int secondByte = stream.ReadByte();
            if (secondByte < 0) return 0;

            id = (id << 8) | (uint)secondByte;

            if (id is 0x54B0 // DisplayWidth
                   or 0x54BA // DisplayHeight
                   or 0x54AA // PixelCropBottom
                   or 0x54BB // PixelCropTop
                   or 0x54CC // PixelCropLeft
                   or 0x54DD // PixelCropRight
                   or 0x54B2 // DisplayUnit
                   or 0x54B3) // AspectRatioType
            {
                return id;
            }

            int thirdByte = stream.ReadByte();
            if (thirdByte < 0) return 0;

            id = (id << 8) | (uint)thirdByte;

            return id == 0x2EB524 // UncompressedFourCC
                ? id
                : 0;
        }

        private long GetMatroskaVariableSizeUnsignedInt(FileStream stream, long sizeOfSize)
        {
            if (sizeOfSize < 1L || sizeOfSize > sizeof(ulong))
            {
                throw new ArgumentOutOfRangeException(nameof(sizeOfSize));
            }

            Span<byte> value = stackalloc byte[sizeof(ulong)];
            value.Clear();
            stream.ReadExactly(value.Slice(value.Length - (int)sizeOfSize));
            return (long)BinaryPrimitives.ReadUInt64BigEndian(value);
        }

        private static int ReadMatroskaBytes(FileStream stream, ref Span<byte> destination)
        {
            int bytesToRead = destination.Length;
            while (!destination.IsEmpty)
            {
                int bytesRead = stream.Read(destination);
                if (bytesRead == 0)
                {
                    break;
                }

                destination = destination.Slice(bytesRead);
            }

            return bytesToRead - destination.Length;
        }

        private static int GetMatroskaVariableIntLength(byte b)
        {
            byte num = 0;
            int num2 = 0xff;
            num2 |= b;
            if (num2 == 0xff)
            {
                num = 1;
            }
            num2 = 0x7f;
            num2 |= b;
            if (num2 == 0x7f)
            {
                num = 2;
            }
            num2 = 0x3f;
            num2 |= b;
            if (num2 == 0x3f)
            {
                num = 3;
            }
            num2 = 0x1f;
            num2 |= b;
            if (num2 == 0x1f)
            {
                num = 4;
            }
            num2 = 15;
            num2 |= b;
            if (num2 == 15)
            {
                num = 5;
            }
            num2 = 7;
            num2 |= b;
            if (num2 == 7)
            {
                num = 6;
            }
            num2 = 3;
            num2 |= b;
            if (num2 == 3)
            {
                num = 7;
            }
            num2 = 1;
            num2 |= b;
            if (num2 == 1)
            {
                num = 8;
            }
            return num;
        }

        public Subtitle GetMatroskaSubtitle(string fileName, int trackNumber, out bool isValid)
        {
            var subtitle = new Subtitle();
            using (var stream = new FileStream(fileName, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                if (GetMatroskaId(stream) != 0x1a45dfa3)
                {
                    isValid = false;
                }
                else
                {
                    isValid = true;
                    byte b = (byte)stream.ReadByte();
                    int matroskaVariableIntLength = GetMatroskaVariableIntLength(b);
                    long matroskaDataSize = GetMatroskaDataSize(stream, matroskaVariableIntLength, b);
                    stream.Seek(matroskaDataSize, SeekOrigin.Current);
                    bool flag = false;
                    for (bool flag2 = false; !flag2 && !flag; flag2 = stream.Position >= stream.Length)
                    {
                        uint matroskaId = GetMatroskaId(stream);
                        if (matroskaId == 0)
                        {
                            flag = true;
                        }
                        else
                        {
                            long num5;
                            b = (byte)stream.ReadByte();
                            matroskaVariableIntLength = GetMatroskaVariableIntLength(b);
                            matroskaDataSize = GetMatroskaDataSize(stream, matroskaVariableIntLength, b);
                            switch (matroskaId)
                            {
                                case 0x1549a966:
                                    num5 = stream.Position + matroskaDataSize;
                                    this.AnalyzeMatroskaSegmentInformation(stream, num5);
                                    stream.Seek(num5, SeekOrigin.Begin);
                                    break;
                                case 0x1654ae6b:
                                    num5 = stream.Position + matroskaDataSize;
                                    //    this.AnalyzeMatroskaTracks(stream, subtitleTracks);
                                    stream.Seek(num5, SeekOrigin.Begin);
                                    break;
                                case 0x1f43b675:
                                    num5 = stream.Position + matroskaDataSize;
                                    this.AnalyzeMatroskaCluster(stream, subtitle, trackNumber);
                                    stream.Seek(num5, SeekOrigin.Begin);
                                    break;
                                default:
                                    if (matroskaId != 0x18538067)
                                    {
                                        stream.Seek(matroskaDataSize, SeekOrigin.Current);
                                    }
                                    break;
                            }
                        }
                    }
                }
            }
            return subtitle;
        }

        public IEnumerable<MatroskaSubtitleInfo> GetMatroskaSubtitleTracks(string fileName)
        {
            var subtitleTracks = new List<MatroskaSubtitleInfo>();
            using (var stream = new FileStream(fileName, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                if (GetMatroskaId(stream) == 0x1a45dfa3)
                {
                    byte b = (byte)stream.ReadByte();
                    int matroskaVariableIntLength = GetMatroskaVariableIntLength(b);
                    long matroskaDataSize = GetMatroskaDataSize(stream, matroskaVariableIntLength, b);
                    stream.Seek(matroskaDataSize, SeekOrigin.Current);
                    bool flag = false;
                    for (bool flag2 = false; !flag2 && !flag; flag2 = stream.Position >= stream.Length)
                    {
                        uint matroskaId = GetMatroskaId(stream);
                        if (matroskaId == 0)
                        {
                            flag = true;
                        }
                        else
                        {
                            long num5;
                            b = (byte)stream.ReadByte();
                            matroskaVariableIntLength = GetMatroskaVariableIntLength(b);
                            matroskaDataSize = GetMatroskaDataSize(stream, matroskaVariableIntLength, b);
                            switch (matroskaId)
                            {
                                case 0x1549a966:
                                    num5 = stream.Position + matroskaDataSize;
                                    this.AnalyzeMatroskaSegmentInformation(stream, num5);
                                    stream.Seek(num5, SeekOrigin.Begin);
                                    break;
                                case 0x1654ae6b:
                                    num5 = stream.Position + matroskaDataSize;
                                    this.AnalyzeMatroskaTracks(stream, subtitleTracks);
                                    stream.Seek(num5, SeekOrigin.Begin);
                                    flag = true;
                                    break;
                                default:
                                    if (matroskaId != 0x18538067)
                                    {
                                        stream.Seek(matroskaDataSize, SeekOrigin.Current);
                                    }
                                    break;
                            }
                        }
                    }
                }
            }
            return subtitleTracks.ToArray();
        }
    }
}
