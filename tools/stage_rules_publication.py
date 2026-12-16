"""Prepare an explicitly reviewed tax rules publication candidate, offline.

This tool does not approve legal content, deploy a server, change active rules,
or infer approval from a version string. The reviewer record must be supplied
independently and must bind the exact rules bytes.
"""
import argparse
import hashlib
import json
import os
from pathlib import Path
import re
import tempfile
from urllib.parse import urlsplit

MAX_RULES = 10 * 1024 * 1024
MAX_REVIEW = 64 * 1024


def read_bounded(path, limit):
    with path.open("rb") as stream:
        data = stream.read(limit + 1)
    if not data or len(data) > limit:
        raise ValueError("Invalid input size")
    return data


def unique(pairs):
    result = {}
    seen = set()
    for k, v in pairs:
        folded = k.casefold()
        if folded in seen:
            raise ValueError("Ambiguous JSON property")
        seen.add(folded)
        result[k] = v
    return result


def decode(raw):
    return json.loads(raw.decode("utf-8-sig"), object_pairs_hook=unique,
                      parse_constant=lambda value: (_ for _ in ()).throw(ValueError("Nonfinite JSON")))


def prepare(raw, review, base_url):
    data = decode(raw)
    if not isinstance(data, dict):
        raise ValueError("Rules object required")
    if {"pendingreview", "draftnote"} & {k.casefold() for k in data}:
        raise ValueError("Editorial draft cannot be packaged")
    version = data.get("version")
    if not isinstance(version, str) or not re.fullmatch(r"[0-9][A-Za-z0-9._-]{0,79}", version) or "draft" in version.lower():
        raise ValueError("Invalid version")
    digest = hashlib.sha256(raw).hexdigest()
    if not isinstance(review, dict) or set(review) != {"schema", "version", "sha256", "reviewer", "evidence"}:
        raise ValueError("Explicit reviewer record required")
    if type(review["schema"]) is not int or review["schema"] != 1 or review["version"] != version or review["sha256"] != digest:
        raise ValueError("Review does not identify exact rules")
    for field in ("reviewer", "evidence"):
        if not isinstance(review[field], str) or not review[field].strip() or len(review[field]) > 4096:
            raise ValueError("Missing review provenance")
    parsed = urlsplit(base_url)
    if (parsed.scheme != "https" or not parsed.hostname or parsed.username or parsed.password
            or parsed.query or parsed.fragment or not base_url.endswith("/")
            or any(ord(c) < 33 or ord(c) > 126 for c in base_url)):
        raise ValueError("Explicit HTTPS publication base ending in / required")
    name = "rules-" + version + "-" + digest + ".json"
    manifest = {"version": version, "url": base_url + name, "sha256": digest}
    return name, manifest


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--rules", type=Path, required=True)
    parser.add_argument("--review", type=Path, required=True)
    parser.add_argument("--base-url", required=True)
    parser.add_argument("--output", type=Path, required=True)
    a = parser.parse_args()
    raw = read_bounded(a.rules, MAX_RULES)
    review = decode(read_bounded(a.review, MAX_REVIEW))
    name, manifest = prepare(raw, review, a.base_url)
    output = a.output.absolute()
    if output.exists() or output.is_symlink():
        raise ValueError("Output must be new")
    output.parent.mkdir(parents=True, exist_ok=True)
    # Own a new directory exclusively; no overwrite of a prior candidate.
    output.mkdir()
    try:
        for filename, content in (
            (name, raw),
            ("manifest.json", (json.dumps(manifest, indent=2) + "\n").encode()),
            ("review-receipt.json", (json.dumps({"state": "STAGED_NOT_PUBLISHED", "review": review}, indent=2) + "\n").encode())
        ):
            with (output / filename).open("xb") as f:
                f.write(content)
                f.flush()
                os.fsync(f.fileno())
        # Consumer should admit a candidate only with this final marker.
        with (output / "READY-FOR-INDEPENDENT-REVIEW").open("xb") as f:
            f.write(b"Not legal acceptance or deployment.\n")
    except BaseException:
        # Leave partial evidence intact, without a ready marker.
        raise
    print(json.dumps(manifest))


if __name__ == "__main__":
    main()
