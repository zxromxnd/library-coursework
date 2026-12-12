from pathlib import Path
import sys
import xml.etree.ElementTree as ET

paths = list(Path("tests/Library.Tests/TestResults").glob("**/coverage.cobertura.xml"))
paths += list(Path("artifacts/test-results").glob("**/coverage.cobertura.xml"))
if not paths:
    sys.exit("Run dotnet test --collect:'XPlat Code Coverage' first.")
report = max(paths, key=lambda p: p.stat().st_mtime)
lines = {}
for item in ET.parse(report).findall(".//class"):
    filename = item.attrib["filename"].replace(chr(92), "/")
    if filename.endswith(("Services/LibraryService.cs", "Services/ReportService.cs")) or item.attrib["name"] == "Library.Api.Services.Validation":
        for line in item.findall("./lines/line"):
            key = (filename, line.attrib["number"])
            lines[key] = max(lines.get(key, 0), int(line.attrib["hits"]))
if not lines:
    sys.exit("Business-logic coverage is absent.")
covered = sum(hits > 0 for hits in lines.values())
rate = covered / len(lines) * 100
print(f"Business logic: {covered}/{len(lines)} lines ({rate:.2f}%)")
sys.exit(0 if rate >= 70 else 1)
