// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Numerics;
using System.Text;

namespace SHVLCHCK.Soundtrack.Audio;

/// <summary>The sound and tags of a decoded Ogg Vorbis file.</summary>
/// <param name="Channels">How many channels the file has.</param>
/// <param name="SampleRate">Frames per second.</param>
/// <param name="Samples">Interleaved samples, <see cref="Channels"/> per frame.</param>
/// <param name="Tags">The comment tags, such as <c>LOOPSTART</c>. Names are upper case; a repeated name keeps its last value.</param>
public sealed record DecodedAudio(int Channels, int SampleRate, float[] Samples, IReadOnlyDictionary<string, string> Tags)
{
    /// <summary>How many frames (a sample for each channel) the file holds.</summary>
    public int Frames => Channels == 0 ? 0 : Samples.Length / Channels;
}

/// <summary>
/// Reads Ogg Vorbis files, written from the Vorbis I specification (Xiph.Org) and the Ogg bitstream specification (RFC 3533).
/// It decodes a whole file at once. It handles one logical stream, floor type 1, residue types 0 to 2, channel coupling and
/// both block sizes, which covers the files this program writes and ordinary files from other encoders.
/// </summary>
public static class OggVorbisDecoder
{
    /// <summary>Decodes a file.</summary>
    /// <param name="path">The file to read.</param>
    /// <returns>Its sound and tags.</returns>
    /// <exception cref="InvalidDataException">The file is not Ogg Vorbis, or uses a feature that is not supported.</exception>
    public static DecodedAudio Decode(string path) => Decode(File.ReadAllBytes(path));

    /// <summary>Decodes the bytes of a file.</summary>
    /// <param name="data">The whole file.</param>
    /// <returns>Its sound and tags.</returns>
    /// <exception cref="InvalidDataException">The data is not Ogg Vorbis, or uses a feature that is not supported.</exception>
    public static DecodedAudio Decode(byte[] data)
    {
        ArgumentNullException.ThrowIfNull(data);
        try
        {
            return DecodeAll(data);
        }
        // A damaged file can make a size or an index nonsense in ways the checks below do not foresee. It is still
        // a damaged file, whatever the arithmetic says.
        catch (Exception e) when (e is OverflowException or IndexOutOfRangeException or ArgumentException
            or OutOfMemoryException or DivideByZeroException or InvalidCastException)
        {
            throw new InvalidDataException("The Ogg Vorbis file is damaged.", e);
        }
    }

    private static DecodedAudio DecodeAll(byte[] data)
    {
        var (packets, lastGranule) = OggPackets.Split(data);
        if (packets.Count < 3) throw new InvalidDataException("The file has no Vorbis headers.");

        var identification = ReadIdentification(packets[0]);
        var tags = ReadComments(packets[1]);
        var setup = Setup.Read(packets[2], identification.Channels);

        var decoder = new PacketDecoder(setup, identification.Channels, identification.Block0, identification.Block1);

        // The last page says how many frames the file really holds; the rest of the last block is padding. The
        // sound goes straight into one array of that size, so the file is never held twice. No packet can add more
        // than half a long block, which bounds the size when the page's number is missing or nonsense.
        var channels = identification.Channels;
        var bound = (long)(packets.Count - 3) * (identification.Block1 / 2);
        var capacity = lastGranule >= 0 ? Math.Min(lastGranule, bound) : bound;
        var samples = new float[capacity * channels];
        var at = 0L;
        for (var i = 3; i < packets.Count; i++)
        {
            var block = decoder.Decode(packets[i]);
            if (block is null) continue;
            var count = Math.Min(block.Length, samples.Length - at);
            if (count <= 0) break;
            Array.Copy(block, 0, samples, at, count);
            at += count;
        }
        if (at < samples.Length) Array.Resize(ref samples, (int)at);
        return new DecodedAudio(channels, identification.SampleRate, samples, tags);
    }

    private readonly record struct Identification(int Channels, int SampleRate, int Block0, int Block1);

    private static Identification ReadIdentification(byte[] packet)
    {
        var bits = new BitReader(packet);
        if (bits.Read(8) != 1 || !ReadMagic(bits)) throw new InvalidDataException("The file is not Ogg Vorbis.");
        if (bits.Read(32) != 0) throw new InvalidDataException("This Vorbis version is not supported.");
        var channels = (int)bits.Read(8);
        var rate = (int)bits.Read(32);
        bits.Read(32); bits.Read(32); bits.Read(32); // bitrates
        var block0 = 1 << (int)bits.Read(4);
        var block1 = 1 << (int)bits.Read(4);
        if (bits.Read(1) != 1) throw new InvalidDataException("The Vorbis identification header is damaged.");
        if (channels < 1 || rate < 1 || block0 < 64 || block1 > 8192 || block0 > block1)
            throw new InvalidDataException("The Vorbis identification header is damaged.");
        return new Identification(channels, rate, block0, block1);
    }

    private static bool ReadMagic(BitReader bits)
    {
        foreach (var c in "vorbis") if (bits.Read(8) != c) return false;
        return true;
    }

