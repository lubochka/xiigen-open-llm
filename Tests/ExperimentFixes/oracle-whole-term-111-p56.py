# Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
# Licensed under GNU Affero General Public License v3.0.
# SPDX-License-Identifier: AGPL-3.0-only
# See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
#
# Executable oracle of the transfer "the checker demands the learned word as a whole and not
# as a piece of text" (address 111-P56 of the plan
# docs/plans/replanning-possible-diffs/fixes-based-on-experiments/
# 111-post-p55-transfer-plan-2026-11-01.md; the basis is the whole-word experiment P5601).
#
# WHY THIS FILE EXISTS. The build and the run of the bench tests are closed
# by the session setting (.claude/settings.local.json forbids the Bash and PowerShell
# variants of dotnet build, dotnet test, dotnet run, Start-Process). This is a closed
# verification lane, not a stop of the work: the invariant being checked is pure
# string logic, so it can be proved by an executable oracle without a .NET build.
#
# THE LIMIT OF THE PROOF, directly and without blurring:
#   the oracle PROVES the behaviour of the algorithm on the named panel and the sensitivity
#   to a mutation (that is, that the former expression fails on this same panel);
#   the oracle does NOT PROVE the compilation of the C# code and does NOT REPLACE a run of the bench
#   test. It must not be said on the basis of this file that "the tests passed".
#
# WHAT IS CHECKED, IN HUMAN TERMS. After a lesson the quality checker knows that
# the translation of this phrase must contain the word "ready". It looked for its presence as a piece
# of text. The word "already" contains the letters "ready" inside itself, so the candidate
# "already" passed the check as a correct translation; the same piece is in
# "unready" (the opposite meaning) and in "readyState" (a name from code). The new
# check demands that the word stand as whole words.
#
# THE ACCURACY OF THE LOGIC TRANSFER. Below are two functions, each taken verbatim from the live
# source 27.TranslationDomain/TranslationTrainedUnits.cs; the line numbers
# are quoted next to each function, so that a divergence is visible to the eye.
#
# ONE HONEST DIVERGENCE OF THE LANGUAGES, named in advance. In C# the word boundary is set by
# char.IsLetterOrDigit (the Unicode categories Lu, Ll, Lt, Lm, Lo, Nd). In Python
# the nearest predicate, str.isalnum(), is wider in the numeric categories Nl and No. On
# the panel of this oracle all the candidates are only ASCII letters, a full stop and a space,
# so on it both boundaries coincide letter for letter. For a text with numeric
# Nl/No characters the transfer would not be verbatim, and that is not claimed here.

import sys

# ── The data of the panel: the same rows as in the bench test ────────────────
#
# The panel repeats Tests/ExperimentFixes/TranslationRequiredWholeTermLearningTests.cs
# row by row: the same learned term and the same eight candidates.

# The learned mandatory word of the lesson, taken verbatim from the experiment card.
REQUIRED_TERM = "ready"

# The main panel: four candidates. The main row of the factor is P2 "already".
MAIN_PANEL = [
    ("P1", "ready", True,
     "положительный контроль: ровно выученное слово целиком"),
    ("P2", "already", False,
     "ГЛАВНАЯ СТРОКА ФАКТОРА: выученное слово стоит куском внутри другого слова"),
    ("P3", "not ready", True,
     "выученное слово стоит целым словом рядом с другим словом"),
    ("P4", "", False,
     "пустой кандидат не несёт выученного слова"),
]

# The edges: four candidates that check the word boundaries and the letter case.
EDGE_PANEL = [
    ("E1", "READY", True,
     "регистр не учитывается: верхний регистр удовлетворяет требование"),
    ("E2", "ready.", True,
     "знак препинания заканчивает слово, поэтому требование найдено"),
    ("E3", "readyState", False,
     "имя из кода: выученное слово стоит куском, целым словом не стоит"),
    ("E4", "unready", False,
     "противоположный смысл: выученное слово стоит куском, целым словом не стоит"),
]

# The rows that must flip the verdict when the former expression is brought back.
EXPECTED_FLIPPED_ROWS = ["P2", "E3", "E4"]

# The expected counts, set in advance by the plan and by the experiment readings.
EXPECTED_OLD_MAIN_CORRECT = 3
EXPECTED_OLD_EDGE_CORRECT = 2
EXPECTED_NEW_MAIN_CORRECT = 4
EXPECTED_NEW_EDGE_CORRECT = 4


