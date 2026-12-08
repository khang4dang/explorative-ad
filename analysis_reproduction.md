# Reproducing the quantitative results

The seven paired questionnaire tests and their direction-only sensitivity checks reproduce the IUI manuscript's item-level results. Two items survived Holm correction. The archived coded trace supports 111 information-seeking questions from **14 contributors among 15 enrolled participants**. Both the working manuscript and the August 21 submission describe all 15 as asking questions. The contributor count, denominators, and interval definitions below matter when interpreting the published summaries.

## Run from the release root

The checked-in CSVs are study-level summaries. Recomputing them requires authorized access to the corresponding private files. The commands below take the private inputs by path and write only aggregate results. The questionnaire and coded-trace runs were tested on Intel macOS 26.5.2 with Python 3.12.16, NumPy 2.3.5, openpyxl 3.1.5 and base R 4.3.3.

```sh
# Set STUDY to the location of the private study archive.
Q=analysis/quantitative
OUT="$(mktemp -d)"
python3.12 -m venv "$OUT/venv"
"$OUT/venv/bin/python" -m pip install -r "$Q/requirements.txt"

"$OUT/venv/bin/python" "$Q/questionnaire.py" \
  "$STUDY/Likert Scale Data.xlsx" "$OUT/results" --sheet Sheet1

"$OUT/venv/bin/python" "$Q/trace_workbook.py" \
  "$STUDY/AI Q&A.xlsx" "$OUT/results" --demographics "$STUDY/Demographic Information.csv"

# Alternative entry points for the archived processed data.
Rscript --vanilla "$Q/trace.R" \
  "$STUDY/outputs/iui27_aiqa_analysis/intermediate/processed_trace.csv" "$OUT/from-csv"
"$OUT/venv/bin/python" "$Q/trace_workbook.py" \
  "$STUDY/outputs/iui27_aiqa_analysis/AI_QA_Analysis.xlsx" "$OUT/from-workbook"

diff -r "$Q/results" "$OUT/results"
```

The source-workbook reader ports the quantitative fields of the archived JavaScript preprocessing to Python. It uses the same private participant grouping, including the single unmatched header resolved after 14 exact one-to-one matches. It reads the supplied annotations, scores and sequence fields into memory and forwards the coded columns to R. It can also read those same fields from the **Processed Trace** sheet of the archived analysis workbook. The R entry point accepts the private processed CSV directly. The aggregate files use fixed filenames and may replace previous results in the selected output directory. Runtime logging uses a separate input layout and commands. [Runtime reproduction](analysis/runtime/README.md)

## Questionnaire

The original IUI input contains 315 integer scores (1–5), 15 participant columns and 21 stage–item combinations. Pairing uses a common column across stages and a verbatim match on statement text. Only Experiment 3 enters the calculation. Seven common statements each contribute 15 pairs. Six augmentation-only statements and one baseline-only spatial-audio statement contribute descriptive statistics. The stage order was fixed. Changes compare production AD at first viewing with the complete augmented repeat.

`questionnaire.py` is a new implementation of the published definitions. The archived private analysis workbook records the results and describes an external analysis. The workspace questionnaire inspection script reads sheets but does not calculate the paired tests. An earlier Experiment 3 notebook uses a different analysis, including paired t tests and a composite. Its original code cell also ran in a private temporary directory with Python 3.13.5, NumPy 2.1.3, pandas 3.0.3, SciPy 1.15.3 and Matplotlib 3.10.0. Its hard-coded participant rows and individual figures stay private.

For each repeated item, the script computes medians and type-7 quartiles, counts higher, unchanged and lower scores, drops zero differences for signed ranks and gives equal absolute differences their midrank. The two-sided exact test enumerates all signs and counts absolute signed sums at least as extreme as observed. Holm adjustment spans the seven items. The matched-pairs rank-biserial correlation is the positive minus negative rank sum divided by their sum. Percentile 95% intervals resample the 15 pairs with replacement 50,000 times per item and recompute ranks within every resample. All-zero resamples have undefined effects and are excluded from those intervals. The CSV reports the number of defined resamples. The independent implementation uses NumPy PCG64 seeds 20260806 through 20260812 in C1–C7 order.