    private static Dictionary<string, string> ReadComments(byte[] packet)
    {
        var bits = new BitReader(packet);
        if (bits.Read(8) != 3 || !ReadMagic(bits)) throw new InvalidDataException("The Vorbis comment header is missing.");
        string Text(uint size)
        {
            // A text cannot be longer than what is left of the packet.
            if (size > (uint)(packet.Length - (bits.Position >> 3))) throw new InvalidDataException("The Vorbis comment header is damaged.");
            var length = (int)size;
            var bytes = new byte[length];
            for (var i = 0; i < length; i++) bytes[i] = (byte)bits.Read(8);
            return Encoding.UTF8.GetString(bytes);
        }
        Text(bits.Read(32)); // vendor
        var count = (int)bits.Read(32);
        var tags = new Dictionary<string, string>();
        for (var i = 0; i < count && !bits.Ended; i++)
        {
            var line = Text(bits.Read(32));
            var equals = line.IndexOf('=');
            if (equals > 0) tags[line[..equals].ToUpperInvariant()] = line[(equals + 1)..];
        }
        return tags;
    }

    // ---- Ogg pages ----------------------------------------------------------------------------------------------

    private static class OggPackets
    {
        public static (List<byte[]> Packets, long LastGranule) Split(byte[] data)
        {
            var packets = new List<byte[]>();
            var current = new MemoryStream();
            var last = -1L;
            var position = 0;
            while (position + 27 <= data.Length)
            {
                if (data[position] != 'O' || data[position + 1] != 'g' || data[position + 2] != 'g' || data[position + 3] != 'S')
                    throw new InvalidDataException("The file is not an Ogg file.");
                var granule = BitConverter.ToInt64(data, position + 6);
                var segments = data[position + 26];
                var body = position + 27 + segments;
                if (body > data.Length) break;
                var lacing = data.AsSpan(position + 27, segments);
                foreach (var length in lacing)
                {
                    if (body + length > data.Length) throw new InvalidDataException("The Ogg file is cut short.");
                    current.Write(data, body, length);
                    body += length;
                    if (length < 255)
                    {
                        packets.Add(current.ToArray());
                        current.SetLength(0);
                    }
                }
                if (granule >= 0) last = granule;
                position = body;
            }
            if (packets.Count == 0) throw new InvalidDataException("The file is not an Ogg file.");
            return (packets, last);
        }
    }

    // ---- Bits ---------------------------------------------------------------------------------------------------

    /// <summary>Reads bits least significant first, as Vorbis does. Past the end it returns zeros and sets <see cref="Ended"/>.</summary>
    private sealed class BitReader(byte[] data)
    {
        private int _bit;

        public bool Ended => _bit > data.Length * 8;

        public int Position => _bit;

        public uint Read(int count)
        {
            ulong value = 0;
            for (var done = 0; done < count;)
            {
                var index = _bit >> 3;
                var offset = _bit & 7;
                var take = Math.Min(8 - offset, count - done);
                var chunk = index < data.Length ? (uint)(data[index] >> offset) & ((1u << take) - 1) : 0;
                value |= (ulong)chunk << done;
                done += take;
                _bit += take;
            }
            return (uint)value;
        }
    }

    private static int ILog(int value)
    {
        var bits = 0;
        while (value > 0) { bits++; value >>= 1; }
        return bits;
    }

    // ---- Codebooks ----------------------------------------------------------------------------------------------

    private sealed class Codebook
    {
        public int Dimensions { get; }
        public int Entries { get; }

        // A tree: each node holds the index of its 0 child and its 1 child, or a leaf holding an entry number.
        private readonly List<int> _zero = [-1];
        private readonly List<int> _one = [-1];
        private readonly List<int> _leaf = [-1];
        private readonly float[]? _vectors;

        public Codebook(BitReader bits)
        {
            if (bits.Read(24) != 0x564342) throw new InvalidDataException("A Vorbis codebook is damaged.");
            Dimensions = (int)bits.Read(16);
            Entries = (int)bits.Read(24);
            if (Dimensions < 1) throw new InvalidDataException("A Vorbis codebook is damaged.");

            var lengths = new int[Entries];
            if (bits.Read(1) == 0)
            {
                var sparse = bits.Read(1) == 1;
                for (var i = 0; i < Entries; i++)
                    lengths[i] = !sparse || bits.Read(1) == 1 ? (int)bits.Read(5) + 1 : 0;
            }
            else
            {
                var length = (int)bits.Read(5) + 1;
                for (var entry = 0; entry < Entries;)
                {
                    var number = (int)bits.Read(ILog(Entries - entry));
                    if (entry + number > Entries || length > 32) throw new InvalidDataException("A Vorbis codebook is damaged.");
                    for (var i = 0; i < number; i++) lengths[entry++] = length;
                    length++;
                }
            }
            BuildTree(lengths);

            var lookup = (int)bits.Read(4);
            if (lookup == 0) return;
            if (lookup > 2) throw new InvalidDataException("A Vorbis codebook is damaged.");
            var minimum = Unpack(bits.Read(32));
            var delta = Unpack(bits.Read(32));
            var valueBits = (int)bits.Read(4) + 1;
            var sequence = bits.Read(1) == 1;
            if ((long)Entries * Dimensions > 1 << 24) throw new InvalidDataException("A Vorbis codebook is too large.");
            var values = lookup == 1 ? LookupValues(Entries, Dimensions) : Entries * Dimensions;
            var multiplicands = new int[values];
            for (var i = 0; i < values; i++) multiplicands[i] = (int)bits.Read(valueBits);

            _vectors = new float[Entries * Dimensions];
            for (var entry = 0; entry < Entries; entry++)
            {
                var last = 0f;
                var divisor = 1;
                for (var j = 0; j < Dimensions; j++)
                {
                    var offset = lookup == 1 ? entry / divisor % values : entry * Dimensions + j;
                    var value = multiplicands[offset] * delta + minimum + last;
                    _vectors[entry * Dimensions + j] = value;
                    if (sequence) last = value;
                    if (lookup == 1) divisor *= values;
                }
            }
        }