# ── Function (a): THE FORMER check by a piece of text ────────────────────────
#
# Taken from 27.TranslationDomain/TranslationTrainedUnits.cs. On the base after the merge
# (tip 7199ca1dcd3) this was line 1058: the only line in the branch of
# words learned by structural signature that the edit removed:
#
#   if (!candidateText.Contains(required, StringComparison.OrdinalIgnoreCase))
#
# THE VERY SAME EXPRESSION STAYS ALIVE in two neighbouring branches of the same method after
# the edit as well: line 1107 (the branch of the source marker) and line 1119 (the branch of
# concept rules). By the plan these are separate owners, they are not part of
# this transfer, and here this is recorded as a checkable reference and not as corrected.
#
# StringComparison.OrdinalIgnoreCase on ASCII letters equals a comparison after
# bringing to one case, so the transfer is verbatim for this panel.
def old_substring_contains(candidate_text: str, required: str) -> bool:
    # The former expression looked for the requirement as a piece of text without regard to case.
    return required.lower() in candidate_text.lower()


# ── Function (b): THE NEW check by whole words ───────────────────────────────
#
# Taken from 27.TranslationDomain/TranslationTrainedUnits.cs, lines 1268-1304
# (the method ContainsRequiredTermAsWholeWords) and lines 1308-1332 (the method
# SplitIntoWholeWords). The call of the new method stands on line 1099 of the same file.
def split_into_whole_words(value: str) -> list[str]:
    # Transfer of SplitIntoWholeWords, lines 1308-1332: the string is cut into
    # the longest chains of letters and digits, so a space, a punctuation mark and
    # an underscore end a word.
    words: list[str] = []
    current: list[str] = []
    for ch in value or "":
        # A letter or a digit continues the word being accumulated.
        if ch.isalnum():
            current.append(ch)
            continue
        # Any other character closes the accumulated word.
        if current:
            words.append("".join(current))
            current = []
    # A string that ended inside a word adds the last word.
    if current:
        words.append("".join(current))
    return words


def contains_required_term_as_whole_words(candidate_text: str, required: str) -> bool:
    # Transfer of ContainsRequiredTermAsWholeWords, lines 1268-1304.
    required_words = split_into_whole_words(required)
    # An empty requirement carries no evidence and does not count as satisfied.
    if not required_words:
        return False

    candidate_words = split_into_whole_words(candidate_text)
    # A candidate shorter than the requirement cannot contain the whole chain.
    if len(candidate_words) < len(required_words):
        return False

    # The chain of the requirement slides over the words of the candidate looking for an adjacent match.
    for start in range(0, len(candidate_words) - len(required_words) + 1):
        matches = True
        for offset in range(0, len(required_words)):
            # Letter case is not taken into account, so "READY" satisfies "ready".
            if candidate_words[start + offset].lower() != required_words[offset].lower():
                matches = False
                break
        if matches:
            return True

    return False


# ── A run of both functions over one and the same panel ──────────────────────

def run_panel(panel_name: str, rows: list[tuple[str, str, bool, str]],
              report: list[str]) -> tuple[int, int, list[str]]:
    # A count of correctly closed rows separately for the former and for the new logic.
    old_correct = 0
    new_correct = 0
    flipped: list[str] = []

    report.append("")
    report.append(f"ПАНЕЛЬ: {panel_name}")
    report.append(
        "  код | кандидат              | ожидание | прежняя | новая  | прежняя верна | новая верна"
    )
    report.append(
        "  -----+-----------------------+----------+---------+--------+---------------+------------"
    )

    for row_id, candidate, expected_pass, meaning in rows:
        # Both functions get one and the same candidate and one and the same requirement.
        old_pass = old_substring_contains(candidate, REQUIRED_TERM)
        new_pass = contains_required_term_as_whole_words(candidate, REQUIRED_TERM)

        old_ok = old_pass == expected_pass
        new_ok = new_pass == expected_pass
        if old_ok:
            old_correct += 1
        if new_ok:
            new_correct += 1
        # A row is "flipped" if the former logic was wrong and the new one is right.
        if old_pass != new_pass:
            flipped.append(row_id)

        shown = f'"{candidate}"'
        report.append(
            f"  {row_id:<4} | {shown:<21} | "
            f"{'принято' if expected_pass else 'отказ  ':<8} | "
            f"{'принято' if old_pass else 'отказ  ':<7} | "
            f"{'принято' if new_pass else 'отказ  ':<6} | "
            f"{'да' if old_ok else 'НЕТ':<13} | {'да' if new_ok else 'НЕТ'}"
        )
        report.append(f"       смысл строки: {meaning}")

    report.append(f"  ИТОГ {panel_name}: прежняя логика {old_correct} из {len(rows)}; "
                  f"новая логика {new_correct} из {len(rows)}")
    return old_correct, new_correct, flipped


