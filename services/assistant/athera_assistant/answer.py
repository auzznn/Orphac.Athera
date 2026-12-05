import re

_DOUBLE_UNDERSCORED = re.compile(r"(?<![A-Za-z0-9_])__([^_]+?)__(?![A-Za-z0-9_])")
_HEADING_MARK = re.compile(r"^#{1,6}\s+", re.MULTILINE)


def normalize_answer(answer: str) -> str:
    result = answer.replace("**", "")
    result = _DOUBLE_UNDERSCORED.sub(r"\1", result)
    result = _HEADING_MARK.sub("", result)
    return result.replace("`", "")