        public bool HasVectors => _vectors is not null;

        public int ReadEntry(BitReader bits)
        {
            var node = 0;
            while (_leaf[node] < 0)
            {
                node = bits.Read(1) == 0 ? _zero[node] : _one[node];
                if (node < 0 || bits.Ended) return -1;
            }
            return _leaf[node];
        }

        public ReadOnlySpan<float> Vector(int entry) => _vectors.AsSpan(entry * Dimensions, Dimensions);

        // The specification gives each used entry, in order, the first codeword of its length that no earlier
        // codeword is a prefix of, taking 0 before 1. That is the leftmost free place in the tree at that depth.
        private void BuildTree(int[] lengths)
        {
            for (var entry = 0; entry < lengths.Length; entry++)
            {
                if (lengths[entry] == 0) continue;
                if (!Place(0, 0, lengths[entry], entry))
                    throw new InvalidDataException("A Vorbis codebook is overspecified.");
            }
        }

        private bool Place(int node, int depth, int length, int entry)
        {
            if (_leaf[node] >= 0) return false;
            if (depth == length)
            {
                if (_zero[node] >= 0 || _one[node] >= 0) return false;
                _leaf[node] = entry;
                return true;
            }
            for (var side = 0; side < 2; side++)
            {
                var children = side == 0 ? _zero : _one;
                if (children[node] < 0)
                {
                    children[node] = _leaf.Count;
                    _zero.Add(-1); _one.Add(-1); _leaf.Add(-1);
                }
                if (Place(children[node], depth + 1, length, entry)) return true;
            }
            return false;
        }

        private static int LookupValues(int entries, int dimensions)
        {
            var values = (int)Math.Floor(Math.Pow(entries, 1.0 / dimensions));
            while (Power(values + 1, dimensions) <= entries) values++;
            while (values > 1 && Power(values, dimensions) > entries) values--;
            return values;
        }

        private static long Power(int value, int exponent)
        {
            var result = 1L;
            for (var i = 0; i < exponent; i++)
            {
                result *= value;
                if (result > int.MaxValue) return result;
            }
            return result;
        }

        private static float Unpack(uint packed)
        {
            double mantissa = packed & 0x1fffff;
            var exponent = (int)((packed & 0x7fe00000) >> 21);
            if ((packed & 0x80000000) != 0) mantissa = -mantissa;
            return (float)(mantissa * Math.Pow(2, exponent - 788));
        }
    }

    // ---- Setup --------------------------------------------------------------------------------------------------

    private sealed class Floor
    {
        public int[] PartitionClasses = [];
        public int[] ClassDimensions = [];
        public int[] ClassSubclassBits = [];
        public int[] ClassMasterBooks = [];
        public int[][] ClassSubclassBooks = [];
        public int Multiplier;
        public int[] X = [];
        public int[] Order = [];       // indexes of X sorted by X
        public int[] LowNeighbor = [];
        public int[] HighNeighbor = [];
    }

    private sealed class Residue
    {
        public int Type;
        public int Begin;
        public int End;
        public int PartitionSize;
        public int Classifications;
        public int ClassBook;
        public int[][] Books = [];     // [class][pass], -1 for none
    }

    private sealed class Mapping
    {
        public int[] CouplingMagnitude = [];
        public int[] CouplingAngle = [];
        public int[] Mux = [];
        public int[] SubmapFloor = [];
        public int[] SubmapResidue = [];
    }

    private sealed class Setup
    {
        public Codebook[] Books = [];
        public Floor[] Floors = [];
        public Residue[] Residues = [];
        public Mapping[] Mappings = [];
        public (bool Long, int Mapping)[] Modes = [];

