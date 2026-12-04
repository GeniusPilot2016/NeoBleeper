// NeoBlee// NeoBleeper - AI-enabled tune creation software using the system speaker (aka PC Speaker) on the motherboard
// Copyright (C) 2023 GeniusPilot2016
//
// This program is free software: you can redistribute it and/or modify
// it under the terms of the GNU General Public License as published by
// the Free Software Foundation, either version 3 of the License, or
// (at your option) any later version.
//
// This program is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the
// GNU General Public License for more details.
//
// You should have received a copy of the GNU General Public License
// along with this program. If not, see <https://www.gnu.org/licenses/>.

namespace NeoBleeper
{
    public class MIDIFileValidator
    {
        private const long MaximumMidiFileSizeBytes = 256 * 1024 * 1024;
        private const int MaximumTrackCount = 1024;
        private const long MaximumTrackLengthBytes = 64 * 1024 * 1024;

        public static bool IsMidiFileSizeAllowed(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
                return false;

            try
            {
                return new FileInfo(filePath).Length <= MaximumMidiFileSizeBytes;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Determines whether the specified file is a valid Standard MIDI file (SMF) based on its structure and
        /// content.
        /// </summary>
        /// <remarks>This method checks the file's header and track structure to ensure it conforms to the
        /// MIDI file format. It can be used to distinguish genuine MIDI files from files with a .mid extension that are
        /// actually other file types or are corrupted. The method does not throw exceptions for invalid or unreadable
        /// files; instead, it returns false in such cases.</remarks>
        /// <param name="filePath">The full path to the file to validate as a MIDI file. The file must exist and be accessible for reading.</param>
        /// <returns>true if the file at the specified path is a valid MIDI file; otherwise, false.</returns>
        public static bool IsMidiFile(string filePath) // Validates if the file at filePath is a valid MIDI file 
        // For example, if a file such as a .mid file is actually foreign file such as an image, text, executable, etc., or the .mid file is corrupted or malformed, this function will return false.
        {
            try
            {
                if (!IsMidiFileSizeAllowed(filePath))
                    return false;

                using (FileStream fs = new FileStream(filePath, FileMode.Open, FileAccess.Read))
                using (BinaryReader br = new BinaryReader(fs))
                {
                    // Step 1: Check for "MThd" header
                    byte[] header = br.ReadBytes(4);
                    if (header.Length < 4 || header[0] != 'M' || header[1] != 'T' || header[2] != 'h' || header[3] != 'd')
                        return false;

                    // Step 2: Header length (should be 6 bytes)
                    int headerLength = BitConverter.ToInt32(br.ReadBytes(4).Reverse().ToArray(), 0);
                    if (headerLength != 6)
                        return false;

                    // Step 3: Format type (0, 1, or 2)
                    ushort formatType = BitConverter.ToUInt16(br.ReadBytes(2).Reverse().ToArray(), 0);
                    if (formatType > 2)
                        return false;

                    // Step 4: Number of tracks (should be at least 1)
                    ushort trackCount = BitConverter.ToUInt16(br.ReadBytes(2).Reverse().ToArray(), 0);
                    if (trackCount < 1 || trackCount > MaximumTrackCount || (formatType == 0 && trackCount != 1))
                        return false;

                    // Step 5: Ticks per quarter note (should be positive)
                    ushort ticksPerQuarter = BitConverter.ToUInt16(br.ReadBytes(2).Reverse().ToArray(), 0);
                    if (ticksPerQuarter == 0)
                        return false;

                    // Step 6: Validate each track
                    for (int i = 0; i < trackCount; i++)
                    {
                        // Check for "MTrk" track header
                        byte[] trackHeader = br.ReadBytes(4);
                        if (trackHeader.Length < 4 || trackHeader[0] != 'M' || trackHeader[1] != 'T' || trackHeader[2] != 'r' || trackHeader[3] != 'k')
                            return false;

                        // Track length
                        int trackLength = BitConverter.ToInt32(br.ReadBytes(4).Reverse().ToArray(), 0);
                        if (trackLength <= 0 || trackLength > MaximumTrackLengthBytes)
                            return false;

                        // Validate track data
                        long trackStartPosition = br.BaseStream.Position;
                        long trackEndPosition = trackStartPosition + trackLength;
                        if (trackEndPosition > br.BaseStream.Length)
                            return false;
                        if (trackEndPosition - trackStartPosition != trackLength)
                            return false;

                        byte lastCommand = 0;
                        byte lastChannel = 0;
                        bool endOfTrackFound = false;

                        while (br.BaseStream.Position < trackEndPosition)
                        {
                            // Read delta time (variable-length quantity)
                            if (!ReadVariableLengthQuantity(br, out _, trackEndPosition) ||
                                br.BaseStream.Position >= trackEndPosition)
                                return false;

                            // Read event type
                            byte eventType = br.ReadByte();
                            if ((eventType & 0xF0) == 0xF0) // Meta or system event
                            {
                                if (eventType == 0xFF) // Meta event
                                {
                                    if (br.BaseStream.Position >= trackEndPosition)
                                        return false;
                                    byte metaType = br.ReadByte();
                                    if (!ReadVariableLengthQuantity(br, out int metaLength, trackEndPosition))
                                        return false;
                                    if (metaLength < 0 || br.BaseStream.Position + metaLength > trackEndPosition)
                                        return false;

                                    br.BaseStream.Seek(metaLength, SeekOrigin.Current); // Skip meta event data
                                    if (metaType == 0x2F)
                                    {
                                        if (metaLength != 0 || br.BaseStream.Position != trackEndPosition)
                                            return false;
                                        endOfTrackFound = true;
                                    }
                                }
                                else if (eventType == 0xF0 || eventType == 0xF7) // SysEx event
                                {
                                    if (!ReadVariableLengthQuantity(br, out int sysExLength, trackEndPosition))
                                        return false;
                                    if (sysExLength < 0 || br.BaseStream.Position + sysExLength > trackEndPosition)
                                        return false;

                                    br.BaseStream.Seek(sysExLength, SeekOrigin.Current); // Skip SysEx data
                                }
                                else
                                {
                                    return false; // Unknown system event
                                }
                            }
                            else // MIDI event or running status
                            {
                                byte command;
                                int channel;

                                if ((eventType & 0x80) == 0) // Running status
                                {
                                    // Use the previous command and the current byte as the data
                                    if (lastCommand == 0)
                                    {
                                        return false; // No previous command to use
                                    }
                                    command = lastCommand;
                                    channel = lastChannel;

                                    //Rewind one byte, so the switch statement can consume the eventType
                                    br.BaseStream.Seek(-1, SeekOrigin.Current);
                                }
                                else // New MIDI event
                                {
                                    command = (byte)(eventType & 0xF0);
                                    channel = eventType & 0x0F;

                                    // Remember the last command and channel
                                    lastCommand = command;
                                    lastChannel = (byte)channel;
                                }

                                // Validate MIDI event data
                                switch (command)
                                {
                                    case 0x80: // Note Off
                                    case 0x90: // Note On
                                    case 0xA0: // Polyphonic Key Pressure
                                        if (!ReadChannelDataByte(br, trackEndPosition) ||
                                            !ReadChannelDataByte(br, trackEndPosition))
                                            return false;
                                        break;
                                    case 0xB0: // Control Change
                                        if (!ReadChannelDataByte(br, trackEndPosition) ||
                                            !ReadChannelDataByte(br, trackEndPosition))
                                            return false;
                                        break;
                                    case 0xE0: // Pitch Bend
                                        if (!ReadChannelDataByte(br, trackEndPosition) ||
                                            !ReadChannelDataByte(br, trackEndPosition))
                                            return false;
                                        break;
                                    case 0xC0: // Program Change
                                    case 0xD0: // Channel Pressure
                                        if (!ReadChannelDataByte(br, trackEndPosition))
                                            return false;
                                        break;
                                    default:
                                        return false; // Unknown MIDI event
                                }
                            }
                        }

                        // Ensure track ends at the correct position
                        if (br.BaseStream.Position != trackEndPosition)
                            return false;

                        if (!endOfTrackFound || br.BaseStream.Position != trackEndPosition)
                            return false;
                    }

                    // All checks passed
                    return true;
                }
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Reads a variable-length quantity (VLQ) from the specified binary stream.
        /// </summary>
        /// <remarks>A variable-length quantity is encoded using one to four bytes, where each byte uses
        /// the lower 7 bits for data and the highest bit as a continuation flag. This method reads up to four bytes to
        /// decode the value. If the VLQ is malformed or exceeds four bytes, the method returns false.</remarks>
        /// <param name="br">The binary reader from which to read the variable-length quantity. Must not be null and must be positioned
        /// at the start of the VLQ.</param>
        /// <param name="value">When this method returns, contains the integer value of the variable-length quantity read from the stream,
        /// if successful; otherwise, the value is undefined.</param>
        /// <returns>true if a valid variable-length quantity was read; otherwise, false if the data is not a valid VLQ (for
        /// example, if it exceeds the maximum supported length).</returns>
        private static bool ReadChannelDataByte(BinaryReader br, long trackEndPosition)
        {
            if (br.BaseStream.Position >= trackEndPosition)
                return false;

            return br.ReadByte() < 0x80;
        }

        private static bool ReadVariableLengthQuantity(BinaryReader br, out int value, long endPosition)
        {
            value = 0;
            for (int i = 0; i < 4; i++) // Max 4 bytes for VLQ
            {
                if (br.BaseStream.Position >= endPosition)
                    return false;

                byte b = br.ReadByte();
                value = (value << 7) | (b & 0x7F);
                if ((b & 0x80) == 0) // Last byte of VLQ
                    return true;
            }
            return false; // VLQ too long
        }
    }
}