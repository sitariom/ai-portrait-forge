#!/usr/bin/env python3
"""Runtime-aware texture reference audit for AI Portrait Forge.

Wave-0-stabilization task 4.1 / 6.2 (design D5).

Extracts the 9 customized path fields of AvatarDef-derived defs from every
XML under Mods/ and Defs/, then classifies each reference using the runtime
resolution model:

  - lifestage fallback (newborn -> child -> adult) applies ONLY via a null
    field; an absent field is NOT a defect, a non-null field pointing at a
    missing file IS a candidate;
  - mask variants use the 'm' suffix (e.g. ChinHornsm.png masks ChinHorns.png);
  - A-F variants exist only in HandleRenderNode/gene texPaths context, never
    in these 9 XML fields, so they are not modeled here;
  - textures missing from this mod's Assets/ may be provided by the
    integration-target mod via ContentFinder -> classified as intentional
    external fallback candidates, NOT auto-fixed;
  - unambiguous defects (typo'd directory segments, references into this
    mod's own asset space with no file on disk) are classified as
    confirmed_defect.

Classification output (stdout + scripts/audit_texture_refs_report.txt):
  ok                         resolved inside this mod's Assets/
  confirmed_defect           missing file, unambiguous -> fix in task 4.2
  external_fallback_candidate missing here, plausibly ContentFinder-provided
                             by the target mod -> do NOT edit without in-game
                             classification
  pending_ingame             requires in-game classification (AlphaGenes)

Exit 0 = audit ran (regardless of findings); exit 1 = script error.
No /tmp dependencies; reads only the repo.
"""
import os
import re
import sys
import xml.etree.ElementTree as ET

REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
REPORT = os.path.join(REPO, "scripts", "audit_texture_refs_report.txt")

PATH_FIELDS = [
    "unisexPath", "unisexChildPath", "unisexNewbornPath",
    "femalePath", "malePath",
    "femaleChildPath", "maleChildPath",
    "femaleNewbornPath", "maleNewbornPath",
]

# Folders this mod ships under Assets/ — a reference whose first segment is
# one of these resolves (or should resolve) inside THIS mod.
OWN_ASSET_ROOTS = set()
_assets_dir = os.path.join(REPO, "Assets")
if os.path.isdir(_assets_dir):
    OWN_ASSET_ROOTS = {d for d in os.listdir(_assets_dir)
                       if os.path.isdir(os.path.join(_assets_dir, d))}

# Mods whose texture space may be provided by the target mod itself via
# ContentFinder when missing here. Classified as external_fallback_candidate.
EXTERNAL_MOD_ROOTS = {
    "OuterRim", "AlphaGenes", "OutlandGenetics", "VanillaExpanded",
    "REVIA", "Revia", "SOS2", "AndroidTiers", "AncientArmory",
}

# Defs in these files require in-game classification before any edit
# (wave-0 baseline: 11 AlphaGenes candidates pending classification).
PENDING_INGAME_FILES = {"AlphaGenes.xml"}


def iter_def_xmls():
    for base in ("Mods", "Defs", "Patches"):
        root = os.path.join(REPO, base)
        if not os.path.isdir(root):
            continue
        for dirpath, _dirs, files in os.walk(root):
            for fn in sorted(files):
                if fn.endswith(".xml"):
                    yield os.path.join(dirpath, fn)


def asset_exists(rel_path):
    """Check Assets/<rel_path>.png and the mask variant <rel_path>m.png."""
    p = rel_path.replace("\\", "/").strip("/")
    base = os.path.join(REPO, "Assets", p)
    if os.path.isfile(base + ".png"):
        return True
    if os.path.isfile(base + "m.png"):
        return True
    return False


VARIANT_LETTERS = "ABCDEF"
# Def types resolved through the gene/hediff variant mechanism: the runtime
# appends the last character of the gene/hediff's own texture path (A-F) to
# the def's base path (AvatarManager.HandleRenderNode / gene loop,
# 'path += variant[variant.Length-1]'). Applies ONLY in that context.
VARIANT_CONTEXT_TAGS = {
    "Avatar.AvatarFacialDef", "Avatar.AvatarEarsDef", "Avatar.AvatarNoseDef",
    "Avatar.AvatarMouthDef", "Avatar.AvatarBrowsDef", "Avatar.AvatarHeadboneDef",
    "Avatar.AvatarBackDef", "Avatar.AvatarEyesDef",
    "Avatar.AvatarHeadHediffDef", "Avatar.AvatarBodyHediffDef",
}


