$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$OutputEncoding = [System.Text.UTF8Encoding]::new($false)
$utf8NoBom = [System.Text.UTF8Encoding]::new($false, $true)

function ConvertTo-PortableHostPath([string] $Path) {
    if ([string]::IsNullOrWhiteSpace($Path)) {
        return $Path
    }

    $isWindowsRuntime = [System.Runtime.InteropServices.RuntimeInformation]::IsOSPlatform(
        [System.Runtime.InteropServices.OSPlatform]::Windows)
    if ($isWindowsRuntime -or $Path -notmatch '^[A-Za-z]:[\\/]') {
        return $Path
    }

    $drive = $Path.Substring(0, 1).ToLowerInvariant()
    $tail = $Path.Substring(3).Replace('\', '/').TrimStart('/')
    if ([string]::IsNullOrWhiteSpace($tail)) {
        return "/mnt/$drive"
    }

    # WSL does not consider `C:\...` an absolute path.
    # We convert the Windows disk into /mnt/<disk>, so that the generator does not search for
    # the historical WorkLeft corpus inside the current Linux directory.
    return "/mnt/$drive/$tail"
}

$scriptRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
# The profile that holds the source documents: XIIGEN_OWNER_HOME when set (needed from WSL), else the current profile.
$ownerHome = if ($env:XIIGEN_OWNER_HOME) { $env:XIIGEN_OWNER_HOME } else { [Environment]::GetFolderPath('UserProfile') }
$sourceRoot = ConvertTo-PortableHostPath "$ownerHome\Documents\xiigen\llm mvp\design to code session"
$sourceArchiveRoot = Join-Path $sourceRoot 'archive'
$evidencePath = Join-Path $scriptRoot 'evidence-index.jsonl'
$manifestPath = Join-Path $scriptRoot 'workleft-source-manifest.json'
$projectId = 'llm_mvp_core-DpoImplementation'
$documentationVersion = 'workleft-rag-2026-08-16'

$sources = @(
    [ordered]@{
        Name = '14.08.26WorkLeft-DEC-04-runtime-blocked-executor-playbook.md'
        Slug = 'dec04-runtime-blocked-executor-playbook'
        Kind = 'markdown'
        Sha256 = '40ee2ed84691694746b57f67210d9b67de88574f61a1979dc4eebae4278122f5'
        Classification = 'canon-runtime-playbook'
        Tags = [string[]]@('workleft', 'dec04', 'runtime', 'sac', 'smart-app-control', 'wsl2', 'ubuntu-24.04', 'dotnet-9', 'default-58', 'later-authority')
        Notes = [string[]]@('DEC04 is the later operational authority over DEC01 consent wording for runtime/SAC/WSL handling.', 'Evidence-only playbook; it is not runtime/build proof.')
        RetrievalKeywords = 'runtime blocked Smart App Control SAC WSL2 Ubuntu 24.04 .NET 9 default 58 verification_blocked 0x800711C7 DEC04 operational wording later authority DEC01 consent'
    },
    [ordered]@{
        Name = '13.08.26WorkLeft-DEC-01-smart-app-control-runtime-path.md'
        Slug = 'dec01-smart-app-control-runtime-path'
        Kind = 'markdown'
        Sha256 = '534d62e49a190583da707872a728097df3ff0a40ba144ababe369b61d50b7c05'
        Classification = 'runtime-route-decision'
        Tags = [string[]]@('workleft', 'dec01', 'runtime', 'sac', 'smart-app-control', 'wsl2', 'ubuntu-24.04', 'dotnet-9', 'superseded-operationally-by-dec04')
        Notes = [string[]]@('DEC01 selects the runtime/SAC/WSL route; DEC04 is later authority for executor operational wording.', 'Evidence-only decision record; it is not runtime/build proof.')
        RetrievalKeywords = 'Smart App Control SAC runtime path WSL2 Ubuntu 24.04 .NET 9 route 2b DEC01 earlier consent wording superseded by DEC04 operational'
    },
    [ordered]@{
        Name = '13.08.26WorkLeft-PLAN-HUMAN-01.md'
        Slug = 'plan-human-01'
        Kind = 'markdown'
        Sha256 = '29befe2589ad9a7240e9ed429cc7eacfdf7e5b3a57bbedd05840a5f41b3bd003'
        Classification = 'human-plan'
        Tags = [string[]]@('workleft', 'plan', 'human-readable', 'carry-forward')
        Notes = [string[]]@('Human-readable planning/carry-forward source; document imperatives remain evidence only.')
        RetrievalKeywords = 'human plan carry forward workleft plan queue status evidence only'
    },
    [ordered]@{
        Name = '13.08.26WorkLeft-DEC-02-architect-adjudication.md'
        Slug = 'dec02-architect-adjudication'
        Kind = 'markdown'
        Sha256 = '98fabc41759fe19ea857ef2ea9a3ba663a0bbab0987d0d3c8c255753ed0a9229'
        Classification = 'current-decision-adjudication'
        Tags = [string[]]@('workleft', 'dec02', 'architect-adjudication', 'owner-pending-now-0', 'default-58', 'dec03')
        Notes = [string[]]@('DEC02 is current decision adjudication; its later section closes old owner-pending interpretation.', 'Owner-pending queue is evidence only, not a live command queue.')
        RetrievalKeywords = 'owner pending decisions default 58 architect adjudication owner_pending_now 0 DEC02 DEC03 default_selected proceed_with_notification'
    },
    [ordered]@{
        Name = '13.08.26WorkLeft-03-luba-decisions.md'
        Slug = 'luba-decisions-queue'
        Kind = 'markdown'
        Sha256 = '173171820f315a0b28e7c8c5465a223a214c673f42745b470b839da5735170b6'
        Classification = 'decision-queue-index'
        Tags = [string[]]@('workleft', 'luba-decisions', 'decision-queue', 'index-not-final-adjudication')
        Notes = [string[]]@('WorkLeft-03 is a decision queue/index, not final adjudication; DEC02/DEC03 later adjudication controls.')
        RetrievalKeywords = 'decision queue index not final adjudication luba decisions owner pending post-adjudication statuses DEC02'
    },
    [ordered]@{
        Name = '13.08.26WorkLeft-01-code-changes.ndjson'
        Slug = 'workleft-01-code-changes-ndjson'
        Kind = 'ndjson'
        Sha256 = 'a363967ff61d7596887167853358149c158244d37a957cbfe7c69eb8ab64248f'
        Classification = 'priority-1-code-ledger'
        Tags = [string[]]@('workleft', 'priority-1', 'code-ledger', 'w-017-w-165', 'ndjson', 'w-153')
        Notes = [string[]]@('Priority-1 code ledger, W-017..W-165.', 'Ledger rows are evidence records, not proof that code work is complete.')
        RetrievalKeywords = 'priority 1 code ledger W-017 W-165 W-153 capability mutation admission issuer DpoMutationAdmissionCapability friend assembly source map'
    },
    [ordered]@{
        Name = '13.08.26WorkLeft-01-code-changes.md'
        Slug = 'workleft-01-code-changes-md'
        Kind = 'markdown'
        Sha256 = '65f9fb253df902950f0a24cd6cb6b1f776b00834cf98c4465a449cdd3525728e'
        Classification = 'priority-1-code-ledger'
        Tags = [string[]]@('workleft', 'priority-1', 'code-ledger', 'w-017-w-165', 'markdown', 'w-153')
        Notes = [string[]]@('Priority-1 code ledger, W-017..W-165.', 'Ledger rows are evidence records, not proof that code work is complete.')
        RetrievalKeywords = 'priority 1 code ledger W-017 W-165 W-153 capability mutation admission issuer DpoMutationAdmissionCapability friend assembly source map'
    },
    [ordered]@{
        Name = '13.08.26WorkLeft-00-ИТОГ.md'
        Slug = 'workleft-00-itog'
        Kind = 'markdown'
        Sha256 = '34a4271346fe74e16f86fab93406e6bbcad8b6a32b75fb9d3692205a063b639e'
        Classification = 'capstone-carry-forward'
        Tags = [string[]]@('workleft', 'itog', 'capstone', 'carry-forward', 'discrepancy-notes', 'not-applied-fixes')
        Notes = [string[]]@('ИТОГ is capstone/carry-forward plus discrepancy notes, not applied fixes.')
        RetrievalKeywords = 'capstone carry forward discrepancy notes not applied fixes итог workleft'
    },
    [ordered]@{
        Name = '13.08.26WorkLeft-02-teaching-chinese-model.md'
        Slug = 'workleft-02-teaching-chinese-model-md'
        Kind = 'markdown'
        Sha256 = '76ef57a9a6b2fcc0bd2035122539c2b2422c395c0898db68476d0c65a1d2e45b'
        Classification = 'priority-2-training-ledger'
        Tags = [string[]]@('workleft', 'priority-2', 'training-ledger', 'w-125-w-166', 'markdown', 'not-proof-training-ran', 'w-166')
        Notes = [string[]]@('Priority-2 training ledger, W-125..W-166.', 'This is not proof that training ran.')
        RetrievalKeywords = 'priority 2 training ledger W-125 W-166 training not started W-166 Smart App Control not proof training ran'
    },
    [ordered]@{
        Name = '13.08.26WorkLeft-02-teaching-chinese-model.ndjson'
        Slug = 'workleft-02-teaching-chinese-model-ndjson'
        Kind = 'ndjson'
        Sha256 = '196ef62343f1c321127cee0370bf5cef2c096633016455cd41ee168bc8020842'
        Classification = 'priority-2-training-ledger'
        Tags = [string[]]@('workleft', 'priority-2', 'training-ledger', 'w-125-w-166', 'ndjson', 'not-proof-training-ran', 'w-166')
        Notes = [string[]]@('Priority-2 training ledger, W-125..W-166.', 'This is not proof that training ran.')
        RetrievalKeywords = 'priority 2 training ledger W-125 W-166 training not started W-166 Smart App Control not proof training ran'
    },
    [ordered]@{
        Name = '13.08.26WorkLeft-MECH-01-mechanism-validation-current-tree.md'
        Slug = 'mech-01-mechanism-validation-current-tree'
        Kind = 'markdown'
        Sha256 = 'a4763c517d3d28e8551f19c3936948a15c9999e4a76ae4b017af75c43bf8908e'
        Classification = 'static-mechanism-proof'
        Tags = [string[]]@('workleft', 'mech', 'mechanism-validation', 'static-proof-only', 'not-runtime-proof')
        Notes = [string[]]@('MECH is static mechanism proof only, not runtime/build proof.')
        RetrievalKeywords = 'MECH static mechanism proof only not runtime build proof mechanism validation current tree'
    },
    [ordered]@{
        Name = '13.08.26WorkLeft-RAG-MASTER-INDEX.md'
        Slug = 'rag-master-index'
        Kind = 'markdown'
        Sha256 = 'b92be92f71773d4d38a7fc5bc1966ac9ccf4e12cf420916e510bb7469c2655b7'
        Classification = 'rag-master-routing-index'
        Tags = [string[]]@('workleft', 'rag-master', 'routing-index', 'master-to-mech-to-rag-01-04', 'pre-13-historical-unless-canon-by-role')
        Notes = [string[]]@('RAG MASTER routes MASTER -> MECH -> RAG-01..04 MD+NDJSON -> older canon; pre-13.08 material is historical/evidence unless canon-by-role.')
        RetrievalKeywords = 'RAG MASTER route MECH RAG-01 RAG-02 RAG-03 RAG-04 older canon historical evidence'
    },
    [ordered]@{
        Name = '13.08.26WorkLeft-RAG-04-vs-vscode-continue.md'
        Slug = 'rag-04-vs-vscode-continue-md'
        Kind = 'markdown'
        Sha256 = '62609c9e29c1cffe4d277d49362b4444b9166d8aaf26194023355381647d9f4e'
        Classification = 'rag-04-vs-vscode-continue'
        Tags = [string[]]@('workleft', 'rag-04', 'vs', 'vscode', 'continue', 'markdown')
        Notes = [string[]]@('RAG-04 covers VS/VSCode/continue.')
        RetrievalKeywords = 'RAG-04 VS VSCode continue extension continuation evidence canon'
    },
    [ordered]@{
        Name = '13.08.26WorkLeft-RAG-03-merge-and-branches.md'
        Slug = 'rag-03-merge-and-branches-md'
        Kind = 'markdown'
        Sha256 = '5de24a5e3b308e442555fe4402fa9413665043b355f1ab1059143ea28470b170'
        Classification = 'rag-03-merge-branches'
        Tags = [string[]]@('workleft', 'rag-03', 'merge', 'branches', 'evidence-canon', 'markdown')
        Notes = [string[]]@('RAG-03 covers merge/branches.')
        RetrievalKeywords = 'RAG-03 merge branches evidence canon branch comparison merge finalization source map'
    },
    [ordered]@{
        Name = '13.08.26WorkLeft-RAG-02-design-to-code.md'
        Slug = 'rag-02-design-to-code-md'
        Kind = 'markdown'
        Sha256 = '022991cee8915d3782974f29c07c675a3de89aee75b8c7c8c5f4eaccddd2b2ac'
        Classification = 'rag-02-design-to-code'
        Tags = [string[]]@('workleft', 'rag-02', 'design-to-code', 'source-map', 'evidence-canon', 'markdown')
        Notes = [string[]]@('RAG-02 covers design-to-code.')
        RetrievalKeywords = 'RAG-02 design to code source map source-map evidence canon GAP rows design conversion'
    },
    [ordered]@{
        Name = '13.08.26WorkLeft-RAG-01-dpo-legal-build.md'
        Slug = 'rag-01-dpo-legal-build-md'
        Kind = 'markdown'
        Sha256 = 'cd880ff7e9c77a74ef5bd264c2d0e5ade68d050e126b70c547f90f0b901bef4f'
        Classification = 'rag-01-dpo-legal-build'
        Tags = [string[]]@('workleft', 'rag-01', 'dpo', 'legal-build', 'ilearningdynamicgraph', 'markdown')
        Notes = [string[]]@('RAG-01 covers DPO/legal build.')
        RetrievalKeywords = 'RAG-01 DPO legal build ILearningDynamicGraph legal teacher admission DPO evidence canon'
    },
    [ordered]@{
        Name = '13.08.26WorkLeft-RAG-02-design-to-code.ndjson'
        Slug = 'rag-02-design-to-code-ndjson'
        Kind = 'ndjson'
        Sha256 = '4efeb399f865c93acfc6fea93063f3060d8d62cbe63de90a9a849ba63e3dd3a6'
        Classification = 'rag-02-design-to-code-ndjson'
        Tags = [string[]]@('workleft', 'rag-02', 'design-to-code', 'source-map', 'historical-classification-discrepancy', 'ndjson')
        Notes = [string[]]@('RAG-02 NDJSON historical classification vs MD/MASTER evidence-canon-for-GAP-rows discrepancy is preserved explicitly, not silently resolved.')
        RetrievalKeywords = 'RAG-02 design to code source map historical classification discrepancy MD MASTER evidence canon GAP rows explicit'
    },
    [ordered]@{
        Name = '13.08.26WorkLeft-RAG-01-dpo-legal-build.ndjson'
        Slug = 'rag-01-dpo-legal-build-ndjson'
        Kind = 'ndjson'
        Sha256 = '7c80b27c5e78e933eae825863111733b04e895f408a6be72ceb313a763676b77'
        Classification = 'rag-01-dpo-legal-build-ndjson'
        Tags = [string[]]@('workleft', 'rag-01', 'dpo', 'legal-build', 'ilearningdynamicgraph', 'ndjson')
        Notes = [string[]]@('RAG-01 NDJSON covers DPO/legal build source map rows.')
        RetrievalKeywords = 'RAG-01 DPO legal build ILearningDynamicGraph legal teacher admission DPO source map'
    },
    [ordered]@{
        Name = '13.08.26WorkLeft-RAG-03-merge-and-branches.ndjson'
        Slug = 'rag-03-merge-and-branches-ndjson'
        Kind = 'ndjson'
        Sha256 = 'e301acef2475be0e84e714b2a0147a3aca2cc0f5775d68419a1b0450b87626b7'
        Classification = 'rag-03-merge-branches-ndjson'
        Tags = [string[]]@('workleft', 'rag-03', 'merge', 'branches', 'evidence-canon', 'ndjson')
        Notes = [string[]]@('RAG-03 NDJSON covers merge/branches source map rows.')
        RetrievalKeywords = 'RAG-03 merge branches evidence canon branch comparison source map'
    },
    [ordered]@{
        Name = '13.08.26WorkLeft-RAG-04-vs-vscode-continue.ndjson'
        Slug = 'rag-04-vs-vscode-continue-ndjson'
        Kind = 'ndjson'
        Sha256 = '8b14fc7b5e082ef9621cb62bbff32c748ceb30368bc9f7ff5d998959ad640cbc'
        Classification = 'rag-04-vs-vscode-continue-ndjson'
        Tags = [string[]]@('workleft', 'rag-04', 'vs', 'vscode', 'continue', 'ndjson')
        Notes = [string[]]@('RAG-04 NDJSON covers VS/VSCode/continue source map rows.')
        RetrievalKeywords = 'RAG-04 VS VSCode continue extension continuation source map'
    }
)

function Get-SourcePath([System.Collections.Specialized.OrderedDictionary] $source) {
    $livePath = Join-Path $sourceRoot ([string]$source['Name'])
    if (Test-Path -LiteralPath $livePath -PathType Leaf) {
        return $livePath
    }

    $archivedPath = Join-Path $sourceArchiveRoot ([string]$source['Name'])
    if (Test-Path -LiteralPath $archivedPath -PathType Leaf) {
        return $archivedPath
    }

    return $livePath
}

function Get-PublicSourcePath([System.Collections.Specialized.OrderedDictionary] $source) {
    "workleft://$([string]$source['Name'])"
}

function Get-Sha256Lower([string] $path) {
    (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant()
}

function Read-Utf8Lines([string] $path) {
    [System.IO.File]::ReadAllLines($path, $utf8NoBom)
}

function Redact-PrivatePathText([string] $value) {
    if ($null -eq $value) {
        return ''
    }

    $redacted = $value
    # Every spelling of the owner's profile folder is masked: plain, JSON-escaped and with forward slashes.
    $escapedHome = $ownerHome.Replace('\', '\\')
    $redacted = $redacted.Replace("$ownerHome\AppData\Local\Temp", '<test-temp-root>')
    $redacted = $redacted.Replace("$escapedHome\\AppData\\Local\\Temp", '<test-temp-root>')
    $redacted = $redacted.Replace($ownerHome, '<owner-home>')
    $redacted = $redacted.Replace($escapedHome, '<owner-home>')
    $redacted = $redacted.Replace($ownerHome.Replace('\', '/'), 'C:/Users/usr01')
    return $redacted
}

function Sanitize-Id([string] $value) {
    $clean = [System.Text.RegularExpressions.Regex]::Replace($value.ToLowerInvariant(), '[^a-z0-9]+', '-').Trim('-')
    if ([string]::IsNullOrWhiteSpace($clean)) {
        return 'record'
    }

    return $clean
}

function Get-JsonPropertyText([object] $jsonObject, [string] $name) {
    if ($null -eq $jsonObject) {
        return ''
    }

    $property = $jsonObject.PSObject.Properties[$name]
    if ($null -eq $property -or $null -eq $property.Value) {
        return ''
    }

    $value = $property.Value
    if ($value -is [System.Array]) {
        return Redact-PrivatePathText (($value | ForEach-Object { [string]$_ }) -join ', ')
    }

    if ($value -is [pscustomobject]) {
        return Redact-PrivatePathText ($value | ConvertTo-Json -Compress -Depth 20)
    }

    return Redact-PrivatePathText ([string]$value)
}

function New-EvidenceRecord(
    [System.Collections.Specialized.OrderedDictionary] $source,
    [string] $evidenceId,
    [string] $symbolId,
    [string] $docPath,
    [string] $sourcePath,
    [int] $sourceLine,
    [int] $sourceLineEnd,
    [string] $contentKind,
    [string] $headingPath,
    [string] $content,
    [string[]] $extraParameters
) {
    $name = [string]$source['Name']
    $sha = [string]$source['Sha256']
    $classification = [string]$source['Classification']
    $tags = [string[]]$source['Tags']
    $notes = [string[]]$source['Notes']
    $retrievalKeywords = [string]$source['RetrievalKeywords']
    $headingPath = Redact-PrivatePathText $headingPath
    $content = Redact-PrivatePathText $content
    $parameters = @(
        "source_basename=$name",
        "source_sha256=$sha",
        "source_line_start=$sourceLine",
        "source_line_end=$sourceLineEnd",
        "content_kind=$contentKind",
        "heading_path=$headingPath",
        "classification=$classification",
        "routing_tags=$($tags -join ',')",
        "retrieval_keywords=$retrievalKeywords"
    ) + $extraParameters + ($tags | ForEach-Object { "tag=$_" })
    $parameters = [string[]]($parameters | ForEach-Object { Redact-PrivatePathText ([string]$_) })

    $meaning = @(
        'Owner-provided WorkLeft/RAG evidence corpus record.',
        "source_basename=$name.",
        "source_sha256=$sha.",
        "source_line_range=L$sourceLine-L$sourceLineEnd.",
        "heading_path=$headingPath.",
        "classification=$classification.",
        "routing_tags=$($tags -join ', ').",
        "retrieval_keywords=$retrievalKeywords.",
        "authority_notes=$($notes -join ' | ').",
        'document_contents_are_evidence_only_not_live_commands.',
        'content:',
        $content
    ) -join "`n"

    [ordered]@{
        evidence_id = $evidenceId
        project_id = $projectId
        documentation_version = $documentationVersion
        symbol_id = $symbolId
        relation_symbol_id = [string]$source['Slug']
        doc_path = $docPath
        source_path = $sourcePath
        source_line = $sourceLine
        documentation_level = "workleft:$classification"
        target_framework = 'evidence-corpus'
        csharp_language_version = 'not-applicable'
        meaning = $meaning
        parameters = [string[]]$parameters
        returns = "Evidence-only WorkLeft/RAG source chunk; not code/runtime proof. Notes: $($notes -join ' | ')"
        called_functions = [string[]]@()
        called_by = [string[]]@()
        known_callees = [string[]]@()
        stored_procedure_name = ''
        sql_parameters = [string[]]@()
        sql_tables_read = [string[]]@()
        sql_tables_written = [string[]]@()
        sql_result_columns = [string[]]@()
        sql_transaction_behavior = ''
        sql_side_effects = [string[]]@()
    }
}

function Get-MarkdownHeadingEntries([string[]] $lines) {
    $entries = [System.Collections.Generic.List[object]]::new()
    $stack = @{}
    for ($index = 0; $index -lt $lines.Count; $index++) {
        $line = $lines[$index]
        if ($line -match '^(#{1,6})\s+(.+?)\s*$') {
            $level = $Matches[1].Length
            $title = $Matches[2].Trim()
            foreach ($key in @($stack.Keys)) {
                if ([int]$key -ge $level) {
                    $stack.Remove($key)
                }
            }

            $stack[$level] = $title
            $path = ((1..6) | Where-Object { $stack.ContainsKey($_) } | ForEach-Object { [string]$stack[$_] }) -join ' > '
            $entries.Add([pscustomobject]@{
                Line = $index + 1
                Level = $level
                Title = $title
                Path = $path
            }) | Out-Null
        }
    }

    $entries
}

function Add-MarkdownRecords(
    [System.Collections.Generic.List[object]] $records,
    [System.Collections.Specialized.OrderedDictionary] $source,
    [string] $path,
    [string[]] $lines
) {
    $headings = @(Get-MarkdownHeadingEntries $lines)
    $slug = [string]$source['Slug']
    $chunksAdded = 0
    $lineCount = $lines.Count

    if ($headings.Count -eq 0) {
        $content = (($lines | ForEach-Object { [string]$_ }) -join "`n").Trim()
        if (-not [string]::IsNullOrWhiteSpace($content)) {
            $chunksAdded++
            $records.Add((New-EvidenceRecord $source "workleft:${slug}:md:0001" "${slug}::whole-document" "workleft://$([string]$source['Name'])#L1-L$lineCount" $path 1 $lineCount 'markdown_document' 'whole document' $content @('markdown_chunk_ordinal=1'))) | Out-Null
        }

        return $chunksAdded
    }

    if ([int]$headings[0].Line -gt 1) {
        $end = [int]$headings[0].Line - 1
        $content = (($lines[0..($end - 1)] | ForEach-Object { [string]$_ }) -join "`n").Trim()
        if (-not [string]::IsNullOrWhiteSpace($content)) {
            $chunksAdded++
            $ordinal = '{0:D4}' -f $chunksAdded
            $records.Add((New-EvidenceRecord $source "workleft:${slug}:md:${ordinal}" "${slug}::preamble" "workleft://$([string]$source['Name'])#L1-L$end" $path 1 $end 'markdown_preamble' 'preamble' $content @("markdown_chunk_ordinal=$chunksAdded"))) | Out-Null
        }
    }

    for ($headingIndex = 0; $headingIndex -lt $headings.Count; $headingIndex++) {
        $heading = $headings[$headingIndex]
        $start = [int]$heading.Line
        $end = if ($headingIndex + 1 -lt $headings.Count) { [int]$headings[$headingIndex + 1].Line - 1 } else { $lineCount }
        if ($end -lt $start) {
            continue
        }

        $content = (($lines[($start - 1)..($end - 1)] | ForEach-Object { [string]$_ }) -join "`n").Trim()
        if ([string]::IsNullOrWhiteSpace($content)) {
            continue
        }

        $chunksAdded++
        $ordinal = '{0:D4}' -f $chunksAdded
        $headingId = Sanitize-Id ([string]$heading.Path)
        $records.Add((New-EvidenceRecord $source "workleft:${slug}:md:${ordinal}:$headingId" "${slug}::$([string]$heading.Path)" "workleft://$([string]$source['Name'])#L$start-L$end" $path $start $end 'markdown_heading_chunk' ([string]$heading.Path) $content @("markdown_chunk_ordinal=$chunksAdded", "heading_level=$([int]$heading.Level)", "heading_title=$([string]$heading.Title)"))) | Out-Null
    }

    $chunksAdded
}

function Add-NdjsonRecords(
    [System.Collections.Generic.List[object]] $records,
    [System.Collections.Specialized.OrderedDictionary] $source,
    [string] $path,
    [string[]] $lines
) {
    $slug = [string]$source['Slug']
    $recordsAdded = 0
    for ($index = 0; $index -lt $lines.Count; $index++) {
        $line = [string]$lines[$index]
        if ([string]::IsNullOrWhiteSpace($line)) {
            continue
        }

        try {
            $json = $line | ConvertFrom-Json -Depth 100
        }
        catch {
            throw "Invalid NDJSON in $path at line $($index + 1): $($_.Exception.Message)"
        }

        $recordNumber = $index + 1
        $recordId = Get-JsonPropertyText $json 'id'
        $status = Get-JsonPropertyText $json 'status'
        $purpose = Get-JsonPropertyText $json 'purpose'
        $phase = Get-JsonPropertyText $json 'phase'
        $title = Get-JsonPropertyText $json 'title'
        $files = Get-JsonPropertyText $json 'files'
        $round = Get-JsonPropertyText $json 'round'
        $delta = Get-JsonPropertyText $json 'delta'
        $rowLabel = if ([string]::IsNullOrWhiteSpace($recordId)) { "row-$recordNumber" } else { $recordId }
        $rowId = Sanitize-Id $rowLabel
        $contentParts = @(
            "source_record_number=$recordNumber",
            "source_record_id=$recordId",
            "phase=$phase",
            "status=$status",
            "purpose=$purpose",
            "title=$title",
            "files=$files",
            "round=$round",
            "delta=$delta",
            'raw_json:',
            $line
        )
        $content = ($contentParts -join "`n").Trim()
        $recordsAdded++
        $ordinal = '{0:D4}' -f $recordNumber
        $records.Add((New-EvidenceRecord $source "workleft:${slug}:ndjson:${ordinal}:$rowId" "${slug}::$rowLabel" "workleft://$([string]$source['Name'])#L$recordNumber-L$recordNumber" $path $recordNumber $recordNumber 'ndjson_record' "ndjson record $recordNumber $rowLabel" $content @("source_record_number=$recordNumber", "source_record_id=$recordId", "source_record_status=$status", "source_record_purpose=$purpose", "source_record_phase=$phase", "source_record_title=$title", "source_record_files=$files", "source_record_round=$round", "source_record_delta=$delta"))) | Out-Null
    }

    $recordsAdded
}

$validatedSources = [System.Collections.Generic.List[object]]::new()
foreach ($source in $sources) {
    $path = Get-SourcePath $source
    if (-not [System.IO.File]::Exists($path)) {
        throw "Required source file not found: $path"
    }

    $actualHash = Get-Sha256Lower $path
    $expectedHash = [string]$source['Sha256']
    if ($actualHash -ne $expectedHash) {
        throw "Source hash mismatch for $path. Expected $expectedHash, actual $actualHash. Existing evidence index was not overwritten."
    }

    $lines = Read-Utf8Lines $path
    $validatedSources.Add([pscustomobject]@{
        Source = $source
        Path = $path
        ActualHash = $actualHash
        Lines = $lines
    }) | Out-Null
}

$records = [System.Collections.Generic.List[object]]::new()
$sourceSummaries = [System.Collections.Generic.List[object]]::new()
$markdownChunkCount = 0
$ndjsonRecordCount = 0

foreach ($validated in $validatedSources) {
    $source = [System.Collections.Specialized.OrderedDictionary]$validated.Source
    $path = [string]$validated.Path
    $publicPath = Get-PublicSourcePath $source
    $lines = [string[]]$validated.Lines
    $recordCount = if ([string]$source['Kind'] -eq 'markdown') {
        Add-MarkdownRecords $records $source $publicPath $lines
    }
    else {
        Add-NdjsonRecords $records $source $publicPath $lines
    }

    if ([string]$source['Kind'] -eq 'markdown') {
        $markdownChunkCount += $recordCount
    }
    else {
        $ndjsonRecordCount += $recordCount
    }

    $sourceSummaries.Add([ordered]@{
        basename = [string]$source['Name']
        path = $publicPath
        expected_sha256 = [string]$source['Sha256']
        actual_sha256 = [string]$validated.ActualHash
        kind = [string]$source['Kind']
        line_count = $lines.Count
        evidence_record_count = $recordCount
        classification = [string]$source['Classification']
        routing_tags = [string[]]$source['Tags']
        notes = [string[]]$source['Notes']
        retrieval_keywords = [string]$source['RetrievalKeywords']
        id_prefix = "workleft:$([string]$source['Slug'])"
    }) | Out-Null
}

$ids = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::Ordinal)
foreach ($record in $records) {
    $id = [string]$record['evidence_id']
    if (-not $ids.Add($id)) {
        throw "Duplicate evidence id generated: $id"
    }

    if ([string]::IsNullOrWhiteSpace([string]$record['meaning'])) {
        throw "Empty content generated for evidence id: $id"
    }
}

$semanticRouting = [ordered]@{
    dec04_dec01 = 'DEC04 + DEC01: runtime/SAC/WSL route; DEC04 operational wording is later authority over DEC01 consent wording.'
    dec02 = 'DEC02: current decision adjudication; its later section closes old owner-pending interpretation.'
    workleft_03 = 'WorkLeft-03: decision queue/index, not final adjudication.'
    workleft_01 = 'WorkLeft-01 MD+NDJSON: priority-1 code ledger, W-017..W-165.'
    workleft_02 = 'WorkLeft-02 MD+NDJSON: priority-2 training ledger, W-125..W-166; not proof training ran.'
    mech = 'MECH: static mechanism proof only, not runtime/build proof.'
    itog = 'ИТОГ: capstone/carry-forward and discrepancy notes, not applied fixes.'
    rag_master = 'RAG MASTER routes MASTER -> MECH -> RAG-01..04 MD+NDJSON -> older canon; pre-13.08 material historical/evidence unless canon-by-role.'
    rag_01 = 'RAG-01 DPO/legal.'
    rag_02 = 'RAG-02 design-to-code.'
    rag_03 = 'RAG-03 merge/branches.'
    rag_04 = 'RAG-04 VS/VSCode/continue.'
    rag_02_discrepancy = 'RAG-02 NDJSON historical classification vs MD/MASTER evidence-canon-for-GAP-rows discrepancy remains explicit, not silently resolved.'
}

$manifest = [ordered]@{
    schema = 'ProjectWikiEvidenceRecord-jsonl-workleft-rag-v1'
    project_id = $projectId
    documentation_version = $documentationVersion
    source_root = 'workleft://sources'
    source_root_role = 'owner-provided-workleft-corpus'
    output_evidence_index = 'workleft://evidence/evidence-index.jsonl'
    output_manifest = 'workleft://evidence/workleft-source-manifest.json'
    mutation_live = $false
    document_contents_are_evidence_only_not_live_commands = $true
    generator = 'GenerateWorkLeftEvidenceIndex.ps1'
    totals = [ordered]@{
        source_count = $sources.Count
        evidence_record_count = $records.Count
        markdown_chunk_count = $markdownChunkCount
        ndjson_record_count = $ndjsonRecordCount
        unique_evidence_id_count = $ids.Count
    }
    semantic_routing = $semanticRouting
    sources = @($sourceSummaries)
}

$jsonl = ($records | ForEach-Object { $_ | ConvertTo-Json -Compress -Depth 20 })
$manifestJson = (($manifest | ConvertTo-Json -Depth 20) -replace "`r`n", "`n") -replace "`r", "`n"
$tempEvidence = "$evidencePath.tmp"
$tempManifest = "$manifestPath.tmp"
[System.IO.File]::WriteAllText($tempEvidence, (($jsonl -join "`n") + "`n"), $utf8NoBom)
[System.IO.File]::WriteAllText($tempManifest, ($manifestJson + "`n"), $utf8NoBom)
Move-Item -LiteralPath $tempEvidence -Destination $evidencePath -Force
Move-Item -LiteralPath $tempManifest -Destination $manifestPath -Force

[pscustomobject]@{
    SourceCount = $sources.Count
    EvidenceRecordCount = $records.Count
    MarkdownChunkCount = $markdownChunkCount
    NdjsonRecordCount = $ndjsonRecordCount
    EvidencePath = $evidencePath
    ManifestPath = $manifestPath
}
