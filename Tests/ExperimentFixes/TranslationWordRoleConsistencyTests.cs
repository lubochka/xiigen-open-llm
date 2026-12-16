// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Permanent coverage of the remainder "the roles of words are consistent with the corrected meaning"
// (the assignment FIX-124-S05, section S05 of the plan
// docs/plans/replanning-possible-diffs/fixes-based-on-experiments/
// codex-124-post107-addressed-repair-plan-2026-11-02.md; the basis is the primary
// parse of arm B of the experiment about readings and verdicts P10601, where the corrected pattern and
// signature coexisted with "файл" ("file")=VERB/IMPERATIVE and the lexeme "фай").
//
// What is checked here, in human terms. The parser determines the role of a word by its
// ending. Because of this a noun could be called an action: the suffix rule assigned the word
// "файл" ("file") to the verbs only because it
// ends in "л". Further on this wrong role spread over the whole result
// of the parse:
//
//   * the lexeme was cut to "фай", and the concept declared by the dictionary for "файл" ("file"),
//     DATA_ENTITY, disappeared from the full key altogether;
//   * the role of the word became "imperative", that is, the direct object passed itself off
//     as the command itself;
//   * the sentence pattern was turned upside down: "Он проверил файл" ("He checked the file") looked like
//     a sentence with the verb at the end, and the passive "файл проверен" ("the file is checked") like
//     an imperative one;
//   * the tags of the sentence received the past tense, the gender of the past-form
//     verb and the agreement of the subject with it, all of this invented on top of
//     a noun;
//   * all three keys of a record were assembled from these tokens, so the trained memory
//     was addressed by the false role of the word.
//
// The boundary of this remainder is named directly, and the report does not widen it:
//
//   * the raw parse's guess about the tense of an ordinary verb is NOT fixed: for
//     "Он проверяет файл" ("He checks the file") the parser still reports the past one. This is
//     pinned by a separate test of the neighbouring set
//     `TranslationVerifiedRuleTagTests`, and it is not weakened here;
//   * the protection extends only to the entities DECLARED by the dictionary.
//     An unfamiliar word ending in "л" stays the former guess of the suffix, and this is
//     pinned by a separate test below as an honest limit;
//   * the search for the subject by the words of the sentence has not changed: in an imperative
//     sentence it may still point to the direct object. This is a separate
//     mechanism of determining the gender and not the basic classification of a word's role;
//   * this remainder does not claim an improvement of translation: on the trained rows the text
//     is right both before and after the change. The basis of the admission is the logical integrity
//     of the parse and the retention of the right answers.
//
// The sensitivity to a mutation. Each decisive test below fails on
// the UNCHANGED product code on the merits: the word "файл" ("file") comes as a verb with
// the lexeme "фай" and the role of an imperative, the sentence pattern is turned upside down,
// the imperative and the passive sentences have changed places, the tags carry
// an invented past tense with the gender of the verb, and the keys of the trained record
// name two verbs where there is one verb. Failures because of a build that did not
// compile or of a missing set do not count as red.

namespace LlmFromScratch.Tests;

using System.Text;
using System.Text.Json;
using AgentInfrastructure.Logical;
using TranslationDomain;
using Xunit;

// The set of checks of the consistency of a word's role with the whole result of the parse.
public sealed class TranslationWordRoleConsistencyTests
{
    // The assignment and the attempt: the evidence directory of this work is named by them.
    private const string FixId = "FIX-124-S05";
    private const string AttemptId = "attempt-0001";

    // The direction of the parse: a Russian source, an English target.
    private const string SourceLanguage = "ru";
    private const string TargetLanguage = "en";

    // A declarative row with the direct object "файл" ("file").
    private const string StatementSource = "Он проверил файл";

    // An imperative row: the command stands first, "файл" ("file") is the direct object.
    private const string CommandSource = "проверь файл";

    // A passive row: "файл" ("file") stands first, but it is not a command.
    private const string PassiveSource = "файл проверен";

    // The word that the suffix rule assigned to a role that is not its own.
    private const string EntityWord = "файл";

