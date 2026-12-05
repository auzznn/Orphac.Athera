import io
from dataclasses import dataclass

import pypdfium2 as pdfium

TEXT_LAYER_MIN_CHARS = 40
RENDER_SCALE = 150 / 72
MAX_SIDE_PX = 1800


@dataclass
class DocumentPage:
    page_number: int
    method: str
    text: str | None = None
    png: bytes | None = None


@dataclass
class DocumentRead:
    pages: list[DocumentPage]
    truncated: bool
    readable: bool


def read_pdf(data: bytes, max_pages: int) -> DocumentRead:
    try:
        document = pdfium.PdfDocument(data)
    except Exception:  # noqa: BLE001 - any pdfium failure means unreadable
        return DocumentRead(pages=[], truncated=False, readable=False)
    try:
        total = len(document)
    except Exception:  # noqa: BLE001 - any pdfium failure means unreadable
        document.close()
        return DocumentRead(pages=[], truncated=False, readable=False)
    if total == 0:
        document.close()
        return DocumentRead(pages=[], truncated=False, readable=False)
    truncated = total > max_pages
    pages: list[DocumentPage] = []
    try:
        for index in range(min(total, max_pages)):
            page = document[index]
            try:
                textpage = page.get_textpage()
                try:
                    text = textpage.get_text_range() or ""
                finally:
                    textpage.close()
                non_space = sum(1 for ch in text if not ch.isspace())
                if non_space >= TEXT_LAYER_MIN_CHARS:
                    pages.append(
                        DocumentPage(page_number=index + 1, method="text", text=text)
                    )
                    continue
                bitmap = page.render(scale=RENDER_SCALE)  # pyright: ignore[reportArgumentType] - stub types scale as int, dpi scaling needs float
                try:
                    image = bitmap.to_pil()
                finally:
                    bitmap.close()
                if max(image.size) > MAX_SIDE_PX:
                    ratio = MAX_SIDE_PX / max(image.size)
                    image = image.resize(
                        (
                            max(1, round(image.size[0] * ratio)),
                            max(1, round(image.size[1] * ratio)),
                        )
                    )
                buffer = io.BytesIO()
                image.save(buffer, format="PNG")
                pages.append(
                    DocumentPage(
                        page_number=index + 1, method="image", png=buffer.getvalue()
                    )
                )
            finally:
                page.close()
    except Exception:  # noqa: BLE001 - any pdfium failure means unreadable
        document.close()
        return DocumentRead(pages=[], truncated=False, readable=False)
    document.close()
    return DocumentRead(pages=pages, truncated=truncated, readable=True)
