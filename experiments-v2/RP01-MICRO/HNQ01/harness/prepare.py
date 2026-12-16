#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Experiment HNSW-QUERY-NORM-REUSE-01 (HNQ01): preparation of the working copies.

The script takes the bytes of ten sources and three data sets exactly from
the pinned snapshot of the repository, checks the fingerprint of the Git object before any
edit of the line endings, puts the originals into work/original, then assembles
two working copies: arm A without the factor, arm B with the single factor:
the sum of squares of the query is computed once per call of the search method.
"""

import argparse
import hashlib
import json
import os
import subprocess
import sys

HERE = os.path.dirname(os.path.abspath(__file__))


def fail(message):
    """A refusal of the preparation: we print the reason and exit with a non-zero code."""
    sys.stderr.write("HNQ01_PREPARE_REFUSED: " + message + "\n")
    sys.exit(2)


def git_blob_sha1(data: bytes) -> str:
    """The fingerprint of a Git object for the exact bytes, without normalisation."""
    header = ("blob %d\0" % len(data)).encode("ascii")
    return hashlib.sha1(header + data).hexdigest()


def sha256_hex(data: bytes) -> str:
    return hashlib.sha256(data).hexdigest()


def git_show(repo: str, pin: str, path: str) -> bytes:
    """Reading the exact bytes of an object through an argv subprocess without a shell."""
    completed = subprocess.run(
        ["git", "-C", repo, "show", "%s:%s" % (pin, path)],
        stdout=subprocess.PIPE,
        stderr=subprocess.PIPE,
        shell=False,
        check=False,
    )
    if completed.returncode != 0:
        fail("git show %s:%s вернул код %d: %s"
             % (pin, path, completed.returncode, completed.stderr.decode("utf-8", "replace").strip()))
    return completed.stdout


def write_bytes(path: str, data: bytes) -> None:
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "wb") as handle:
        handle.write(data)


def replace_once(text: str, old: str, new: str, label: str) -> str:
    """Exactly one replacement: otherwise the form of the source is not the one the card expected."""
    count = text.count(old)
    if count != 1:
        fail("замена '%s' встретилась %d раз вместо одного — форма исходника не совпала" % (label, count))
    return text.replace(old, new, 1)


# ── Forms of the original that are replaced in both arms ────────────────────

RNG_OLD = "    private static readonly Random _rng = new();"
RNG_NEW = "    private static readonly Random _rng = new(7331);"

ADD_OLD = (
    "    public void Add(float[] vector, string id, Dictionary<string, string>? metadata = null)\n"
    "    {\n"
    "        int newId = _vectors.Count;"
)
ADD_NEW = (
    "    public void Add(float[] vector, string id, Dictionary<string, string>? metadata = null)\n"
    "    {\n"
    "        // Опыт HNQ01: измеряемый промежуток одного Add, общий для обеих рук.\n"
    "        using var scope = LabProbe.MeasureAdd();\n"
    "        int newId = _vectors.Count;"
)

GREEDY_OLD = (
    "    private int GreedySearch(float[] query, int entry, int level)\n"
    "    {\n"
    "        int best = entry;\n"
    "        float bestDist = Distances.CosineSimilarity(query, _vectors[entry]);"
)

GREEDY_NEIGHBOUR_OLD = (
    "                float d = Distances.CosineSimilarity(query, _vectors[nb]);\n"
    "                if (d > bestDist)"
)

SEARCH_LAYER_OLD = (
    "    private List<(int id, float score)> SearchLayer(float[] query, List<int> entries, int ef, int level)\n"
    "    {\n"
    "        var visited    = new HashSet<int>(entries);"
)

SEARCH_LAYER_ENTRY_OLD = "            float d = Distances.CosineSimilarity(query, _vectors[e]);"

SEARCH_LAYER_NEIGHBOUR_OLD = (
    "                    float d = Distances.CosineSimilarity(query, _vectors[nb]);\n"
    "                    results.Add((d, nb));"
)

SELECT_OLD = (
    "    private List<int> SelectNeighbours(float[] query, List<int> candidates, int maxM)\n"
    "    {\n"
    "        return candidates\n"
    "            .OrderByDescending(c => Distances.CosineSimilarity(query, _vectors[c]))"
)

HELPERS_ANCHOR = "    private class SerializedIndex"

HELPERS_A = """    // Опыт HNQ01, рука A: обёртка считает вызовы косинуса и зовёт неизменный исходный расчёт.
    private static float OriginalCosineWithProbe(float[] a, float[] b)
    {
        LabProbe.CosineCall();
        return Distances.CosineSimilarity(a, b);
    }