    // The tag of the past tense in the spelling of the raw parse.
    private const string RawPastTense = "RU:TENSE:PAST";

    // The tag of the imperative mood of the consistent parse.
    private const string RawImperativeMood = "RU:MOOD:IMPERATIVE";

    // The beginning of the tense family and of the mood family.
    private const string RawTenseFamily = "RU:TENSE:";
    private const string RawMoodFamily = "RU:MOOD:";

    // The settings of the evidence files: a readable indentation and Russian text as it is.
    private static readonly JsonSerializerOptions ReceiptJson = new()
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    // ── Decisive test 1: a declared entity stays a thing ──────────
    [Fact]
    public void DeclaredEntity_IsNotTurnedIntoAVerbByItsLastLetter()
    {
        var tokenizer = new TranslationSemanticTokenizer();

        // One and the same word is checked in three different sentences: its role cannot
        // depend on what stands next to it.
        var observed = new List<object>();
        foreach (var source in new[] { StatementSource, CommandSource, PassiveSource })
        {
            var sequence = tokenizer.Tokenize(source, SourceLanguage);
            var entity = sequence.Tokens.Single(token =>
                string.Equals(token.Word, EntityWord, StringComparison.OrdinalIgnoreCase));

            observed.Add(new
            {
                строка = source,
                часть_речи = entity.Pos.ToString(),
                лексема = entity.Lemma,
                понятие = entity.Concept.ToString(),
                роль = entity.Role
            });
        }

        // The evidence is written BEFORE the decisive assertions, so that the detection log
        // is left by a red run too.
        WriteReceipt("word-role-of-the-declared-entity.json", new
        {
            назначение = FixId,
            попытка = AttemptId,
            объявленное_понятие_слова = SemanticConcept.DATA_ENTITY.ToString(),
            наблюдения = observed
        });

        foreach (var source in new[] { StatementSource, CommandSource, PassiveSource })
        {
            var sequence = tokenizer.Tokenize(source, SourceLanguage);
            var entity = sequence.Tokens.Single(token =>
                string.Equals(token.Word, EntityWord, StringComparison.OrdinalIgnoreCase));

            // A thing is not an action. The reference is taken from the Russian language and from
            // the declared dictionary of concepts and not from the behaviour of the code.
            Assert.Equal(TranslationPos.NOUN, entity.Pos);

            // The lexeme must stay resolvable to the declared concept:
            // cutting it to "фай" destroyed the concept silently.
            Assert.Equal(EntityWord, entity.Lemma);
            Assert.Equal(SemanticConcept.DATA_ENTITY, entity.Concept);

            // A direct object cannot be the command itself.
            Assert.NotEqual("IMPERATIVE", entity.Role);
        }
    }

    // ── Decisive test 2: the role of one word no longer rewrites the pattern ─
    [Fact]
    public void TheRoleOfOneWord_NoLongerRewritesTheSentencePattern()
    {
        var tokenizer = new TranslationSemanticTokenizer();

        var statement = tokenizer.Tokenize(StatementSource, SourceLanguage);
        var command = tokenizer.Tokenize(CommandSource, SourceLanguage);
        var passive = tokenizer.Tokenize(PassiveSource, SourceLanguage);

        WriteReceipt("sentence-pattern-of-three-readings.json", new
        {
            назначение = FixId,
            попытка = AttemptId,
            образцы = new
            {
                повествование = new { строка = StatementSource, образец = statement.Pattern.ToString() },
                повеление = new { строка = CommandSource, образец = command.Pattern.ToString() },
                страдательное = new { строка = PassiveSource, образец = passive.Pattern.ToString() }
            },
            части_речи = new
            {
                повествование = statement.Tokens.Select(token => token.Pos.ToString()),
                повеление = command.Tokens.Select(token => token.Pos.ToString()),
                страдательное = passive.Tokens.Select(token => token.Pos.ToString())
            }
        });

        // "Он проверил файл" ("He checked the file") is a subject, an action, a direct object. A direct object
        // at the end does not make the sentence a sentence with the verb at the end.
        Assert.Equal(SentencePattern.SVO, statement.Pattern);

        // "проверь файл" ("check the file") is a real imperative: the command stands first.
        Assert.Equal(SentencePattern.IMPERATIVE_V, command.Pattern);
        Assert.Equal(TranslationPos.VERB, command.Tokens[0].Pos);
        Assert.Equal("IMPERATIVE", command.Tokens[0].Role);

        // "файл проверен" ("the file is checked") is not an imperative, and not one of its words
        // receives the role of a command: the imperative and the passive are no longer
        // swapped.
        Assert.NotEqual(SentencePattern.IMPERATIVE_V, passive.Pattern);
        Assert.DoesNotContain(passive.Tokens, token => token.Role == "IMPERATIVE");
    }

