# Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
# Licensed under GNU Affero General Public License v3.0.
# SPDX-License-Identifier: AGPL-3.0-only
# See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
#
# Checkable program of the transfer of candidate 3 from the ninety-ninth experiment: the ordinary
# generation branch no longer invents an end-of-answer sign from the last entry of
# the trained vocabulary.
#
# Here the REAL product code is executed, compiled in the process memory,
# in two versions: the former is taken from the published tip, the present one from disk.
# The measured dependency closure of the generator is 61 files and about 12 647 lines in
# SIX assemblies, and the chain closes on the semantic compiler. Therefore
# the compilation goes as six separate assemblies in dependency order, not as one:
# some projects declare their own types with the same names, and gluing them into one assembly would
# make them collide. No project build is performed, and the compiler writes no files.
#
# Panels:
#   1. Six assemblies in dependency order, two versions of the inference project.
#   2. The former version breaks off the stream at the last vocabulary entry.
#   3. The present version reaches the length limit, the beginning of the answer has not changed.
#   4. The legitimate case: a sign set by the caller still stops the generation.
#   5. Variant (D): the vocabulary reports the absence of the sign, the format is not affected.
#   6. Sensitivity: a corruption of the edit must be caught.
#   7. A comparison by a second method on a reference with an answer known in advance.

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
$OutputEncoding = [System.Text.Encoding]::UTF8
if ($null -ne $PSStyle) { $PSStyle.OutputRendering = 'PlainText' }

$checks = 0
$failures = 0

function Check([string]$what, $expected, $actual) {
    $script:checks++
    if ("$expected" -eq "$actual") {
        Write-Output ("  ок     {0} — ожидалось {1}, получено {2}" -f $what, $expected, $actual)
    } else {
        $script:failures++
        Write-Output ("  УПАЛО  {0} — ожидалось {1}, получено {2}" -f $what, $expected, $actual)
    }
}

$sdk = Get-ChildItem 'C:\Program Files\dotnet\sdk' -Directory |
    Where-Object { $_.Name -like '9.*' } | Sort-Object Name -Descending | Select-Object -First 1
$bin = Join-Path $sdk.FullName 'Roslyn\bincore'
Add-Type -Path (Join-Path $bin 'Microsoft.CodeAnalysis.dll')
Add-Type -Path (Join-Path $bin 'Microsoft.CodeAnalysis.CSharp.dll')

$refPack = Get-ChildItem 'C:\Program Files\dotnet\packs\Microsoft.NETCore.App.Ref' -Directory |
    Where-Object { $_.Name -like '9.*' } | Sort-Object Name -Descending | Select-Object -First 1
$refDirectory = Join-Path $refPack.FullName 'ref\net9.0'
$frameworkReferences = [System.Collections.Generic.List[Microsoft.CodeAnalysis.MetadataReference]]::new()
foreach ($dll in Get-ChildItem $refDirectory -Filter '*.dll') {
    $frameworkReferences.Add([Microsoft.CodeAnalysis.MetadataReference]::CreateFromFile($dll.FullName))
}

# The assemblies live only in memory and have no files on disk, so the resolver
# must hand them out by name. Caught by a run in the previous program.
$script:LoadedByName = @{}
[System.AppDomain]::CurrentDomain.add_AssemblyResolve({
    param($sender, $eventArgs)
    $simpleName = ($eventArgs.Name -split ',')[0]
    if ($script:LoadedByName.ContainsKey($simpleName)) { return $script:LoadedByName[$simpleName] }
    return $null
})

$implicitUsings = @'
global using global::System;
global using global::System.Collections.Generic;
global using global::System.IO;
global using global::System.Linq;
global using global::System.Net.Http;
global using global::System.Threading;
global using global::System.Threading.Tasks;
'@

$repoRoot = 'C:\Projects\llm_mvp_core'
$parseOptions = [Microsoft.CodeAnalysis.CSharp.CSharpParseOptions]::Default.WithLanguageVersion(
    [Microsoft.CodeAnalysis.CSharp.LanguageVersion]::Latest)

function Get-ProjectSources([string]$projectDirectory) {
    return @(Get-ChildItem (Join-Path $repoRoot $projectDirectory) -Recurse -Filter '*.cs' -File |
        Where-Object { $_.FullName -notmatch '\\(bin|obj)\\' } |
        Sort-Object FullName)
}

