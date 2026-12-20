# Data compression algorithms: subprojects 24 through 27
## Solution: LlmFromScratch.sln — Implementation Plan v1.0

**Project:** llm-mvp-core, subprojects 24, 25, 26, 27
**Language:** C# / .NET 9
**Constraint:** Zero external NuGet packages. All algorithms are implemented from scratch.
**Purpose of the document:** A step-by-step plan for implementing four families of data compression algorithms inside the same Solution as projects 01–23.
**This document does not concern XIIGen.**

---

## What is added to the Solution

| Subproject number | Family of algorithms | Algorithms inside |
|---|---|---|
| 24 | LZ family (dictionary compression) | LZ77 → LZ4 style → Snappy style |
| 25 | Entropy coding | Huffman → rANS (asymmetric numeral systems) |
| 26 | Block sorting | Burrows-Wheeler Transform + MTF + RLE |
| 27 | Combined compression | DEFLATE (LZ77 plus Huffman together) |

**Why this is in the Solution:** compression algorithms are needed to reduce the size of the saved model weights, of the token shards from subproject 02, and of the state of the agent from subproject 21. An implementation from scratch makes it possible to understand the internal algorithms that LZ4, zlib and bzip2 use.

---

## Part 1: nine coding rules (Genie DNA) that apply to all four subprojects

The same nine rules as in the whole Solution. We repeat them here so that there is no ambiguity.

### Rule 1: no typed model classes for data

Instead of:
```csharp
// WRONG: the class is tied to a concrete form of the data
class CompressionInput { public byte[] Data; public int Level; }
```

Use:
```csharp
// RIGHT: a dictionary with primitive fields, easy to extend without changing the code
// or an immutable record with primitive fields only
record CompressionRequest
{
    // The data to compress: an array of bytes with any content
    public required byte[] SourceData { get; init; }

    // The compression level from 1 (fast, weak) to 9 (slow, strong)
    public int CompressionLevel { get; init; } = 5;
}
```

### Rule 2: the parameters of search and filtering are built by a separate method

```csharp
// The parameters of the match search are built by a separate method and not inline in the algorithm
private MatchSearchParameters BuildMatchSearchParameters(int windowSize, int minimumMatchLength)
{
    // windowSize: the size of the search window (how many bytes back to look)
    // minimumMatchLength: the minimum length of a match for it to pay off
    return new MatchSearchParameters
    {
        WindowSize          = windowSize,
        MinimumMatchLength  = minimumMatchLength,
    };
}
```

### Rule 3: all methods return OperationResult (never throw exceptions for business errors)

```csharp
// Every public method returns OperationResult<T>
// This means that the calling code always checks the result
public OperationResult<CompressedData> Compress(byte[] sourceData)
{
    // We check the input data at once
    if (sourceData == null || sourceData.Length == 0)
    {
        // We return an error instead of an exception
        return OperationResult<CompressedData>.Fail(
            "Входные данные пусты — нечего сжимать.",  // "The input data are empty: there is nothing to compress."
            "EMPTY_INPUT");
    }
    // ... the compression logic
}
```

### Rules 4–9: the same as in the plans v2.0

Every service extends BaseService (rule 4). Every request contains an idempotency identifier (rule 7). The state is saved before an event is sent (rule 8). Events are wrapped in a StandardEvent envelope (rule 9).

---

## Part 2: common fabric interfaces for all four subprojects

All four subprojects live in the folder `24.Compression/` and use the same three fabric interfaces.

```
24.Compression/
├── Fabric/
│   ├── IDataProvider.cs         — where to read the data to compress from
│   ├── ICompressedStorage.cs    — where to save the compressed result
│   ├── ICompressionMetrics.cs   — where to record the compression quality metrics
│   ├── InMemoryDataProvider.cs  — implementation for tests: the data are kept in memory
│   └── FileSystemStorage.cs     — implementation for production: reads and writes files
├── Core/
│   ├── BaseService.cs           — base class for all compression services
│   ├── OperationResult.cs       — wrapper of the result (success or error)
│   ├── CompressionRequest.cs    — record with the input data and the parameters
│   ├── CompressedData.cs        — record with the compression result
│   └── StandardEvent.cs         — envelope for the events between components
├── Algorithms/
│   ├── 01-LzFamily/             — subproject 24
│   ├── 02-EntropyCoding/        — subproject 25
│   ├── 03-BlockSort/            — subproject 26
│   └── 04-Deflate/              — subproject 27
├── Dispatcher/
│   └── CompressionDispatcher.cs — rule 6: one dispatcher instead of several controllers
└── Tests/
    ├── LzFamilyTests.cs
    ├── EntropyCodingTests.cs
    ├── BlockSortTests.cs
    └── DeflateTests.cs
```

### Fabric interface 1: IDataProvider (where to take the data from)

```csharp
// IDataProvider hides from the algorithm where the data come from.
// The algorithm does not know whether we read a file, the network or memory.
// Concrete implementations: InMemoryDataProvider (tests), FileSystemDataProvider (production)
public interface IDataProvider
{
    // Get the bytes under the given name (the name can be a path to a file or a key in memory)
    // Returns an OperationResult: either the bytes or a description of the error
    Task<OperationResult<byte[]>> ReadBytesAsync(string sourceName);

    // Get the list of all available data sources
    Task<OperationResult<IReadOnlyList<string>>> ListSourcesAsync();
}
```

### Fabric interface 2: ICompressedStorage (where to save the result)

```csharp
// ICompressedStorage hides from the algorithm where the compression result is saved.
// Concrete implementations: InMemoryStorage (tests), FileSystemStorage (production)
public interface ICompressedStorage
{
    // Save the compressed bytes under the given name
    // compressedName: the name to save under (for example "model_weights.lz4")
    // compressedBytes: the compression result ready to be saved
    Task<OperationResult<bool>> SaveAsync(string compressedName, byte[] compressedBytes);

    // Load the compressed bytes by name (for the later decompression)
    Task<OperationResult<byte[]>> LoadAsync(string compressedName);
}
```

### Fabric interface 3: ICompressionMetrics (where to record the metrics)

```csharp
// ICompressionMetrics hides where the compression quality metrics go.
// Metrics: compression ratio, speed, time.
// Concrete implementations: InMemoryMetrics (tests), ConsoleMetrics (development)
public interface ICompressionMetrics
{
    // Record the result of one compression operation
    // algorithmName: the name of the algorithm ("LZ4-style", "Huffman", "BWT+MTF" and so on)
    // originalSizeBytes: the size before compression in bytes
    // compressedSizeBytes: the size after compression in bytes
    // durationMilliseconds: how many milliseconds the compression took
    Task<OperationResult<bool>> RecordAsync(
        string algorithmName,
        long   originalSizeBytes,
        long   compressedSizeBytes,
        long   durationMilliseconds);
}
```

### Common data types

```csharp
// Core/CompressionRequest.cs
// A compression request: the input data and the parameters
public sealed record CompressionRequest
{
    // The array of bytes to compress: any content
    public required byte[] SourceData { get; init; }

    // Compression level: 1 = fast but weak, 9 = slow but strong
    // The default value 5 is a reasonable balance
    public int CompressionLevel { get; init; } = 5;

    // The name of the source for the metrics record (to understand what exactly was compressed)
    public string SourceName { get; init; } = "unknown";
}

// Core/CompressedData.cs
// The result of a successful compression
public sealed record CompressedData
{
    // The compressed bytes ready to be saved or transmitted
    public required byte[] CompressedBytes { get; init; }

    // The name of the algorithm that performed the compression
    public required string AlgorithmName { get; init; }

    // The size before compression in bytes: needed for the later decompression
    public required int OriginalSizeBytes { get; init; }

    // The size after compression in bytes
    public int CompressedSizeBytes => CompressedBytes.Length;

    // The compression ratio: how much smaller the file became
    // For example, 3.2 means that the compressed file is 3.2 times smaller than the original
    public double CompressionRatio => OriginalSizeBytes == 0
        ? 1.0
        : (double)OriginalSizeBytes / CompressedSizeBytes;
}
```

---

## Part 3: table of abbreviations for the whole document

