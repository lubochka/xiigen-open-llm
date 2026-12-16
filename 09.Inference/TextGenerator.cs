// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

using System.Runtime.CompilerServices;
using System.Text;
using TensorCore.Core;
using Tokenizer;
using TransformerModel;

[assembly: InternalsVisibleTo("LlmFromScratch.Tests")]

namespace Inference;

public sealed record TextGenerationReceipt(string Text, int PromptTokenCount,
    int GeneratedTokenCount, string StopReason, double ElapsedMilliseconds,
    // HeldBackByteCount — how many trailing answer bytes were NOT included in the text because they
    // formed an incomplete character. Zero means the answer boundary fell exactly between
    // characters. The field is last and has a default value, so all existing
    // callers and all existing record constructions work unchanged.
    //
    // Why this field is needed. Without it, shortening the answer at the boundary would be silent: the reader
    // would see less text without knowing that some bytes were discarded. Silently losing bytes is
    // no more acceptable than returning a split character.
    int HeldBackByteCount = 0);

// Diagnostics retain copies of numbers, not a Tensor or mutable generator state.
public sealed class FirstTokenDecision
{
    internal FirstTokenDecision(float[] logits, int[] promptTokenIds, int selectedTokenId)
    {
        Logits = Array.AsReadOnly((float[])logits.Clone());
        PromptTokenIds = Array.AsReadOnly((int[])promptTokenIds.Clone());
        SelectedTokenId = selectedTokenId;
    }
    public IReadOnlyList<float> Logits { get; }
    public IReadOnlyList<int> PromptTokenIds { get; }
    public int SelectedTokenId { get; }
}

public sealed record FirstTokenGenerationResult(TextGenerationReceipt Receipt, FirstTokenDecision Decision,
    int PrefillForwardCalls, int DecodeForwardCalls, double PrefillElapsedMilliseconds);

// Autoregressive text generation.
// Prefill: all prompt tokens in a single pass.
// Decode: one token at a time, stopping at EOS or maxNewTokens.
public class TextGenerator
{
    private readonly LlmModel _model;
    private readonly BpeTokenizer _tokenizer;
    private readonly Func<int, KvCache> _cacheFactory;
    private readonly Func<Tensor, Random, float, int, float, int> _sampler;

    public TextGenerator(LlmModel model, BpeTokenizer tokenizer)
        : this(model, tokenizer, layers => new KvCache(layers))
    {
    }

    internal TextGenerator(
        LlmModel model,
        BpeTokenizer tokenizer,
        Func<int, KvCache> cacheFactory)
        : this(model, tokenizer, cacheFactory, Sampler.Sample)
    {
    }

    internal TextGenerator(
        LlmModel model,
        BpeTokenizer tokenizer,
        Func<int, KvCache> cacheFactory,
        Func<Tensor, Random, float, int, float, int> sampler)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(tokenizer);
        ArgumentNullException.ThrowIfNull(cacheFactory);
        ArgumentNullException.ThrowIfNull(sampler);

