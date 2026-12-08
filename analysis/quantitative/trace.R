# Aggregate-only adaptation of the study's analyze_aiqa_trace.R.
# Input is the original private processed_trace.csv or the coded stream from trace_workbook.py.
args <- commandArgs(trailingOnly = TRUE)
if (length(args) != 2) stop("Usage: Rscript trace.R <coded CSV or -> <aggregate output directory>")
input_csv <- if (args[1] == "-") file("stdin") else args[1]
output_dir <- args[2]
dir.create(output_dir, recursive = TRUE, showWarnings = FALSE)

d <- read.csv(input_csv, check.names = FALSE, stringsAsFactors = FALSE, na.strings = character())
all_participants <- sort(unique(d$Pseudonym))
d$ASRIntentPreserved <- d$ASRMatch %in% c("Exact", "Close")
d$EndToEndFullyCorrect <- as.integer(d$ASRIntentPreserved & d$FullyCorrect == 1)
d$EndToEndCorrectOrPartial <- as.integer(d$ASRIntentPreserved & d$CorrectOrPartial == 1)
d$LaterWithinPause <- d$TurnWithinPause > 1

eval_turns <- subset(d, Experiment == "ExplorativeAD" & AnalysisEligibleUserTurn == "Yes")
eval_q <- subset(d, Experiment == "ExplorativeAD" & InformationSeekingQuery == "Yes")
practice_turns <- subset(d, Experiment == "Practice" & AnalysisEligibleUserTurn == "Yes")
practice_q <- subset(d, Experiment == "Practice" & InformationSeekingQuery == "Yes")
write_table <- function(x, name) write.csv(x, file.path(output_dir, name), row.names = FALSE, na = "")

cluster_prop_ci <- function(data, outcome, B = 20000, seed = 2701) {
  ok <- !is.na(data[[outcome]])
  data <- data[ok, , drop = FALSE]
  ids <- unique(data$Pseudonym)
  if (!nrow(data) || !length(ids)) return(c(estimate = NA, low = NA, high = NA))
  totals <- sapply(ids, function(id) sum(data$Pseudonym == id))
  successes <- sapply(ids, function(id) sum(data[data$Pseudonym == id, outcome] == 1))
  set.seed(seed)
  boot <- replicate(B, {
    draw <- sample(seq_along(ids), length(ids), replace = TRUE)
    sum(successes[draw]) / sum(totals[draw])
  })
  c(estimate = sum(successes) / sum(totals), low = unname(quantile(boot, .025)), high = unname(quantile(boot, .975)))
}

group_rate <- function(data, group_col, group_value, outcome = "FullyCorrect") {
  z <- data[data[[group_col]] == group_value, , drop = FALSE]
  ci <- cluster_prop_ci(z, outcome)
  data.frame(
    Group = group_value,
    N = nrow(z),
    Participants = length(unique(z$Pseudonym)),
    Successes = sum(z[[outcome]] == 1),
    Rate = ci[["estimate"]],
    CI_Low = ci[["low"]],
    CI_High = ci[["high"]],
    stringsAsFactors = FALSE
  )
}

paired_compare <- function(data, group_col, level_a, level_b, outcome, contrast) {
  z <- data[data[[group_col]] %in% c(level_a, level_b), c("Pseudonym", group_col, outcome), drop = FALSE]
  names(z)[2:3] <- c("Group", "Outcome")
  rates <- aggregate(Outcome ~ Pseudonym + Group, z, mean)
  wide <- reshape(rates, idvar = "Pseudonym", timevar = "Group", direction = "wide")
  col_a <- paste0("Outcome.", level_a)
  col_b <- paste0("Outcome.", level_b)
  if (!all(c(col_a, col_b) %in% names(wide))) {
    return(data.frame(Contrast = contrast, Outcome = outcome, LevelA = level_a, LevelB = level_b, ParticipantsPaired = 0, MeanDifferencePP = NA, CI_LowPP = NA, CI_HighPP = NA, ExactSignFlipP = NA))
  }
  wide <- wide[complete.cases(wide[, c(col_a, col_b)]), ]
  differences <- wide[[col_a]] - wide[[col_b]]
  n <- length(differences)
  set.seed(2702 + n)
  boot <- if (n) replicate(20000, mean(sample(differences, n, replace = TRUE))) else NA
  observed <- if (n) mean(differences) else NA
  if (n > 0 && n <= 20) {
    masks <- 0:(2^n - 1)
    perm_means <- vapply(masks, function(mask) {
      signs <- ifelse(bitwAnd(mask, bitwShiftL(1L, 0:(n - 1))) != 0, 1, -1)
      mean(differences * signs)
    }, numeric(1))
    p <- mean(abs(perm_means) >= abs(observed) - 1e-12)
  } else {
    p <- NA
  }
  data.frame(
    Contrast = contrast,
    Outcome = outcome,
    LevelA = level_a,
    LevelB = level_b,
    ParticipantsPaired = n,
    MeanDifferencePP = 100 * observed,
    CI_LowPP = if (n) 100 * unname(quantile(boot, .025)) else NA,
    CI_HighPP = if (n) 100 * unname(quantile(boot, .975)) else NA,
    ExactSignFlipP = p,
    stringsAsFactors = FALSE
  )
}