"""

HELPERS_B = """    // Опыт HNQ01, рука B: сумма квадратов запроса считается один раз на вызов метода поиска.
    private static float QuerySquaredNorm(float[] query)
    {
        float na = 0f;
        for (int i = 0; i < query.Length; i++) na += query[i] * query[i];
        return na;
    }

    // Тот же косинус, но готовая сумма квадратов запроса передаётся снаружи.
    private static float CosineWithQueryNorm(float[] a, float[] b, float na)
    {
        float dot = 0f, nb = 0f;
        for (int i = 0; i < a.Length; i++)
        {
            dot += a[i] * b[i];
            nb += b[i] * b[i];
        }
        float denom = MathF.Sqrt(na) * MathF.Sqrt(nb);
        return denom < 1e-9f ? 0f : dot / denom;
    }

    // Обёртка считает вызовы тем же счётчиком, что и рука A.
    private static float PatchedCosineWithProbe(float[] a, float[] b, float na)
    {
        LabProbe.CosineCall();
        return CosineWithQueryNorm(a, b, na);
    }

"""


def transform_hnsw(text: str, arm: str) -> str:
    """The shared changes of both arms plus the single factor of arm B."""
    text = replace_once(text, RNG_OLD, RNG_NEW, "общее зерно 7331")
    text = replace_once(text, ADD_OLD, ADD_NEW, "измеряемый промежуток Add")

    if arm == "A":
        greedy_new = (
            "    private int GreedySearch(float[] query, int entry, int level)\n"
            "    {\n"
            "        LabProbe.QueryMethod(query.Length);\n"
            "        int best = entry;\n"
            "        float bestDist = OriginalCosineWithProbe(query, _vectors[entry]);"
        )
        greedy_neighbour_new = (
            "                float d = OriginalCosineWithProbe(query, _vectors[nb]);\n"
            "                if (d > bestDist)"
        )
        search_layer_new = (
            "    private List<(int id, float score)> SearchLayer(float[] query, List<int> entries, int ef, int level)\n"
            "    {\n"
            "        LabProbe.QueryMethod(query.Length);\n"
            "        var visited    = new HashSet<int>(entries);"
        )
        search_layer_entry_new = "            float d = OriginalCosineWithProbe(query, _vectors[e]);"
        search_layer_neighbour_new = (
            "                    float d = OriginalCosineWithProbe(query, _vectors[nb]);\n"
            "                    results.Add((d, nb));"
        )
        select_new = (
            "    private List<int> SelectNeighbours(float[] query, List<int> candidates, int maxM)\n"
            "    {\n"
            "        LabProbe.QueryMethod(query.Length);\n"
            "        return candidates\n"
            "            .OrderByDescending(c => OriginalCosineWithProbe(query, _vectors[c]))"
        )
        helpers = HELPERS_A
    else:
        greedy_new = (
            "    private int GreedySearch(float[] query, int entry, int level)\n"
            "    {\n"
            "        LabProbe.QueryMethod(query.Length);\n"
            "        float querySquaredNorm = QuerySquaredNorm(query);\n"
            "        int best = entry;\n"
            "        float bestDist = PatchedCosineWithProbe(query, _vectors[entry], querySquaredNorm);"
        )
        greedy_neighbour_new = (
            "                float d = PatchedCosineWithProbe(query, _vectors[nb], querySquaredNorm);\n"
            "                if (d > bestDist)"
        )
        search_layer_new = (
            "    private List<(int id, float score)> SearchLayer(float[] query, List<int> entries, int ef, int level)\n"
            "    {\n"
            "        LabProbe.QueryMethod(query.Length);\n"
            "        float querySquaredNorm = QuerySquaredNorm(query);\n"
            "        var visited    = new HashSet<int>(entries);"
        )
        search_layer_entry_new = "            float d = PatchedCosineWithProbe(query, _vectors[e], querySquaredNorm);"
        search_layer_neighbour_new = (
            "                    float d = PatchedCosineWithProbe(query, _vectors[nb], querySquaredNorm);\n"
            "                    results.Add((d, nb));"
        )
        select_new = (
            "    private List<int> SelectNeighbours(float[] query, List<int> candidates, int maxM)\n"
            "    {\n"
            "        LabProbe.QueryMethod(query.Length);\n"
            "        float querySquaredNorm = QuerySquaredNorm(query);\n"
            "        return candidates\n"
            "            .OrderByDescending(c => PatchedCosineWithProbe(query, _vectors[c], querySquaredNorm))"
        )
        helpers = HELPERS_B

    text = replace_once(text, GREEDY_OLD, greedy_new, "начало GreedySearch и первое место косинуса")
    text = replace_once(text, GREEDY_NEIGHBOUR_OLD, greedy_neighbour_new, "второе место косинуса")
    text = replace_once(text, SEARCH_LAYER_OLD, search_layer_new, "начало SearchLayer")
    text = replace_once(text, SEARCH_LAYER_ENTRY_OLD, search_layer_entry_new, "третье место косинуса")
    text = replace_once(text, SEARCH_LAYER_NEIGHBOUR_OLD, search_layer_neighbour_new, "четвёртое место косинуса")
    text = replace_once(text, SELECT_OLD, select_new, "начало SelectNeighbours и пятое место косинуса")
    text = replace_once(text, HELPERS_ANCHOR, helpers + HELPERS_ANCHOR, "вставка вспомогательных методов")

    # All five places of the cosine must be converted: no original calls remain.
    leftover = text.count("Distances.CosineSimilarity(query")
    if leftover != 0:
        fail("в копии руки %s осталось %d прямых вызовов косинуса с запросом" % (arm, leftover))

    probe_sites = text.count("LabProbe.QueryMethod(query.Length);")
    if probe_sites != 3:
        fail("в копии руки %s %d входов пробы вместо трёх" % (arm, probe_sites))

    wrapper = "OriginalCosineWithProbe(query" if arm == "A" else "PatchedCosineWithProbe(query"
    if text.count(wrapper) != 5:
        fail("в копии руки %s %d мест косинуса вместо пяти" % (arm, text.count(wrapper)))

    if arm == "B" and text.count("float querySquaredNorm = QuerySquaredNorm(query);") != 3:
        fail("в копии руки B сумма квадратов запроса считается не ровно три раза")

    return text


def main():
    parser = argparse.ArgumentParser(description="Подготовка рабочих копий опыта HNQ01")
    parser.add_argument("--repo", required=True)
    parser.add_argument("--work", required=True)
    parser.add_argument("--source", required=True)
    args = parser.parse_args()

    repo = os.path.abspath(args.repo)
    work = os.path.abspath(args.work)
    pin = args.source

    with open(os.path.join(HERE, "manifest.json"), "r", encoding="utf-8") as handle:
        manifest = json.load(handle)

    if pin != manifest["sourcePin"]:
        fail("закреплённый снимок %s не совпадает с записанным в manifest.json %s" % (pin, manifest["sourcePin"]))

    if os.path.isdir(work) and os.listdir(work):
        fail("рабочий каталог уже не пуст: " + work)

    receipt = {
        "experimentId": manifest["experimentId"],
        "sourcePin": pin,
        "repo": repo,
        "work": work,
        "originals": [],
        "armFiles": [],
        "fixtures": [],
        "templates": [],
    }

    # Ten sources: the exact bytes of the snapshot, the fingerprint check, then the copies of the arms.
    for entry in manifest["sources"]:
        data = git_show(repo, pin, entry["repoPath"])
        actual_blob = git_blob_sha1(data)
        if actual_blob != entry["blob"]:
            fail("отпечаток %s не совпал: ожидался %s, получен %s"
                 % (entry["repoPath"], entry["blob"], actual_blob))

        original_path = os.path.join(work, "original", entry["repoPath"].replace("/", os.sep))
        write_bytes(original_path, data)
        receipt["originals"].append({
            "repoPath": entry["repoPath"],
            "blob": actual_blob,
            "bytes": len(data),
            "sha256": sha256_hex(data),
            "copiedTo": os.path.relpath(original_path, work).replace(os.sep, "/"),
        })

        text = data.decode("utf-8")

        if entry["projection"] == "prefix":
            lines = text.split("\n")
            marker = entry["markerLine"]
            if lines[entry["prefixLines"]] != marker:
                fail("в %s строка %d не является ожидаемой границей" % (entry["repoPath"], entry["prefixLines"] + 1))
            text = "\n".join(lines[: entry["prefixLines"]]) + "\n"

        for arm in ("A", "B"):
            arm_text = transform_hnsw(text, arm) if entry["copyName"] == "HnswIndex.cs" else text
            arm_path = os.path.join(work, arm, "src", entry["copyName"])
            arm_bytes = arm_text.encode("utf-8")
            write_bytes(arm_path, arm_bytes)
            receipt["armFiles"].append({
                "arm": arm,
                "file": "src/" + entry["copyName"],
                "fromRepoPath": entry["repoPath"],
                "bytes": len(arm_bytes),
                "sha256": sha256_hex(arm_bytes),
                "changedFromOriginal": arm_bytes != data,
            })

    # Three data sets: only reading from the same snapshot.
    for fixture in manifest["fixtures"]:
        repo_path = manifest["fixturePrefix"] + "/" + fixture["name"]
        data = git_show(repo, pin, repo_path)
        actual_blob = git_blob_sha1(data)
        if actual_blob != fixture["blob"]:
            fail("отпечаток набора %s не совпал: ожидался %s, получен %s"
                 % (fixture["name"], fixture["blob"], actual_blob))
        fixture_path = os.path.join(work, "input", fixture["name"])
        write_bytes(fixture_path, data)
        receipt["fixtures"].append({
            "name": fixture["name"],
            "blob": actual_blob,
            "bytes": len(data),
            "sha256": sha256_hex(data),
        })

    # Three shell templates are the same in both arms.
    for template, target in (("Program.cs.txt", "Program.cs"),
                             ("LabProbe.cs.txt", "LabProbe.cs"),
                             ("Hnq.csproj.txt", "Hnq.csproj")):
        with open(os.path.join(HERE, template), "rb") as handle:
            data = handle.read()
        receipt["templates"].append({
            "template": template,
            "bytes": len(data),
            "sha256": sha256_hex(data),
        })
        for arm in ("A", "B"):
            write_bytes(os.path.join(work, arm, target), data)

    # The length of every path is limited to two hundred characters.
    for root, _dirs, files in os.walk(work):
        for name in files:
            full = os.path.join(root, name)
            if len(full) > 200:
                fail("PATH_CONTRACT_FAILURE: путь длиннее 200 знаков: " + full)

    receipt_dir = os.path.join(os.path.dirname(work), "logs")
    os.makedirs(receipt_dir, exist_ok=True)
    receipt_path = os.path.join(receipt_dir, "prepare-receipt.json")
    if os.path.exists(receipt_path):
        fail("расписка подготовки уже существует: " + receipt_path)
    with open(receipt_path, "w", encoding="utf-8") as handle:
        json.dump(receipt, handle, ensure_ascii=False, indent=2)

    sys.stdout.write("HNQ01_PREPARE_OK originals=%d armFiles=%d fixtures=%d templates=%d\n"
                     % (len(receipt["originals"]), len(receipt["armFiles"]),
                        len(receipt["fixtures"]), len(receipt["templates"])))


if __name__ == "__main__":
    main()
