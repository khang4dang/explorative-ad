"""Independent reproduction of the seven paired items and stage-specific ratings."""
import argparse
import csv
import math
from collections import Counter
from itertools import product
from pathlib import Path

import numpy as np
from openpyxl import load_workbook


ITEMS = {
    "C1": "I could clearly tell where the performers were.",
    "C2": "I felt confident about the visual layout of the space.",
    "C3": "I felt like I was really inside the performance.",
    "C4": "I wanted to keep exploring and turning to different parts of the space.",
    "C5": "The performance kept my attention from start to finish.",
    "C6": "I could picture what the performers were doing.",
    "C7": "The descriptions helped me understand what is going on.",
    "E1": "The interaction with the AI felt easy to use.",
    "E2": "The AI assistant felt like it was having a conversation with me.",
    "E3": "I liked being able to ask questions when I was curious.",
    "E4": "The AI gave me answers in a tone that suited me.",
    "E5": "The level of detail in the responses matched what I needed.",
    "E6": "The AI's responses felt natural and conversational rather than robotic.",
    "B1": "The spatial audio helped me follow the performers.",
}
BASELINE = "TraditionalAD"
AUGMENTED = "ExplorativeAD"


def read_scores(path, sheet, allow_missing):
    workbook = load_workbook(path, read_only=True, data_only=True)
    try:
        rows = iter(workbook[sheet].values)
        for header in rows:
            if "Statement" in header and "AD Type" in header:
                break
        else:
            raise ValueError("Missing AD Type and Statement headers")
        start = header.index("Statement") + 1
        keys = list(header[start:start + 15])
        if len(keys) != 15 or not all(keys) or len(set(keys)) != 15 or any(header[start + 15:]):
            raise ValueError("Expected 15 distinct response columns following Statement")
        names = {statement: key for key, statement in ITEMS.items()}
        experiment_col = header.index("Experiment Type") if "Experiment Type" in header else None
        result = {}
        for row in rows:
            if not any(row):
                continue
            if experiment_col is not None and row[experiment_col] != "Experiment 3":
                continue
            stage = row[header.index("AD Type")]
            item = names.get(str(row[header.index("Statement")]).strip())
            if item is None or (stage, item) in result:
                raise ValueError("Unrecognized or duplicate Experiment 3 item")
            scores = []
            for value in row[start:start + 15]:
                if value in (None, "", "N/A") and allow_missing:
                    scores.append(np.nan)
                elif isinstance(value, (int, float)) and not isinstance(value, bool) and value in range(1, 6):
                    scores.append(int(value))
                else:
                    raise ValueError("Missing or invalid score (expected integer 1–5)")
            if len(scores) != 15:
                raise ValueError("Incomplete response columns")
            result[stage, item] = np.array(scores)
        expected = {(stage, key) for key in ITEMS for stage in (BASELINE, AUGMENTED)
                    if not (key.startswith("B") and stage == AUGMENTED or key.startswith("E") and stage == BASELINE)}
        if set(result) != expected:
            raise ValueError("Expected seven repeated, six augmentation-only and one baseline-only item")
        return result
    finally:
        workbook.close()


def quartiles(values):
    q1, median, q3 = np.quantile(values, [0.25, 0.5, 0.75])
    return median, q1, q3


def signed_rank_sums(changes):
    """Calculate midranks for tied absolute differences separately in every sample."""
    total_lower = np.zeros(changes.shape[:-1])
    positive = np.zeros_like(total_lower)
    negative = np.zeros_like(total_lower)
    for magnitude in range(1, 5):
        n_pos = (changes == magnitude).sum(axis=-1)
        n_neg = (changes == -magnitude).sum(axis=-1)
        midrank = total_lower + (n_pos + n_neg + 1) / 2
        positive += n_pos * midrank
        negative += n_neg * midrank
        total_lower += n_pos + n_neg
    return positive, negative


def holm(p_values):
    order = np.argsort(p_values)
    adjusted = np.zeros(len(p_values))
    adjusted[order] = np.minimum(1, np.maximum.accumulate(np.array(p_values)[order] * np.arange(len(order), 0, -1)))
    return adjusted