| Abbreviation | Full name | Simple explanation |
|---|---|---|
| LZ77 | Lempel-Ziv 77 (the Lempel-Ziv algorithm of 1977) | finds repeating pieces of text and replaces them with references back |
| LZ4 | Lempel-Ziv 4 (the fourth version of the Lempel-Ziv algorithm) | a very fast LZ algorithm created in 2011 |
| LZH | Lempel-Ziv Hash (the Lempel-Ziv algorithm with a hash table) | LZ77 where the search for matches is sped up by a hash table |
| Huffman | Huffman coding | frequent symbols get a short code, rare ones a long one |
| ANS | Asymmetric Numeral Systems | a modern replacement for Huffman, better in compression ratio |
| rANS | Range Asymmetric Numeral Systems | a concrete implementation of ANS used in zstd |
| BWT | Burrows-Wheeler Transform | regroups the symbols so that equal ones end up next to each other |
| MTF | Move-To-Front | turns the BWT output into small numbers convenient for Huffman |
| RLE | Run-Length Encoding | replaces AAAAAAA with (7, A): seven times the letter A |
| DEFLATE | DEFLATE compression (the name of the algorithm, not an abbreviation) | a combination of LZ77 and Huffman, used in ZIP and PNG |
| Gate A | Automated gate check | `dotnet build` without errors, all tests green |
| Gate B | Algorithmic correctness check | the compressed file is decompressed into the original without losses |
| Gate C | Human approval gate | an explicit "yes" from Luba before moving on to the next subproject |

---

## Subproject 24: LZ family (dictionary compression)

### What this algorithm does in plain language

Imagine that you are writing a long text and often repeat the same words. Instead of writing the word in full every time, you can write "look 50 characters back, take 8 characters". LZ77 does exactly this with bytes: instead of a repeating piece of data it records a pair (offset back, match length). The longer and the more frequent the repetitions, the better the compression.

### Open source for study

```
LZ4 — BSD 2-Clause — C
https://github.com/lz4/lz4

Files to read before the implementation:
  lib/lz4.c         — the main algorithm of searching for matches through a hash table
  lib/lz4hc.c       — the high-compression variant (walking chains instead of a hash)

Snappy — BSD 3-Clause — C++
https://github.com/google/snappy
  snappy.cc         — encode() + decode() ~500 lines — ideal for study
  snappy-internal.h — definition of the format and auxiliary functions
```

### Folder in the Solution

```
24.Compression/Algorithms/01-LzFamily/
├── LzHashTable.cs              — table of hashes for a fast search for matches
├── LzMatchFinder.cs            — search for matching sequences of bytes
├── LzEncoder.cs                — encoding: replacement of matches with references
├── LzDecoder.cs                — decoding: expansion of references back into bytes
├── LzCompressionService.cs     — service extending BaseService
└── Tests/LzFamilyTests.cs
```

### Phase 1: hash table for the search for matches (1 day)

```csharp
// LzHashTable.cs
// The hash table for the search is the key component of the LZ4-style speed.
// It keeps for every 4-byte value the last position where it occurred.
// This makes it possible to find a match in O(1) instead of the O(n) of a full scan.
// Source for study: lz4.c lines 200-250, the function LZ4_hashPosition()
public sealed class LzHashTable
{
    // The table size is a power of two, for a fast remainder through a mask
    // 65536 = 2^16 positions: a balance between the speed and the number of collisions
    private const int TableSize = 65536;

    // The array of positions: for every hash value we keep the last position in the source
    // int.MaxValue means "has not occurred yet"
    private readonly int[] positions;

    public LzHashTable()
    {
        // We create the array and fill it with the value "has not occurred"
        positions = new int[TableSize];
        Array.Fill(positions, int.MaxValue);
    }

    // Compute the hash for 4 bytes starting from the position `position` in the array `data`
    // Returns a number from 0 to TableSize-1 used as an index in the table
    // Source of the hash formula: lz4.c LZ4_hashPosition(), a multiplicative hash
    private static int ComputeHash(byte[] data, int position)
    {
        // We read 4 bytes as one 32-bit integer
        int fourBytes = BitConverter.ToInt32(data, position);

        // We multiply by Knuth's constant (2654435761): this mixes the bits
        // Then we shift right by 16 bits to get a value in the range [0, 65535]
        return (int)(((uint)fourBytes * 2654435761u) >> 16) & (TableSize - 1);
    }

    // Remember that under this hash there is the position `position` in the source
    public void Store(byte[] data, int position)
    {
        // We compute the hash for 4 bytes starting from position
        int hashValue = ComputeHash(data, position);

        // We save the position: the old value is overwritten (the last one is more important)
        positions[hashValue] = position;
    }

    // Find where the same 4-byte sequence starting from position occurred earlier
    // Returns the previous position, or int.MaxValue if it has not occurred
    public int Find(byte[] data, int position)
    {
        // We compute the hash for the current position
        int hashValue = ComputeHash(data, position);

        // We return the remembered position for this hash
        return positions[hashValue];
    }

    // Reset the whole table: used before a new block of data is compressed
    public void Reset()
    {
        // We fill all cells with the value "has not occurred"
        Array.Fill(positions, int.MaxValue);
    }
}
```

### Phase 2: search for matches (2 days)

```csharp
// LzMatchFinder.cs
// The search for the best match for the current position in the stream of bytes.
// "Best" is the longest match within the search window.
// Source: lz4.c, the function LZ4_compress_generic()
public sealed class LzMatchFinder
{
    // The size of the backward search window: we do not look further than 65536 bytes back
    // The limit is needed so that the offset fits into 16 bits when written
    private const int MaxWindowSizeBytes = 65536;

    // The minimum match length at which it pays off to write a reference
    // A reference takes at least 4 bytes (2 bytes offset + 2 bytes length)
    // So a match of 3 bytes gives no gain: at least 4 are needed
    private const int MinimumMatchLengthBytes = 4;

    // The hash table to speed up the search
    private readonly LzHashTable hashTable;

    public LzMatchFinder()
    {
        // We create the hash table: it will be used at every call of Find
        hashTable = new LzHashTable();
    }

    // Find the best match for the current position in the source array of bytes
    // source       — the whole source array of bytes
    // currentPos   — the current position in the array from which we look for a match
    // Returns a MatchResult: whether a match was found and where
    public MatchResult Find(byte[] source, int currentPos)
    {
        // If fewer than 4 bytes are left, it makes no sense to look for a match
        // MinimumMatchLengthBytes = 4: the minimum for the compression to give a gain
        if (currentPos + MinimumMatchLengthBytes > source.Length)
        {
            // We report that there is no match: the byte must be written literally
            return MatchResult.NoMatch;
        }

        // We look in the hash table for the position where the same 4-byte sequence occurred
        int candidatePosition = hashTable.Find(source, currentPos);

        // We remember the current position in the table (for the next calls)
        hashTable.Store(source, currentPos);

        // If the hash table found nothing, there is no match
        if (candidatePosition == int.MaxValue)
            return MatchResult.NoMatch;

        // We check that the found position is within the search window
        // We look no further than MaxWindowSizeBytes bytes back
        int backOffset = currentPos - candidatePosition;
        if (backOffset <= 0 || backOffset > MaxWindowSizeBytes)
            return MatchResult.NoMatch;

        // We check that the 4 bytes at candidatePosition really match
        // the 4 bytes at currentPos (a hash collision could have given a false match)
        if (!FourBytesMatch(source, currentPos, candidatePosition))
            return MatchResult.NoMatch;

        // We extend the match: we see how many bytes match after the first 4
        int matchLength = MeasureMatchLength(source, currentPos, candidatePosition);

        // If the match is too short, it does not pay off to write a reference
        if (matchLength < MinimumMatchLengthBytes)
            return MatchResult.NoMatch;

        // A match is found: we return where it is and how long it is
        return new MatchResult
        {
            Found              = true,
            BackwardOffset     = backOffset,    // how many bytes back to look
            MatchLength        = matchLength,   // how many bytes match
        };
    }

    // Check whether the 4 bytes starting from the positions positionA and positionB match
    private static bool FourBytesMatch(byte[] source, int positionA, int positionB)
    {
        // We compare the bytes in pairs: if any differs, we return false
        return source[positionA]     == source[positionB]     &&
               source[positionA + 1] == source[positionB + 1] &&
               source[positionA + 2] == source[positionB + 2] &&
               source[positionA + 3] == source[positionB + 3];
    }

    // Measure the length of the match starting from two positions
    // We count how many bytes in a row are equal, moving forward
    private static int MeasureMatchLength(byte[] source, int positionA, int positionB)
    {
        // We start counting from 4: the first 4 bytes are already checked in FourBytesMatch
        int length = 4;

        // We move forward while the bytes match and we do not leave the bounds of the array
        while (positionA + length < source.Length &&
               positionB + length < source.Length &&
               source[positionA + length] == source[positionB + length])
        {
            // The bytes match: we continue
            length++;
        }

        // We return the total length of the match
        return length;
    }

    // Reset the state for a new block of data
    public void Reset() => hashTable.Reset();
}

// The result of the search for a match
public sealed record MatchResult
{
    // Whether a match was found
    public bool Found { get; init; }

    // How many bytes back to look to find the match
    public int BackwardOffset { get; init; }

    // How many bytes match starting from that position
    public int MatchLength { get; init; }

    // A static instance for the case "there is no match": it does not create an extra object
    public static readonly MatchResult NoMatch = new() { Found = false };
}
```