    // ── Decisive test 3: there is no invented past tense any more ────────
    [Fact]
    public void NoFabricatedPastTense_IsStampedOnACommandOrOnAThing()
    {
        var tokenizer = new TranslationSemanticTokenizer();

        var command = tokenizer.Tokenize(CommandSource, SourceLanguage);
        var passive = tokenizer.Tokenize(PassiveSource, SourceLanguage);

        WriteReceipt("rule-tags-of-the-command-and-the-passive.json", new
        {
            назначение = FixId,
            попытка = AttemptId,
            повеление = new { строка = CommandSource, пометки = command.RuleTags },
            страдательное = new { строка = PassiveSource, пометки = passive.RuleTags }
        });

        // An imperative has no tense at all, so a past one must not be invented for it.
        Assert.DoesNotContain(RawPastTense, command.RuleTags);

        // The gender of a past-form verb and the agreement with it make sense only
        // with the past tense. On top of the noun "файл" ("file") they were
        // invented entirely.
        Assert.DoesNotContain(
            command.RuleTags,
            tag => tag.Contains("VERB_GENDER", StringComparison.Ordinal) ||
                   tag.Contains("_PAST_", StringComparison.Ordinal));

        // The consistent parse speaks of the imperative directly and does not stay silent.
        Assert.Contains(RawImperativeMood, command.RuleTags);

        // In the passive row the declared parse finds no verb, so
        // it attributes neither a tense nor a mood to it.
        Assert.DoesNotContain(
            passive.RuleTags,
            tag => tag.StartsWith(RawTenseFamily, StringComparison.Ordinal) ||
                   tag.StartsWith(RawMoodFamily, StringComparison.Ordinal));
    }

    // ── Decisive test 4: the keys carry the same reading as the tokens ───────────
    [Fact]
    public void TheThreeKeys_CarryTheSameReadingAsTheTokens()
    {
        var tokenizer = new TranslationSemanticTokenizer();
        var statement = tokenizer.Tokenize(StatementSource, SourceLanguage);

        // How many actions are named in the list of parts of speech of the structure key and how many
        // verbs there are in the tokens themselves: this must be one and the same number.
        var verbsInKey = VerbsNamedInStructureKey(statement);
        var verbsInTokens = statement.Tokens.Count(token => token.Pos == TranslationPos.VERB);

        WriteReceipt("keys-and-tokens-of-the-statement.json", new
        {
            назначение = FixId,
            попытка = AttemptId,
            строка = StatementSource,
            полный_ключ = statement.Signature,
            префиксный_ключ = statement.PrefixSignature,
            структурный_ключ = statement.StructureSignature,
            части_речи_в_ключе = PartsOfSpeechNamedInStructureKey(statement),
            части_речи_в_токенах = statement.Tokens.Select(token => token.Pos.ToString()),
            глаголов_в_ключе = verbsInKey,
            глаголов_в_токенах = verbsInTokens
        });

        // In "Он проверил файл" ("He checked the file") there is exactly one verb. Two was precisely the diverged
        // role of the word, written directly into the address of the trained memory.
        Assert.Equal(1, verbsInTokens);
        Assert.Equal(verbsInTokens, verbsInKey);

        // The list of parts of speech in the key must repeat the roles of the tokens word for word.
        Assert.Equal(
            statement.Tokens.Select(token => token.Pos.ToString()).ToList(),
            PartsOfSpeechNamedInStructureKey(statement));

        // The declared concept of the direct object must reach the keys: it is precisely
        // what cutting the lexeme to "фай" destroyed.
        Assert.Contains(SemanticConcept.DATA_ENTITY.ToString(), statement.Signature);
        Assert.Contains(SemanticConcept.DATA_ENTITY.ToString(), statement.PrefixSignature);

        // Each returned tag must stand both in the full and in the structure
        // key: otherwise the key describes not the answer that the tags describe.
        foreach (var tag in statement.RuleTags)
        {
            Assert.Contains(tag, statement.Signature);
            Assert.Contains(tag, statement.StructureSignature);
        }

        // The sentence pattern is the beginning of each of the three keys.
        var pattern = statement.Pattern.ToString();
        Assert.StartsWith(pattern, statement.Signature, StringComparison.Ordinal);
        Assert.StartsWith(pattern, statement.PrefixSignature, StringComparison.Ordinal);
        Assert.StartsWith(pattern, statement.StructureSignature, StringComparison.Ordinal);
    }