# Group summaries keep query-weighted rates and participant-cluster uncertainty.
summary_metrics <- list(
  context_dependent = as.integer(eval_q$ContextDependent == "Yes"),
  later_within_pause = as.integer(eval_q$LaterWithinPause),
  asr_preserved = as.integer(eval_q$ASRIntentPreserved),
  fully_correct = eval_q$FullyCorrect,
  correct_or_partial = eval_q$CorrectOrPartial,
  end_to_end_fully_correct = eval_q$EndToEndFullyCorrect,
  end_to_end_correct_or_partial = eval_q$EndToEndCorrectOrPartial
)
rates <- do.call(rbind, lapply(names(summary_metrics), function(name) {
  binary <- summary_metrics[[name]]
  ci <- cluster_prop_ci(transform(eval_q, binary = binary), "binary")
  data.frame(metric = name, numerator = sum(binary), denominator = length(binary),
             rate = ci[["estimate"]], low = ci[["low"]], high = ci[["high"]])
}))
write_table(rates, "trace_rates.csv")

counts <- as.integer(table(factor(eval_q$Pseudonym, levels = all_participants)))
episodes <- unique(eval_q[, c("Pseudonym", "PauseNumber")])
numeric_episodes <- episodes[grepl("^[0-9]+$", episodes$PauseNumber), ]
sizes <- table(interaction(eval_q$Pseudonym, eval_q$PauseNumber, drop = TRUE))
inventory <- c(source_rows = nrow(d), participants_in_source = length(all_participants),
               practice_turns = nrow(practice_turns), practice_queries = nrow(practice_q),
               primary_rows = sum(d$Experiment == "ExplorativeAD"), primary_turns = nrow(eval_turns),
               primary_queries = nrow(eval_q), contributors = sum(counts > 0), zero_queries = sum(counts == 0),
               questions_min = min(counts), questions_min_contributors = min(counts[counts > 0]),
               questions_max = max(counts), questions_median = median(counts),
               questions_q1 = unname(quantile(counts, .25)), questions_q3 = unname(quantile(counts, .75)),
               pause_episodes = nrow(numeric_episodes), questions_per_pause_mean = mean(sizes),
               questions_per_pause_median = median(sizes), questions_per_pause_min = min(sizes),
               questions_per_pause_max = max(sizes))
write_table(data.frame(metric = names(inventory), value = unname(inventory)), "trace_inventory.csv")

# Question taxonomy. Multi-label membership percentages may sum above 100%; x2 is retained in assignments.
type_labels <- c(
  SCN = "Scene overview / summary", ACT = "Actions / activities", CNT = "Counts (people/objects)", IDR = "Identity / roles", APP = "Appearance / attributes", COS = "Costumes / attire", SET = "Setting / environment", LOC = "Spatial layout / positions", MOT = "Movement / change over time", DNC = "Dance / choreography", MUS = "Music / instruments / vocals", OBJ = "Objects / props", REL = "Relationships / social ties", WHY = "Causal / intent"
)
type_rows <- lapply(names(type_labels), function(code) {
  hit <- grepl(paste0("(^|; )", code, "(;|$)"), eval_q$QuestionTypes)
  z <- eval_q[hit, , drop = FALSE]
  extra_x2 <- if (code == "CNT") sum(z$ExplicitQuestionMultiplicity - 1) else 0
  data.frame(
    Code = code,
    QuestionType = unname(type_labels[[code]]),
    InteractionRows = nrow(z),
    PercentOfQueries = 100 * nrow(z) / nrow(eval_q),
    IntentAssignments = nrow(z) + extra_x2,
    stringsAsFactors = FALSE
  )
})
question_types <- do.call(rbind, type_rows)
question_types <- question_types[order(-question_types$InteractionRows, question_types$Code), ]
write_table(question_types[, c("Code", "QuestionType", "InteractionRows", "PercentOfQueries", "IntentAssignments")], "question_types.csv")

