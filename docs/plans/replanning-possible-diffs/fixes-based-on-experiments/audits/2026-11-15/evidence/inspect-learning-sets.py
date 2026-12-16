"""Read the tracked learning-set files and report what can be checked without training."""
from collections import Counter, defaultdict
import json
from pathlib import Path
import subprocess


def read_json(path):
    return json.loads(path.read_text(encoding="utf-8-sig"), object_pairs_hook=unique_fields)


def unique_fields(items):
    result = {}
    for key, value in items:
        if key in result:
            raise ValueError(f"repeated JSON field: {key}")
        result[key] = value
    return result


def overlaps(index):
    cross = [locations for locations in index.values() if len(locations) > 1]
    return {"keys": len(cross), "examples": cross[:5]}


def inspect(repo):
    result = {"head": subprocess.check_output(["git", "rev-parse", "HEAD"], cwd=repo, text=True).strip()}
    tracked = subprocess.check_output(["git", "ls-files", "-z", "learning-sets"], cwd=repo).decode("utf-8")
    paths = [Path(p) for p in tracked.split("\0") if p]
    files, counts, splits, issues = Counter(), Counter(), Counter(), Counter()
    samples, rowsets = defaultdict(list), {}
    id_index, prompt_index, family_index = defaultdict(dict), defaultdict(dict), defaultdict(dict)
    id_locations = defaultdict(list)
    request_paths = {path.parent for path in paths if path.name == "request.json"}
    draft_paths = {path.parent for path in paths if path.name == "draft.jsonl"}

    def issue(kind, location):
        issues[kind] += 1
        if len(samples[kind]) < 3:
            samples[kind].append(location)

    def location(path, number):
        return f"{path.as_posix()}:{number}"

    for path in paths:
        if path.suffix not in {".json", ".jsonl"}:
            continue
        files[path.suffix] += 1
        if path.suffix == ".json":
            try:
                read_json(repo / path)
            except (ValueError, UnicodeError) as exc:
                issue("json_document", f"{path}: {exc}")
            continue

        rows = []
        for number, line in enumerate((repo / path).read_text(encoding="utf-8-sig").splitlines(), 1):
            if not line.strip():
                issue("blank_jsonl_line", location(path, number))
                continue
            counts["jsonl_nonempty_lines"] += 1
            try:
                row = json.loads(line, object_pairs_hook=unique_fields)
                if not isinstance(row, dict):
                    raise ValueError("expected an object")
                rows.append((number, row))
            except ValueError as exc:
                issue("jsonl_row", f"{location(path, number)}: {exc}")

        if path.name != "draft.jsonl":
            if "M001" in path.parts and "ru-en" in path.parts and "TR07-OMISSION" in path.parts:
                rowsets[path.name] = [row for _, row in rows]
            continue

        pool = "campaign" if "campaigns" in path.parts else "stream"
        counts[pool + "_draft_files"] += 1
        counts[pool + "_draft_rows"] += len(rows)
        request_path = path.parent / "request.json"
        request = read_json(repo / request_path) if path.parent in request_paths else {}
        if request.get("count") != len(rows):
            issue("requested_count_mismatch", path.as_posix())
        for number, row in rows:
            loc = location(path, number)
            for field in ("pair_id", "family_id", "profile_id", "prompt", "chosen", "rejected", "split"):
                if not isinstance(row.get(field), str) or not row[field].strip():
                    issue("missing_or_empty_" + field, loc)
            if row.get("chosen") == row.get("rejected"):
                issue("identical_preference_sides", loc)
            meta = row.get("metadata")
            if not isinstance(meta, dict):
                issue("missing_metadata", loc)
                continue
            for key in ("split", "profile_id", "domain_id", "topic_id"):
                if row.get(key) != request.get(key):
                    issue("request_mismatch_" + key, loc)
            splits[(pool, str(row.get("split")))] += 1
            if meta.get("training_allowed") is False:
                counts["explicitly_excluded_draft_rows"] += 1
                continue
            pair, split = row.get("pair_id"), row.get("split")
            scope = (meta.get("learning_objective_id"), row.get("profile_id"))
            id_locations[pair].append(loc)
            id_index[pair].setdefault(split, loc)
            prompt_index[scope + (row.get("prompt"),)].setdefault(split, loc)
            for group in set(meta.get("leakage_group_ids") or []):
                family_index[scope + (group,)].setdefault(split, loc)

    result.update(files=dict(files), counts=dict(counts),
                  split_rows={f"{pool}/{split}": n for (pool, split), n in sorted(splits.items())},
                  requests_without_draft=sorted(p.as_posix() for p in request_paths - draft_paths),
                  problems=dict(issues), examples=dict(samples),
                  repeated_nonexcluded_pair_ids=sum(len(v) > 1 for v in id_locations.values()),
                  cross_split_pair_ids=overlaps(id_index),
                  cross_split_exact_prompts_within_objective_profile=overlaps(prompt_index),
                  cross_split_declared_groups_within_objective_profile=overlaps(family_index),
                  accepted_files=[p.as_posix() for p in paths if p.name == "accepted.jsonl"])
    path = Path("learning-sets/TR07-OMISSION/ru-en/M001")
    accepted = rowsets["accepted.jsonl"]
    blind = {r["pair_id"]: r for r in rowsets["blind.jsonl"]}
    keys = read_json(repo / path / "blind.key.json")["chosen_positions"]
    review = {r["pair_id"]: r for r in read_json(repo / path / "review.json")["rows"]}
    draft = [json.loads(l) for l in (repo / path / "draft.jsonl").read_text(encoding="utf-8-sig").splitlines() if l]
    triple = lambda r: (r["prompt"], r["chosen"], r["rejected"])
    good, mutation_ok = [], []
    for row in accepted:
        key = row["pair_id"]
        answer = keys[key]
        other = "A" if answer == "B" else "B"
        if (blind[key]["prompt"] == row["prompt"] and blind[key][answer] == row["chosen"]
                and blind[key][other] == row["rejected"] and review[key]["winner"] == answer
                and review[key]["valid"] is True):
            good.append(key)
        m = row["metadata"]
        word, n = m["canonical_token"], m["mutation"]["index"]
        if (0 <= n < len(word) and word[:n] + word[n+1:] == m["raw_token"]
                and m["source_raw"] in row["prompt"] and m["raw_token"] in m["source_raw"]):
            mutation_ok.append(key)
    result["m001"] = dict(rows=len(accepted), split=dict(Counter(r["split"] for r in accepted)),
                          blind_ids_match=set(keys) == set(blind) == set(review) == {r["pair_id"] for r in accepted},
                          bound_blind_winners=len(good), checked_one_letter_deletions=len(mutation_ok),
                          draft_payloads_match=draft == accepted,
                          export_triples_match=Counter(map(triple, accepted)) == Counter(map(triple, rowsets["dpo.train.jsonl"])),
                          provenance_matches=accepted == rowsets["provenance.jsonl"],
                          dev_rows=len(rowsets["dpo.dev.jsonl"]), exam_rows=len(rowsets["dpo.exam.jsonl"]))
    return result


if __name__ == "__main__":
    home = Path(__file__).resolve().parent
    repo = Path(subprocess.check_output(["git", "rev-parse", "--show-toplevel"], cwd=home, text=True).strip())
    print(json.dumps(inspect(repo), ensure_ascii=False, indent=2))
