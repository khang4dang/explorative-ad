# Runtime timing and head motion

The study's R script parsed Unity event times and head-motion CSVs. The release adaptation accepts two paths and writes the three original group summaries. An optional wall-clock sensitivity run adds a fourth group table. The main analysis retains the archived event matching, session selection, clock handling and summary statistics. Base R is sufficient. The check used R 4.3.3 on x86_64-apple-darwin20. [Results](results/)

## Run the release analysis

From the repository root, set `STUDY_ROOT` to an authorized private directory containing `Participants/`. This is the parent of the participant folders. Each relevant condition directory ends in `Experiment3_ExplorativeAD/Metrics/` and contains timestamped `unity_logs*.txt` files and, where available, `head_motion.csv`. Supply the original directory structure because session selection depends on the paths.

```sh
Rscript --vanilla analysis/runtime/analyze_runtime_metrics.R "$STUDY_ROOT" /tmp/explorative-runtime-results
Rscript --vanilla analysis/runtime/analyze_runtime_metrics.R "$STUDY_ROOT" /tmp/explorative-runtime-results --wall-clock
diff -ru analysis/runtime/results /tmp/explorative-runtime-results
```

## Reproduction of the archived script

The unmodified private script was `analysis/analyze_runtime_metrics.R`, SHA-256 `caf9fc0ae2adf4da98007630e8d4f3cc107ffedcdfb11ecf8f05b8fd0fda3557`. Its working directory determines where it reads data and writes detailed outputs. The check used the following layout, with `ORIGINAL_SCRIPT` set to the absolute path of that script. All intermediate logs, selected paths, per-person and cycle-level results stayed in a private scratch directory.

```sh
scratch=$(mktemp -d)
ln -s "$STUDY_ROOT/Participants" "$scratch/Participants"
(cd "$scratch" && Rscript --vanilla "$ORIGINAL_SCRIPT" > run.log 2>&1)
```

All three aggregate files from the archived script matched the study's saved tables byte-for-byte. The release adaptation produced the same three files from the private records.

## Inclusion and interpretation

- The script finds logs in the Explorative condition directory, drops nested copies under `/files/`, then selects one session per participant by count of parsed responses, count of recording starts, and descending filename/path to break ties. Of 21 candidate logs, 15 were selected. The session folder supplies the condition. An augmented session can carry either historical Experiment 3 Android package ID.
- A new recording-start event opens a cycle. A subsequent start closes an incomplete cycle. A TTS playback-finished event closes a completed cycle. In 113 recording cycles, 112 reached playback completion. Each component uses the finite, nonnegative time differences available for that component. Fourteen participants contributed completed cycles.
- The turn table pools cycles. The participant table gives each contributing participant equal weight by taking a median within participant and then summarizing those medians. The two units yield different recording-start-to-spoken-end medians, 21.923 s across turns and 25.6925 s across participants. Quartiles use R's default type 7.
- The submitted timing table calls the 5.81 s interval “End of speech to answer playback.” Its script subtracts the recording-stop time from the parsed-answer time. This measures **recording stop to logged parsed text**. It ends before TTS generation and playback. The 10.248 s median from parsed text to playback finish combines synthesis, transfer and playback. Neither interval measures the onset of audible speech. The 21.923 s interval starts at the beginning of question recording and ends at playback finish.
- For motion, the most recent video resume/pause event labels each sample playback/inquiry. Times before the first applicable event drop out. For a `t_rel_s` CSV the first resume supplies the reference time. A `time` CSV uses the logged clock directly. Speed is the Euclidean norm of yaw and pitch velocities. The group summary uses participants' within-state medians and available finite samples. Its medians were 3.48°/s during playback (15 participants) and 1.12°/s during inquiry (14). Inquiry covers speaking, waiting and listening. The analysis is descriptive.
- The curated dialogue data and runtime event analysis use different inclusion rules and units. See [analysis reproduction](../../analysis_reproduction.md) for the trace counts.

## Motion clock sensitivity

All 12 relative-clock files contain backward jumps in `t_rel_s` when playback resumes. The archived script anchors the pause/resume timeline just once. A later sample can therefore be assigned to an earlier playback or inquiry interval. The new `--wall-clock` check computes elapsed seconds from the first `unix_ms` timestamp, adds the first sample's `t_rel_s`, and applies the same event alignment and summary rules. It keeps the three engine-clock files on their recorded time base.

The playback median changes from 3.48 to **3.36°/s** (IQR 1.57–4.67). The inquiry median changes from 1.12 to **1.06°/s** (IQR 0.91–1.50). The descriptive ordering and contributing participant counts stay the same. This alternative alignment assumes that elapsed wall time tracks elapsed engine time within each session. [Wall-clock sensitivity result](results/motion_wall_clock_sensitivity.csv)
