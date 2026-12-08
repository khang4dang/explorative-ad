"""Run aggregate R analysis from either the private Q&A workbook or its processed analysis workbook."""
import argparse
import csv
import io
import re
from pathlib import Path
import subprocess

from openpyxl import load_workbook


COLUMNS = (
    "Pseudonym", "Experiment", "ASRMatch", "FullyCorrect", "CorrectOrPartial",
    "TurnWithinPause", "AnalysisEligibleUserTurn", "InformationSeekingQuery",
    "ContextDependent", "PauseNumber", "PauseTransition", "HeadTurn", "QuestionTypes",
    "ExplicitQuestionMultiplicity", "FullySupported", "AccuracyOverall", "Groundedness",
    "ManualCorrectionPresent", "ConversationalityLabels", "ErrorTypes",
)


CONVERSATION = {
    "Standalone": r"\bS\s*[—-]\s*Standalone",
    "Follow-up: Elaborate": r"\bFE\s*[—-]\s*Follow-up",
    "Follow-up: Clarify/Confirm": r"\bFC\s*[—-]\s*Follow-up",
    "Coreference/Ellipsis": r"Coreference/Ellipsis",
    "Change/Compare": r"Change/Compare since before",
}


def participants(rows, demographics):
    # Reproduce the study's one-to-one reconciliation, including the one spelling discrepancy.
    def key(value):
        return " ".join(value.lower().split())
    with demographics.open(encoding="utf-8-sig", errors="replace", newline="") as f:
        lookup = {key(r["First Name"]): r["Pseudonym"].strip() for r in csv.DictReader(f)}
    names = {key(r["Participant"]) for r in rows}
    missing = names - lookup.keys()
    unused = set(lookup.values()) - {lookup[n] for n in names if n in lookup}
    if len(missing) == len(unused) == 1:
        lookup[missing.pop()] = unused.pop()
    if missing or len({lookup[n] for n in names}) != len(names):
        raise ValueError("Participant headers cannot be reconciled one-to-one")
    return {r["Participant"]: lookup[key(r["Participant"])] for r in rows}


def label(value):
    prefix = re.match(r"^([A-Z_]+)\b", value)
    return prefix[1] if prefix else value or "Missing"


def source_rows(sheet, demographics):
    data = iter(sheet.values)
    header = next(data)
    rows = [{k: str(v).strip() if v is not None else "" for k, v in zip(header, row)}
            for row in data if any(row)]
    ids = participants(rows, demographics)
    previous = {}
    for row in rows:
        group = (ids[row["Participant"]], row["Experiment"])
        recorded = row["Pause #"]
        pause = int(recorded) if recorded.isdigit() else None
        head = row["Head turn?"].capitalize()
        head = head if head in ("Yes", "No") else "Missing"
        position, transition = 1, "First inquiry"
        if pause is None:
            transition = "Pause not recorded"
        elif group in previous:
            last_pause, last_position = previous[group]
            within = last_pause == pause
            position = last_position + 1 if within else 1
            motion = {"Yes": "head turn", "No": "same view" if within else "same heading"}
            transition = ("Within pause + " if within else "New pause + ") + motion.get(head, "head not recorded")
        previous[group] = pause, position

        text = row["ConversationHistory_User"]
        correction = re.search(r"\(\s*Correct\s*:\s*([\s\S]*?)\s*\)\s*$", text, re.I)
        if not correction:
            correction = re.search(r"\(\s*Correct\s*:\s*([^)]*?)\s*\)", text, re.I)
        intended = correction[1].strip() if correction else text
        evidence = [intended, row["UserAudio"], row["AIAudio"], row["CapturedImages"]]
        eligible = any(v.lower() not in ("", "n/a", "na") for v in evidence)
        types = re.findall(r"\b(SCN|ACT|CNT|IDR|APP|COS|SET|LOC|MOT|COT|DNC|MUS|OBJ|REL|WHY)\b", row["Question Type"])
        types = list(dict.fromkeys("MOT" if code == "COT" else code for code in types))
        patterns = [k for k, regex in CONVERSATION.items() if re.search(regex, row["Conversationality"], re.I)]
        accuracy = label(row["Accuracy Overall 1 (single select)"])
        grounded = label(row["Accuracy Groundedness 1 (are the claims image supported?)"])
        errors = row["Accuracy Error Type 1 (multi select; choose all that apply)"]
        error_codes = [k for k in ("COUNT", "ACT", "ATTR", "ID", "HALLUC", "LOC", "TEMP", "OBJ")
                       if re.search(r"\b" + k + r"\s*\(", errors, re.I)]
        if re.search(r"\bUNVERIFIABLE\b", errors, re.I):
            error_codes.insert(0, "UNVERIFIABLE")
        if re.search(r"Recycled info from previous conversation", errors, re.I):
            error_codes.append("RECYCLED")

        yield {
            "Pseudonym": group[0], "Experiment": group[1], "ASRMatch": row["AudioTextMatch_User"] or "Missing",
            "FullyCorrect": int(accuracy == "CORRECT"), "CorrectOrPartial": int(accuracy in ("CORRECT", "PARTIAL")),
            "TurnWithinPause": position, "AnalysisEligibleUserTurn": "Yes" if eligible else "No",
            "InformationSeekingQuery": "Yes" if eligible and types else "No",
            "ContextDependent": "Yes" if any(k != "Standalone" for k in patterns) else "No",
            "PauseNumber": recorded, "PauseTransition": transition, "HeadTurn": head,
            "QuestionTypes": "; ".join(types) or "Missing",
            "ExplicitQuestionMultiplicity": 2 if re.search(r"\bx2\b", row["Question Type"], re.I) else 1,
            "FullySupported": int(grounded == "SUPPORTED"), "AccuracyOverall": accuracy,
            "Groundedness": grounded, "ManualCorrectionPresent": "Yes" if correction else "No",
            "ConversationalityLabels": "; ".join(patterns) or "Missing", "ErrorTypes": "; ".join(error_codes) or "None coded",
        }


def processed_rows(sheet):
    rows = iter(sheet.values)
    for header in rows:
        if all(name in header for name in COLUMNS):
            break
    else:
        raise ValueError("Coded trace header missing")
    positions = [header.index(name) for name in COLUMNS]
    for row in rows:
        if any(row):
            yield dict(zip(COLUMNS, (row[i] for i in positions)))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("workbook", type=Path)
    parser.add_argument("output", type=Path)
    parser.add_argument("--demographics", type=Path, help="Private mapping CSV, required with the original Q&A workbook")
    args = parser.parse_args()
    buffer = io.StringIO(newline="")
    writer = csv.DictWriter(buffer, fieldnames=COLUMNS)
    writer.writeheader()
    workbook = load_workbook(args.workbook, read_only=True, data_only=True)
    try:
        if args.demographics:
            writer.writerows(source_rows(workbook.worksheets[0], args.demographics))
        else:
            writer.writerows(processed_rows(workbook["Processed Trace"]))
    finally:
        workbook.close()
    script = Path(__file__).with_name("trace.R")
    subprocess.run(["Rscript", "--vanilla", str(script), "-", str(args.output)],
                   input=buffer.getvalue(), text=True, check=True)


if __name__ == "__main__":
    main()