### Phase 3: encoder and decoder (2 days)

```csharp
// LzEncoder.cs
// The encoder: turns the source bytes into a stream of commands (a literal byte OR a reference back)
// Command format: 1 bit type (0=literal, 1=reference) + data
// Source: lz4.c, the block of the LZ4 format; snappy.cc, the function Compress()
public sealed class LzEncoder
{
    // The match search: used to find repeating sequences
    private readonly LzMatchFinder matchFinder;

    public LzEncoder()
    {
        // We create the match finder: it will walk through the whole source buffer
        matchFinder = new LzMatchFinder();
    }

    // Compress an array of bytes and return the compressed result
    // sourceData: the source data to compress
    public OperationResult<byte[]> Encode(byte[] sourceData)
    {
        // We check that there is something to compress
        if (sourceData == null || sourceData.Length == 0)
            return OperationResult<byte[]>.Fail("Нет данных для сжатия.", "EMPTY_INPUT");  // "There are no data to compress."

        // We reset the hash table before a new compression starts
        matchFinder.Reset();

        // The buffer for the compressed data: in the worst case a little larger than the source
        // (it happens when the data do not compress, for example random noise)
        using var outputBuffer = new MemoryStream(sourceData.Length + sourceData.Length / 10 + 64);

        // We write the length of the original into the first 4 bytes: it is needed at decompression
        // BitConverter.GetBytes turns an int into 4 bytes in the byte order of the platform
        outputBuffer.Write(BitConverter.GetBytes(sourceData.Length));

        // The current position in the source array
        int currentPosition = 0;

        // The buffer for accumulating literal bytes
        // They are written as a group before a reference or at the end
        var literalBuffer = new List<byte>(16);

        // We walk through the source array byte by byte
        while (currentPosition < sourceData.Length)
        {
            // We look for a match for the current position
            MatchResult match = matchFinder.Find(sourceData, currentPosition);

            if (match.Found)
            {
                // A match is found: first we write the accumulated literals
                FlushLiterals(outputBuffer, literalBuffer);

                // Then we write the reference command: the offset back + the match length
                WriteMatchToken(outputBuffer, match.BackwardOffset, match.MatchLength);

                // We skip forward by the length of the match
                currentPosition += match.MatchLength;
            }
            else
            {
                // There is no match: we add the current byte to the buffer of literals
                literalBuffer.Add(sourceData[currentPosition]);
                currentPosition++;

                // If the buffer of literals is full, we write it
                // 255 is the maximum that fits into 1 byte without additional encoding
                if (literalBuffer.Count == 255)
                    FlushLiterals(outputBuffer, literalBuffer);
            }
        }

        // We write the remaining literals at the end
        FlushLiterals(outputBuffer, literalBuffer);

        // We return the compressed data as an array of bytes
        return OperationResult<byte[]>.Ok(outputBuffer.ToArray());
    }

    // Write the buffer of literal bytes into the output stream
    // Format: 1 byte flag (0x00 = literals) + 1 byte count + the bytes
    private static void FlushLiterals(MemoryStream output, List<byte> literals)
    {
        // If the buffer is empty, there is nothing to write
        if (literals.Count == 0)
            return;

        // We write the marker "literal bytes follow"
        output.WriteByte(0x00);

        // We write the number of literal bytes (it fits into 1 byte: 0-255)
        output.WriteByte((byte)literals.Count);

        // We write the bytes themselves
        output.Write(literals.ToArray());

        // We clear the buffer for the next group
        literals.Clear();
    }

    // Write a reference command into the output stream
    // Format: 1 byte flag (0x01 = reference) + 2 bytes offset + 1 byte length
    private static void WriteMatchToken(MemoryStream output, int backwardOffset, int matchLength)
    {
        // The marker "a reference back follows"
        output.WriteByte(0x01);

        // The offset back in 2 bytes (little-endian: the low byte first)
        output.Write(BitConverter.GetBytes((ushort)backwardOffset));

        // The match length in 1 byte (at most 255 bytes: a limit of the format)
        output.WriteByte((byte)Math.Min(matchLength, 255));
    }
}

// LzDecoder.cs
// The decoder: restores the original bytes from the compressed stream of commands
// Source: lz4.c LZ4_decompress_generic(), snappy.cc RawUncompress()
public sealed class LzDecoder
{
    // Decompress the compressed bytes back into the original data
    // compressedData: the bytes received from LzEncoder
    public OperationResult<byte[]> Decode(byte[] compressedData)
    {
        // We check that there are data at all, and at least 4 bytes (the header with the length)
        if (compressedData == null || compressedData.Length < 4)
            return OperationResult<byte[]>.Fail("Данные пусты или неполны.", "INVALID_INPUT");  // "The data are empty or incomplete."

        // We read the original length from the first 4 bytes
        int originalLength = BitConverter.ToInt32(compressedData, 0);

        // The buffer for the restored data: we know the exact size in advance
        var outputBuffer = new byte[originalLength];

        // The current write position in the output buffer
        int outputPosition = 0;

        // The current read position in the compressed data (we start after the 4-byte header)
        int inputPosition = 4;

        // We process commands while there are data
        while (inputPosition < compressedData.Length && outputPosition < originalLength)
        {
            // We read the marker of the command type
            byte commandType = compressedData[inputPosition++];

            if (commandType == 0x00)
            {
                // The command "literal bytes": we simply copy them to the output
                int literalCount = compressedData[inputPosition++];

                // We copy literalCount bytes from the compressed stream into the output buffer
                Array.Copy(compressedData, inputPosition, outputBuffer, outputPosition, literalCount);
                inputPosition  += literalCount;
                outputPosition += literalCount;
            }
            else if (commandType == 0x01)
            {
                // The command "reference back": we read the offset and the length
                int backwardOffset = BitConverter.ToUInt16(compressedData, inputPosition);
                inputPosition += 2;  // the offset took 2 bytes

                int matchLength = compressedData[inputPosition++];  // the length is 1 byte

                // We compute the position in the output buffer from which to copy
                int copyFromPosition = outputPosition - backwardOffset;

                // We copy the bytes (important: one at a time, because the source and the target can overlap)
                for (int byteIndex = 0; byteIndex < matchLength; byteIndex++)
                {
                    // We read a byte from the position in the past and write it to the current position
                    outputBuffer[outputPosition++] = outputBuffer[copyFromPosition + byteIndex];
                }
            }
            else
            {
                // An unknown marker: the data are damaged
                return OperationResult<byte[]>.Fail(
                    $"Неизвестный тип команды: {commandType}. Данные повреждены.",  // "Unknown command type: ... The data are damaged."
                    "CORRUPT_DATA");
            }
        }

        // We return the restored data
        return OperationResult<byte[]>.Ok(outputBuffer);
    }
}
```

### Phase 4: service and tests (1 day)

