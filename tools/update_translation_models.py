"""Rebuilds the list of translation models from the Firefox Translations registry.

The registry has hashes only for the models themselves, so the small files
(vocabularies and shortlists) are downloaded once to calculate theirs.

Usage: python tools/update_translation_models.py
"""

import gzip
import hashlib
import json
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path
from urllib.request import urlopen

HOST = "https://storage.googleapis.com/moz-fx-translations-data--303e-prod-translations-data/"
OUTPUT = Path(__file__).parent.parent / "src/Glossover.Engines/Translation/models.json"
STATUSES = ["Release", "Release Desktop", "Release Android"]
NAMES = {
    "model": "model",
    "lexicalShortlist": "shortlist",
    "vocab": "sourceVocabulary",
    "srcVocab": "sourceVocabulary",
    "trgVocab": "targetVocabulary",
}


def pick(models):
    released = [m for m in models if m["releaseStatus"] in STATUSES]
    return min(released, key=lambda m: STATUSES.index(m["releaseStatus"]), default=None)


def describe(file):
    path = file["path"]
    if "uncompressedHash" in file:
        return {"path": path, "size": file["uncompressedSize"], "sha256": file["uncompressedHash"]}
    with urlopen(HOST + path) as response:
        content = gzip.decompress(response.read())
    return {"path": path, "size": len(content), "sha256": hashlib.sha256(content).hexdigest()}


def main():
    with urlopen(HOST + "db/models.json") as response:
        registry = json.load(response)["models"]

    picked = {pair: pick(models) for pair, models in sorted(registry.items())}
    result = {}
    with ThreadPoolExecutor(8) as pool:
        for pair, model in picked.items():
            if model:
                result[pair] = {
                    NAMES[name]: pool.submit(describe, file)
                    for name, file in sorted(model["files"].items())
                    if name in NAMES
                }
        result = {
            pair: {name: file.result() for name, file in files.items()}
            for pair, files in result.items()
        }

    lines = [f'  "{pair}": {json.dumps(files)}' for pair, files in result.items()]
    OUTPUT.write_text("{\n" + ",\n".join(lines) + "\n}\n", encoding="utf-8", newline="\n")
    print(f"{len(result)} language pairs written to {OUTPUT}")


if __name__ == "__main__":
    main()