        public static Setup Read(byte[] packet, int channels)
        {
            var bits = new BitReader(packet);
            if (bits.Read(8) != 5 || !ReadMagic(bits)) throw new InvalidDataException("The Vorbis setup header is missing.");
            var setup = new Setup { Books = new Codebook[(int)bits.Read(8) + 1] };
            for (var i = 0; i < setup.Books.Length; i++) setup.Books[i] = new Codebook(bits);

            for (var count = bits.Read(6) + 1; count > 0; count--)
                if (bits.Read(16) != 0) throw new InvalidDataException("Vorbis time domain transforms are not supported.");

            setup.Floors = new Floor[(int)bits.Read(6) + 1];
            for (var i = 0; i < setup.Floors.Length; i++) setup.Floors[i] = ReadFloor(bits, setup.Books.Length);

            setup.Residues = new Residue[(int)bits.Read(6) + 1];
            for (var i = 0; i < setup.Residues.Length; i++) setup.Residues[i] = ReadResidue(bits, setup.Books.Length);

            setup.Mappings = new Mapping[(int)bits.Read(6) + 1];
            for (var i = 0; i < setup.Mappings.Length; i++)
                setup.Mappings[i] = ReadMapping(bits, channels, setup.Floors.Length, setup.Residues.Length);

            setup.Modes = new (bool, int)[(int)bits.Read(6) + 1];
            for (var i = 0; i < setup.Modes.Length; i++)
            {
                var isLong = bits.Read(1) == 1;
                if (bits.Read(16) != 0 || bits.Read(16) != 0) throw new InvalidDataException("A Vorbis mode is not supported.");
                var mapping = (int)bits.Read(8);
                if (mapping >= setup.Mappings.Length) throw new InvalidDataException("A Vorbis mode is damaged.");
                setup.Modes[i] = (isLong, mapping);
            }
            if (bits.Read(1) != 1) throw new InvalidDataException("The Vorbis setup header is damaged.");
            return setup;
        }

        private static Floor ReadFloor(BitReader bits, int books)
        {
            if (bits.Read(16) != 1) throw new InvalidDataException("Only Vorbis floor type 1 is supported.");
            var floor = new Floor();
            floor.PartitionClasses = new int[(int)bits.Read(5)];
            var classes = 0;
            for (var i = 0; i < floor.PartitionClasses.Length; i++)
            {
                floor.PartitionClasses[i] = (int)bits.Read(4);
                classes = Math.Max(classes, floor.PartitionClasses[i] + 1);
            }
            floor.ClassDimensions = new int[classes];
            floor.ClassSubclassBits = new int[classes];
            floor.ClassMasterBooks = new int[classes];
            floor.ClassSubclassBooks = new int[classes][];
            for (var c = 0; c < classes; c++)
            {
                floor.ClassDimensions[c] = (int)bits.Read(3) + 1;
                floor.ClassSubclassBits[c] = (int)bits.Read(2);
                floor.ClassMasterBooks[c] = floor.ClassSubclassBits[c] != 0 ? (int)bits.Read(8) : -1;
                floor.ClassSubclassBooks[c] = new int[1 << floor.ClassSubclassBits[c]];
                for (var j = 0; j < floor.ClassSubclassBooks[c].Length; j++) floor.ClassSubclassBooks[c][j] = (int)bits.Read(8) - 1;
                if (floor.ClassMasterBooks[c] >= books || floor.ClassSubclassBooks[c].Any(b => b >= books))
                    throw new InvalidDataException("A Vorbis floor is damaged.");
            }
            floor.Multiplier = (int)bits.Read(2) + 1;
            var rangeBits = (int)bits.Read(4);
            var x = new List<int> { 0, 1 << rangeBits };
            foreach (var cls in floor.PartitionClasses)
                for (var j = 0; j < floor.ClassDimensions[cls]; j++) x.Add((int)bits.Read(rangeBits));
            floor.X = [.. x];

            var n = floor.X.Length;
            floor.Order = [.. Enumerable.Range(0, n).OrderBy(i => floor.X[i])];
            if (floor.X.Distinct().Count() != n) throw new InvalidDataException("A Vorbis floor is damaged.");
            floor.LowNeighbor = new int[n];
            floor.HighNeighbor = new int[n];
            for (var i = 2; i < n; i++)
            {
                int low = 0, high = 1;
                for (var j = 0; j < i; j++)
                {
                    if (floor.X[j] < floor.X[i] && floor.X[j] > floor.X[low]) low = j;
                    if (floor.X[j] > floor.X[i] && floor.X[j] < floor.X[high]) high = j;
                }
                floor.LowNeighbor[i] = low;
                floor.HighNeighbor[i] = high;
            }
            return floor;
        }

