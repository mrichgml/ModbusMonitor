"""Build docs/user-manual.pdf from docs/user-manual.md.

Uses the Python markdown package and Microsoft Edge's headless print-to-PDF.
Screenshots under docs/images are embedded so the PDF is self-contained.
"""

from __future__ import annotations

import base64
import html
import re
import shutil
import subprocess
import sys
import tempfile
from pathlib import Path

import markdown

ROOT = Path(__file__).resolve().parents[1]
DOCS = ROOT / "docs"
SOURCE = DOCS / "user-manual.md"
OUTPUT = DOCS / "user-manual.pdf"

EDGE_CANDIDATES = [
    Path(r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe"),
    Path(r"C:\Program Files\Microsoft\Edge\Application\msedge.exe"),
]

IMG = re.compile(r'<img alt="([^"]*)" src="([^"]+)"\s*/?>')

CSS = """
@page {
  size: A4;
  margin: 16mm 15mm 16mm 15mm;
  @top-center {
    content: "Modbus Monitor  ·  User Manual";
    font-family: "Segoe UI", sans-serif;
    font-size: 9pt;
    color: #5c6b7a;
  }
  @bottom-right {
    content: counter(page);
    font-family: "Segoe UI", sans-serif;
    font-size: 9pt;
    color: #5c6b7a;
  }
}
@page :first {
  @top-center { content: none; }
}
* { box-sizing: border-box; }
html { font-size: 11pt; }
body {
  font-family: "Segoe UI", Calibri, sans-serif;
  color: #1c2430;
  line-height: 1.45;
  margin: 0;
}
h1 {
  font-size: 22pt;
  font-weight: 650;
  line-height: 1.2;
  margin: 0 0 10pt;
  color: #14324f;
}
h2 {
  font-size: 15pt;
  font-weight: 650;
  line-height: 1.25;
  margin: 16pt 0 6pt;
  color: #14324f;
  border-bottom: 1px solid #d5dee8;
  padding-bottom: 2pt;
  page-break-after: avoid;
}
h3 {
  font-size: 12.5pt;
  font-weight: 650;
  line-height: 1.25;
  margin: 12pt 0 4pt;
  color: #1d4e79;
  page-break-after: avoid;
}
p { margin: 0 0 8pt; orphans: 3; widows: 3; }
ul, ol { margin: 0 0 8pt; padding-left: 1.25em; }
li { margin: 0 0 2pt; }
li > p { margin: 0; }
code {
  font-family: Consolas, "Cascadia Mono", monospace;
  font-size: 0.92em;
  background: #f2f5f8;
  padding: 0 2px;
}
a { color: #1d4e79; text-decoration: none; }
hr { border: none; border-top: 1px solid #d5dee8; margin: 10pt 0 12pt; }
table {
  width: 100%;
  border-collapse: collapse;
  margin: 6pt 0 12pt;
  font-size: 9.5pt;
  line-height: 1.35;
}
thead { display: table-header-group; }
th {
  background: #e7eef5;
  font-weight: 650;
  text-align: left;
}
th, td {
  border: 0.6pt solid #c5d0dc;
  padding: 3.5pt 6pt;
  vertical-align: top;
}
tr { page-break-inside: avoid; }
figure {
  margin: 8pt 0 12pt;
  page-break-inside: avoid;
  text-align: center;
}
figure img {
  max-width: 100%;
  max-height: 115mm;
  width: auto;
  height: auto;
}
figcaption {
  font-size: 9pt;
  color: #4a5968;
  margin-top: 3pt;
}
"""


def embed_images(body: str) -> str:
    def replace(match: re.Match[str]) -> str:
        alt = match.group(1)
        src = match.group(2)
        path = (DOCS / src).resolve()
        if not path.is_file():
            return f"<p><em>{alt} (image missing)</em></p>"
        encoded = base64.b64encode(path.read_bytes()).decode("ascii")
        safe_alt = html.escape(alt, quote=True)
        return (
            "<figure>"
            f'<img alt="{safe_alt}" src="data:image/png;base64,{encoded}" />'
            f"<figcaption>{safe_alt}</figcaption>"
            "</figure>"
        )

    return IMG.sub(replace, body)


def build_html() -> str:
    source = SOURCE.read_text(encoding="utf-8")
    body = markdown.markdown(
        source,
        extensions=["tables", "fenced_code", "toc", "sane_lists", "attr_list"],
    )
    body = embed_images(body)
    return f"""<!DOCTYPE html>
<html lang="en">
<head>
<meta charset="utf-8" />
<title>Modbus Monitor — User Manual</title>
<style>{CSS}</style>
</head>
<body>
{body}
</body>
</html>
"""


def find_edge() -> Path:
    for candidate in EDGE_CANDIDATES:
        if candidate.is_file():
            return candidate
    found = shutil.which("msedge")
    if found:
        return Path(found)
    raise SystemExit("Microsoft Edge was not found. It is required to print the manual to PDF.")


def main() -> None:
    html_text = build_html()
    edge = find_edge()
    with tempfile.TemporaryDirectory(prefix="mm-manual-") as temp:
        html_path = Path(temp) / "user-manual.html"
        html_path.write_text(html_text, encoding="utf-8")
        profile = Path(temp) / "edge-profile"
        OUTPUT.parent.mkdir(parents=True, exist_ok=True)
        if OUTPUT.exists():
            OUTPUT.unlink()
        command = [
            str(edge),
            "--headless=new",
            "--disable-gpu",
            "--no-first-run",
            "--no-pdf-header-footer",
            f"--user-data-dir={profile}",
            f"--print-to-pdf={OUTPUT}",
            html_path.as_uri(),
        ]
        completed = subprocess.run(command, capture_output=True, text=True)
        if completed.returncode != 0 or not OUTPUT.is_file():
            sys.stderr.write(completed.stdout)
            sys.stderr.write(completed.stderr)
            raise SystemExit(f"Edge print failed with exit code {completed.returncode}")
    print(f"Wrote {OUTPUT} ({OUTPUT.stat().st_size} bytes)")


if __name__ == "__main__":
    main()