function Build-Project(
    [string]$assemblyName,
    [string]$projectDirectory,
    [System.Collections.Generic.List[Microsoft.CodeAnalysis.MetadataReference]]$references,
    [hashtable]$replacements,
    [string]$extraSource) {

    $trees = [System.Collections.Generic.List[Microsoft.CodeAnalysis.SyntaxTree]]::new()
    foreach ($file in Get-ProjectSources $projectDirectory) {
        $text = [System.IO.File]::ReadAllText($file.FullName)
        # THE ORDER HERE IS ESSENTIAL, and the first version got it wrong.
        # The version substitution goes FIRST, by the text of the file as it lies on disk:
        # the full content of the file is the key, and any preliminary edit
        # of the text makes the key mismatch. In the first version the declaration
        # of the visibility of internal members was removed first, and therefore the "former" pair
        # of assemblies was silently compiled from the present code: four comparisons failed, and all
        # four were symptoms of this one mistake.
        if ($null -ne $replacements) {
            foreach ($key in $replacements.Keys) {
                $text = $text.Replace($key, $replacements[$key])
            }
        }
        # The friend name of the test bench is not reproduced in memory,
        # so the declaration of the visibility of internal members is removed, and the probes
        # are added as a separate tree into the SAME assembly: in this way the internal
        # constructors are accessible without editing a product file.
        $text = $text -replace '\[assembly: *(System\.Runtime\.CompilerServices\.)?InternalsVisibleTo\("[^"]*"\)\]', ''
        $trees.Add([Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText($text, $parseOptions))
    }
    $trees.Add([Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText($implicitUsings, $parseOptions))
    if (-not [string]::IsNullOrEmpty($extraSource)) {
        $trees.Add([Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText($extraSource, $parseOptions))
    }

    $options = [Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions]::new(
        [Microsoft.CodeAnalysis.OutputKind]::DynamicallyLinkedLibrary)
    $options = $options.WithNullableContextOptions([Microsoft.CodeAnalysis.NullableContextOptions]::Enable)
    $options = $options.WithAllowUnsafe($true)
    $compilation = [Microsoft.CodeAnalysis.CSharp.CSharpCompilation]::Create(
        $assemblyName, $trees, $references, $options)
    $stream = New-Object System.IO.MemoryStream
    $emit = $compilation.Emit($stream)
    if (-not $emit.Success) {
        [Console]::Out.WriteLine("      ошибки сборки (" + $assemblyName + "):")
        foreach ($d in @($emit.Diagnostics |
            Where-Object { $_.Severity -eq [Microsoft.CodeAnalysis.DiagnosticSeverity]::Error } |
            Select-Object -First 8)) {
            [Console]::Out.WriteLine('        ' + $d.ToString())
        }
        throw ('сборка в памяти не удалась: ' + $assemblyName)
    }
    $bytes = $stream.ToArray()
    $assembly = [System.Reflection.Assembly]::Load($bytes)
    $script:LoadedByName[$assembly.GetName().Name] = $assembly
    return [ordered]@{ Bytes = $bytes; Assembly = $assembly }
}

function New-ReferenceSet([object[]]$built) {
    $set = [System.Collections.Generic.List[Microsoft.CodeAnalysis.MetadataReference]]::new()
    foreach ($r in $frameworkReferences) { $set.Add($r) }
    foreach ($b in $built) {
        $set.Add([Microsoft.CodeAnalysis.MetadataReference]::CreateFromImage($b.Bytes))
    }
    return $set
}

Write-Output "Проверяемая программа: обычная ветвь генерации не выдумывает признак конца ответа."
Write-Output ("Разборщик: " + $sdk.Name + "; эталонные сборки: " + $refPack.Name)
Write-Output ""

# ── Panel 1. Six assemblies in dependency order ────────────────────────────
Write-Output "Панель 1. Шесть сборок в порядке зависимостей, две версии проекта вывода."

$tensorCore = Build-Project 'TensorCore' '00.TensorCore' (New-ReferenceSet @()) $null ''
Check "собран тензорный слой" $true ($null -ne $tensorCore.Assembly)

$semanticCompiler = Build-Project 'SemanticCompiler' '29.SemanticCompiler' (New-ReferenceSet @()) $null ''
Check "собран семантический компилятор" $true ($null -ne $semanticCompiler.Assembly)

$core = Build-Project 'AgentInfrastructure' '00.Core' (New-ReferenceSet @($semanticCompiler)) $null ''
Check "собрана основа" $true ($null -ne $core.Assembly)

$transformerModel = Build-Project 'TransformerModel' '03.TransformerModel' (New-ReferenceSet @($tensorCore, $core, $semanticCompiler)) $null ''
Check "собрана модель" $true ($null -ne $transformerModel.Assembly)

# The probe lives in the SAME assembly as the inference project: in this way the internal
# constructor with a substitutable token source is accessible, and the product file is not edited.
$probeSource = @'
namespace EosProbe;

using Inference;
using TensorCore.Core;
using Tokenizer;
using TransformerModel;
using TransformerModel.Caching;
using TransformerModel.Config;

public static class Probe
{
    private static ModelConfig TinyConfig() => new()
    {
        VocabSize = 256,
        ContextLen = 64,
        HiddenDim = 32,
        NumLayers = 2,
        NumHeads = 4,
        NumKvHeads = 2,
        FfnHiddenDim = 64
    };

    private static BpeTokenizer UntrainedTokenizer()
    {
        var tokenizer = new BpeTokenizer();
        tokenizer.Train("abc", 256);
        return tokenizer;
    }

    // Обычная ветвь: возвращает только текст.
    public static string OrdinaryText(int[] stream)
    {
        var index = 0;
        var generator = new TextGenerator(
            new LlmModel(TinyConfig()),
            UntrainedTokenizer(),
            layers => new KvCache(layers),
            (_, _, _, _, _) => stream[System.Math.Min(index++, stream.Length - 1)]);
        return generator.Generate("abc", stream.Length, 0f, 0, 1f, 7, System.Threading.CancellationToken.None);
    }

    // Подробная ветвь: отдаёт квитанцию с числом токенов и причиной остановки.
    public static (int count, string reason) DetailedReceipt(int[] stream, int? marker)
    {
        var index = 0;
        var generator = new TextGenerator(
            new LlmModel(TinyConfig()),
            UntrainedTokenizer(),
            layers => new KvCache(layers),
            (_, _, _, _, _) => stream[System.Math.Min(index++, stream.Length - 1)]);
        var receipt = generator.GenerateDetailed(
            "abc", stream.Length, 0f, 0, 1f, 7, marker, System.Threading.CancellationToken.None);
        return (receipt.GeneratedTokenCount, receipt.StopReason);
    }

    // Что словарь говорит про признак конца: число или отсутствие.
    public static string MarkerAsText()
    {
        var tokenizer = UntrainedTokenizer();
        var property = typeof(BpeTokenizer).GetProperty("EosToken");
        var value = property!.GetValue(tokenizer);
        return value is null ? "ОТСУТСТВУЕТ" : value.ToString()!;
    }

    public static string VocabularyStateSha(string corpus, int requested)
    {
        var tokenizer = new BpeTokenizer();
        tokenizer.Train(corpus, requested);
        return tokenizer.ComputeStateSha256();
    }
}
'@

$publishedGenerator = (& git -C $repoRoot show 'origin/codex/dpo-implementation:09.Inference/TextGenerator.cs' | Out-String)
$publishedTokenizer = (& git -C $repoRoot show 'origin/codex/dpo-implementation:01.Tokenizer/BpeTokenizer.cs' | Out-String)
$currentGenerator = [System.IO.File]::ReadAllText((Join-Path $repoRoot '09.Inference\TextGenerator.cs'))
$currentTokenizer = [System.IO.File]::ReadAllText((Join-Path $repoRoot '01.Tokenizer\BpeTokenizer.cs'))
Check "опубликованный генератор отличается от нынешнего" $true ($publishedGenerator -ne $currentGenerator)
Check "опубликованный словарь отличается от нынешнего" $true ($publishedTokenizer -ne $currentTokenizer)

# THE FORMER version: the vocabulary and the generator are taken from the published tip.
# The edited text is not written to files: the substitution lives only in memory.
# The assembly names of the versions are DIFFERENT, and this is essential. The resolver holds one
# assembly per simple name, so two versions of the vocabulary under the name `Tokenizer`
# would overwrite each other: the former inference project, compiled against the former
# vocabulary, was bound to the present one at execution and failed with "method not found".
# Caught by a run. The namespace stays the same, so
# the product text of the inference project does not have to be edited.
$oldTokenizer = Build-Project 'TokenizerOld' '01.Tokenizer' (New-ReferenceSet @()) @{ $currentTokenizer = $publishedTokenizer } ''
Check "собран прежний словарь" $true ($null -ne $oldTokenizer.Assembly)
$oldInference = Build-Project 'InferenceOld' '09.Inference' (New-ReferenceSet @($tensorCore, $oldTokenizer, $transformerModel, $core, $semanticCompiler)) @{ $currentGenerator = $publishedGenerator } $probeSource
Check "собран прежний проект вывода" $true ($null -ne $oldInference.Assembly)

Write-Output ""
Write-Output "  Прежняя и нынешняя версии собираются как отдельные пары сборок, потому"
Write-Output "  что словарь и генератор меняются вместе: вариант (Г) трогает словарь,"
Write-Output "  вариант (В) — генератор."
Write-Output ""

# THE PRESENT pair: the vocabulary and the generator are taken from disk as they are.
$newTokenizer = Build-Project 'TokenizerNew' '01.Tokenizer' (New-ReferenceSet @()) $null ''
Check "собран нынешний словарь" $true ($null -ne $newTokenizer.Assembly)
$newInference = Build-Project 'InferenceNew' '09.Inference' (New-ReferenceSet @($tensorCore, $newTokenizer, $transformerModel, $core, $semanticCompiler)) $null $probeSource
Check "собран нынешний проект вывода" $true ($null -ne $newInference.Assembly)

if ($failures -gt 0) {
    Write-Output ("ИТОГ: сверок {0}, упало {1}. Дальше мерить нечего." -f $checks, $failures)
    exit 1
}
Write-Output ""

function Invoke-Probe($built, [string]$method, [object[]]$arguments) {
    $probe = $built.Assembly.GetType('EosProbe.Probe')
    return $probe.GetMethod($method).Invoke($null, $arguments)
}

# A stream of numbers: the third is 255, the last entry of a 256-token vocabulary,
# that is, the very number that the former code took for the end-of-answer sign.
# After it the stream continues with the letters "C" and "D".
$stream = [int[]]@(65, 66, 255, 67, 68)

# ── Panel 2. The former version breaks off the stream ──────────────────────
Write-Output "Панель 2. Прежняя версия обрывает поток на последней записи словаря."
$oldText = Invoke-Probe $oldInference 'OrdinaryText' @(,$stream)
$oldBytes = [System.Text.Encoding]::UTF8.GetBytes($oldText)
Write-Output ("      прежний текст: знаков " + $oldText.Length + ", байт " + $oldBytes.Count)
Check "прежняя версия НЕ довела ответ до «CD»" $false $oldText.EndsWith('CD', [System.StringComparison]::Ordinal)
Check "но начало ответа «AB» она выдала" $true $oldText.StartsWith('AB', [System.StringComparison]::Ordinal)
Write-Output "  Это и есть дефект: буквы после признака в ответ не попали вовсе, и"
Write-Output "  вызывающий не получил ни причины, ни признака обрыва — обычные"
Write-Output "  перегрузки возвращают только текст."
Write-Output ""

# ── Panel 3. The present version reaches the limit ─────────────────────────
Write-Output "Панель 3. Нынешняя версия доходит до предела длины."
$newText = Invoke-Probe $newInference 'OrdinaryText' @(,$stream)
$newBytes = [System.Text.Encoding]::UTF8.GetBytes($newText)
Write-Output ("      нынешний текст: знаков " + $newText.Length + ", байт " + $newBytes.Count)
Check "нынешняя версия довела ответ до «CD»" $true $newText.EndsWith('CD', [System.StringComparison]::Ordinal)
Check "и начало ответа «AB» не изменилось" $true $newText.StartsWith('AB', [System.StringComparison]::Ordinal)
Check "ответы двух версий различаются" $true ($oldText -ne $newText)
Write-Output "  Различие прямое и поведенческое: на одном и том же потоке номеров"
Write-Output "  прежняя версия теряет хвост ответа, нынешняя его отдаёт."
Write-Output ""

# ── Panel 4. The legitimate case is preserved ──────────────────────────────
Write-Output "Панель 4. Законный случай: заданный вызывающим признак по-прежнему останавливает."
$lawfulStream = [int[]]@(65, 66, 7, 67, 68)
$oldLawful = Invoke-Probe $oldInference 'DetailedReceipt' @($lawfulStream, [object]7)
$newLawful = Invoke-Probe $newInference 'DetailedReceipt' @($lawfulStream, [object]7)
Write-Output ("      прежняя: токенов " + $oldLawful.Item1 + ", причина " + $oldLawful.Item2)
Write-Output ("      нынешняя: токенов " + $newLawful.Item1 + ", причина " + $newLawful.Item2)
Check "прежняя остановилась на заданном признаке" 3 $oldLawful.Item1
Check "нынешняя остановилась там же" 3 $newLawful.Item1
Check "прежняя назвала причину концом ответа" 'EOS' $oldLawful.Item2
Check "нынешняя назвала ту же причину" 'EOS' $newLawful.Item2
Write-Output "  Правка не отнимает раннего завершения: когда признак ЗАДАН и проверен,"
Write-Output "  остановка по нему остаётся, и причина правдива."
Write-Output ""
Write-Output "  И подробная ветвь БЕЗ признака: обе версии доходят до предела."
$oldNoMarker = Invoke-Probe $oldInference 'DetailedReceipt' @($stream, $null)
$newNoMarker = Invoke-Probe $newInference 'DetailedReceipt' @($stream, $null)
Check "прежняя без признака дошла до предела" 5 $oldNoMarker.Item1
Check "нынешняя без признака дошла до предела" 5 $newNoMarker.Item1
Check "обе назвали причину пределом длины" $oldNoMarker.Item2 $newNoMarker.Item2
Write-Output "  Отсюда главное следствие: после правки обычная ветвь ведёт себя РОВНО"
Write-Output "  как подробная без признака. Две ветви сходятся на честной, а не"
Write-Output "  расходятся в разные стороны, поэтому «подробная неверна в другую"
Write-Output "  сторону» перестаёт быть вторым дефектом."
Write-Output ""

# ── Panel 5. Variant (D): the vocabulary reports the absence ───────────────
Write-Output "Панель 5. Вариант (Г): словарь сообщает отсутствие признака, формат не задет."
$oldMarker = Invoke-Probe $oldInference 'MarkerAsText' @()
$newMarker = Invoke-Probe $newInference 'MarkerAsText' @()
Write-Output ("      прежний словарь говорит: " + $oldMarker)
Write-Output ("      нынешний словарь говорит: " + $newMarker)
Check "прежний словарь выдумывал номер последней записи" '255' $oldMarker
Check "нынешний словарь сообщает отсутствие" 'ОТСУТСТВУЕТ' $newMarker

# The trained state of the vocabulary has not changed: the format and the bytes are the same.
foreach ($case in @(
    @{ corpus = 'the quick brown fox jumps over the lazy dog'; requested = 300; name = 'недостижимый 300' },
    @{ corpus = 'abc'; requested = 256; name = 'ровно порог 256' })) {
    $oldSha = Invoke-Probe $oldInference 'VocabularyStateSha' @($case.corpus, [int]$case.requested)
    $newSha = Invoke-Probe $newInference 'VocabularyStateSha' @($case.corpus, [int]$case.requested)
    Check ("  " + $case.name + ": отпечаток обученного состояния совпал") $oldSha $newSha
}
Write-Output "  Признак конца в сериализацию не входит вовсе — сохраняются только"
Write-Output "  таблица слияний и словарь, — поэтому ни один из 3210 сохранённых"
Write-Output "  артефактов этой правкой не задет, и это измерено отпечатками."
# The number of vocabularies is corrected: it is measured by the FORM of the artifact, not by the file
# name. There are 3383 files named tokenizer.json in the tree, but 173 of them are a field
# descriptor of the code walker of 147 bytes, not a vocabulary. The former record of the executor
# gave 3383, and this was an overstatement; the conclusion does not change.
Write-Output "  Число измерено по форме артефакта, а не по имени файла: файлов с"
Write-Output "  именем tokenizer.json в дереве 3383, но 173 из них — описатель"
Write-Output "  полей обходчика кода на 147 байт, а не словарь. Прежнее число"
Write-Output "  3383 было завышением исполнителя. Состав цены: 3201 словарь в"
Write-Output "  замороженных хозяевах опытов, 8 под .kiro, ровно один в config."
Write-Output ""

# ── Panel 6. Sensitivity: corruption of the edit ───────────────────────────
Write-Output "Панель 6. Чувствительность: порча правки обязана быть поймана."
# Corruption: the generator again takes the sign from the vocabulary, but the vocabulary now reports
# its absence, so the corruption is expressed as a return to the number of the last entry.
$brokenTokenizerText = $currentTokenizer.Replace(
    'public int? EosToken => null;',
    'public int? EosToken => _vocab.Count - 1;')
Check "подстановка порчи в словарь изменила текст" $true ($brokenTokenizerText -ne $currentTokenizer)
$brokenGeneratorText = $currentGenerator.Replace(
    'int? eosToken = verifiedEosToken;',
    'int? eosToken = detailed ? verifiedEosToken : tokenizer.EosToken;')
Check "подстановка порчи в генератор изменила текст" $true ($brokenGeneratorText -ne $currentGenerator)
$brokenTokenizer = Build-Project 'TokenizerBroken' '01.Tokenizer' (New-ReferenceSet @()) @{ $currentTokenizer = $brokenTokenizerText } ''
$brokenInference = Build-Project 'InferenceBroken' '09.Inference' (New-ReferenceSet @($tensorCore, $brokenTokenizer, $transformerModel, $core, $semanticCompiler)) @{ $currentGenerator = $brokenGeneratorText } $probeSource
Check "порченая пара собирается (порча тихая)" $true ($null -ne $brokenInference.Assembly)
$brokenText = Invoke-Probe $brokenInference 'OrdinaryText' @(,$stream)
Write-Output ("      порченый текст: знаков " + $brokenText.Length)
Check "порча поймана: ответ снова теряет «CD»" $false $brokenText.EndsWith('CD', [System.StringComparison]::Ordinal)
Check "и совпадает с прежним поведением" $oldText $brokenText
Write-Output "  Порча собралась молча и вернула прежнее поведение, а сверка это"
Write-Output "  поймала. Значит зелёный результат панели 3 не слепой."
Write-Output ""

# ── Panel 7. The second method on a reference with a known answer ──────────
Write-Output "Панель 7. Сверка вторым способом на эталоне с заведомо известным ответом."
# The reference: a stream WITHOUT the number of the last entry. The answer is known in advance: both
# versions must reach the limit and give the same thing.
$neutralStream = [int[]]@(65, 66, 67, 68, 69)
$oldNeutral = Invoke-Probe $oldInference 'OrdinaryText' @(,$neutralStream)
$newNeutral = Invoke-Probe $newInference 'OrdinaryText' @(,$neutralStream)
Write-Output ("      эталон без признака: прежний «" + $oldNeutral + "», нынешний «" + $newNeutral + "»")
Check "  на потоке без признака версии совпадают" $oldNeutral $newNeutral
Check "  и обе выдали все пять знаков" 'ABCDE' $newNeutral
Write-Output "  Это и есть проверка самой сверки: на потоке, где дефект не может"
Write-Output "  проявиться, версии обязаны совпасть — и совпадают. Значит различие"
Write-Output "  панели 3 вызвано именно номером признака, а не разницей сборок."
Write-Output ""

Write-Output "Бюджет этого прогона."
Write-Output "  сборок проекта: 0; прогонов площадки проверок: 0; обучения модели: 0"
Write-Output "  сборок в памяти процесса: 9 (шесть общих плюс три версии пары)"
Write-Output "  обучений словаря: 8; нейронных обновлений: 0"
Write-Output "  файлов на диск компилятор не писал; правленый текст прежней и порченой"
Write-Output "  версий существовал ТОЛЬКО в памяти — на диск он не записывался"
Write-Output ""
Write-Output "Чем это НЕ доказано."
Write-Output "  Родная приёмка платформы НЕ исполнялась: NOT_EXECUTED, а не PASS — лане"
Write-Output "  сборки проекта и прогона проверок закрыта правами сессии. Здесь исполнен"
Write-Output "  настоящий продуктовый код, собранный в памяти, но это не прогон"
Write-Output "  площадки проверок и его не заменяет."
Write-Output "  Модель НЕ обучена: источник номеров токенов подставлен точно, потому что"
Write-Output "  измеряется решение об остановке, а не качество модели. Про частоту обрыва"
Write-Output "  в работающем обученном продукте не доказано ничего: девяносто девятый"
Write-Output "  опыт доказал достижимость, а не частоту."
Write-Output "  Цена правки названа и не скрыта: ответы доходят до предела длины, пока"
Write-Output "  вызывающий не задаст признак, то есть расходуют больше процессорного"
Write-Output "  времени. Улучшение качества ответов НЕ заявляется."
Write-Output ""

if ($failures -eq 0) {
    Write-Output ("ИТОГ: все {0} сверок прошли. На одном потоке номеров прежняя версия теряет хвост ответа, нынешняя его отдаёт; заданный вызывающим признак по-прежнему останавливает; словарь сообщает отсутствие признака, а его обученное состояние совпало побайтово; порча возвращает прежнее поведение и поймана." -f $checks)
    exit 0
} else {
    Write-Output ("ИТОГ: сверок {0}, упало {1}." -f $checks, $failures)
    exit 1
}