# Transcription fidelity, keeping the manual-correction audit separate from the model-answer score.
asr_levels <- c("Exact", "Close", "Partial", "Mismatch", "NoAudio", "NoText", "Unintelligible", "Missing")
asr_rows <- lapply(asr_levels, function(level) {
  z <- eval_q[eval_q$ASRMatch == level, , drop = FALSE]
  if (!nrow(z)) return(NULL)
  data.frame(
    ASRMatch = level,
    N = nrow(z),
    Percent = 100 * nrow(z) / nrow(eval_q),
    Participants = length(unique(z$Pseudonym)),
    ManualCorrectionAnnotations = sum(z$ManualCorrectionPresent == "Yes"),
    FullyCorrectAnswers = sum(z$FullyCorrect),
    FullyCorrectPercent = 100 * mean(z$FullyCorrect),
    CorrectOrPartialPercent = 100 * mean(z$CorrectOrPartial),
    EndToEndFullyCorrect = sum(z$EndToEndFullyCorrect),
    stringsAsFactors = FALSE
  )
})
asr_summary <- do.call(rbind, asr_rows)
write_table(asr_summary, "asr_summary.csv")

# Accuracy and groundedness distributions.
accuracy_levels <- c("CORRECT", "PARTIAL", "INCORRECT", "NO_ANSWER", "REFUSAL", "UNVERIFIABLE", "Missing")
accuracy_summary <- do.call(rbind, lapply(accuracy_levels, function(level) {
  z <- eval_q[eval_q$AccuracyOverall == level, , drop = FALSE]
  if (!nrow(z)) return(NULL)
  data.frame(Label = level, N = nrow(z), Percent = 100 * nrow(z) / nrow(eval_q), Participants = length(unique(z$Pseudonym)), stringsAsFactors = FALSE)
}))
write_table(accuracy_summary, "accuracy_summary.csv")
ground_levels <- c("SUPPORTED", "PARTIAL", "CONTRADICTED", "UNVERIFIABLE", "NO_CLAIM", "Missing")
groundedness_summary <- do.call(rbind, lapply(ground_levels, function(level) {
  z <- eval_q[eval_q$Groundedness == level, , drop = FALSE]
  if (!nrow(z)) return(NULL)
  data.frame(Label = level, N = nrow(z), PercentAllQueries = 100 * nrow(z) / nrow(eval_q), Participants = length(unique(z$Pseudonym)), stringsAsFactors = FALSE)
}))
write_table(groundedness_summary, "groundedness_summary.csv")

# Conversation labels overlap by design; group-level performance uses the binary context-dependence flag.
context_group <- rbind(
  group_rate(eval_q, "ContextDependent", "No", "FullyCorrect"),
  group_rate(eval_q, "ContextDependent", "Yes", "FullyCorrect")
)
context_group$CorrectOrPartial <- sapply(context_group$Group, function(g) sum(eval_q$CorrectOrPartial[eval_q$ContextDependent == g]))
context_group$CorrectOrPartialPercent <- sapply(context_group$Group, function(g) 100 * mean(eval_q$CorrectOrPartial[eval_q$ContextDependent == g]))
context_group$FullySupported <- sapply(context_group$Group, function(g) sum(eval_q$FullySupported[eval_q$ContextDependent == g]))
context_group$FullySupportedPercentAllQueries <- sapply(context_group$Group, function(g) 100 * mean(eval_q$FullySupported[eval_q$ContextDependent == g]))
context_group$Label <- ifelse(context_group$Group == "Yes", "Context-dependent", "Standalone/current-view")
write_table(context_group, "context_group_summary.csv")

conversation_patterns <- c("Standalone", "Follow-up: Elaborate", "Follow-up: Clarify/Confirm", "Coreference/Ellipsis", "Change/Compare")
conversation_summary <- do.call(rbind, lapply(conversation_patterns, function(pattern) {
  z <- eval_q[grepl(pattern, eval_q$ConversationalityLabels, fixed = TRUE), , drop = FALSE]
  data.frame(
    ConversationPattern = pattern,
    N = nrow(z),
    PercentOfQueries = 100 * nrow(z) / nrow(eval_q),
    stringsAsFactors = FALSE
  )
}))
write_table(conversation_summary[, c("ConversationPattern", "N", "PercentOfQueries")], "conversation_patterns.csv")

# Pause/head-turn sequence structure.
transition_order <- c("First inquiry", "New pause + head turn", "New pause + same heading", "Within pause + head turn", "Within pause + same view", "Within pause + head not recorded", "New pause + head not recorded", "Pause not recorded")
transition_summary <- do.call(rbind, lapply(transition_order, function(label) {
  z <- eval_q[eval_q$PauseTransition == label, , drop = FALSE]
  if (!nrow(z)) return(NULL)
  data.frame(
    Transition = label,
    N = nrow(z),
    Percent = 100 * nrow(z) / nrow(eval_q),
    stringsAsFactors = FALSE
  )
}))
write_table(transition_summary[, c("Transition", "N", "Percent")], "transition_summary.csv")