    // ── Decisive test 5: punctuation marks and a permutation of words ─────────────
    [Fact]
    public void PunctuationVariantsAndWordOrder_ReadTheSameWordRoles()
    {
        var tokenizer = new TranslationSemanticTokenizer();

        // Three variants of the same command: with a full stop, with a comma and with the words
        // permuted. The role of a word cannot depend on a punctuation mark.
        var variants = new[] { "Проверь файл.", "проверь, файл", "файл проверь" };

        var observed = new List<object>();
        foreach (var source in variants)
        {
            var sequence = tokenizer.Tokenize(source, SourceLanguage);
            observed.Add(new
            {
                строка = source,
                токены = sequence.Tokens.Select(token => new
                {
                    слово = token.Word,
                    часть_речи = token.Pos.ToString(),
                    лексема = token.Lemma,
                    понятие = token.Concept.ToString(),
                    роль = token.Role
                })
            });
        }

        WriteReceipt("punctuation-and-word-order-variants.json", new
        {
            назначение = FixId,
            попытка = AttemptId,
            наблюдения = observed
        });

        foreach (var source in variants)
        {
            var sequence = tokenizer.Tokenize(source, SourceLanguage);

            // The command stays an action with the role of an imperative with any order
            // of words and any punctuation mark.
            var verb = sequence.Tokens.Single(token =>
                token.Word.Contains("роверь", StringComparison.Ordinal));
            Assert.Equal(TranslationPos.VERB, verb.Pos);
            Assert.Equal("IMPERATIVE", verb.Role);

            // The direct object stays a declared thing.
            var entity = sequence.Tokens.Single(token =>
                token.Word.Contains(EntityWord, StringComparison.OrdinalIgnoreCase));
            Assert.Equal(TranslationPos.NOUN, entity.Pos);
            Assert.Equal(SemanticConcept.DATA_ENTITY, entity.Concept);
        }
    }

    // ── Decisive test 6: unsupported morphology stays unparsed ─
    [Fact]
    public void UnsupportedMorphology_IsLeftUnreadWithoutInventingATenseOrAMood()
    {
        var tokenizer = new TranslationSemanticTokenizer();

        // A negation with an imperative form of the imperfective aspect: the declared
        // parse does not support such a form and must stay silent and not invent.
        var sequence = tokenizer.Tokenize("не проверяй файл", SourceLanguage);

        WriteReceipt("unsupported-morphology-stays-unread.json", new
        {
            назначение = FixId,
            попытка = AttemptId,
            строка = "не проверяй файл",
            пометки = sequence.RuleTags,
            токены = sequence.Tokens.Select(token => new
            {
                слово = token.Word,
                часть_речи = token.Pos.ToString(),
                понятие = token.Concept.ToString(),
                роль = token.Role
            })
        });

        // Neither a tense nor a mood is attributed to an unparsed row.
        Assert.DoesNotContain(
            sequence.RuleTags,
            tag => tag.StartsWith(RawTenseFamily, StringComparison.Ordinal) ||
                   tag.StartsWith(RawMoodFamily, StringComparison.Ordinal));

        // The declared thing still stays a thing: the negation and
        // the unparsed word next to it do not change its role.
        var entity = sequence.Tokens.Single(token =>
            string.Equals(token.Word, EntityWord, StringComparison.OrdinalIgnoreCase));
        Assert.Equal(TranslationPos.NOUN, entity.Pos);
        Assert.Equal(SemanticConcept.DATA_ENTITY, entity.Concept);
    }

