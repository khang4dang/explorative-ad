options(stringsAsFactors = FALSE)

# Release adaptation of the archived study analysis. Only group summaries are written.
args <- commandArgs(trailingOnly = TRUE)
wall_clock_check <- length(args) == 3L && args[3] == "--wall-clock"
if (length(args) != 2L && !wall_clock_check) {
  stop("Usage: Rscript analyze_runtime_metrics.R <private-study-root> <output-dir> [--wall-clock]")
}
root <- normalizePath(args[1], mustWork = TRUE)
participant_root <- file.path(root, "Participants")
output_dir <- args[2]
if (!dir.exists(participant_root)) stop("Expected a Participants directory under the study root.")
dir.create(output_dir, recursive = TRUE, showWarnings = FALSE)

extract_participant <- function(path) {
  match <- regexec("Participants/([^/]+)/", path)
  parts <- regmatches(path, match)[[1]]
  if (length(parts) < 2) return(NA_character_)
  parts[2]
}

read_log <- function(path) {
  lines <- readLines(path, warn = FALSE, encoding = "UTF-8")
  keep <- grepl("^\\[[0-9.]+\\]", lines)
  lines <- lines[keep]
  time <- as.numeric(sub("^\\[([0-9.]+)\\].*$", "\\1", lines))
  data.frame(time = time, line = lines, stringsAsFactors = FALSE)
}

all_logs <- list.files(participant_root, pattern = "unity_logs.*\\.txt$",
                       recursive = TRUE, full.names = TRUE)
all_logs <- all_logs[grepl("Experiment3_ExplorativeAD/Metrics/unity_logs", all_logs)]
all_logs <- all_logs[!grepl("/files/", all_logs)]

if (!length(all_logs)) stop("No Explorative AD session logs in the study input layout.")
log_index <- do.call(rbind, lapply(all_logs, function(path) {
  log <- read_log(path)
  data.frame(
    participant = extract_participant(path),
    path = path,
    parsed_responses = sum(grepl("\\[Parsed AI Response", log$line)),
    inquiry_starts = sum(grepl("Log: Recording( follow-up)?\\.\\.\\. \\(speak now\\)", log$line)),
    lines = nrow(log),
    stringsAsFactors = FALSE
  )
}))

# Some participants have aborted or earlier runs. Select the run with the most
# parsed responses, then the most inquiry starts, then the latest filename.
log_index <- log_index[order(log_index$participant, -log_index$parsed_responses,
                             -log_index$inquiry_starts, log_index$path,
                             decreasing = c(FALSE, FALSE, FALSE, TRUE),
                             method = "radix"), ]
selected_logs <- log_index[!duplicated(log_index$participant), ]

parse_cycles <- function(path, participant) {
  log <- read_log(path)
  cycles <- list()
  current <- NULL
  for (i in seq_len(nrow(log))) {
    line <- log$line[i]
    timestamp <- log$time[i]
    if (grepl("Log: Recording( follow-up)?\\.\\.\\. \\(speak now\\)", line)) {
      if (!is.null(current)) cycles[[length(cycles) + 1]] <- current
      current <- list(participant = participant, log = basename(path),
                      recording_start = timestamp, recording_stop = NA_real_,
                      transcribed = NA_real_, parsed = NA_real_, tts_finished = NA_real_)
    } else if (!is.null(current) && grepl("Log: Stopped recording\\.", line)) {
      current$recording_stop <- timestamp
    } else if (!is.null(current) && grepl("Log: Transcribed(:| follow-up:)", line)) {
      current$transcribed <- timestamp
    } else if (!is.null(current) && grepl("\\[Parsed AI Response", line)) {
      current$parsed <- timestamp
    } else if (!is.null(current) && grepl("\\[TTS\\] Playback finished", line)) {
      current$tts_finished <- timestamp
      cycles[[length(cycles) + 1]] <- current
      current <- NULL
    }
  }
  if (!is.null(current)) cycles[[length(cycles) + 1]] <- current
  if (length(cycles) == 0) return(NULL)
  out <- do.call(rbind, lapply(cycles, as.data.frame))
  out$speech_capture_s <- out$recording_stop - out$recording_start
  out$transcription_s <- out$transcribed - out$recording_stop
  out$generation_s <- out$parsed - out$transcribed
  out$text_answer_after_speech_s <- out$parsed - out$recording_stop
  out$tts_and_playback_s <- out$tts_finished - out$parsed
  out$question_to_spoken_end_s <- out$tts_finished - out$recording_start
  out
}

cycle_list <- lapply(seq_len(nrow(selected_logs)), function(i) {
  parse_cycles(selected_logs$path[i], selected_logs$participant[i])
})
cycle_list <- cycle_list[!vapply(cycle_list, is.null, logical(1))]
if (!length(cycle_list)) stop("No recording cycles found.")
cycles <- do.call(rbind, cycle_list)

metric_names <- c("speech_capture_s", "transcription_s", "generation_s",
                  "text_answer_after_speech_s", "tts_and_playback_s",
                  "question_to_spoken_end_s")

valid_summary <- function(x) {
  x <- x[is.finite(x) & x >= 0]
  if (length(x) == 0) {
    return(data.frame(n = 0, median = NA, q1 = NA, q3 = NA, min = NA, max = NA))
  }
  data.frame(n = length(x), median = median(x), q1 = unname(quantile(x, .25)),
             q3 = unname(quantile(x, .75)), min = min(x), max = max(x))
}