        private static Residue ReadResidue(BitReader bits, int books)
        {
            var residue = new Residue { Type = (int)bits.Read(16) };
            if (residue.Type > 2) throw new InvalidDataException("A Vorbis residue is damaged.");
            residue.Begin = (int)bits.Read(24);
            residue.End = (int)bits.Read(24);
            residue.PartitionSize = (int)bits.Read(24) + 1;
            residue.Classifications = (int)bits.Read(6) + 1;
            residue.ClassBook = (int)bits.Read(8);
            if (residue.ClassBook >= books) throw new InvalidDataException("A Vorbis residue is damaged.");
            var cascade = new int[residue.Classifications];
            for (var c = 0; c < cascade.Length; c++)
            {
                var low = (int)bits.Read(3);
                var high = bits.Read(1) == 1 ? (int)bits.Read(5) : 0;
                cascade[c] = high * 8 + low;
            }
            residue.Books = new int[residue.Classifications][];
            for (var c = 0; c < cascade.Length; c++)
            {
                residue.Books[c] = new int[8];
                for (var pass = 0; pass < 8; pass++)
                {
                    residue.Books[c][pass] = (cascade[c] & (1 << pass)) != 0 ? (int)bits.Read(8) : -1;
                    if (residue.Books[c][pass] >= books) throw new InvalidDataException("A Vorbis residue is damaged.");
                }
            }
            return residue;
        }

        private static Mapping ReadMapping(BitReader bits, int channels, int floors, int residues)
        {
            if (bits.Read(16) != 0) throw new InvalidDataException("A Vorbis mapping is damaged.");
            var submaps = bits.Read(1) == 1 ? (int)bits.Read(4) + 1 : 1;
            var mapping = new Mapping();
            if (bits.Read(1) == 1)
            {
                var steps = (int)bits.Read(8) + 1;
                mapping.CouplingMagnitude = new int[steps];
                mapping.CouplingAngle = new int[steps];
                for (var i = 0; i < steps; i++)
                {
                    mapping.CouplingMagnitude[i] = (int)bits.Read(ILog(channels - 1));
                    mapping.CouplingAngle[i] = (int)bits.Read(ILog(channels - 1));
                    if (mapping.CouplingMagnitude[i] == mapping.CouplingAngle[i] ||
                        mapping.CouplingMagnitude[i] >= channels || mapping.CouplingAngle[i] >= channels)
                        throw new InvalidDataException("A Vorbis mapping is damaged.");
                }
            }
            if (bits.Read(2) != 0) throw new InvalidDataException("A Vorbis mapping is damaged.");
            mapping.Mux = new int[channels];
            if (submaps > 1)
                for (var i = 0; i < channels; i++)
                {
                    mapping.Mux[i] = (int)bits.Read(4);
                    if (mapping.Mux[i] >= submaps) throw new InvalidDataException("A Vorbis mapping is damaged.");
                }
            mapping.SubmapFloor = new int[submaps];
            mapping.SubmapResidue = new int[submaps];
            for (var i = 0; i < submaps; i++)
            {
                bits.Read(8);
                mapping.SubmapFloor[i] = (int)bits.Read(8);
                mapping.SubmapResidue[i] = (int)bits.Read(8);
                if (mapping.SubmapFloor[i] >= floors || mapping.SubmapResidue[i] >= residues)
                    throw new InvalidDataException("A Vorbis mapping is damaged.");
            }
            return mapping;
        }
    }

    // ---- Audio packets ------------------------------------------------------------------------------------------

    private sealed class PacketDecoder
    {
        private static readonly int[] FloorRanges = [256, 128, 86, 64];
        private static readonly float[] InverseDb = BuildInverseDb();

        private readonly Setup _setup;
        private readonly int _channels;
        private readonly int _short;
        private readonly int _long;
        private readonly Dictionary<int, float[]> _slopes = [];
        private readonly Dictionary<int, Imdct> _transforms = [];
        private float[][]? _previous;   // windowed time data of the last block, per channel
        private int _previousSize;

        public PacketDecoder(Setup setup, int channels, int shortBlock, int longBlock)
        {
            _setup = setup;
            _channels = channels;
            _short = shortBlock;
            _long = longBlock;
        }

        private static float[] BuildInverseDb()
        {
            // The specification's table of 256 values runs from -139.45 dB to 0 dB in equal steps of 140/256 dB.
            var table = new float[256];
            for (var i = 0; i < 256; i++) table[i] = (float)Math.Pow(10, (i - 255) * (140.0 / 256.0) / 20.0);
            return table;
        }

