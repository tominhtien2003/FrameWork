"""Count local samples produced by Test-Context.ps1 using tiktoken 0.14.0."""
import json
import sys
from pathlib import Path

import tiktoken

encoding = tiktoken.get_encoding("o200k_base")
for directory in sys.argv[1:]:
    for sample in sorted(Path(directory).glob("*.json")):
        if sample.stem in {"plans", "results"}:
            continue
        records = json.loads(sample.read_text(encoding="utf-8-sig"))
        counts = [len(encoding.encode_ordinary(record)) for record in records]
        print(sample.parent.name, sample.stem, len(counts), sum(counts))