latency_turn_summary <- do.call(rbind, lapply(metric_names, function(metric) {
  cbind(metric = metric, valid_summary(cycles[[metric]]))
}))

participant_latency <- do.call(rbind, lapply(split(cycles, cycles$participant), function(df) {
  values <- lapply(metric_names, function(metric) {
    x <- df[[metric]]
    x <- x[is.finite(x) & x >= 0]
    if (length(x) == 0) NA_real_ else median(x)
  })
  out <- as.data.frame(as.list(setNames(values, metric_names)))
  out$participant <- df$participant[1]
  out$completed_cycles <- sum(is.finite(df$question_to_spoken_end_s))
  out[, c("participant", "completed_cycles", metric_names)]
}))

latency_participant_summary <- do.call(rbind, lapply(metric_names, function(metric) {
  cbind(metric = metric, valid_summary(participant_latency[[metric]]))
}))

parse_motion <- function(path, log_path, participant) {
  motion <- tryCatch(read.csv(path, check.names = FALSE), error = function(e) NULL)
  if (is.null(motion) || nrow(motion) == 0) return(NULL)
  if ("t_rel_s" %in% names(motion)) {
    motion_time <- as.numeric(motion$t_rel_s)
    if (wall_clock_check) {
      # The historical logger can restart t_rel_s at a later resume event.
      # Preserve the first sample's offset and use wall time for later samples.
      if (!"unix_ms" %in% names(motion)) stop("Missing unix_ms for relative-clock sensitivity check.")
      wall_ms <- as.numeric(motion$unix_ms)
      if (any(!is.finite(wall_ms)) || any(diff(wall_ms) < 0)) {
        stop("Nonfinite or decreasing unix_ms in the relative-clock motion data.")
      }
      motion_time <- (wall_ms - wall_ms[1]) / 1000 + motion_time[1]
    }
    relative_clock <- TRUE
  } else if ("time" %in% names(motion)) {
    motion_time <- as.numeric(motion$time)
    relative_clock <- FALSE
  } else {
    return(NULL)
  }

  log <- read_log(log_path)
  event_rows <- grepl("Log: Video (resumed|paused)", log$line)
  events <- log[event_rows, ]
  if (nrow(events) == 0) return(NULL)
  events$state <- ifelse(grepl("Video resumed", events$line), "playback", "inquiry")
  if (relative_clock) {
    first_resume <- events$time[events$state == "playback"][1]
    events$time <- events$time - first_resume
  }
  events <- events[order(events$time), ]
  interval <- findInterval(motion_time, events$time)
  state <- rep(NA_character_, length(interval))
  valid_interval <- interval > 0
  state[valid_interval] <- events$state[interval[valid_interval]]

  yaw_speed <- suppressWarnings(as.numeric(motion$angVelYaw))
  pitch_speed <- suppressWarnings(as.numeric(motion$angVelPitch))
  angular_speed <- sqrt(yaw_speed^2 + pitch_speed^2)
  angular_speed[!is.finite(angular_speed)] <- NA_real_
  data.frame(participant = participant, time = motion_time, state = state,
             angular_speed_deg_s = angular_speed)
}

motion_list <- lapply(seq_len(nrow(selected_logs)), function(i) {
  metric_dir <- dirname(selected_logs$path[i])
  motion_path <- file.path(metric_dir, "head_motion.csv")
  if (!file.exists(motion_path)) return(NULL)
  parse_motion(motion_path, selected_logs$path[i], selected_logs$participant[i])
})
motion_list <- motion_list[!vapply(motion_list, is.null, logical(1))]
motion <- do.call(rbind, motion_list)

motion_participant_state <- do.call(rbind, lapply(
  split(motion, interaction(motion$participant, motion$state, drop = TRUE)),
  function(df) {
    x <- df$angular_speed_deg_s
    x <- x[is.finite(x)]
    if (length(x) == 0) return(NULL)
    data.frame(participant = df$participant[1], state = df$state[1],
               samples = length(x), median_angular_speed_deg_s = median(x),
               mean_angular_speed_deg_s = mean(x),
               q1_angular_speed_deg_s = unname(quantile(x, .25)),
               q3_angular_speed_deg_s = unname(quantile(x, .75)))
  }
))

motion_state_summary <- do.call(rbind, lapply(split(motion_participant_state,
                                                   motion_participant_state$state),
                                             function(df) {
  x <- df$median_angular_speed_deg_s
  data.frame(state = df$state[1], participants = length(x),
             median_participant_median_deg_s = median(x),
             q1 = unname(quantile(x, .25)), q3 = unname(quantile(x, .75)),
             min = min(x), max = max(x))
}))

if (wall_clock_check) {
  write.csv(motion_state_summary, file.path(output_dir, "motion_wall_clock_sensitivity.csv"), row.names = FALSE)
  print(motion_state_summary)
  quit(status = 0)
}

write.csv(latency_turn_summary, file.path(output_dir, "latency_turn_summary.csv"), row.names = FALSE)
write.csv(latency_participant_summary,
          file.path(output_dir, "latency_participant_summary.csv"), row.names = FALSE)
write.csv(motion_state_summary, file.path(output_dir, "motion_state_summary.csv"), row.names = FALSE)

cat("Selected logs:", nrow(selected_logs), "\n")
cat("Participants with completed response cycles:",
    length(unique(cycles$participant[is.finite(cycles$tts_finished)])), "\n")
cat("Completed response cycles:", sum(is.finite(cycles$tts_finished)), "\n")
print(latency_turn_summary)
print(latency_participant_summary)
print(motion_state_summary)