        /// <summary>Decodes a packet. Returns the interleaved samples it completes, or null when it completes none.</summary>
        public float[]? Decode(byte[] packet)
        {
            var bits = new BitReader(packet);
            if (bits.Read(1) != 0) return null; // not an audio packet
            var mode = (int)bits.Read(ILog(_setup.Modes.Length - 1));
            if (mode >= _setup.Modes.Length) return null;
            var (isLong, mappingIndex) = _setup.Modes[mode];
            var n = isLong ? _long : _short;
            var half = n / 2;
            var previousLong = true;
            var nextLong = true;
            if (isLong)
            {
                previousLong = bits.Read(1) == 1;
                nextLong = bits.Read(1) == 1;
            }
            var mapping = _setup.Mappings[mappingIndex];

            // Floors
            var floors = new float[]?[_channels];
            var noResidue = new bool[_channels];
            for (var ch = 0; ch < _channels; ch++)
            {
                var floor = _setup.Floors[mapping.SubmapFloor[mapping.Mux[ch]]];
                floors[ch] = ReadFloor(bits, floor, half);
                noResidue[ch] = floors[ch] is null;
            }

            // A coupled pair is decoded if either of its channels has a floor.
            for (var step = 0; step < mapping.CouplingMagnitude.Length; step++)
            {
                var m = mapping.CouplingMagnitude[step];
                var a = mapping.CouplingAngle[step];
                if (!noResidue[m] || !noResidue[a]) { noResidue[m] = false; noResidue[a] = false; }
            }

            // Residue
            var spectrum = new float[_channels][];
            for (var ch = 0; ch < _channels; ch++) spectrum[ch] = new float[half];
            for (var submap = 0; submap < mapping.SubmapResidue.Length; submap++)
            {
                var members = Enumerable.Range(0, _channels).Where(ch => mapping.Mux[ch] == submap).ToArray();
                var skip = members.Select(ch => noResidue[ch]).ToArray();
                DecodeResidue(bits, _setup.Residues[mapping.SubmapResidue[submap]], members.Select(ch => spectrum[ch]).ToArray(), skip, half);
            }

            // Undo channel coupling, last step first.
            for (var step = mapping.CouplingMagnitude.Length - 1; step >= 0; step--)
            {
                var magnitude = spectrum[mapping.CouplingMagnitude[step]];
                var angle = spectrum[mapping.CouplingAngle[step]];
                for (var i = 0; i < half; i++)
                {
                    float m = magnitude[i], a = angle[i], newMagnitude, newAngle;
                    if (m > 0)
                    {
                        if (a > 0) { newMagnitude = m; newAngle = m - a; }
                        else { newAngle = m; newMagnitude = m + a; }
                    }
                    else
                    {
                        if (a > 0) { newMagnitude = m; newAngle = m + a; }
                        else { newAngle = m; newMagnitude = m - a; }
                    }
                    magnitude[i] = newMagnitude;
                    angle[i] = newAngle;
                }
            }

            // Floor times residue, back to the time domain, then the window.
            var window = Window(n, previousLong, nextLong, isLong);
            var current = new float[_channels][];
            var transform = Transform(n);
            for (var ch = 0; ch < _channels; ch++)
            {
                var data = new float[n];
                if (floors[ch] is { } curve)
                {
                    for (var i = 0; i < half; i++) spectrum[ch][i] *= curve[i];
                    transform.Inverse(spectrum[ch], data);
                    for (var i = 0; i < n; i++) data[i] *= window[i];
                }
                current[ch] = data;
            }

            float[]? result = null;
            if (_previous is not null)
            {
                // The centre of the last block to the centre of this one.
                var length = _previousSize / 4 + n / 4;
                result = new float[length * _channels];
                for (var ch = 0; ch < _channels; ch++)
                    for (var t = 0; t < length; t++)
                    {
                        var sum = 0f;
                        var fromPrevious = t + _previousSize / 2;
                        if (fromPrevious < _previousSize) sum += _previous[ch][fromPrevious];
                        var fromCurrent = t - length + n / 2;
                        if (fromCurrent >= 0) sum += current[ch][fromCurrent];
                        result[t * _channels + ch] = sum;
                    }
            }
            _previous = current;
            _previousSize = n;
            return result;
        }

        private Imdct Transform(int n)
        {
            if (!_transforms.TryGetValue(n, out var transform)) _transforms[n] = transform = new Imdct(n);
            return transform;
        }

        // The Vorbis power-sine window. Where a long block neighbours a short one, its slope is the short block's.
        private float[] Window(int n, bool previousLong, bool nextLong, bool isLong)
        {
            var key = n | (isLong && !previousLong ? 1 << 20 : 0) | (isLong && !nextLong ? 1 << 21 : 0);
            if (_slopes.TryGetValue(key, out var cached)) return cached;
            var window = new float[n];
            var leftN = isLong && !previousLong ? _short / 2 : n / 2;
            var leftStart = isLong && !previousLong ? n / 4 - _short / 4 : 0;
            var rightN = isLong && !nextLong ? _short / 2 : n / 2;
            var rightStart = isLong && !nextLong ? n * 3 / 4 - _short / 4 : n / 2;
            for (var i = 0; i < n; i++)
            {
                double value;
                if (i < n / 2)
                {
                    if (i < leftStart) value = 0;
                    else if (i < leftStart + leftN) value = Slope((i - leftStart + 0.5) / leftN);
                    else value = 1;
                }
                else
                {
                    if (i < rightStart) value = 1;
                    else if (i < rightStart + rightN) value = Slope(1 - (i - rightStart + 0.5) / rightN);
                    else value = 0;
                }
                window[i] = (float)value;
            }
            return _slopes[key] = window;
        }

        private static double Slope(double position)
        {
            var s = Math.Sin(position * Math.PI / 2);
            return Math.Sin(Math.PI / 2 * s * s);
        }