turn_position_summary <- rbind(
  group_rate(transform(eval_q, TurnPosition = ifelse(LaterWithinPause, "Later within pause", "First in pause")), "TurnPosition", "First in pause", "FullyCorrect"),
  group_rate(transform(eval_q, TurnPosition = ifelse(LaterWithinPause, "Later within pause", "First in pause")), "TurnPosition", "Later within pause", "FullyCorrect")
)
turn_position_summary$CorrectOrPartial <- sapply(turn_position_summary$Group, function(g) sum(eval_q$CorrectOrPartial[ifelse(eval_q$LaterWithinPause, "Later within pause", "First in pause") == g]))
turn_position_summary$CorrectOrPartialPercent <- sapply(turn_position_summary$Group, function(g) 100 * mean(eval_q$CorrectOrPartial[ifelse(eval_q$LaterWithinPause, "Later within pause", "First in pause") == g]))
turn_position_summary$ContextDependentPercent <- sapply(turn_position_summary$Group, function(g) 100 * mean(eval_q$ContextDependent[ifelse(eval_q$LaterWithinPause, "Later within pause", "First in pause") == g] == "Yes"))
write_table(turn_position_summary, "turn_position_summary.csv")

# Multi-label failure taxonomy.
error_codes <- c("COUNT", "ACT", "ID", "ATTR", "UNVERIFIABLE", "HALLUC", "LOC", "TEMP", "OBJ", "RECYCLED")
error_descriptions <- c(COUNT = "Incorrect number", ACT = "Incorrect action/activity", ID = "Incorrect identity/role", ATTR = "Incorrect attribute", UNVERIFIABLE = "Claim not checkable from image", HALLUC = "Fabricated entity/detail", LOC = "Incorrect position/direction", TEMP = "Temporal claim from single image", OBJ = "Incorrect object", RECYCLED = "Stale information from prior turn")
error_rows <- lapply(error_codes, function(code) {
  z <- eval_q[grepl(paste0("(^|; )", code, "(;|$)"), eval_q$ErrorTypes), , drop = FALSE]
  if (!nrow(z)) return(NULL)
  data.frame(
    ErrorCode = code,
    ErrorType = unname(error_descriptions[[code]]),
    Queries = nrow(z),
    PercentAllQueries = 100 * nrow(z) / nrow(eval_q),
    stringsAsFactors = FALSE
  )
})
error_types <- do.call(rbind, error_rows)
error_types <- error_types[order(-error_types$Queries, error_types$ErrorCode), ]
write_table(error_types[, c("ErrorCode", "ErrorType", "Queries", "PercentAllQueries")], "error_types.csv")

# Participant-unit exploratory tests. These avoid treating 111 nested queries as independent.
test_data <- eval_q
test_data$ContextGroup <- ifelse(test_data$ContextDependent == "Yes", "Context-dependent", "Standalone")
test_data$ASRGroup <- ifelse(test_data$ASRMatch %in% c("Partial", "Mismatch"), "Degraded", ifelse(test_data$ASRMatch %in% c("Exact", "Close"), "Preserved", "Excluded"))
test_data$TurnGroup <- ifelse(test_data$LaterWithinPause, "Later within pause", "First in pause")
test_data$HeadGroup <- ifelse(test_data$HeadTurn %in% c("Yes", "No"), test_data$HeadTurn, "Excluded")
inferential <- rbind(
  paired_compare(test_data, "ContextGroup", "Context-dependent", "Standalone", "FullyCorrect", "Context dependence: fully correct"),
  paired_compare(test_data, "ContextGroup", "Context-dependent", "Standalone", "CorrectOrPartial", "Context dependence: correct or partial"),
  paired_compare(test_data[test_data$ASRGroup != "Excluded", ], "ASRGroup", "Degraded", "Preserved", "FullyCorrect", "ASR degradation: downstream fully correct rating"),
  paired_compare(test_data, "TurnGroup", "Later within pause", "First in pause", "FullyCorrect", "Within-pause position: fully correct"),
  paired_compare(test_data[test_data$HeadGroup != "Excluded", ], "HeadGroup", "Yes", "No", "FullyCorrect", "Head turn: fully correct")
)
inferential$HolmAdjustedP <- p.adjust(inferential$ExactSignFlipP, method = "holm")
inferential$SignificantAt05 <- ifelse(inferential$HolmAdjustedP < .05, "Yes", "No")
inferential$Interpretation <- "Exploratory paired participant-level contrast; positive difference favors LevelA. Exact sign-flip p; Holm correction across five contrasts."
write_table(inferential, "inferential_tests.csv")