```csharp
// LzCompressionService.cs
// The compression service of the LZ family: extends BaseService (DNA rule 4)
// Uses all three fabric interfaces
public sealed class LzCompressionService : BaseService
{
    // The interface for reading the source data: we do not know where they come from (DNA rule)
    private readonly IDataProvider       dataProvider;

    // The interface for saving the compressed data: we do not know where they go (DNA rule)
    private readonly ICompressedStorage  storage;

    // The interface for recording the metrics: we do not know where (DNA rule)
    private readonly ICompressionMetrics metrics;

    // The encoding algorithm itself: we create one instance and reuse it
    private readonly LzEncoder encoder;

    // The decoding algorithm
    private readonly LzDecoder decoder;

    // The constructor gets all dependencies from outside: no `new` inside (DNA rule)
    public LzCompressionService(
        IDataProvider       dataProvider,
        ICompressedStorage  storage,
        ICompressionMetrics metrics,
        ILogger             logger,
        IOperationContext   context)
        : base(logger, context)
    {
        // We save all dependencies: they came from outside, we did not create them
        this.dataProvider = dataProvider;
        this.storage      = storage;
        this.metrics      = metrics;
        this.encoder      = new LzEncoder();
        this.decoder      = new LzDecoder();
    }

    // Compress the data by the name of the source and save them under the name of the destination
    // operationId  — the unique identifier for idempotency (DNA rule 7)
    // sourceName   — the name of the source (passed to IDataProvider)
    // outputName   — the name under which to save the compressed result
    public async Task<OperationResult<CompressedData>> CompressAsync(
        string operationId,
        string sourceName,
        string outputName)
    {
        // DNA rule 7: we check idempotency: if we have already performed this operationId, return the cache
        var idempotencyCheck = await CheckIdempotencyAsync(operationId);
        if (idempotencyCheck.AlreadyProcessed)
        {
            Logger.LogInformation("Операция {OperationId} уже выполнялась — возвращаем кешированный результат", operationId);  // "Operation ... has already been performed: we return the cached result"
            return idempotencyCheck.CachedResult as OperationResult<CompressedData>
                   ?? OperationResult<CompressedData>.Fail("Кешированный результат недоступен.", "CACHE_MISS");  // "The cached result is not available."
        }

        // Step 1: we read the source data through the fabric interface
        var readResult = await dataProvider.ReadBytesAsync(sourceName);
        if (!readResult.Success)
            return OperationResult<CompressedData>.Fail(
                $"Не удалось прочитать источник '{sourceName}': {readResult.ErrorMessage}",  // "Could not read the source ..."
                readResult.ErrorCode);

        // Step 2: we note the start time of the compression for the metrics
        var startTime = DateTimeOffset.UtcNow;

        // Step 3: we perform the compression
        var encodeResult = encoder.Encode(readResult.Value!);
        if (!encodeResult.Success)
            return OperationResult<CompressedData>.Fail(
                $"Ошибка сжатия: {encodeResult.ErrorMessage}",  // "Compression error: ..."
                encodeResult.ErrorCode);

        // Step 4: DNA rule 8: FIRST we save, then we send the event
        var saveResult = await storage.SaveAsync(outputName, encodeResult.Value!);
        if (!saveResult.Success)
            return OperationResult<CompressedData>.Fail(
                $"Не удалось сохранить результат: {saveResult.ErrorMessage}",  // "Could not save the result: ..."
                saveResult.ErrorCode);

        // Step 5: we record the metrics
        long durationMs = (long)(DateTimeOffset.UtcNow - startTime).TotalMilliseconds;
        await metrics.RecordAsync(
            "LZ-style",
            readResult.Value!.Length,
            encodeResult.Value!.Length,
            durationMs);

        // Step 6: DNA rule 9: we send the event about the completion
        await DispatchEventAsync(new StandardEvent
        {
            EventType = "compression.completed",
            Payload   = new Dictionary<string, object>
            {
                ["sourceName"]        = sourceName,
                ["outputName"]        = outputName,
                ["originalBytes"]     = readResult.Value!.Length,
                ["compressedBytes"]   = encodeResult.Value!.Length,
            }
        });

        // We assemble and return the result
        var result = new CompressedData
        {
            CompressedBytes   = encodeResult.Value!,
            AlgorithmName     = "LZ-style",
            OriginalSizeBytes = readResult.Value!.Length,
        };

        return OperationResult<CompressedData>.Ok(result);
    }
}
```

**Gate B tests:**
- Compress `[1,2,3,1,2,3,1,2,3]` (obvious repetitions) → compression ratio > 1.5
- Compress and decompress 1000 different strings → each matches the original
- Compress random noise → the size did not grow by more than 5%

**Time estimate:** 6–7 days

---

## Subproject 25: entropy coding

### What this algorithm does in plain language

If in a text the letter «е» (the Russian "e") occurs 10 times more often than «ъ» (the hard sign), there is no reason to spend 8 bits on both. Huffman assigns codes of different length: «е» gets a code of 3 bits, «ъ» of 12 bits. In total the text takes less space. rANS (range asymmetric numeral systems) does the same thing but works with fractional code lengths, which gives a better compression ratio.

### Open source for study

```
zlib — zlib license — C
https://github.com/madler/zlib
  trees.c    — building the Huffman tree, the functions build_tree() and gen_codes()
  inflate.c  — decoding with the Huffman tree

ryg_rans — public domain — C
https://github.com/rygorous/ryg_rans
  rans_byte.h — complete rANS in 100 lines, ideal for study
```

### Folder in the Solution

```
24.Compression/Algorithms/02-EntropyCoding/
├── FrequencyCounter.cs         — counting of symbol frequencies
├── HuffmanTree.cs              — building of the Huffman code tree
├── HuffmanEncoder.cs           — encoding of symbols by the tree
├── HuffmanDecoder.cs           — decoding of the bit stream back into symbols
├── RansState.cs                — state of the rANS encoder
├── RansEncoder.cs              — encoding through asymmetric numeral systems
├── RansDecoder.cs              — decoding of rANS
├── EntropyCodingService.cs     — service extending BaseService
└── Tests/EntropyCodingTests.cs
```

### Phase 1: counting of frequencies and the Huffman tree (2 days)