        _model = model;
        _tokenizer = tokenizer;
        _cacheFactory = cacheFactory;
        _sampler = sampler;
    }

    public string Generate(
        string prompt,
        int maxNewTokens = 200,
        float temperature = 0.8f,
        int topK = 50,
        float topP = 0.95f)
    {
        return GenerateCore(
            prompt,
            maxNewTokens,
            temperature,
            topK,
            topP,
            seed: null,
            CancellationToken.None).Text;
    }

    public string Generate(
        string prompt,
        int maxNewTokens,
        float temperature,
        int topK,
        float topP,
        CancellationToken cancellationToken)
    {
        return GenerateCore(
            prompt,
            maxNewTokens,
            temperature,
            topK,
            topP,
            seed: null,
            cancellationToken: cancellationToken).Text;
    }

    public string Generate(
        string prompt,
        int maxNewTokens,
        float temperature,
        int topK,
        float topP,
        int seed,
        CancellationToken cancellationToken)
    {
        return GenerateCore(
            prompt,
            maxNewTokens,
            temperature,
            topK,
            topP,
            seed,
            cancellationToken).Text;
    }

    public TextGenerationReceipt GenerateDetailed(string prompt, int maxNewTokens,
        float temperature, int topK, float topP, int seed, int? verifiedEosToken,
        CancellationToken cancellationToken)
        => GenerateCore(prompt, maxNewTokens, temperature, topK, topP, seed,
            cancellationToken, detailed: true, verifiedEosToken);

    // WHOLE-CHARACTER ADMISSION — EXPLICIT ENTRY POINT FOR BEHAVIOR THAT IS NOW THE DEFAULT.
    //
    // What this entry point does. It enables valid-continuation filtering BEFORE token selection: invalid
    // candidates are masked in a generator-owned copy of the logits, so a split character
    // cannot be selected at all. Trimming an incomplete tail after generation remains
    // in place as a second, independent safeguard.
    //
    // Why this is NO LONGER opt-in. Whole, readable UTF-8 output with no corrupted characters is a
    // standing project requirement, so admission is now the DEFAULT of every ordinary generation entry
    // point: the flag on GenerateCore below defaults to enabled. This entry point therefore only names
    // the same behavior explicitly at the call site. It is not a second mode and not a stronger one.
    //
    // What the earlier wording claimed here, and why it is gone. It said that switching admission on by
    // default was "a separate project-owner decision", on the grounds that the neighboring answer-boundary
    // contract needed a length limit falling inside a character in order to produce honestly shorter text
    // plus a reported count of discarded bytes. That decision has since been made: admission is the
    // default. The consequence is named instead of hidden — on the ordinary path a leading byte can no
    // longer be selected on the final step, so an answer always ends on a whole character and the
    // reported count of discarded bytes is zero. Trimming stays as defense in depth, not as the only guard.
    public string GenerateWithWholeCharacterAdmission(string prompt, int maxNewTokens,
        float temperature, int topK, float topP, int seed, CancellationToken cancellationToken)
        => GenerateCore(prompt, maxNewTokens, temperature, topK, topP, seed,
            cancellationToken, wholeCharacterAdmission: true).Text;

    // Detailed entry point with admission: the same result record as the ordinary detailed entry point,
    // so the caller supplies the end-of-answer marker as before.
    public TextGenerationReceipt GenerateDetailedWithWholeCharacterAdmission(string prompt,
        int maxNewTokens, float temperature, int topK, float topP, int seed, int? verifiedEosToken,
        CancellationToken cancellationToken)
        => GenerateCore(prompt, maxNewTokens, temperature, topK, topP, seed,
            cancellationToken, detailed: true, verifiedEosToken, wholeCharacterAdmission: true);

    // Internal entry point that additionally returns the measured admission cost. Acceptance checks need it
    // to quantify resource use instead of saying "seems inexpensive"; it does not affect selection.
    internal TextGenerationReceipt GenerateDetailedWithWholeCharacterAdmission(string prompt,
        int maxNewTokens, float temperature, int topK, float topP, int seed, int? verifiedEosToken,
        CancellationToken cancellationToken, Utf8AdmissionCost admissionCost)
        => GenerateCore(prompt, maxNewTokens, temperature, topK, topP, seed,
            cancellationToken, detailed: true, verifiedEosToken,
            wholeCharacterAdmission: true, admissionCost: admissionCost);

    // Admission uses the same forward pass and the same sampler, so this observation entry point gets the
    // ordinary receipt unchanged; it is no longer an opt-in and needs no flag of its own.
    public FirstTokenGenerationResult GenerateWithFirstDecision(string prompt, int maxNewTokens,
        float temperature, int topK, float topP, int seed, int? verifiedEosToken,
        CancellationToken cancellationToken)
    {
        if (maxNewTokens < 1) throw new ArgumentException("TEXT_GENERATOR_FIRST_DECISION_REQUIRES_TOKEN");
        var capture = new FirstDecisionCapture();
        var receipt = GenerateCore(prompt, maxNewTokens, temperature, topK, topP, seed,
            cancellationToken, detailed: true, verifiedEosToken, capture);
        return new(receipt, capture.Decision ?? throw new InvalidOperationException("TEXT_GENERATOR_FIRST_DECISION_MISSING"),
            capture.PrefillCalls, capture.DecodeCalls, capture.PrefillMilliseconds);
    }

    // Visibility is internal, not private, for the same reason GenerateCore below is: the acceptance
    // checks construct this capture themselves when they call the core directly.
    internal sealed class FirstDecisionCapture
    {
        internal FirstTokenDecision? Decision;
        internal int PrefillCalls, DecodeCalls;
        internal double PrefillMilliseconds;
    }

    // WHY THIS CORE IS internal AND NOT private. ONE REASON, NAMED EXACTLY.
    //
    // A saved experiment measured the exact answer of this generator on the route WITHOUT admission, and
    // its recorded candidate set contains an identifier whose byte is a lone UTF-8 continuation byte
    // (0xB6). Admission forbids that identifier correctly, which is the point of the default above — but
    // the recorded measurement must keep reproducing bit for bit, and a recorded measurement is never
    // rewritten to match new behavior. The acceptance check for that experiment therefore has to reach
    // the historical route explicitly, and the only way to express it is this flag.
    //
    // Nothing was added for it: no new overload and no new public entry point. Visibility of an EXISTING
    // member is widened to the assembly that already has internal access, declared by InternalsVisibleTo
    // at the top of this file. The new default behavior is still proven through the ordinary product
    // entry points, never through a surface that exists only for checks.
    internal TextGenerationReceipt GenerateCore(
        string prompt,
        int maxNewTokens,
        float temperature,
        int topK,
        float topP,
        int? seed,
        CancellationToken cancellationToken,
        bool detailed = false,
        int? verifiedEosToken = null,
        FirstDecisionCapture? firstDecision = null,
        // The whole-character admission flag comes AFTER all existing parameters and now defaults to
        // ENABLED, so every ordinary generation entry point admits whole characters only: readable UTF-8
        // output with no corrupted characters is a standing project requirement, and the default path must
        // not cut an answer in the middle of a character.
        // No entry point passes this flag as disabled any more, so the branch without admission is
        // currently unreachable from the product. The parameter is kept deliberately, not left over: the
        // internal cost-measuring entry point sets it explicitly, and a sensitivity control must be able
        // to put this default back to disabled and watch the whole-character checks turn red.
        bool wholeCharacterAdmission = true,
        // Admission-cost accounting: diagnostics that do not affect any selection.
        Utf8AdmissionCost? admissionCost = null)
    {
        var elapsed = System.Diagnostics.Stopwatch.StartNew();
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(prompt);
        if (maxNewTokens < 0)
            throw new ArgumentException("TEXT_GENERATOR_MAX_NEW_TOKENS_NEGATIVE");

        var tokenizer = _tokenizer;
        if (detailed)
        {
            using var tokenizerArtifact = new MemoryStream();
            _tokenizer.Save(tokenizerArtifact);
            tokenizer = BpeTokenizer.ValidateAndLoadCanonicalArtifact(
                tokenizerArtifact, _model.Config.VocabSize, cancellationToken);
        }

        var inputIds = tokenizer.Encode(prompt);
        cancellationToken.ThrowIfCancellationRequested();
        if (inputIds.Count == 0)
            throw new ArgumentException("TEXT_GENERATOR_PROMPT_EMPTY");
        if (inputIds.Count > _model.Config.ContextLen)
            throw new ArgumentException("TEXT_GENERATOR_PROMPT_CONTEXT_LENGTH_EXCEEDED");
        if (detailed && (inputIds.Any(id => id < 0 || id >= _model.Config.VocabSize || id >= tokenizer.VocabSize) ||
            verifiedEosToken is { } eos && (eos < 0 || eos >= _model.Config.VocabSize || eos >= tokenizer.VocabSize)))
            throw new ArgumentException("TEXT_GENERATOR_TOKEN_ID_INVALID");
        if (maxNewTokens == 0)
            return new(string.Empty, inputIds.Count, 0, "LENGTH_LIMIT", elapsed.Elapsed.TotalMilliseconds);

        long requiredContextLength = (long)inputIds.Count + maxNewTokens - 1;
        if (requiredContextLength > _model.Config.ContextLen)
            throw new ArgumentException("TEXT_GENERATOR_CONTEXT_BUDGET_EXCEEDED");

        Random random = seed.HasValue ? new Random(seed.Value) : Random.Shared;
        using var cache = _cacheFactory(_model.Config.NumLayers)
            ?? throw new InvalidOperationException("TEXT_GENERATOR_CACHE_FACTORY_RETURNED_NULL");
        cancellationToken.ThrowIfCancellationRequested();
        long prefillStarted = firstDecision is null ? 0 : System.Diagnostics.Stopwatch.GetTimestamp();
        var logits = _model.ForwardWithCache(
            IdsToTensor(inputIds),
            cache,
            cancellationToken);
        if (firstDecision is not null)
        {
            firstDecision.PrefillCalls++;
            firstDecision.PrefillMilliseconds = System.Diagnostics.Stopwatch.GetElapsedTime(prefillStarted).TotalMilliseconds;
        }
        var generated = new List<int>(maxNewTokens);
        // FIX-EOS-MARKER-01: the end-of-answer marker comes ONLY from the caller.
        //
        // Previously, the ordinary branch obtained it from the vocabulary, where it was not a designated special
        // token but was computed as the LAST ENTRY in the trained vocabulary. On
        // the measured corpus, that last entry was the ordinary word fragment
        // ` close` with ID 335, so whenever the model emitted that
        // fragment, the ordinary branch cut off the answer. Which fragment becomes the marker
        // depends on the corpus and changes with every retraining; no
        // check pinned to the old vocabulary would have caught this.
        //
        // The exact scope of the previous harm, stated explicitly: ordinary overloads
        // return only text and DISCARD the stop reason, so
        // the caller received a shorter string with no reason at all. This
        // was silent truncation, not a false explanation: the "end of answer" reason
        // is returned only by detailed overloads, where the marker is caller-supplied and
        // validated, so it is truthful there.
        //
        // The cost of the change is stated in advance: until the caller supplies a marker,
        // answers reach the length limit, consuming more
        // CPU time. This does not remove an early-termination capability —
        // the previous termination triggered on an arbitrary word fragment and
        // only appeared to be a capability. Both branches now behave identically:
        // a caller-supplied marker or none.
        int? eosToken = verifiedEosToken;

        // WHOLE-CHARACTER ADMISSION: vocabulary snapshot and ANSWER byte state.
        //
        // The snapshot is taken ONCE for the entire generation, not at every step; otherwise, the vocabulary traversal
        // would repeat for every emitted token, needlessly increasing admission cost.
        // The snapshot comes from the SAME vocabulary used to decode the answer below, so
        // admission bytes and answer bytes cannot diverge.
        //
        // Answer byte state starts CLEAN. This is a requirement, not a simplification: validity
        // is evaluated over ANSWER bytes, while the prompt has its own parsing path and ID validation
        // above. Otherwise, an incomplete prompt suffix would silently allow the answer to begin with a
        // continuation byte.
        Utf8TokenByteSnapshot? admissionSnapshot = null;
        Utf8AnswerByteState? answerBytes = null;
        // Candidate-decision buffer: allocated once and reused at every step.
        bool[]? admittedCandidates = null;
        if (wholeCharacterAdmission)
        {
            // One vocabulary traversal for the entire generation.
            admissionSnapshot = Utf8TokenByteSnapshot.Create(tokenizer, cancellationToken);
            // Clean answer state: no bytes have been emitted yet.
            answerBytes = new Utf8AnswerByteState();
            if (admissionCost is not null)
            {
                // Snapshot cost is recorded from the actual construction.
                admissionCost.SnapshotBuilds++;
                admissionCost.SnapshotIdentifiersScanned = admissionSnapshot.ScannedIdentifierCount;
                admissionCost.SnapshotRetainedBytes = admissionSnapshot.RetainedByteCount;
            }
        }

        while (generated.Count < maxNewTokens)
        {
            var lastLogits = ExtractLastLogits(logits);
            float[]? firstLogits = null;
            if (firstDecision is not null && generated.Count == 0)
            {
                firstLogits = (float[])lastLogits.Data.Clone();
                if (firstLogits.Any(value => !float.IsFinite(value)))
                    throw new InvalidDataException("TEXT_GENERATOR_FIRST_LOGITS_NONFINITE");
            }
            cancellationToken.ThrowIfCancellationRequested();

            // How many answer steps remain AFTER this one. Zero means the final step: there will be no opportunity
            // to complete a started character, so an incomplete form is invalid at that step.
            var stepsRemainingAfterThis = maxNewTokens - generated.Count - 1;
            // The vector passed to the sampler. Without admission, this is EXACTLY the same object as before.
            var samplerLogits = lastLogits;
            if (wholeCharacterAdmission)
            {
                // Valid-continuation filtering happens HERE — before calling the sampler. The order
                // is unambiguous: first character admission, then the existing temperature, candidate-count
                // filter, and cumulative-probability filter inside the sampler.
                samplerLogits = AdmitWholeCharacterCandidates(lastLogits, admissionSnapshot!,
                    answerBytes!, eosToken, stepsRemainingAfterThis, ref admittedCandidates, admissionCost);
            }

            int nextToken = _sampler(samplerLogits, random, temperature, topK, topP);
            // The sampler is called exactly once per step, as before: admission adds no calls,
            // and therefore no additional random draws.
            if (admissionCost is not null) admissionCost.SamplerInvocations++;
            // First-step diagnostics record the ORIGINAL numbers before masking and, separately,
            // the admitted winner. Masked logits are not substituted for the measured
            // distribution.
            if (firstLogits is not null)
                firstDecision!.Decision = new(firstLogits, inputIds.ToArray(), nextToken);
            cancellationToken.ThrowIfCancellationRequested();
            if (detailed && (nextToken < 0 || nextToken >= _model.Config.VocabSize || nextToken >= tokenizer.VocabSize))
                throw new ArgumentException("TEXT_GENERATOR_TOKEN_ID_INVALID");

            if (wholeCharacterAdmission)
            {
                // RECHECK THE SELECTED ID BEFORE APPENDING.
                //
                // Why this is needed when invalid candidates are already masked. The sampler is
                // a replaceable dependency: an erroneous or test sampler may return
                // an ID that was not admitted by the mask. Without this check, such a sampler would bypass
                // the condition and a split character could enter the answer again. The check occurs BEFORE
                // appending, so an invalid ID cannot corrupt answer state.
                var chosenBytes = RequireAdmittedChoice(admissionSnapshot!, answerBytes!, nextToken,
                    eosToken, stepsRemainingAfterThis);
                // The choice is accepted: only now do its bytes enter answer state.
                answerBytes!.Append(chosenBytes);
            }

            generated.Add(nextToken);

            if (nextToken == eosToken || generated.Count == maxNewTokens)
                break;

            cancellationToken.ThrowIfCancellationRequested();
            logits = _model.ForwardWithCache(
                IdsToTensor([nextToken]),
                cache,
                cancellationToken);
            if (firstDecision is not null) firstDecision.DecodeCalls++;
        }

        cancellationToken.ThrowIfCancellationRequested();

        // THE ANSWER BOUNDARY DOES NOT SPLIT A CHARACTER.
        //
        // What was wrong. Generation stopped by TOKEN COUNT — the condition above: an end-marker
        // token or the length limit. This tokenizer's vocabulary is byte-based, meaning
        // one token equals one byte, a Russian letter takes two tokens, and
        // a compound character takes four. Thus the length limit could fall inside a character.
        // The bytes were then converted to a string in one call, and the incomplete character became
        // a replacement character: the answer was split mid-character SILENTLY, without rejection or a trace.
        //
        // What changed. Answer bytes are obtained before conversion to a string, and only the
        // initial segment consisting entirely of complete characters enters the text. The incomplete tail
        // is excluded from the text, and its length is reported as a separate number in the result record.
        //
        // Why use a boundary rather than catch an error or substitute a question mark? Catching
        // masks the issue: it does not say that a character was split. Substituting a replacement character
        // is the current problem itself: the reader receives garbage instead of an honestly shorter answer.
        // The boundary does not split a character at all, which is a verifiable property of the bytes.
        //
        // Where this boundary now stands relative to admission. Admission is the default above, so on
        // every ordinary path the loop can no longer end on an incomplete character and the count of
        // discarded bytes below is zero. This boundary is therefore the SECOND, independent safeguard
        // rather than the only one, and it is kept precisely because it does not depend on admission:
        // it validates the bytes that were actually produced, whatever chose them.
        var generatedBytes = tokenizer.DecodeToBytes(generated);
        // Length of the initial segment consisting only of complete characters.
        var completeLength = CompleteUtf8PrefixLength(generatedBytes);
        // The string is assembled from exactly that segment, so it cannot contain a split character.
        var generatedText = Encoding.UTF8.GetString(generatedBytes, 0, completeLength);
        // Discarded bytes are counted, not assumed.
        var heldBackByteCount = generatedBytes.Length - completeLength;

        cancellationToken.ThrowIfCancellationRequested();
        return new(generatedText, inputIds.Count, generated.Count,
            eosToken.HasValue && generated[^1] == eosToken.Value ? "EOS" : "LENGTH_LIMIT",
            elapsed.Elapsed.TotalMilliseconds,
            heldBackByteCount);
    }

    // AdmitWholeCharacterCandidates creates a GENERATOR-OWNED copy of the logits with
    // invalid candidates masked by negative infinity, and passes it to the sampler.
    //
    // Why copy instead of modifying in place? The original logits vector is the model's measured
    // distribution. It must not be damaged: first-step diagnostics and finiteness
    // checks use it. The mask therefore lives in a separate array.
    private static Tensor AdmitWholeCharacterCandidates(
        Tensor lastLogits,
        Utf8TokenByteSnapshot snapshot,
        Utf8AnswerByteState answerBytes,
        int? eosToken,
        int stepsRemainingAfterThis,
        ref bool[]? admittedCandidates,
        Utf8AdmissionCost? admissionCost)
    {
        // There are exactly as many candidates as numbers in THIS model's logits vector. Vocabulary size
        // may differ, which is handled below: an ID unknown to the vocabulary
        // does not pass admission.
        var candidateCount = lastLogits.Shape.TotalElements;
        // The decision buffer is allocated once per generation and reused afterward, so
        // a step does not create a new decision array.
        if (admittedCandidates is null || admittedCandidates.Length != candidateCount)
            admittedCandidates = new bool[candidateCount];

        // Number of candidates admitted on this step.
        var admitted = 0;
        for (int identifier = 0; identifier < candidateCount; identifier++)
        {
            // Decision for one candidate. Vocabulary traversal never calls the random-number
            // generator, so admission does not change the cost of randomness.
            admittedCandidates[identifier] =
                IsAdmittedCandidate(snapshot, answerBytes, identifier, eosToken, stepsRemainingAfterThis);
            if (admittedCandidates[identifier]) admitted++;
        }

        if (admissionCost is not null)
        {
            // Step cost is recorded from actual work: how many masks were built, how many candidates
            // were examined, and how many were masked out.
            admissionCost.MaskBuilds++;
            admissionCost.CandidateClassifications += candidateCount;
            admissionCost.MaskedCandidateTotal += candidateCount - admitted;
            // Minimum admitted count across all steps: shows that a choice was always available.
            if (admitted < admissionCost.MinimumAdmittedCandidates)
                admissionCost.MinimumAdmittedCandidates = admitted;
        }

        // No valid candidates remain: rejection occurs EXPLICITLY and BEFORE the random draw, that is, before
        // the sampler and the next model forward pass. Passing an all-negative-infinity vector to the sampler
        // is forbidden: the greedy branch would return an arbitrary ID from it, effectively
        // inventing an answer, while the random branch would fail on an empty distribution inside
        // the sampler, where the reason would be obscured.
        if (admitted == 0)
            throw new InvalidOperationException("TEXT_GENERATOR_UTF8_ADMISSION_NO_CANDIDATE");

        // The mask excluded NOTHING: the sampler receives the same vector as before. This
        // returns the original object, not a copy with equal numbers, so previous
        // behavior is preserved byte for byte with no arithmetic on the values.
        if (admitted == candidateCount)
        {
            if (admissionCost is not null) admissionCost.StepsWithNothingExcluded++;
            return lastLogits;
        }

        // At least one candidate was excluded: create a generator-owned copy of the logits.
        var admittedLogits = new float[candidateCount];
        for (int identifier = 0; identifier < candidateCount; identifier++)
            // A valid candidate retains its measured value; an invalid one is masked by negative
            // infinity, which both the greedy and random sampler branches already know not to select.
            admittedLogits[identifier] = admittedCandidates[identifier]
                ? lastLogits.Data[identifier]
                : float.NegativeInfinity;

        // The vector shape is unchanged: the sampler receives exactly the same input structure as before.
        return new Tensor(admittedLogits, lastLogits.Shape);
    }

    // IsAdmittedCandidate is ONE admission rule shared by all candidates, including the end-of-answer
    // marker. There is deliberately no separate "this ID is special" branch: the end marker
    // remains admissible exactly where it is valid, and becomes inadmissible not because
    // it is an end marker but because the answer would remain incomplete at that point.
    private static bool IsAdmittedCandidate(
        Utf8TokenByteSnapshot snapshot,
        Utf8AnswerByteState answerBytes,
        int identifier,
        int? eosToken,
        int stepsRemainingAfterThis)
    {
        // An unknown ID is invalid based on the RANGE of known IDs, not the byte
        // count. The distinction matters: byte assembly silently returns zero bytes for an unknown ID,
        // so judging by byte count would make it look like it "adds nothing," allowing it through
        // admission and losing the answer without a trace.
        if (!snapshot.TryGetBytes(identifier, out var bytes)) return false;

        // The result of appending ALL this candidate's bytes and how many character bytes would
        // remain incomplete.
        var status = answerBytes.Classify(bytes, out var pendingAfterCandidate);
        // An invalid byte sequence is inadmissible at every step.
        if (status == Utf8CandidateStatus.Invalid) return false;

        // REMAINING-BUDGET RULE. An incomplete prefix is admissible only while the character
        // can still be completed. Each subsequent step adds at least one byte,
        // so missing bytes must not exceed the number of remaining steps.
        //
        // This rule GENERALIZES the final-step rule: on the final step, remaining steps equal
        // zero, requiring exactly zero missing bytes, that is, a complete form.
        // A separate "final step" branch is therefore unnecessary and would duplicate the rule.
        //
        // Why the final-step rule alone is INSUFFICIENT, quantified: a three-byte character
        // needs two continuation bytes; if its leading byte is admitted with only one step left
        // before the answer ends, there will be NO WAY to complete it on the final step — no candidate
        // will pass, yielding a rejection instead of a valid answer. This was measured: without this rule,
        // a twelve-token generation failed with the no-candidates code.
        //
        // The rule is deliberately CONSERVATIVE in one direction: it assumes one byte per step, although
        // a merged token in a trained vocabulary can supply several. Thus, on a vocabulary with
        // merges, it may reject a prefix that a merged token could complete in one step.
        // This strictness is safe — it never admits an unfinishable prefix — and
        // is stated here explicitly rather than hidden.
        if (pendingAfterCandidate > stepsRemainingAfterThis) return false;

        // A complete form is also required at the end-of-answer marker supplied by the CALLER: generation
        // stops immediately after it, however many steps remain. The vocabulary has no
        // end marker of its own, so the rule relies on the supplied value,
        // not on a vocabulary property.
        if (eosToken.HasValue && identifier == eosToken.Value)
            return status == Utf8CandidateStatus.ValidComplete;

        // Other candidates pass: the sequence is valid and can be completed within the remaining budget.
        return true;
    }

    // RequireAdmittedChoice checks the ALREADY SELECTED ID using the same rule and returns its bytes.
    // Rejection codes DIFFER because the reasons differ: they distinguish an invalid ID itself
    // from an invalid byte sequence it would form.
    private static byte[] RequireAdmittedChoice(
        Utf8TokenByteSnapshot snapshot,
        Utf8AnswerByteState answerBytes,
        int chosenIdentifier,
        int? eosToken,
        int stepsRemainingAfterThis)
    {
        // Unknown ID: a separate code, because silent emptiness is worse than rejection —
        // otherwise, the caller would not know the answer was lost.
        if (!snapshot.TryGetBytes(chosenIdentifier, out var bytes))
            throw new InvalidOperationException("TEXT_GENERATOR_UTF8_ADMISSION_IDENTIFIER_UNKNOWN");

        // EXACTLY THE SAME rule as the mask; otherwise, revalidation could allow what
        // the mask blocked, or block what it allowed.
        if (!IsAdmittedCandidate(snapshot, answerBytes, chosenIdentifier, eosToken,
                stepsRemainingAfterThis))
            throw new InvalidOperationException("TEXT_GENERATOR_UTF8_ADMISSION_SEQUENCE_INVALID");

        // The ID is valid: return its bytes so answer state is updated with exactly those bytes.
        return bytes;
    }

    // CompleteUtf8PrefixLength returns the length of the initial byte segment consisting entirely
    // of COMPLETE characters. An incomplete character's tail is not included in this length.
    //
    // How this works, in plain language. In UTF-8, a character takes one to four
    // bytes. Its first byte indicates the total count: one byte — high bit zero;
    // two bytes — high bits 110; three bytes — 1110; four bytes — 11110. All remaining bytes
    // start with 10 and have no independent meaning. It is therefore enough to walk backward from the end
    // to the first byte of the last character and compare its promised byte count with
    // the number actually remaining. If fewer remain than promised, the character is incomplete and
    // the boundary is placed before it.
    //
    // What this method does NOT solve is stated explicitly. It handles the boundary of ONE encoded character.
    // A compound sign made of several characters — a letter with a separate accent character, a flag
    // made of two regional-indicator characters, a zero-width-joiner sequence, or a variation selector —
    // can still be split at the boundary, because each of its characters is individually valid and
    // complete. This is a separate class of cases and separate work: it requires grapheme-segmentation
    // rules rather than byte validation. Surrogate pairs do not arise here at all: they belong to
    // UTF-16, while the answer boundary works with UTF-8 bytes.
    private static int CompleteUtf8PrefixLength(byte[] bytes)
    {
        // An empty answer is already complete: there is nothing to split.
        if (bytes.Length == 0)
            return 0;

        // Walk backward from the end through continuation bytes: at most three can occur consecutively.
        var index = bytes.Length - 1;
        var continuations = 0;
        while (index >= 0 && (bytes[index] & 0xC0) == 0x80 && continuations < 3)
        {
            // A continuation byte starts with bits 10 and cannot be a character's first byte.
            continuations++;
            index--;
        }

        // No leading byte was found: the entire tail is a fragment of another character.
        if (index < 0)
            return 0;

        // The last character's leading byte and the byte count it promises.
        var lead = bytes[index];
        var needed = lead < 0x80 ? 1
            : (lead & 0xE0) == 0xC0 ? 2
            : (lead & 0xF0) == 0xE0 ? 3
            : (lead & 0xF8) == 0xF0 ? 4
            : 0;

        // A byte that is neither a leading byte nor a continuation byte is corrupt
        // encoding, not a boundary. This fix does not change that case: the bytes remain as they are, and
        // string conversion handles them by its own rules.
        if (needed == 0)
            return bytes.Length;

        // How many bytes of the last character actually reached the end of the answer.
        var have = bytes.Length - index;

        // Fewer bytes than promised: the character is incomplete, so place the boundary before it.
        // Otherwise, the entire answer consists of complete characters and needs no shortening.
        return have < needed ? index : bytes.Length;
    }

    // Convert a list of tokens into a Tensor [1, seqLen]
    private static Tensor IdsToTensor(IEnumerable<int> ids)
    {
        var arr = ids.Select(i => (float)i).ToArray();
        return new Tensor(arr, new TensorShape(1, arr.Length));
    }

    // Extract the logits of the last position: [1, T, vocab] → [vocab]
    private static Tensor ExtractLastLogits(Tensor logits)
    {
        ArgumentNullException.ThrowIfNull(logits);
        if (logits.Shape.Rank != 3)
            throw new ArgumentException("TEXT_GENERATOR_LOGITS_RANK_INVALID");

        var dimensions = logits.Shape.Dimensions;
        if (dimensions[0] != 1)
            throw new ArgumentException("TEXT_GENERATOR_LOGITS_BATCH_INVALID");

        int queryLength = dimensions[1];
        if (queryLength < 1)
            throw new ArgumentException("TEXT_GENERATOR_LOGITS_QUERY_LENGTH_INVALID");

        int vocabSize = dimensions[2];
        if (vocabSize < 1)
            throw new ArgumentException("TEXT_GENERATOR_LOGITS_VOCAB_SIZE_INVALID");

        int offset = (queryLength - 1) * vocabSize;
        var data = new float[vocabSize];
        Array.Copy(logits.Data, offset, data, 0, vocabSize);
        return new Tensor(data, new TensorShape(vocabSize));
    }
}
