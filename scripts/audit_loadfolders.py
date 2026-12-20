#!/usr/bin/env python3
"""Audit folder<->LoadFolders.xml consistency for AI Portrait Forge.

Wave-0-stabilization task 1.2 / 6.2.
Verifies:
  1. Every content folder under Mods/ (containing .xml) has a LoadFolders entry.
  2. Every LoadFolders entry points to an existing folder.
Exit 0 = consistent, 1 = orphans/phantoms found.
"""
import os
import sys
import xml.dom.minidom

REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))


def main():
    doc = xml.dom.minidom.parse(os.path.join(REPO, "LoadFolders.xml"))
    entries = []
    for li in doc.getElementsByTagName("li"):
        if not li.firstChild:
            continue
        path = li.firstChild.nodeValue.strip()
        if path and path not in ("/", "1.6"):
            entries.append(path)

    listed = set(e.replace("\\", "/").rstrip("/") for e in entries)

    content_folders = set()
    mods_root = os.path.join(REPO, "Mods")
    for root, _dirs, files in os.walk(mods_root):
        if any(f.endswith(".xml") for f in files):
            rel = os.path.relpath(root, REPO).replace("\\", "/").rstrip("/")
            content_folders.add(rel)

    def is_covered(folder):
        """A folder is covered if it or any ancestor has a LoadFolders entry."""
        current = folder
        while current and current != "Mods":
            if current in listed:
                return True
            current = os.path.dirname(current).replace("\\", "/")
        return False

    missing_entry = sorted(f for f in content_folders if not is_covered(f))
    phantom_entry = sorted(
        l for l in listed if not os.path.isdir(os.path.join(REPO, l))
    )

    print(f"Content folders with XML under Mods/: {len(content_folders)}")
    print(f"LoadFolders entries (excl / and 1.6): {len(listed)}")
    print(f"\nFolders WITHOUT LoadFolders entry: {len(missing_entry)}")
    for f in missing_entry:
        print(f"  ORPHAN: {f}")
    print(f"\nEntries pointing to MISSING folders: {len(phantom_entry)}")
    for f in phantom_entry:
        print(f"  PHANTOM: {f}")

    if missing_entry or phantom_entry:
        print("\nRESULT: INCONSISTENT")
        return 1
    print("\nRESULT: CONSISTENT — zero orphans, zero phantoms")
    return 0


if __name__ == "__main__":
    sys.exit(main())