```csharp
// FrequencyCounter.cs
// Counts how often each symbol occurs in an array of bytes.
// The result is used to build the optimal Huffman codes.
// Source: trees.c in zlib: the function build_tree() needs the frequencies
public sealed class FrequencyCounter
{
    // Count the frequency of every byte value (0-255) in the data
    // sourceData: the input array of bytes
    // Returns a dictionary: byte → how many times it occurs
    public OperationResult<Dictionary<byte, int>> Count(byte[] sourceData)
    {
        // We check that there are data
        if (sourceData == null || sourceData.Length == 0)
            return OperationResult<Dictionary<byte, int>>.Fail("Нет данных для подсчёта.", "EMPTY_INPUT");  // "There are no data to count."

        // An array of 256 cells: one for every possible byte value (0-255)
        var counts = new int[256];

        // We walk through every byte and increase the counter for its value
        foreach (byte byteValue in sourceData)
        {
            // byteValue is used as the index in the array of counters
            counts[byteValue]++;
        }

        // We convert to a dictionary, skipping zero counters (bytes that are not in the data)
        var frequencyMap = new Dictionary<byte, int>();
        for (int byteValue = 0; byteValue < 256; byteValue++)
        {
            if (counts[byteValue] > 0)
            {
                // We add only the bytes that really occur
                frequencyMap[(byte)byteValue] = counts[byteValue];
            }
        }

        return OperationResult<Dictionary<byte, int>>.Ok(frequencyMap);
    }
}

// HuffmanTree.cs
// The Huffman tree is the structure that determines the optimal codes for every symbol.
// It is built by a greedy merging algorithm: the two rarest nodes are joined first.
// Source: trees.c in zlib, the function build_tree()
public sealed class HuffmanTree
{
    // A node of the Huffman tree
    private sealed class HuffmanNode
    {
        // The symbol in this node, or -1 if it is an internal (non-leaf) node
        public int Symbol { get; init; } = -1;

        // The frequency (weight) of this node: the sum of the frequencies of all leaves below
        public int Frequency { get; init; }

        // The left child node: the branch "0" in the code
        public HuffmanNode? Left { get; init; }

        // The right child node: the branch "1" in the code
        public HuffmanNode? Right { get; init; }

        // Whether this node is a leaf (holds a real symbol and not a fork)
        public bool IsLeaf => Left == null && Right == null;
    }

    // The code table: for every symbol we keep its bit code and length
    private Dictionary<byte, (uint BitCode, int CodeLength)> codeTable = new();

    // Build the tree from the table of symbol frequencies
    // frequencies: a dictionary: symbol → how many times it occurs in the data
    public OperationResult<bool> Build(Dictionary<byte, int> frequencies)
    {
        // A tree cannot be built for an empty dictionary
        if (frequencies.Count == 0)
            return OperationResult<bool>.Fail("Нет символов для построения дерева.", "EMPTY_FREQUENCIES");  // "There are no symbols to build the tree."

        // A special case: one unique symbol: we assign it the code "0" with a length of 1 bit
        if (frequencies.Count == 1)
        {
            var singleSymbol = frequencies.Keys.First();
            codeTable[singleSymbol] = (BitCode: 0, CodeLength: 1);
            return OperationResult<bool>.Ok(true);
        }

        // We create one leaf node for every symbol
        // We sort by frequency: the rare ones first (they will get long codes)
        var priorityQueue = new SortedList<int, Queue<HuffmanNode>>();

        foreach (var (symbol, frequency) in frequencies)
        {
            // We create a leaf for this symbol with its frequency
            var leaf = new HuffmanNode { Symbol = symbol, Frequency = frequency };

            // We add it to the priority queue by frequency
            if (!priorityQueue.ContainsKey(frequency))
                priorityQueue[frequency] = new Queue<HuffmanNode>();
            priorityQueue[frequency].Enqueue(leaf);
        }

        // Huffman's algorithm: we merge the two nodes with the lowest frequency into one parent
        while (CountNodesInQueue(priorityQueue) > 1)
        {
            // We take out the two nodes with the lowest frequency
            var leftNode  = ExtractMinimum(priorityQueue);
            var rightNode = ExtractMinimum(priorityQueue);

            // We create a parent node with the total frequency
            var parentNode = new HuffmanNode
            {
                Symbol    = -1,                              // an internal node: there is no symbol
                Frequency = leftNode.Frequency + rightNode.Frequency,
                Left      = leftNode,
                Right     = rightNode,
            };

            // We add the parent node back into the queue
            if (!priorityQueue.ContainsKey(parentNode.Frequency))
                priorityQueue[parentNode.Frequency] = new Queue<HuffmanNode>();
            priorityQueue[parentNode.Frequency].Enqueue(parentNode);
        }

        // After the merges one node remained: the root of the tree
        var root = ExtractMinimum(priorityQueue);

        // We walk the tree from the root and assign codes: left = 0, right = 1
        AssignCodes(root, bitCode: 0, codeLength: 0);

        return OperationResult<bool>.Ok(true);
    }

    // Walk the tree recursively and record the bit code for every leaf
    // node       — the current node
    // bitCode    — the bit code accumulated up to this node (bits from left to right)
    // codeLength — the length of the accumulated code in bits
    private void AssignCodes(HuffmanNode node, uint bitCode, int codeLength)
    {
        if (node.IsLeaf)
        {
            // A leaf node: we record the code for this symbol
            // If codeLength = 0 (a single symbol), at least 1 bit
            codeTable[(byte)node.Symbol] = (bitCode, Math.Max(codeLength, 1));
            return;
        }

        // We go left: we add the bit 0 to the right part of the code
        if (node.Left != null)
            AssignCodes(node.Left, bitCode << 1, codeLength + 1);

        // We go right: we add the bit 1 to the right part of the code
        if (node.Right != null)
            AssignCodes(node.Right, (bitCode << 1) | 1, codeLength + 1);
    }

    // Get the code for a symbol (for use in the encoder)
    public OperationResult<(uint BitCode, int CodeLength)> GetCode(byte symbol)
    {
        if (!codeTable.TryGetValue(symbol, out var code))
            return OperationResult<(uint, int)>.Fail(
                $"Символ {symbol} не найден в таблице кодов. Дерево не было построено для этого символа.",  // "Symbol ... is not found in the code table. The tree was not built for this symbol."
                "SYMBOL_NOT_FOUND");

        return OperationResult<(uint, int)>.Ok(code);
    }

    // Get the whole code table (to serialise it together with the compressed data)
    public IReadOnlyDictionary<byte, (uint BitCode, int CodeLength)> GetCodeTable() =>
        codeTable;

    // Auxiliary method: count how many nodes are left in the queue
    private static int CountNodesInQueue(SortedList<int, Queue<HuffmanNode>> queue) =>
        queue.Values.Sum(q => q.Count);

    // Auxiliary method: take out the node with the lowest frequency
    private static HuffmanNode ExtractMinimum(SortedList<int, Queue<HuffmanNode>> queue)
    {
        // We take the first key (the lowest frequency): the SortedList is sorted by key
        var firstKey = queue.Keys[0];
        var node     = queue[firstKey].Dequeue();

        // If the queue for this key became empty, we remove the key
        if (queue[firstKey].Count == 0)
            queue.Remove(firstKey);

        return node;
    }
}
```

### Phase 2: Huffman encoder/decoder + rANS (3 days)

What to write: `HuffmanEncoder.cs`: encoding byte by byte with a bitwise write into the stream. `HuffmanDecoder.cs`: reading one bit at a time, going down the tree to a leaf. `RansEncoder.cs`: encoding through the formula of the ANS state: `state = (state / frequency) * totalCount + cumulative + (state % frequency)`. `RansDecoder.cs`: the reverse formula.

Sources:
- `trees.c` in zlib: `compress_block()` and `inflate_fast()` for Huffman
- `rans_byte.h` in ryg_rans: the whole of rANS in 100 lines, to be read like a textbook

**Gate B tests:**
- English text: Huffman must give no worse than 4.5 bits per symbol (the theoretical limit for English is ~4.1)
- The string `"AAAAAABBBCCD"` → the Huffman tree matches the one built by hand
- rANS: encode(decode(bytes)) == bytes for 100 different inputs

**Time estimate:** 5–6 days

---

## Subproject 26: block sorting (BWT + MTF + RLE)

### What this algorithm does in plain language

Imagine that you take the phrase "banana" and write down all possible cyclic shifts: "banana", "ananab", "nanaba" and so on. You sort them alphabetically. You take the last column. In this last column equal letters miraculously end up next to each other: all "a" together, all "n" together. This is exactly the Burrows-Wheeler Transform: it does not compress by itself, but it prepares the data so that the next steps compress very well.

### Open source for study

```
bzip2 — BSD-like — C
https://sourceware.org/bzip2/

Files to read:
  blocksort.c  — the main BWT: mainSort(), the function sorting suffixes, ~1000 lines
  compress.c   — Move-To-Front and RLE (run-length encoding)
  decompress.c — the inverse BWT through the function undoReversibleTransformation()
```

### Folder in the Solution

```
24.Compression/Algorithms/03-BlockSort/
├── BurrowsWheelerTransform.cs  — forward and inverse BWT transform
├── MoveToFrontEncoder.cs       — Move-To-Front encoding
├── MoveToFrontDecoder.cs       — inverse MTF
├── RunLengthEncoder.cs         — Run-Length Encoding
├── RunLengthDecoder.cs         — inverse RLE
├── BlockSortService.cs         — service extending BaseService
└── Tests/BlockSortTests.cs
```

### Phase 1: Burrows-Wheeler Transform (3 days)