| Item | Lower / same / higher | Signed-rank p | Holm p | Direction-only sign p |
| --- | --- | ---: | ---: | ---: |
| C1 Locate performers | 1 / 4 / 10 | .02148 | .10742 | .01172 |
| C2 Visual layout | 2 / 4 / 9 | .04102 | .16406 | .06543 |
| C3 Presence | 2 / 6 / 7 | .14844 | .29688 | .17969 |
| C4 Explore space | 3 / 5 / 7 | .19531 | .29688 | .34375 |
| C5 Attention | 1 / 7 / 7 | .04688 | .16406 | .07031 |
| C6 Picture actions | 0 / 5 / 10 | .00195 | .01367 | .00195 |
| C7 Understand events | 0 / 7 / 8 | .00781 | .04688 | .00781 |

The sensitivity analysis applies a two-sided exact binomial sign test to non-tied changes. It checks direction without using the ranks or sizes of changes. Sign-test values are unadjusted as in the appendix. Across 105 pairs, 58 increased, 38 stayed equal and nine decreased. Each participant supplied seven pairs. The primary inference is by item.

For baseline-only and augmentation-only items, agreement is a score of 4 or 5, with a two-sided 95% Wilson interval. Fourteen of 15 agreed they liked asking questions and 13 of 15 agreed the tone suited them. Three of 15 agreed with the baseline spatial-audio item. The full distributions and denominators are in the results. [Paired results](analysis/quantitative/results/questionnaire_paired.csv) · [Stage-specific results](analysis/quantitative/results/questionnaire_stage_specific.csv)

**Numerical checks.** Running the script on the source workbook and independently on the archived analysis workbook's **Raw Pseudonymized** sheet produced byte-identical output CSVs. Archived signed-rank sums, exact p-values, sign tests, Holm values and rank-biserial point estimates matched. Two bootstrap lower bounds differed from archived full-precision results. For C2 the new lower bound is .19038 and the workbook gives .18681 (both round to .19). For C4 the new lower bound is −.17159 and the workbook gives −.18182. The original item-specific seeds and generator were unavailable. These differences are in resampled intervals, without a change to the exact tests.

**Input version sensitivity.** A December 2025 Experiment 3 workbook has six entries marked N/A on the augmentation-only items. The August 2026 IUI workbook has all 315 scores populated. Running the earlier workbook with `--sheet Sheet1 --allow-missing` leaves the seven paired tests and the baseline-only item unchanged. The augmentation-only denominators are 14 in the earlier workbook and 15 in the IUI source. The files alone do not establish how the missing entries were resolved. The committed output uses the IUI source. No missing values were imputed.

## Coded interaction trace

The archived preprocessing script reads the annotations in the Q&A workbook. It takes the first overall accuracy, groundedness and error-type columns. It derives contextual dependence from the recorded elaboration, clarification, coreference or change/compare labels. It maps the source COT code to MOT and retains an explicit doubled count intent as one turn with two assignments. A parenthetical manual correction identifies intended speech for the analysis. It does not change the transcript that was originally sent to the model.

The source has 215 rows. Practice contributes 101 user turns, of which 100 have a coded question type. The primary condition has 114 rows. Excluding one all-N/A placeholder leaves 113 user turns. Two further turns lack an information-seeking question type, yielding 111 questions. The 54 pause episodes are unique participant and numeric pause-number pairs. Turn position comes from order within each participant and condition, with consecutive equal pause numbers marking follow-ups. Transitions and the head-turn field are archived annotations.

Among all 15 enrolled participants, the question-count median was 5 (IQR 4–9) and range 0–21. The range among the 14 contributors was 3–21. Sixty of 111 questions were marked context-dependent and 57 were later questions in the same pause. Fully correct answers numbered 53/111 against the transcript received by the model and 49/111 after requiring both a correct answer and preserved speech recognition (Exact or Close). For image groundedness, 73/90 assessable rows were Supported, 7 Partial and 10 Unverifiable. The denominator excludes 5 No Claim and 16 missing labels. There were no Contradicted labels among primary questions. [Inventory](analysis/quantitative/results/trace_inventory.csv) · [Rates and intervals](analysis/quantitative/results/trace_rates.csv)

Cohort rates weight questions equally. Their percentile intervals resample contributing participants as clusters 20,000 times with replacement (R seed 2701). Each of the five exploratory contrasts computes rate differences within participants who contributed both levels, then weights those participants equally. Missing or inapplicable head-turn and ASR levels are excluded from the associated contrast. The script enumerates all sign assignments for the mean paired difference, bootstraps the differences 20,000 times with seed 2702 plus the paired sample size, and applies Holm correction across five tests. None remains below .05 after correction. The rate conditioning and unit of analysis explain why pooled and within-participant differences can have different directions. [Paired contrasts](analysis/quantitative/results/inferential_tests.csv)