        // Returns the floor curve for the packet's half block, or null when the channel is silent.
        private float[]? ReadFloor(BitReader bits, Floor floor, int half)
        {
            if (bits.Read(1) == 0) return null;
            var range = FloorRanges[floor.Multiplier - 1];
            var y = new int[floor.X.Length];
            y[0] = (int)bits.Read(ILog(range - 1));
            y[1] = (int)bits.Read(ILog(range - 1));
            var offset = 2;
            foreach (var cls in floor.PartitionClasses)
            {
                var dimension = floor.ClassDimensions[cls];
                var subclassBits = floor.ClassSubclassBits[cls];
                var mask = (1 << subclassBits) - 1;
                var cval = 0;
                if (subclassBits > 0) cval = _setup.Books[floor.ClassMasterBooks[cls]].ReadEntry(bits);
                for (var j = 0; j < dimension; j++)
                {
                    var book = floor.ClassSubclassBooks[cls][cval & mask];
                    cval >>= subclassBits;
                    y[offset + j] = book >= 0 ? Math.Max(0, _setup.Books[book].ReadEntry(bits)) : 0;
                }
                offset += dimension;
            }
            if (bits.Ended) return null;

            // Step 2: turn the coded differences into amplitudes.
            var finalY = new int[y.Length];
            var used = new bool[y.Length];
            finalY[0] = y[0]; finalY[1] = y[1];
            used[0] = used[1] = true;
            for (var i = 2; i < y.Length; i++)
            {
                var low = floor.LowNeighbor[i];
                var high = floor.HighNeighbor[i];
                var predicted = RenderPoint(floor.X[low], finalY[low], floor.X[high], finalY[high], floor.X[i]);
                var value = y[i];
                var highRoom = range - predicted;
                var lowRoom = predicted;
                var room = (highRoom < lowRoom ? highRoom : lowRoom) * 2;
                if (value != 0)
                {
                    used[low] = used[high] = used[i] = true;
                    if (value >= room)
                        finalY[i] = highRoom > lowRoom ? value - lowRoom + predicted : predicted - value + highRoom - 1;
                    else
                        finalY[i] = (value & 1) != 0 ? predicted - (value + 1) / 2 : predicted + value / 2;
                }
                else
                {
                    used[i] = false;
                    finalY[i] = predicted;
                }
            }

            // Step 3: draw straight lines between the points that were coded.
            var curve = new int[half];
            var hx = 0;
            var lx = 0;
            var ly = finalY[floor.Order[0]] * floor.Multiplier;
            var hy = ly;
            for (var k = 1; k < floor.Order.Length; k++)
            {
                var index = floor.Order[k];
                if (!used[index]) continue;
                hy = finalY[index] * floor.Multiplier;
                hx = floor.X[index];
                RenderLine(lx, ly, hx, hy, curve);
                lx = hx;
                ly = hy;
            }
            if (hx < half) RenderLine(hx, hy, half, hy, curve);

            var result = new float[half];
            for (var i = 0; i < half; i++) result[i] = InverseDb[Math.Clamp(curve[i], 0, 255)];
            return result;
        }

        private static int RenderPoint(int x0, int y0, int x1, int y1, int x)
        {
            var dy = y1 - y0;
            var adx = x1 - x0;
            var offset = Math.Abs(dy) * (x - x0) / adx;
            return dy < 0 ? y0 - offset : y0 + offset;
        }

        private static void RenderLine(int x0, int y0, int x1, int y1, int[] curve)
        {
            var dy = y1 - y0;
            var adx = x1 - x0;
            var ady = Math.Abs(dy);
            var baseStep = dy / adx;
            var sy = dy < 0 ? baseStep - 1 : baseStep + 1;
            ady -= Math.Abs(baseStep) * adx;
            var y = y0;
            var err = 0;
            if (x0 < curve.Length) curve[x0] = y;
            for (var x = x0 + 1; x < Math.Min(x1, curve.Length); x++)
            {
                err += ady;
                if (err >= adx) { err -= adx; y += sy; }
                else y += baseStep;
                curve[x] = y;
            }
        }

        private void DecodeResidue(BitReader bits, Residue residue, float[][] vectors, bool[] skip, int half)
        {
            var count = vectors.Length;
            // Type 2 decodes all the channels as one long vector, interleaved.
            float[][] work = vectors;
            bool[] workSkip = skip;
            var size = half;
            if (residue.Type == 2)
            {
                if (skip.All(s => s)) return;
                size = half * count;
                work = [new float[size]];
                workSkip = [false];
                count = 1;
            }

            var classBook = _setup.Books[residue.ClassBook];
            var limitBegin = Math.Min(residue.Begin, size);
            var limitEnd = Math.Min(residue.End, size);
            var toRead = limitEnd - limitBegin;
            if (toRead > 0)
            {
                var partitions = toRead / residue.PartitionSize;
                var classWords = classBook.Dimensions;
                var classes = new int[count][];
                for (var j = 0; j < count; j++) classes[j] = new int[partitions + classWords];

                for (var pass = 0; pass < 8; pass++)
                {
                    var partition = 0;
                    while (partition < partitions)
                    {
                        if (pass == 0)
                            for (var j = 0; j < count; j++)
                            {
                                if (workSkip[j]) continue;
                                var temp = classBook.ReadEntry(bits);
                                if (temp < 0) return;
                                for (var i = classWords - 1; i >= 0; i--)
                                {
                                    classes[j][i + partition] = temp % residue.Classifications;
                                    temp /= residue.Classifications;
                                }
                            }
                        for (var i = 0; i < classWords && partition < partitions; i++, partition++)
                            for (var j = 0; j < count; j++)
                            {
                                if (workSkip[j]) continue;
                                var book = residue.Books[classes[j][partition]][pass];
                                if (book < 0) continue;
                                var offset = limitBegin + partition * residue.PartitionSize;
                                if (!DecodePartition(bits, _setup.Books[book], residue, work[j], offset)) return;
                            }
                    }
                }
            }

            if (residue.Type == 2)
                for (var i = 0; i < size; i++) vectors[i % vectors.Length][i / vectors.Length] = work[0][i];
        }