    // ── An honest limit: an unfamiliar word stays the former guess of the suffix ───
    [Fact]
    public void AnUndeclaredWordOnTheSameLetter_KeepsTheOldSuffixGuess()
    {
        // This limit is named directly, so that the report does not look wider than the work
        // done: the protection extends only to the entities DECLARED by the dictionary.
        // The word "журнал" ("journal") is not declared in the dictionary of concepts, so
        // the suffix rule still considers it an action. This test
        // must not be removed: it pins a boundary and not an achievement.
        var tokenizer = new TranslationSemanticTokenizer();

        var sequence = tokenizer.Tokenize("Он прочитал журнал", SourceLanguage);
        var undeclared = sequence.Tokens.Single(token =>
            token.Word.Contains("журнал", StringComparison.OrdinalIgnoreCase));

        WriteReceipt("named-limit-undeclared-word.json", new
        {
            назначение = FixId,
            попытка = AttemptId,
            строка = "Он прочитал журнал",
            слово = undeclared.Word,
            часть_речи = undeclared.Pos.ToString(),
            понятие = undeclared.Concept.ToString(),
            предел = "защита охватывает только объявленные словарём сущности"
        });

        Assert.Equal(TranslationPos.VERB, undeclared.Pos);
        Assert.Equal(SemanticConcept.UNKNOWN, undeclared.Concept);
    }

    // ── Path 1 of 3: an ordinary reading by the trained unit without training ───────────
    [Fact]
    public void OrdinaryReadPath_OfTheUntrainedUnit_GivesTheSameWordRoles()
    {
        // The trained unit without a single lesson must give out exactly the same as
        // the parse by rules gives out: there is no bypass for the role of a word here.
        var raw = new TranslationSemanticTokenizer().Tokenize(StatementSource, SourceLanguage);
        var unit = new SemanticTokenizerUnit().Tokenize(StatementSource, SourceLanguage);

        WriteReceipt("path-1-ordinary-read.json", new
        {
            назначение = FixId,
            попытка = AttemptId,
            строка = StatementSource,
            разбор_правилами = new
            {
                образец = raw.Pattern.ToString(),
                части_речи = raw.Tokens.Select(token => token.Pos.ToString()),
                структурный_ключ = raw.StructureSignature
            },
            необученная_единица = new
            {
                образец = unit.Pattern.ToString(),
                части_речи = unit.Tokens.Select(token => token.Pos.ToString()),
                структурный_ключ = unit.StructureSignature
            }
        });

        Assert.Equal(raw.Pattern, unit.Pattern);
        Assert.Equal(raw.StructureSignature, unit.StructureSignature);
        Assert.Equal(raw.Signature, unit.Signature);

        var entity = unit.Tokens.Single(token =>
            string.Equals(token.Word, EntityWord, StringComparison.OrdinalIgnoreCase));
        Assert.Equal(TranslationPos.NOUN, entity.Pos);
        Assert.Equal(SemanticConcept.DATA_ENTITY, entity.Concept);
    }

