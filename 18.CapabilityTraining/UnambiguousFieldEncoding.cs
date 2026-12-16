// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace AgentInfrastructure.Logical;

using System.Security.Cryptography;
using System.Text;

// Unambiguous field encoding before fingerprint computation: the SOLE owner of this rule
// for both product consumers, lexical statistics for a trained corpus and the training
// material provenance guard.
//
// What was wrong. Both consumers joined material into one string using fixed
// separators and computed its fingerprint. Statistics used the control characters
// U+001F and U+001E; the guard used a newline. The separator was NOT escaped, so the same
// value within a field shifted field boundaries: two DIFFERENT materials produced the same
// byte stream and fingerprint. A newline inside question text is ordinary content,
// not a rare case, so the guard could encounter it without any forgery. The second
// half of the same defect: a missing value became an empty string, making "field
// absent" and "field empty" the same material.
//
// What changed. Each field's length is declared BEFORE its bytes, so no
// sequence within a value can be mistaken for a boundary: the reader need not look for
// a separator; it takes exactly the declared number of bytes. A missing value carries
// its own marker and therefore never matches an empty value. Length is counted in encoded BYTES,
// not characters: characters outside basic Latin use more than one byte, and counting
// characters would make the boundary approximate again. The stream's record count is included in the stream, and
// the encoding rule version is part of the result identity so that a rule change does not look like
// a content change.
//
// What this is not. This is neither encryption nor protection against forgery: the rule is public and
// reproducible. Its sole purpose is to make different material produce different bytes and
// identical material produce identical bytes.
internal static class UnambiguousFieldEncoding
{
    // Encoding rule name. It is part of the result identity, allowing a future reader
    // to distinguish a fingerprint computed under this rule from one computed under another.
    internal const string EncodingVersion = "length-prefixed-utf8-be32-sha256-v1";

    // Missing-value marker. It is separate precisely so that "field absent" never
    // matches "field empty".
    private const byte AbsentFieldTag = 0x00;

    // Present-value marker: followed by the byte length and the bytes themselves.
    private const byte PresentFieldTag = 0x01;

    // Integer marker: followed by four bytes of the value.
    private const byte CountTag = 0x02;

    // Writer for an unambiguous stream. A regular class, not a struct: it accumulates bytes, and
    // copying the accumulator by value would be a source of errors here.
    internal sealed class Writer
    {
        // Stream byte accumulator. Its fingerprint is computed in full, once.
        private readonly List<byte> _bytes = [];

        // Constructing the writer immediately records the rule version and stream purpose.
        // The purpose prevents identical fields in streams with different meanings from producing one
        // fingerprint: the corpus and training-material fingerprints remain different even for
        // the same set of strings.
        internal Writer(string purpose)
        {
            WriteField(EncodingVersion); // The encoding rule version is the first stream field.
            WriteField(purpose);         // The stream purpose is the second field.
        }

        // Write one potentially absent value.
        internal Writer WriteField(string? value)
        {
            if (value is null)
            {
                _bytes.Add(AbsentFieldTag); // An absent value carries only its marker.
                return this;                // Returning the writer allows field writes to be chained.
            }

            var utf8 = Encoding.UTF8.GetBytes(value); // Value bytes in the stream encoding.
            _bytes.Add(PresentFieldTag);              // Present-value marker.
            WriteBigEndian(utf8.Length);              // Length in BYTES, declared before the bytes themselves.
            _bytes.AddRange(utf8);                    // The value bytes themselves, exactly the declared length.
            return this;                              // Return the writer for the next field.
        }

        // Write an integer: record count, sequence number, or any countable stream quantity.
        internal Writer WriteCount(int value)
        {
            _bytes.Add(CountTag);    // The integer marker distinguishes it from a string value.
            WriteBigEndian(value);   // Four bytes from most to least significant: the order is explicit.
            return this;             // Return the writer for the next field.
        }

        // Fingerprint of the entire accumulated stream. The primitive is named explicitly: SHA-256, lowercase
        // hexadecimal representation. The platform's own hash is not used here: its
        // value need not match across processes.
        internal string Digest()
            => Convert.ToHexString(SHA256.HashData(_bytes.ToArray())).ToLowerInvariant();

        // Four integer bytes from most to least significant. The order is explicit and does not depend on
        // how the current machine stores numbers.
        private void WriteBigEndian(int value)
        {
            _bytes.Add((byte)((value >> 24) & 0xFF)); // Most significant byte.
            _bytes.Add((byte)((value >> 16) & 0xFF)); // Second byte.
            _bytes.Add((byte)((value >> 8) & 0xFF));  // Third byte.
            _bytes.Add((byte)(value & 0xFF));         // Least significant byte.
        }
    }
}
