#!/usr/bin/env python3
"""Fail when backend-service Cobertura line coverage is below the assessment target."""

from __future__ import annotations

import glob
import sys
import xml.etree.ElementTree as ET
from pathlib import Path


reports = [Path(path) for path in glob.glob("BlogSite.API.Tests/TestResults/**/coverage.cobertura.xml", recursive=True)]
if not reports:
    print("No Cobertura report found. Run dotnet test with XPlat Code Coverage first.", file=sys.stderr)
    raise SystemExit(2)

report = max(reports, key=lambda path: path.stat().st_mtime)
root = ET.parse(report).getroot()
line_rate = float(root.attrib.get("line-rate", "0"))
coverage = line_rate * 100
print(f"Backend service line coverage (excluding generated migrations/build output): {coverage:.2f}%")
if coverage < 80:
    print("Coverage is below the assessment requirement of 80%.", file=sys.stderr)
    raise SystemExit(1)