    // ── Path 2 of 3: the training ────────────────────────────────────────────────
    [Fact]
    public void TrainingPath_OfTheCorrectedRecord_AddressesTheMemoryByTheAgreedRoles()
    {
        // A correction changes the sentence pattern and the signature but takes the tokens from
        // the parse by rules. Therefore the wrong role of a word got directly into the address
        // under which the trained memory keeps the translation.
        var unit = TrainSemanticUnit(BuildBatch(StatementRow()));
        var trained = unit.Tokenize(StatementSource, SourceLanguage);

        var verbsInKey = VerbsNamedInStructureKey(trained);
        var verbsInTokens = trained.Tokens.Count(token => token.Pos == TranslationPos.VERB);

        WriteReceipt("path-2-training.json", new
        {
            назначение = FixId,
            попытка = AttemptId,
            строка = StatementSource,
            образец_исправленной_записи = trained.Pattern.ToString(),
            полный_ключ = trained.Signature,
            структурный_ключ = trained.StructureSignature,
            пометки = trained.RuleTags,
            глаголов_в_ключе = verbsInKey,
            глаголов_в_токенах = verbsInTokens,
            токены = trained.Tokens.Select(token => new
            {
                слово = token.Word,
                часть_речи = token.Pos.ToString(),
                лексема = token.Lemma,
                понятие = token.Concept.ToString(),
                роль = token.Role
            })
        });

        // The address of the trained record names one verb, because there is only one
        // in the row.
        Assert.Equal(1, verbsInTokens);
        Assert.Equal(verbsInTokens, verbsInKey);

        // The declared thing stays a thing in the corrected record too.
        var entity = trained.Tokens.Single(token =>
            string.Equals(token.Word, EntityWord, StringComparison.OrdinalIgnoreCase));
        Assert.Equal(TranslationPos.NOUN, entity.Pos);
        Assert.Equal(SemanticConcept.DATA_ENTITY, entity.Concept);
        Assert.NotEqual("IMPERATIVE", entity.Role);
    }

    // ── Path 3 of 3: loading the state from disk by a fresh object without training ──
    [Fact]
    public async Task FreshLoadPath_FromDisk_GivesTheSameWordRolesAsTheLiveObject()
    {
        // The ordinary product machine and not a constructor with a substituted flow.
        var machine = new TranslationMachine();

        var batch = BuildBatch(StatementRow());
        var train = await machine.TrainStructuredBatchAsync(batch);
        Assert.True(train.IsSuccess, train.ErrorMessage);
        Assert.Equal(batch.Examples.Count, train.Value!.RowsTrained);

        // One ordinary answer of the live object: the retention of the text is observed before
        // saving.
        var liveAnswer = await ReadThroughOrdinaryFlowAsync(machine, StatementSource);

        var checkpointPath = Path.Combine(
            Path.GetTempPath(), $"fix-124-s05-{Guid.NewGuid():N}.json");
        try
        {
            var save = await machine.SaveCheckpointAsync(checkpointPath);
            Assert.True(save.IsSuccess, save.ErrorMessage);

            var load = await TranslationMachine.LoadCheckpointAsync(checkpointPath);
            Assert.True(load.IsSuccess, load.ErrorMessage);
            var restoredMachine = load.Value!.Machine;

            // A fresh object: the restored machine is not the same reference.
            Assert.NotSame(machine, restoredMachine);

            // A fresh parser unit assembled from the state read from
            // disk. There is no training in this restoration.
            var restoredUnit = new SemanticTokenizerUnit();
            var restoredExport = restoredMachine.ExportCheckpoint();
            Assert.True(restoredExport.IsSuccess, restoredExport.ErrorMessage);
            restoredUnit.ImportCheckpoint(restoredExport.Value!.SemanticTokenizer);

            var live = new SemanticTokenizerUnit();
            var liveExport = machine.ExportCheckpoint();
            Assert.True(liveExport.IsSuccess, liveExport.ErrorMessage);
            live.ImportCheckpoint(liveExport.Value!.SemanticTokenizer);

            var liveRead = live.Tokenize(StatementSource, SourceLanguage);
            var restoredRead = restoredUnit.Tokenize(StatementSource, SourceLanguage);
            var restoredAnswer = await ReadThroughOrdinaryFlowAsync(restoredMachine, StatementSource);

            var verbsInKey = VerbsNamedInStructureKey(restoredRead);
            var verbsInTokens = restoredRead.Tokens.Count(token => token.Pos == TranslationPos.VERB);

            WriteReceipt("path-3-fresh-load.json", new
            {
                назначение = FixId,
                попытка = AttemptId,
                обучено_уроков_единиц = train.Value!.RowsTrained,
                сохранений = 1,
                свежих_загрузок = 1,
                ответ_живого_объекта = liveAnswer,
                ответ_после_свежей_загрузки = restoredAnswer,
                живой_структурный_ключ = liveRead.StructureSignature,
                восстановленный_структурный_ключ = restoredRead.StructureSignature,
                глаголов_в_ключе = verbsInKey,
                глаголов_в_токенах = verbsInTokens,
                восстановленные_токены = restoredRead.Tokens.Select(token => new
                {
                    слово = token.Word,
                    часть_речи = token.Pos.ToString(),
                    лексема = token.Lemma,
                    понятие = token.Concept.ToString(),
                    роль = token.Role
                })
            });

            // The fresh load must give exactly the same reading as the live object.
            Assert.Equal(liveRead.Pattern, restoredRead.Pattern);
            Assert.Equal(liveRead.Signature, restoredRead.Signature);
            Assert.Equal(liveRead.StructureSignature, restoredRead.StructureSignature);
            Assert.Equal(liveRead.PrefixSignature, restoredRead.PrefixSignature);

            // And this reading is consistent: one verb in the tokens and one in the address.
            Assert.Equal(1, verbsInTokens);
            Assert.Equal(verbsInTokens, verbsInKey);

            var entity = restoredRead.Tokens.Single(token =>
                string.Equals(token.Word, EntityWord, StringComparison.OrdinalIgnoreCase));
            Assert.Equal(TranslationPos.NOUN, entity.Pos);
            Assert.Equal(SemanticConcept.DATA_ENTITY, entity.Concept);

            // The right answer is retained: the reference is read only here, after
            // the actual answers are received.
            Assert.Equal("He checked the file", liveAnswer);
            Assert.Equal("He checked the file", restoredAnswer);
        }
        finally
        {
            if (File.Exists(checkpointPath)) File.Delete(checkpointPath);
        }
    }