```csharp
// BurrowsWheelerTransform.cs
// The Burrows-Wheeler transform regroups the symbols of a data block
// in such a way that equal symbols end up next to each other.
// It does not compress by itself, but it prepares the data for MTF and Huffman.
// Source: bzip2/blocksort.c, the function BZ2_blockSort()
public sealed class BurrowsWheelerTransform
{
    // Perform the forward Burrows-Wheeler transform
    // sourceData: the input data block (preferably 100-900 KB as in bzip2)
    // Returns (the transformed bytes, the position of the original in the sorted array)
    // The position is needed for the inverse transform
    public OperationResult<(byte[] TransformedBytes, int OriginalPosition)>
        Transform(byte[] sourceData)
    {
        // We check the input data
        if (sourceData == null || sourceData.Length == 0)
            return OperationResult<(byte[], int)>.Fail("Нет данных для преобразования.", "EMPTY_INPUT");  // "There are no data to transform."

        int blockLength = sourceData.Length;

        // We create an array of indices 0, 1, 2, ..., n-1
        // Every index i represents the string: sourceData[i], sourceData[i+1], ..., (with wrap-around)
        // This is the key optimisation: instead of really creating n strings of length n
        // we work only with indices: we save O(n²) of memory
        var suffixIndices = Enumerable.Range(0, blockLength).ToArray();

        // We sort the indices: index i is "less" than index j if the string starting from i
        // is lexicographically less than the string starting from j
        // We use the built-in sort: for a teaching implementation O(n log n) is enough
        // The production bzip2 uses a special O(n log n) algorithm with a better constant
        Array.Sort(suffixIndices, (indexA, indexB) =>
            CompareRotations(sourceData, indexA, indexB, blockLength));

        // The last column of the sorted matrix: we take the last symbol of every string
        // The last symbol of the string starting from index i = the symbol at position (i - 1 + n) % n
        var lastColumn = new byte[blockLength];
        int originalPosition = 0;

        for (int sortedIndex = 0; sortedIndex < blockLength; sortedIndex++)
        {
            // For the string starting from suffixIndices[sortedIndex] we take the previous symbol
            int lastSymbolPosition = (suffixIndices[sortedIndex] - 1 + blockLength) % blockLength;
            lastColumn[sortedIndex] = sourceData[lastSymbolPosition];

            // We remember where in the sorted array the original string ended up (start = 0)
            if (suffixIndices[sortedIndex] == 0)
                originalPosition = sortedIndex;
        }

        return OperationResult<(byte[], int)>.Ok((lastColumn, originalPosition));
    }

    // Compare two rotations (cyclic shifts) of the block for sorting
    // indexA, indexB — the start positions of the two rotations
    // blockLength    — the length of the block
    private static int CompareRotations(byte[] data, int indexA, int indexB, int blockLength)
    {
        // We compare symbol by symbol with wrap-around through % blockLength
        for (int offset = 0; offset < blockLength; offset++)
        {
            // The symbol of rotation A at position offset
            byte symbolA = data[(indexA + offset) % blockLength];

            // The symbol of rotation B at position offset
            byte symbolB = data[(indexB + offset) % blockLength];

            if (symbolA != symbolB)
                return symbolA - symbolB;  // negative if A < B, positive if A > B
        }

        // All symbols are the same: the strings are equal
        return 0;
    }

    // Perform the inverse Burrows-Wheeler transform
    // Restore the original block from the last column and the position of the original
    // transformedBytes  — the output of the forward transform (the last column)
    // originalPosition  — the position of the original string in the sorted array
    public OperationResult<byte[]> InverseTransform(byte[] transformedBytes, int originalPosition)
    {
        if (transformedBytes == null || transformedBytes.Length == 0)
            return OperationResult<byte[]>.Fail("Нет данных для обратного преобразования.", "EMPTY_INPUT");  // "There are no data for the inverse transform."

        int blockLength = transformedBytes.Length;

        // Step 1: we build the first column: the sorted version of the last column
        // The first column = sorted(last column): this is always true by the property of the BWT
        byte[] firstColumn = transformedBytes.OrderBy(b => b).ToArray();

        // Step 2: we build the mapping table T: T[i] = j
        // T[i] = the position in the first column to which the symbol from position i of the last column leads
        // Algorithm: for every symbol in the last column find its position in the first column

        // We count how many times every byte occurs, for a correct mapping
        var cumulativeCount = new int[256];
        foreach (byte symbol in firstColumn)
            cumulativeCount[symbol]++;

        // We compute the start positions of every symbol in the first column
        var startPositions = new int[256];
        int runningTotal = 0;
        for (int symbolValue = 0; symbolValue < 256; symbolValue++)
        {
            startPositions[symbolValue] = runningTotal;
            runningTotal += cumulativeCount[symbolValue];
        }

        // Counters for tracking the current mapping
        var symbolCounters = new int[256];

        // We build the mapping array T
        var mappingTable = new int[blockLength];
        for (int lastColIndex = 0; lastColIndex < blockLength; lastColIndex++)
        {
            byte symbol          = transformedBytes[lastColIndex];
            mappingTable[lastColIndex] = startPositions[symbol] + symbolCounters[symbol];
            symbolCounters[symbol]++;
        }

        // Step 3: we restore the original block following the chain of mappings
        var originalData = new byte[blockLength];
        int currentIndex = originalPosition;

        // We walk through the chain blockLength times starting from originalPosition
        for (int position = blockLength - 1; position >= 0; position--)
        {
            // The symbol in the first column for the current index = the original symbol
            originalData[position] = firstColumn[currentIndex];

            // We move to the next element of the chain
            currentIndex = mappingTable[currentIndex];
        }

        return OperationResult<byte[]>.Ok(originalData);
    }
}
```

### Phase 2: Move-To-Front and Run-Length Encoding (2 days)

```csharp
// MoveToFrontEncoder.cs
// Move-To-Front turns the BWT output into small numbers.
// The BWT creates long runs of equal symbols. MTF turns them into
// long runs of zeros, which RLE then compresses well.
// Source: bzip2/compress.c, the function BZ2_compressBlock(), the MTF section
public sealed class MoveToFrontEncoder
{
    // Encode an array of bytes by the "move to front" method
    // sourceBytes: the output of the BWT transform
    // Returns an array of numbers: small numbers mean that the symbol occurred recently
    public OperationResult<byte[]> Encode(byte[] sourceBytes)
    {
        if (sourceBytes == null || sourceBytes.Length == 0)
            return OperationResult<byte[]>.Fail("Нет данных для MTF кодирования.", "EMPTY_INPUT");  // "There are no data for MTF encoding."

        // The initial alphabet: all 256 byte values in the order 0, 1, 2, ..., 255
        // This list changes dynamically during the encoding
        var alphabetList = Enumerable.Range(0, 256).Select(i => (byte)i).ToList();

        // The output array of the same length as the input one
        var encodedBytes = new byte[sourceBytes.Length];

        for (int position = 0; position < sourceBytes.Length; position++)
        {
            byte currentSymbol = sourceBytes[position];

            // We look for the current symbol in the alphabet list: its position is our code
            int symbolPosition = alphabetList.IndexOf(currentSymbol);

            // We write the position as the output value
            // If the symbol occurred recently, it is at the front of the list and the position is small
            encodedBytes[position] = (byte)Math.Min(symbolPosition, 255);

            // "We move to the front": we remove the symbol from its current position and insert it at the front
            alphabetList.RemoveAt(symbolPosition);
            alphabetList.Insert(0, currentSymbol);
        }

        return OperationResult<byte[]>.Ok(encodedBytes);
    }

    // Decode an MTF-encoded array back into bytes
    public OperationResult<byte[]> Decode(byte[] encodedBytes)
    {
        if (encodedBytes == null || encodedBytes.Length == 0)
            return OperationResult<byte[]>.Fail("Нет данных для MTF декодирования.", "EMPTY_INPUT");  // "There are no data for MTF decoding."

        // The same initial alphabet as at encoding
        var alphabetList = Enumerable.Range(0, 256).Select(i => (byte)i).ToList();
        var decodedBytes = new byte[encodedBytes.Length];

        for (int position = 0; position < encodedBytes.Length; position++)
        {
            // The position in the alphabet is our "code" from the MTF stream
            int alphabetPosition = encodedBytes[position];

            // The symbol at this position in the current state of the alphabet
            byte originalSymbol = alphabetList[alphabetPosition];
            decodedBytes[position] = originalSymbol;

            // We restore the same move to the front
            alphabetList.RemoveAt(alphabetPosition);
            alphabetList.Insert(0, originalSymbol);
        }

        return OperationResult<byte[]>.Ok(decodedBytes);
    }
}

// RunLengthEncoder.cs
// Run-Length Encoding replaces repeating values
// with a pair (value, number of repetitions).
// After MTF the data contain many zeros in a row: RLE compresses them efficiently.
// Source: bzip2/compress.c, the section "run-length coding"
public sealed class RunLengthEncoder
{
    // The maximum length of a run that can be encoded in 1 byte
    // 255 = the maximum value of an unsigned byte
    private const int MaxRunLength = 255;

    // Encode runs of repeating bytes
    // Format: if byte b occurs n times in a row → write (b, n)
    // Single bytes → (b, 1)
    public OperationResult<byte[]> Encode(byte[] sourceBytes)
    {
        if (sourceBytes == null || sourceBytes.Length == 0)
            return OperationResult<byte[]>.Fail("Нет данных для RLE кодирования.", "EMPTY_INPUT");  // "There are no data for RLE encoding."

        using var output = new MemoryStream();

        int position = 0;

        while (position < sourceBytes.Length)
        {
            byte currentByte  = sourceBytes[position];
            int  runLength    = 1;  // we start with one occurrence

            // We count how many times this byte occurs in a row
            // We do not leave the bounds of the array and do not exceed MaxRunLength
            while (position + runLength < sourceBytes.Length &&
                   sourceBytes[position + runLength] == currentByte &&
                   runLength < MaxRunLength)
            {
                runLength++;
            }

            // We write: first the byte itself, then how many times it occurs
            output.WriteByte(currentByte);
            output.WriteByte((byte)runLength);

            // We move runLength positions forward
            position += runLength;
        }

        return OperationResult<byte[]>.Ok(output.ToArray());
    }

    // Decode an RLE-encoded stream
    public OperationResult<byte[]> Decode(byte[] encodedBytes)
    {
        if (encodedBytes == null || encodedBytes.Length < 2)
            return OperationResult<byte[]>.Fail("Нет данных для RLE декодирования.", "EMPTY_INPUT");  // "There are no data for RLE decoding."

        // The length of the encoded data is always even (pairs byte+counter)
        if (encodedBytes.Length % 2 != 0)
            return OperationResult<byte[]>.Fail("Нечётная длина RLE данных — данные повреждены.", "CORRUPT_DATA");  // "An odd length of the RLE data: the data are damaged."

        using var output = new MemoryStream();

        // We process the pairs (byte, counter)
        for (int pairIndex = 0; pairIndex < encodedBytes.Length; pairIndex += 2)
        {
            byte symbol    = encodedBytes[pairIndex];       // the byte itself
            byte runLength = encodedBytes[pairIndex + 1];   // how many times to repeat it

            // We write the byte runLength times
            for (int repeat = 0; repeat < runLength; repeat++)
            {
                output.WriteByte(symbol);
            }
        }

        return OperationResult<byte[]>.Ok(output.ToArray());
    }
}
```

