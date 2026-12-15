#!/usr/bin/env python3
"""Liste les tests NUnit en échec : nom, message, premières lignes de pile.
Usage : nunit-failures.py <results.xml> <sortie.txt> [taille_max_octets]"""
import sys
import xml.etree.ElementTree as ET

xml_path, out_path = sys.argv[1], sys.argv[2]
limit = int(sys.argv[3]) if len(sys.argv) > 3 else 200000
lines = []
for tc in ET.parse(xml_path).getroot().iter("test-case"):
    if tc.get("result") != "Failed":
        continue
    msg = tc.findtext("failure/message") or tc.findtext("output") or ""
    allst = (tc.findtext("failure/stack-trace") or "").strip().splitlines()
    own = [l for l in allst if "Assets/Touchline" in l or "Touchline." in l.split("(")[0]]
    stack = [l.split(" in /github")[0][:120] + (" @" + l.split("/Tests/")[-1][:60] if "/Tests/" in l else "") for l in own[:4]] or allst[:3]
    lines.append("## " + (tc.get("fullname") or tc.get("name")))
    lines.append("  msg: " + " ".join(msg.split())[:400])
    lines.extend("  at: " + s.strip()[:200] for s in stack)
    out = " | ".join((tc.findtext("output") or "").split("\n"))
    if out.strip():
        lines.append("  out: " + out.strip()[:16000])
text = "\n".join(lines) + "\n"
n = sum(1 for l in lines if l.startswith("## "))
text = "# %d tests en échec\n" % n + text
if len(text.encode()) > limit:
    text = text.encode()[:limit].decode(errors="ignore") + "\n(tronqué)\n"
open(out_path, "w").write(text)