def variant_exists(rel_path, tag):
    """True when the base path resolves via an A-F variant file on disk and
    the def type is one the runtime variant mechanism applies to."""
    if tag not in VARIANT_CONTEXT_TAGS:
        return False
    p = rel_path.replace("\\", "/").strip("/")
    base = os.path.join(REPO, "Assets", p)
    for letter in VARIANT_LETTERS:
        if os.path.isfile(base + letter + ".png"):
            return True
    return False


def classify(rel_path, xml_file):
    first = rel_path.replace("\\", "/").split("/")[0]
    if first in OWN_ASSET_ROOTS and first not in EXTERNAL_MOD_ROOTS:
        # Inside this mod's own exclusive asset space and missing -> defect.
        return "confirmed_defect"
    if first in EXTERNAL_MOD_ROOTS:
        # May be provided by the target mod via ContentFinder. Typo'd
        # intermediate segments (a segment that matches no directory under
        # Assets/<first>/) are unambiguous defects.
        parts = rel_path.replace("\\", "/").split("/")
        cur = os.path.join(REPO, "Assets")
        for seg in parts[:-1]:
            cur = os.path.join(cur, seg)
            if not os.path.isdir(cur):
                # Directory segment does not exist under Assets. If a
                # near-match exists (typo), it is a confirmed defect;
                # otherwise it may be the target mod's own layout.
                parent = os.path.dirname(cur)
                if os.path.isdir(parent):
                    siblings = [d for d in os.listdir(parent)
                                if os.path.isdir(os.path.join(parent, d))]
                    # Typo heuristic: segment shares a long prefix with an
                    # existing sibling directory.
                    for sib in siblings:
                        if len(seg) >= 6 and (seg.startswith(sib[:6]) or sib.startswith(seg[:6])):
                            return "confirmed_defect"
                if os.path.basename(xml_file) in PENDING_INGAME_FILES:
                    return "pending_ingame"
                return "external_fallback_candidate"
        # Directory chain exists but the file is missing.
        if os.path.basename(xml_file) in PENDING_INGAME_FILES:
            return "pending_ingame"
        return "external_fallback_candidate"
    # Unknown first segment — not this mod's asset root at all.
    if os.path.basename(xml_file) in PENDING_INGAME_FILES:
        return "pending_ingame"
    return "external_fallback_candidate"


def main():
    rows = []
    total_refs = 0
    for xml_path in iter_def_xmls():
        try:
            tree = ET.parse(xml_path)
        except ET.ParseError:
            continue
        root = tree.getroot()
        rel_xml = os.path.relpath(xml_path, REPO).replace("\\", "/")
        for def_el in root:
            tag = def_el.tag
            if not tag.startswith("Avatar."):
                continue
            defname_el = def_el.find("defName")
            defname = defname_el.text if defname_el is not None else "?"
            for field in PATH_FIELDS:
                el = def_el.find(field)
                if el is None or not (el.text or "").strip():
                    continue  # null field -> runtime lifestage fallback; not a defect
                ref = el.text.strip()
                total_refs += 1
                if asset_exists(ref):
                    cls = "ok"
                elif variant_exists(ref, tag):
                    cls = "ok"  # A-F variant resolution (gene/hediff context)
                else:
                    cls = classify(ref, xml_path)
                if cls != "ok":
                    rows.append((cls, rel_xml, tag, defname, field, ref))

    order = {"confirmed_defect": 0, "pending_ingame": 1, "external_fallback_candidate": 2}
    rows.sort(key=lambda r: (order.get(r[0], 9), r[1], r[3], r[4]))

    counts = {}
    for r in rows:
        counts[r[0]] = counts.get(r[0], 0) + 1

    lines = []
    lines.append("AI Portrait Forge — texture reference audit (runtime-aware, D5)")
    lines.append("Total non-null path references scanned: %d" % total_refs)
    lines.append("Unresolved references: %d" % len(rows))
    for k in sorted(counts, key=lambda k: order.get(k, 9)):
        lines.append("  %-30s %d" % (k, counts[k]))
    lines.append("")
    cur = None
    for cls, rel_xml, tag, defname, field, ref in rows:
        if cls != cur:
            lines.append("== %s ==" % cls)
            cur = cls
        lines.append("  %s | %s | %s.%s = %s" % (rel_xml, defname, tag, field, ref))
    lines.append("")
    lines.append("Note: 'external_fallback_candidate' references may resolve via")
    lines.append("ContentFinder from the integration-target mod at runtime; they are")
    lines.append("NOT edited without in-game classification (design D5).")

    report = "\n".join(lines)
    with open(REPORT, "w", encoding="utf-8") as f:
        f.write(report + "\n")
    print(report)
    print("\nReport written to scripts/audit_texture_refs_report.txt")
    return 0


if __name__ == "__main__":
    sys.exit(main())