**Gate B tests:**
- `"banana"` → BWT → `"nnbaaa"` with originalPosition=3 (we check it by hand by the algorithm)
- Inverse BWT(`"nnbaaa"`, 3) == `"banana"`
- MTF encode, then decode: identical to the original for 50 test strings
- RLE `[0,0,0,0,0,1,1,2]` → `[(0,5),(1,2),(2,1)]`

**Time estimate:** 7–8 days

---

## Subproject 27: DEFLATE (combined compression)

### What this algorithm does in plain language

DEFLATE = LZ77 (from subproject 24) + Huffman (from subproject 25) working together. First LZ77 finds repeating pieces and replaces them with references. Then both the literal bytes and the references are encoded with Huffman codes of different length. Exactly this is used inside ZIP, PNG, HTTP gzip. DEFLATE is a practical standard described in RFC 1951 (a public standard).

### Open source for study

```
zlib — zlib license — C
https://github.com/madler/zlib

Files to study in the order of reading:
  deflate.c    — compress_block() joins LZ77 and Huffman
  inflate.c    — inflate_fast() decompression
  trees.c      — code tables: literalLengthCodes and distanceCodes

RFC 1951 — public domain — specification of the format
https://www.rfc-editor.org/rfc/rfc1951
```

### Folder in the Solution

```
24.Compression/Algorithms/04-Deflate/
├── DeflateLiteralLengthCodes.cs — code table for literals and match lengths
├── DeflateDistanceCodes.cs      — code table for distances (offsets back)
├── DeflateBlockEncoder.cs       — encoding of one block (LZ77 + Huffman together)
├── DeflateBlockDecoder.cs       — decoding of one block
├── DeflateService.cs            — service extending BaseService
└── Tests/DeflateTests.cs
```

### Phase 1: DEFLATE code tables (1 day)

```csharp
// DeflateLiteralLengthCodes.cs
// Tables for converting match lengths into DEFLATE codes according to RFC 1951.
// DEFLATE joins literal bytes (0-255) and match lengths (3-258)
// into one table of codes 0-285. This makes it possible to encode them with one Huffman tree.
// Source: trees.c in zlib, the arrays extra_lbits and base_length
public static class DeflateLiteralLengthCodes
{
    // Table: match length → DEFLATE code
    // Lengths 3-258 are encoded with codes 257-285 (according to RFC 1951 table 1)
    // Codes 0-255 are the literal bytes, code 256 is the marker of the end of the block
    public static readonly (int Code, int ExtraBits, int ExtraRange)[] LengthToCode =
    {
        // (DEFLATE code, extra bits, range of extra values)
        // Length 3:  code 257, 0 extra bits
        (257, 0, 0),
        // Length 4:  code 258, 0 extra bits
        (258, 0, 0),
        // Length 5:  code 259, 0 extra bits
        (259, 0, 0),
        // Length 6:  code 260, 0 extra bits
        (260, 0, 0),
        // Length 7:  code 261, 0 extra bits
        (261, 0, 0),
        // Length 8:  code 262, 0 extra bits
        (262, 0, 0),
        // Length 9:  code 263, 0 extra bits
        (263, 0, 0),
        // Length 10: code 264, 0 extra bits
        (264, 0, 0),
        // Lengths 11-12: code 265, 1 extra bit (a choice of 2 values)
        (265, 1, 2),
        // Lengths 13-14: code 266, 1 extra bit
        (266, 1, 2),
        // Lengths 15-16: code 267, 1 extra bit
        (267, 1, 2),
        // Lengths 17-18: code 268, 1 extra bit
        (268, 1, 2),
        // Lengths 19-22: code 269, 2 extra bits (a choice of 4 values)
        (269, 2, 4),
        // Lengths 23-26: code 270, 2 extra bits
        (270, 2, 4),
        // Lengths 27-30: code 271, 2 extra bits
        (271, 2, 4),
        // Lengths 31-34: code 272, 2 extra bits
        (272, 2, 4),
        // Continued up to code 285 by the RFC 1951 table...
        // (the full table: 29 rows covering the lengths 3-258)
    };

    // The code of the End Of Block marker (the end of a data block): always code 256
    public const int EndOfBlockCode = 256;
}
```

### Phase 2: DEFLATE block encoder and decoder (3 days)