    // ── Auxiliary ────────────────────────────────────────────────────────────

    // StatementRow is a training row of a declarative sentence with the direct
    // object "файл" ("file"). The rejected variant deliberately claims another tense.
    private static TranslationTrainReadyPair StatementRow()
    {
        return new TranslationTrainReadyPair(
            Id: "124-S05-r1",
            Source: "simulation",
            Direction: "RU_EN",
            PairFamily: "word-role",
            Prompt: "Переведи",
            ASide: StatementSource,
            Chosen: "He checked the file",
            Rejected: "He checks the file [WRONG: tense] [RULE: TENSE_PRESENT]",
            ValidationOutcome: "train_ready",
            ValidationErrors: [],
            VerifiedRuleTags: ["TENSE_PAST"]);
    }

    // BuildBatch builds a training batch by the ordinary product constructor.
    private static TranslationLearningBatch BuildBatch(params TranslationTrainReadyPair[] pairs)
    {
        return TranslationStructuredBatchBuilder.BuildRuEnGeneralBatch(
            "124-S05-main-v1",
            pairs,
            signatureMode: TranslationSignatureMode.Structural);
    }

    // TrainSemanticUnit feeds the lessons of the parser to the same trained unit
    // that the product machine uses.
    private static SemanticTokenizerUnit TrainSemanticUnit(TranslationLearningBatch batch)
    {
        var unit = new SemanticTokenizerUnit();
        foreach (var example in batch.Examples
            .Where(example => example.UnitId == TranslationUnitIds.SemanticTokenizer))
            unit.TrainOnExample(example);

        return unit;
    }