        private static bool DecodePartition(BitReader bits, Codebook book, Residue residue, float[] vector, int offset)
        {
            if (!book.HasVectors) return false;
            var dimensions = book.Dimensions;
            if (residue.Type == 0)
            {
                var step = residue.PartitionSize / dimensions;
                for (var i = 0; i < step; i++)
                {
                    var entry = book.ReadEntry(bits);
                    if (entry < 0) return false;
                    var values = book.Vector(entry);
                    for (var j = 0; j < dimensions; j++) vector[offset + i + j * step] += values[j];
                }
            }
            else
            {
                for (var position = 0; position < residue.PartitionSize; position += dimensions)
                {
                    var entry = book.ReadEntry(bits);
                    if (entry < 0) return false;
                    var values = book.Vector(entry);
                    for (var j = 0; j < dimensions && offset + position + j < vector.Length; j++)
                        vector[offset + position + j] += values[j];
                }
            }
            return true;
        }
    }

    // ---- The inverse MDCT ---------------------------------------------------------------------------------------

    /// <summary>
    /// The inverse modified discrete cosine transform of a block of <c>n</c> samples from <c>n/2</c> coefficients,
    /// done as a type IV discrete cosine transform, which in turn is a complex FFT of a quarter of the block.
    /// </summary>
    private sealed class Imdct
    {
        private readonly int _n;
        private readonly int _m;               // n / 2
        private readonly Complex[] _pre;
        private readonly Complex[] _post;
        private readonly int[] _reverse;
        private readonly Complex[] _roots;

        public Imdct(int n)
        {
            _n = n;
            _m = n / 2;
            var size = _m / 2;
            _pre = new Complex[size];
            _post = new Complex[size];
            for (var k = 0; k < size; k++)
            {
                _pre[k] = Complex.FromPolarCoordinates(1, -Math.PI * k / _m);
                _post[k] = Complex.FromPolarCoordinates(1, -Math.PI * (k + 0.25) / _m);
            }
            _reverse = new int[size];
            var bits = ILog(size) - 1;
            for (var i = 0; i < size; i++)
            {
                var r = 0;
                for (var b = 0; b < bits; b++) if ((i & (1 << b)) != 0) r |= 1 << (bits - 1 - b);
                _reverse[i] = r;
            }
            _roots = new Complex[size / 2 + 1];
            for (var i = 0; i < _roots.Length; i++) _roots[i] = Complex.FromPolarCoordinates(1, -2 * Math.PI * i / size);
        }

        /// <summary>Turns <c>n/2</c> coefficients into <c>n</c> samples, with no window.</summary>
        public void Inverse(float[] coefficients, float[] output)
        {
            var m = _m;
            var size = m / 2;
            var work = new Complex[size];
            for (var i = 0; i < size; i++)
                work[_reverse[i]] = new Complex(coefficients[2 * i], coefficients[m - 1 - 2 * i]) * _pre[i];
            Fft(work);
            var dct = new float[m];
            for (var k = 0; k < size; k++)
            {
                var u = work[k] * _post[k];
                dct[2 * k] = (float)u.Real;
                dct[m - 1 - 2 * k] = (float)-u.Imaginary;
            }

            // Unfold the cosine transform into the lapped transform.
            for (var i = 0; i < _n; i++)
            {
                output[i] = i < m / 2 ? dct[i + m / 2]
                    : i < 3 * m / 2 ? -dct[3 * m / 2 - 1 - i]
                    : -dct[i - 3 * m / 2];
            }
        }

        private void Fft(Complex[] data)
        {
            var size = data.Length;
            for (var length = 2; length <= size; length <<= 1)
            {
                var stride = size / length;
                for (var start = 0; start < size; start += length)
                    for (var k = 0; k < length / 2; k++)
                    {
                        var even = data[start + k];
                        var odd = data[start + k + length / 2] * _roots[k * stride];
                        data[start + k] = even + odd;
                        data[start + k + length / 2] = even - odd;
                    }
            }
        }
    }
}