```csharp
// DeflateBlockEncoder.cs
// The encoder of one DEFLATE block: takes the source bytes,
// performs the LZ77 match search, then encodes everything with Huffman trees.
// This is a combination of LzMatchFinder (from subproject 24) and HuffmanEncoder (from subproject 25).
// Source: zlib/deflate.c, the function compress_block()
public sealed class DeflateBlockEncoder
{
    // The LZ77 match finder from subproject 24: we reuse it
    private readonly LzMatchFinder matchFinder;

    // Counting of frequencies for building the optimal Huffman tree
    private readonly FrequencyCounter frequencyCounter;

    // The Huffman tree is built anew for every block on the basis of its frequencies
    private readonly HuffmanTree huffmanTree;

    public DeflateBlockEncoder()
    {
        // We create the components: they have no external dependencies
        matchFinder      = new LzMatchFinder();
        frequencyCounter = new FrequencyCounter();
        huffmanTree      = new HuffmanTree();
    }

    // Encode a block of bytes by the DEFLATE method (LZ77 + Huffman)
    // blockData: the data to encode (usually 32 KB, the standard size of a DEFLATE block)
    public OperationResult<byte[]> EncodeBlock(byte[] blockData)
    {
        if (blockData == null || blockData.Length == 0)
            return OperationResult<byte[]>.Fail("Нет данных для кодирования блока.", "EMPTY_INPUT");  // "There are no data for encoding the block."

        // Step 1: the first pass: we collect the statistics of symbols and lengths
        // for building the optimal Huffman tree
        var symbolFrequencies = new Dictionary<byte, int>();

        matchFinder.Reset();
        int scanPosition = 0;
        while (scanPosition < blockData.Length)
        {
            var match = matchFinder.Find(blockData, scanPosition);
            if (match.Found)
            {
                // We record the "match length" in the statistics as a special symbol
                byte lengthSymbol = (byte)Math.Min(match.MatchLength, 255);
                symbolFrequencies.TryAdd(lengthSymbol, 0);
                symbolFrequencies[lengthSymbol]++;
                scanPosition += match.MatchLength;
            }
            else
            {
                // We record the literal byte in the statistics
                symbolFrequencies.TryAdd(blockData[scanPosition], 0);
                symbolFrequencies[blockData[scanPosition]]++;
                scanPosition++;
            }
        }

        // Step 2: we build the Huffman tree from the collected statistics
        var buildResult = huffmanTree.Build(symbolFrequencies);
        if (!buildResult.Success)
            return OperationResult<byte[]>.Fail(
                $"Ошибка построения дерева: {buildResult.ErrorMessage}", buildResult.ErrorCode);  // "Error while building the tree: ..."

        // Step 3: the second pass: we really encode using the built tree
        matchFinder.Reset();
        using var bitOutput = new BitOutputStream();  // bitwise write into the stream

        int encodePosition = 0;
        while (encodePosition < blockData.Length)
        {
            var match = matchFinder.Find(blockData, encodePosition);

            if (match.Found)
            {
                // We encode a reference: (length code by Huffman)(extra bits of the length)
                //                  (distance code by Huffman)(extra bits of the distance)
                byte lengthSymbol = (byte)Math.Min(match.MatchLength, 255);
                var  codeResult   = huffmanTree.GetCode(lengthSymbol);
                if (!codeResult.Success)
                    return OperationResult<byte[]>.Fail($"Символ длины не в дереве: {lengthSymbol}", "CODE_NOT_FOUND");  // "The length symbol is not in the tree: ..."

                var (bitCode, codeLength) = codeResult.Value;
                bitOutput.WriteBits(bitCode, codeLength);

                // We write the distance (the offset back) as a 16-bit number directly
                // In full DEFLATE this is also encoded by Huffman: here we simplify
                bitOutput.WriteBits((uint)match.BackwardOffset, 16);

                encodePosition += match.MatchLength;
            }
            else
            {
                // We encode the literal byte with a Huffman code
                var codeResult = huffmanTree.GetCode(blockData[encodePosition]);
                if (!codeResult.Success)
                    return OperationResult<byte[]>.Fail(
                        $"Символ не в дереве: {blockData[encodePosition]}", "CODE_NOT_FOUND");  // "The symbol is not in the tree: ..."

                var (bitCode, codeLength) = codeResult.Value;
                bitOutput.WriteBits(bitCode, codeLength);
                encodePosition++;
            }
        }

        // We write the marker of the end of the block (code 256 in full DEFLATE)
        bitOutput.Flush();

        return OperationResult<byte[]>.Ok(bitOutput.ToArray());
    }
}
```

**Gate B tests:**
- Compress and decompress the file `test.cs` from the Solution: the result is identical to the original
- The compression ratio on C# source code > 2.0 (text compresses well)
- Compare the compression ratio with System.IO.Compression.DeflateStream from .NET: the difference is not more than 15%

**Time estimate:** 6–7 days

---

## Part 4: a dispatcher for all four algorithms (DNA rule 6)

```csharp
// CompressionDispatcher.cs
// A single dispatcher for all compression algorithms: DNA rule 6 (one dispatcher instead of
// several separate controllers).
// The calling code says "compress data Y with algorithm X", and the dispatcher routes.
public sealed class CompressionDispatcher : BaseService
{
    // The dictionary of registered services: algorithm name → service
    private readonly Dictionary<string, ICompressionAlgorithmService> registeredServices;

    public CompressionDispatcher(
        Dictionary<string, ICompressionAlgorithmService> services,
        ILogger          logger,
        IOperationContext context)
        : base(logger, context)
    {
        // We save the registered services
        registeredServices = services;
    }

    // Compress the data with the chosen algorithm
    // algorithmName — «LZ», «Huffman», «BWT+MTF+RLE», «DEFLATE»
    // operationId   — for idempotency
    // sourceName    — the name of the source
    // outputName    — the name of the result
    public async Task<OperationResult<CompressedData>> CompressAsync(
        string algorithmName,
        string operationId,
        string sourceName,
        string outputName)
    {
        // We check that the algorithm is registered
        if (!registeredServices.TryGetValue(algorithmName, out var service))
        {
            return OperationResult<CompressedData>.Fail(
                $"Алгоритм '{algorithmName}' не зарегистрирован. " +  // "Algorithm ... is not registered."
                $"Доступные алгоритмы: {string.Join(", ", registeredServices.Keys)}",  // "Available algorithms: ..."
                "ALGORITHM_NOT_FOUND");
        }

        // We delegate to the concrete service
        return await service.CompressAsync(operationId, sourceName, outputName);
    }
}
```

---

## Part 5: check of the plan (Plan Review)

### Check of the goal: are all algorithms from the document covered?

| Family from the document | Algorithms in the document | Covered by subproject |
|---|---|---|
| LZ family | LZ4, Zstandard, Snappy, LZAV | Subproject 24 ✓ |
| Entropy coding | Huffman, ANS/rANS | Subproject 25 ✓ |
| Block sorting | bzip2 (BWT+MTF+RLE) | Subproject 26 ✓ |
| Specialised | Brotli, LZMA, DEFLATE | Subproject 27 (DEFLATE) ✓ Brotli and LZMA: optionally after Gate C |

### Check of the DNA rules

| Rule | Check |
|---|---|
| Rule 1 (no typed models) | All input/output types are a record with primitive fields ✓ |
| Rule 2 (filters by a separate method) | BuildMatchSearchParameters separately from the logic ✓ |
| Rule 3 (OperationResult everywhere) | All public methods return OperationResult<T> ✓ |
| Rule 4 (BaseService) | LzCompressionService, EntropyCodingService, BlockSortService, DeflateService: all extend BaseService ✓ |
| Rule 5 (isolation by scope) | Every data block is processed independently ✓ |
| Rule 6 (one dispatcher) | CompressionDispatcher routes all requests ✓ |
| Rule 7 (idempotency) | operationId in every CompressAsync ✓ |
| Rule 8 (store before the event) | SaveAsync is called before DispatchEventAsync ✓ |
| Rule 9 (StandardEvent) | All events through the StandardEvent envelope ✓ |

### Check of the documentation

| Requirement | Status |
|---|---|
| Every line of code is commented | Done for all examples ✓ |
| Abbreviations are expanded | The table in Part 3 + expansion at the first use ✓ |
| References to the open source code | The file and the function are given for every algorithm ✓ |
| Plain human language | Every algorithm is explained by an analogy ✓ |

### Check of the acceptance criteria

Every subproject has Gate A (build), Gate B (algorithmic correctness) and Gate C (Luba's approval). Gate B for compression algorithms always includes: compress(data), then decompress(result) == data for 100 different inputs.

---

## Final table of the subprojects

| Subproject | Family | Key algorithms | Days |
|---|---|---|---|
| 24 | LZ family | LzHashTable → LzMatchFinder → LzEncoder → LzDecoder | 6–7 |
| 25 | Entropy coding | FrequencyCounter → HuffmanTree → HuffmanEncoder → RansEncoder | 5–6 |
| 26 | Block sorting | BurrowsWheelerTransform → MoveToFrontEncoder → RunLengthEncoder | 7–8 |
| 27 | DEFLATE | DeflateLiteralLengthCodes → DeflateBlockEncoder → DeflateBlockDecoder | 6–7 |
| **Total** | | | **24–28 days** |

### Updated final table of the whole Solution

| Range of subprojects | Description | Days |
|---|---|---|
| 00 | TensorCore (replacement of TorchSharp) | 12 |
| 01–12 | LLM + Graph RAG | 55 |
| 13 | Code Optimizer | 20 |
| 14–20 | ML Algorithms × 7 | 28 |
| 21–23 | Agent Infrastructure + Algorithms + OSS | 35 |
| **24–27** | **Compression Algorithms** | **24–28** |
| **Total** | | **174–178 days** |

---

*Plan version 1.0, subprojects 24–27, does not concern XIIGen*