`trace.R` adapts the existing study R code. Its published outputs cover the cohort inventory, rates, ASR, answer accuracy, groundedness, question and error categories, conversation, pause transitions and the five contrasts. The original program additionally emits individual and episode tables, example dialogue and detailed QC. Those artifacts belong in private storage. The release calculates rates from the recorded labels. It does not generate annotations.

## Cross-check against the original trace pipeline

In the private study working directory, the original preprocessing script and unmodified original R script were both rerun. The source workbook has a blank legacy Excel comment author. This prevented the historical workbook importer from reading it directly. A temporary normalization changed only that field, preserving the worksheet XML, cached hyperlink values, formulas, annotations and comments. The regenerated 215-row private trace CSV matched the archived processed CSV byte for byte. All 20 fields consumed by the public statistical reader independently matched that CSV on every row.

These are the private-pipeline commands. `NODE_PATH` must point to a Node modules directory containing the original import dependency, `@oai/artifact-tool` (tested 2.8.229 with Node 22.18.0). The release's Python/R pipeline above runs independently of this package. Run in the private study root, with the scripts and media hierarchy present. The original programs export sensitive outputs, so their destination must be private.

```sh
cd "$STUDY"
AUDIT="$(mktemp -d)"
export AUDIT
python3 - <<'AUDITPY'
import os, re, zipfile
from pathlib import Path

target = Path(os.environ["AUDIT"]) / "input.xlsx"
with zipfile.ZipFile("AI Q&A.xlsx") as src, zipfile.ZipFile(target, "w") as dst:
    for part in src.infolist():
        data = src.read(part)
        if part.filename == "xl/comments1.xml":
            data = re.sub(rb"<author\s*/>|<author>\s*</author>", b"<author>Study</author>", data)
        dst.writestr(part, data)
AUDITPY
node analysis/prepare_aiqa_data.mjs "$AUDIT/input.xlsx" \
  'Demographic Information.csv' "$AUDIT/regenerated" > "$AUDIT/preprocessing.log"
cmp "$AUDIT/regenerated/processed_trace.csv" \
  outputs/iui27_aiqa_analysis/intermediate/processed_trace.csv
Rscript --vanilla analysis/analyze_aiqa_trace.R \
  outputs/iui27_aiqa_analysis/intermediate/processed_trace.csv \
  "$AUDIT/original" "$AUDIT/trace.pdf" "$AUDIT/trace.png" > "$AUDIT/analysis.log"
```

The historical cohort overview, context, question types, ASR, overall accuracy, groundedness, conversation, transitions, turn position and five-contrast tables matched their saved CSVs byte for byte. The release keeps selected aggregate columns from these calculations. Frequencies, denominators, rates, exact tests and bootstrap estimates agree wherever the corresponding columns are retained.

## Runtime and motion

The original R script reproduced the three archived timing and motion summary CSVs byte-for-byte using the private headset inputs. It selected 15 logs from 21 candidates and counted 113 recordings and 112 playback-finished markers. The reported 5.81 s median measures recording stop to parsed text. There was no event identifying audible playback onset. A new motion-clock sensitivity check uses elapsed wall time where the relative clock restarts. The participant-median speeds change from 3.48 to 3.36°/s during playback and from 1.12 to 1.06°/s during inquiry. The runtime guide gives the original and release commands, event definitions, exclusions and both clock alignments. [Runtime reproduction](analysis/runtime/README.md)

## Limits of verification

The August 21 submission reports inter-rater agreement and Krippendorff’s alpha after independent recoding. The archived statistical pipeline uses the final analysis labels and contains a hard-coded 53% historical complete-tuple agreement. These describe different stages and measures. The release omits that hard-coded statistic. Reproduction of the later per-field agreement and multi-label results requires the separate complete pre-adjudication records for both coders. Agreement cannot be recovered from the final labels or the manuscript totals. The public results cover quantitative questionnaire, coded-trace and runtime outcomes. Interview coding and qualitative material are outside this release.

A November study response reports a subsequent four-way classification of the 57 later turns. The interaction workbook records overlapping conversationality labels and does not contain the complete independent four-way recoding. The four category counts and their initial agreement therefore remain unverified.
