"""Read Unishape Player output or an archived series. Requires Python 3.10+."""

import argparse
import csv
import json
import math
from collections import defaultdict
from pathlib import Path
from statistics import median

CASES = ("Color", "Resize", "Discs", "Lines", "Mixed", "Paths", "Spheres")
INTERVALS = ("update_ms", "render_ms", "readback_ms")
HEADER = ("case", "round", "frame", *INTERVALS)


def require(ok, message):
    if not ok:
        raise ValueError(message)


def validate(rows, pixels):
    expected = {(c, r, f) for c in CASES for r in range(4) for f in range(180)}
    require(len(rows) == len(expected), "Wrong sample count")
    for row in rows:
        key = (row["case"], int(row["round"]), int(row["frame"]))
        require(key in expected, f"Unexpected or duplicate sample {key}")
        expected.remove(key)
        a, b, c = (float(row[k]) for k in INTERVALS)
        require(0 < a <= b <= c and math.isfinite(c), f"Invalid elapsed time {key}")
    require(set(pixels) == set(CASES), "Missing capture")
    for name, count in pixels.items():
        require(1000 <= count <= 1280 * 720, f"Invalid pixel count for {name}")


def read(path):
    require(not (path / "error.txt").exists(), f"{path} contains a failed run")
    system = (path / "machine.txt").read_text(encoding="utf-8-sig").strip()
    groups = defaultdict(list)
    counts = defaultdict(dict)
    with (path / "samples.csv").open(encoding="utf-8-sig") as file:
        reader = csv.DictReader(file)
        archived = "run" in reader.fieldnames
        for row in reader:
            run = int(row.pop("run")) if archived else 1
            groups[run].append(row)
    with (path / "pixels.csv").open(encoding="utf-8-sig") as file:
        for record in csv.reader(file):
            name, number = record[-2:]
            run = int(record[0]) if archived else 1
            require(name not in counts[run], f"Duplicate capture {name}")
            counts[run][name] = int(number)
            if not archived:
                png = path / (name + ".png")
                require(name in CASES and png.is_file() and png.stat().st_size > 1000, "Missing image")
    require(groups and groups.keys() == counts.keys(), "Missing run or pixel data")
    for run, rows in groups.items():
        validate(rows, counts[run])
        yield system, rows, counts[run]


def summarize(runs):
    require(bool(runs), "No input")
    require(len({s for s, _, _ in runs}) == 1, "Use a single pipeline and hardware configuration")
    timings = defaultdict(list)
    for _, rows, _ in runs:
        for row in rows:
            for field in INTERVALS:
                timings[row["case"], field].append(float(row[field]))
    cases = {}
    for case in CASES:
        case_data = cases[case] = {}
        for field in INTERVALS:
            ordered = sorted(timings[case, field])
            case_data[field] = {
                "median": round(median(ordered), 7),
                "p95": ordered[math.ceil(0.95 * len(ordered)) - 1],
            }
    return {"machine": runs[0][0], "runs": len(runs), "samples_per_case": len(runs) * 720, "cases": cases}


def archive(folder, runs, report):
    folder.mkdir(parents=True, exist_ok=True)
    require(not any(folder.iterdir()), f"Choose an empty output directory instead of {folder}")
    (folder / "machine.txt").write_text(report["machine"] + "\n", encoding="utf-8")
    (folder / "summary.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    with (folder / "samples.csv").open("w", newline="", encoding="utf-8") as data, \
            (folder / "pixels.csv").open("w", newline="", encoding="utf-8") as counts:
        writer = csv.DictWriter(data, fieldnames=("run", *HEADER), lineterminator="\n")
        writer.writeheader()
        pixels = csv.writer(counts, lineterminator="\n")
        for i, (_, rows, coverage) in enumerate(runs, 1):
            writer.writerows({"run": i, **row} for row in rows)
            pixels.writerows((i, case, coverage[case]) for case in CASES)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("paths", nargs="+", type=Path)
    parser.add_argument("--archive", type=Path)
    parser.add_argument("--verify", action="store_true", help="Check all input archives against their saved summaries.")
    args = parser.parse_args()
    runs = []
    for path in args.paths:
        group = list(read(path))
        if args.verify:
            saved = json.loads((path / "summary.json").read_text(encoding="utf-8-sig"))
            require(summarize(group) == saved, f"Summary mismatch in {path}")
        runs.extend(group)
    report = summarize(runs)
    print(report["machine"])
    print(report["samples_per_case"], "samples per case")
    print("case        update median   render median   render p95   readback median")
    for case, row in report["cases"].items():
        print(f"{case:10s} {row['update_ms']['median']:14.4f} {row['render_ms']['median']:15.4f} "
              f"{row['render_ms']['p95']:12.4f} {row['readback_ms']['median']:17.4f}")
    if args.archive:
        archive(args.archive, runs, report)


if __name__ == "__main__":
    main()