def main() -> int:
    # The whole output is collected into a list of lines, printed and saved as it is,
    # so the file of readings contains exactly the actual output of the run.
    report: list[str] = []
    report.append("ОРАКУЛ ПЕРЕНОСА 111-P56: обязательное выученное слово ищется целыми словами")
    report.append("исходник логики: 27.TranslationDomain/TranslationTrainedUnits.cs")
    report.append("база после слияния: вершина 7199ca1dcd3; номера строк сверены заново")
    report.append("  прежняя проверка  — строка 1058 ДО правки (удалена правкой)")
    report.append("  новая проверка    — строки 1268-1304 и 1308-1332; вызов на строке 1099")
    report.append("  то же прежнее выражение ЖИВО в соседних ветвях: строки 1107 и 1119")
    report.append("  (примета источника и правила понятий — отдельные владельцы, не этот перенос)")
    report.append(f"выученное обязательное слово: '{REQUIRED_TERM}'")
    report.append("")
    report.append("ГРАНИЦА ДОКАЗАТЕЛЬСТВА: доказано поведение алгоритма на панели и")
    report.append("чувствительность к мутации. НЕ доказана компиляция C#-кода и НЕ")
    report.append("заменён прогон теста площадки — полоса закрыта настройкой сессии.")

    # Both panels are run in one and the same way.
    old_main, new_main, flipped_main = run_panel("основная панель", MAIN_PANEL, report)
    old_edge, new_edge, flipped_edge = run_panel("края", EDGE_PANEL, report)
    flipped = flipped_main + flipped_edge

    # An additional invariant of the plan: an empty requirement is never satisfied.
    empty_required_new = contains_required_term_as_whole_words("ready", "")
    empty_required_old = old_substring_contains("ready", "")

    report.append("")
    report.append("ДОПОЛНИТЕЛЬНЫЙ ИНВАРИАНТ ПЛАНА: пустое требование -> отказ")
    report.append(f"  новая логика на пустом требовании: "
                  f"{'принято' if empty_required_new else 'отказ'} (ожидался отказ)")
    report.append(f"  прежняя логика на пустом требовании: "
                  f"{'принято' if empty_required_old else 'отказ'} "
                  f"(прежняя принимала пустое требование — это второй дефект того же выражения)")

    # The actual is compared with the expected, set by the plan IN ADVANCE.
    checks = [
        ("прежняя логика, основная панель", old_main, EXPECTED_OLD_MAIN_CORRECT),
        ("прежняя логика, края", old_edge, EXPECTED_OLD_EDGE_CORRECT),
        ("новая логика, основная панель", new_main, EXPECTED_NEW_MAIN_CORRECT),
        ("новая логика, края", new_edge, EXPECTED_NEW_EDGE_CORRECT),
    ]

    report.append("")
    report.append("СВЕРКА ОЖИДАЕМОГО И ФАКТИЧЕСКОГО")
    failures: list[str] = []
    for name, actual, expected in checks:
        verdict = "совпало" if actual == expected else "РАСХОЖДЕНИЕ"
        if actual != expected:
            failures.append(f"{name}: ожидалось {expected}, фактически {actual}")
        report.append(f"  {name}: ожидалось {expected}, фактически {actual} -> {verdict}")

    # The flipped rows must be exactly those named by the plan.
    flipped_verdict = "совпало" if flipped == EXPECTED_FLIPPED_ROWS else "РАСХОЖДЕНИЕ"
    if flipped != EXPECTED_FLIPPED_ROWS:
        failures.append(
            f"перевёрнутые строки: ожидались {EXPECTED_FLIPPED_ROWS}, фактически {flipped}")
    report.append(f"  перевёрнутые строки: ожидались {EXPECTED_FLIPPED_ROWS}, "
                  f"фактически {flipped} -> {flipped_verdict}")

    # The empty requirement must be refused by the new logic.
    if empty_required_new:
        failures.append("пустое требование удовлетворено новой логикой, ожидался отказ")

    report.append("")
    if failures:
        report.append("ВЕРДИКТ ОРАКУЛА: РАСХОЖДЕНИЕ — это находка, её надо доложить,")
        report.append("а не подгонять ожидание под факт. Расхождения:")
        for failure in failures:
            report.append(f"  - {failure}")
    else:
        report.append("ВЕРДИКТ ОРАКУЛА: фактическое совпало с ожидаемым полностью.")
        report.append("  прежняя логика: основная панель 3 из 4, края 2 из 4;")
        report.append("  новая логика:   основная панель 4 из 4, края 4 из 4;")
        report.append("  вердикт переворачивают ровно строки already, readyState, unready;")
        report.append("  кандидат READY требование удовлетворяет.")
        report.append("  Утрата правильных вердиктов: 0 — ни одна строка, верно закрытая")
        report.append("  прежней логикой, новой логикой не сломана.")

    text = "\n".join(report) + "\n"

    # The output is printed and saved by one and the same string, in UTF-8 without
    # a byte order mark and only with the Unix line feed.
    sys.stdout.reconfigure(encoding="utf-8")
    print(text, end="")
    with open("Tests/ExperimentFixes/oracle-whole-term-111-p56-output.txt",
              "w", encoding="utf-8", newline="\n") as handle:
        handle.write(text)

    # A divergence must make the run red: the oracle is its own gate.
    return 1 if failures else 0


if __name__ == "__main__":
    raise SystemExit(main())