    // ReadThroughOrdinaryFlowAsync makes one ordinary reading of a translation: the same
    // orchestrator and the same flow that the user uses.
    private static async Task<string> ReadThroughOrdinaryFlowAsync(
        TranslationMachine machine,
        string source)
    {
        var orchestrator = await machine.GetOrchestratorAsync();
        Assert.True(orchestrator.IsSuccess, orchestrator.ErrorMessage);

        var result = await orchestrator.Value!.RunAsync(new LogicalOrchestratorRequest(
            RunId: $"fix-124-s05-{Guid.NewGuid():N}",
            ScenarioId: TranslationRoutingFlow.ScenarioId,
            UserRequest: source,
            Flags: new LogicalExecutionFlags(),
            Metadata: new Dictionary<string, object>
            {
                ["source_language"] = SourceLanguage,
                ["target_language"] = TargetLanguage,
                ["topic_domain"] = "general"
            }));

        Assert.True(result.IsSuccess, result.ErrorMessage);
        return result.Value!.FinalHumanResult;
    }

    // VerbsNamedInStructureKey counts how many times the structure key names an action in its
    // list of parts of speech.
    //
    // It is precisely the list of parts of speech that is counted and not the whole key: after it the key also carries
    // the tags, and among them there is "RU:VERB_GENDER:MASC", in which the word "VERB" occurs as
    // a part of the tag's name. Counting over the whole key would give an extra one and hide the real
    // number. The structure key is built like this: first the sentence pattern, then one part of speech
    // for each word, then the tags.
    private static int VerbsNamedInStructureKey(SemanticTokenSequence sequence)
    {
        var segments = sequence.StructureSignature.Split('|');

        return segments
            .Skip(1)
            .Take(sequence.Tokens.Count)
            .Count(segment => string.Equals(segment, nameof(TranslationPos.VERB), StringComparison.Ordinal));
    }

    // PartsOfSpeechNamedInStructureKey returns the same enumeration of the key's parts of speech as a list.
    private static IReadOnlyList<string> PartsOfSpeechNamedInStructureKey(SemanticTokenSequence sequence)
    {
        return sequence.StructureSignature
            .Split('|')
            .Skip(1)
            .Take(sequence.Tokens.Count)
            .ToList();
    }

    // EvidenceDirectory is the evidence directory of this attempt, permitted by the evidence sink.
    private static string EvidenceDirectory() => AllowedEvidenceDirectory.Value;

    // The root of the working tree: a climb from the build directory of the tests to the evidence directory.
    private static string? WorkingTreeRootOrNull()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (Directory.Exists(Path.Combine(directory.FullName, "artifacts", "fbe")))
                return directory.FullName;

            directory = directory.Parent;
        }

        return null;
    }

    // Where this run is permitted to write the evidence. The decision is taken by the common evidence
    // sink ONCE per run, by a single fact: whether the repository tracks files
    // inside the assigned evidence directory.
    //
    // Why this is needed here. The assigned evidence directory of this attempt is already published: its
    // files are tracked by the repository. This means that each next run overwrote
    // the published evidence. While the directory is not published, the run writes into it and stays in
    // the repository: this is the recording of an observation. After the publication the same run becomes
    // a verification one and visibly goes into the ignored test results directory.
    private static readonly Lazy<string> AllowedEvidenceDirectory = new(() =>
    {
        var root = WorkingTreeRootOrNull();

        // The root is not found: the evidence is written next to the build, and this is visible by the path.
        if (root is null)
        {
            var fallback = Path.Combine(AppContext.BaseDirectory, FixId, AttemptId);
            Directory.CreateDirectory(fallback);
            return fallback;
        }

        // The assigned evidence directory of this attempt.
        var declared = Path.Combine(root, "artifacts", "fbe", FixId, AttemptId);

        // The permitted directory is given by the sink, which also reports the kind of the run and the exact path.
        return ExperimentFixes.ExperimentEvidenceSink
            .ForDeclaredDirectory(root, declared)
            .EnsureWriteRootDirectory();
    });

    // WriteReceipt writes one evidence file in the UTF-8 encoding without a byte order
    // mark, only with a Unix line break and with exactly one at the end.
    private static void WriteReceipt(string fileName, object payload)
    {
        var path = Path.Combine(EvidenceDirectory(), fileName);

        var json = JsonSerializer.Serialize(payload, ReceiptJson)
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace("\r", "\n", StringComparison.Ordinal);
        if (!json.EndsWith('\n')) json += "\n";
        File.WriteAllText(path, json, new UTF8Encoding(false));
    }
}