def paired_item(key, before, after, rng):
    observed = np.isfinite(before) & np.isfinite(after)
    before, after = before[observed], after[observed]
    diff = after - before
    nonzero = diff[diff != 0]
    positive, negative = signed_rank_sums(diff)
    abs_diff = np.abs(nonzero)
    midranks = [1 + (abs_diff < x).sum() + ((abs_diff == x).sum() - 1) / 2 for x in abs_diff]
    extreme = sum(abs(np.dot(signs, midranks)) >= abs(positive - negative)
                  for signs in product((-1, 1), repeat=len(nonzero)))
    sign_count = min((diff > 0).sum(), (diff < 0).sum())
    sign_p = min(1, 2 * sum(math.comb(len(nonzero), i) for i in range(sign_count + 1)) / 2**len(nonzero))
    boot = rng.choice(diff, size=(50000, len(diff)))
    boot_pos, boot_neg = signed_rank_sums(boot)
    valid = boot_pos + boot_neg > 0
    effects = (boot_pos[valid] - boot_neg[valid]) / (boot_pos[valid] + boot_neg[valid])
    low, high = np.quantile(effects, [0.025, 0.975]) if effects.size else (None, None)
    return dict(item=key, statement=ITEMS[key], n=len(diff),
                **dict(zip(("baseline_median", "baseline_q1", "baseline_q3"), quartiles(before))),
                **dict(zip(("augmented_median", "augmented_q1", "augmented_q3"), quartiles(after))),
                lower=int((diff < 0).sum()), same=int((diff == 0).sum()), higher=int((diff > 0).sum()),
                w_plus=float(positive), w_minus=float(negative), exact_p=extreme / 2**len(nonzero),
                rank_biserial=(positive - negative) / (positive + negative) if len(nonzero) else None,
                bootstrap_low=low, bootstrap_high=high, bootstrap_defined=len(effects), sign_p=sign_p)


def stage_item(key, values):
    values = values[np.isfinite(values)]
    n = len(values)
    counts = Counter(values)
    agreed = counts[4] + counts[5]
    p = agreed / n
    z = 1.959963984540054
    denominator = 1 + z*z/n
    center = (p + z*z/(2*n)) / denominator
    half_width = z * math.sqrt(p*(1-p)/n + z*z/(4*n*n)) / denominator
    return dict(item=key, statement=ITEMS[key], n=n,
                **dict(zip(("median", "q1", "q3"), quartiles(values))),
                **{f"score_{j}": counts[j] for j in range(1, 6)},
                agree_n=agreed, agree_rate=p, wilson_low=center-half_width, wilson_high=center+half_width)


def write_table(path, rows):
    with path.open("w", newline="", encoding="utf-8") as handle:
        writer = csv.DictWriter(handle, fieldnames=list(rows[0]), lineterminator="\n")
        writer.writeheader()
        writer.writerows(rows)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("workbook", type=Path)
    parser.add_argument("output", type=Path)
    parser.add_argument("--sheet", default="Raw Pseudonymized")
    parser.add_argument("--allow-missing", action="store_true", help="Use complete pairs and available stage-specific ratings")
    args = parser.parse_args()
    scores = read_scores(args.workbook, args.sheet, args.allow_missing)
    paired, single = [], []
    for i, key in enumerate(ITEMS):
        if key.startswith("C"):
            paired.append(paired_item(key, scores[BASELINE, key], scores[AUGMENTED, key], np.random.default_rng(20260806 + i)))
        else:
            single.append(stage_item(key, scores[BASELINE if key.startswith("B") else AUGMENTED, key]))
    for row, p in zip(paired, holm([row["exact_p"] for row in paired])):
        row["holm_p"] = p
    args.output.mkdir(parents=True, exist_ok=True)
    write_table(args.output / "questionnaire_paired.csv", paired)
    write_table(args.output / "questionnaire_stage_specific.csv", single)


if __name__ == "__main__":
    main()
