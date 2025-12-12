from pydantic import BaseModel
from typing import List, Optional


class DoclingBlock(BaseModel):
    block_type: str
    markdown: str
    section_heading: Optional[str] = None
    role: Optional[str] = None


class DoclingPage(BaseModel):
    page_number: int
    blocks: List[DoclingBlock]


class ImageInfo(BaseModel):
    id: str
    page_number: int
    kind: str  # e.g. "page", "picture", "table"
    path: str  # relative URL that FastAPI serves (e.g. /images/{doc_id}/page-1.png)
    caption: Optional[str] = None


class DoclingDocument(BaseModel):
    id: str
    title: Optional[str] = None
    pages: List[DoclingPage]
    # All extracted images for this document.
    images: List[ImageInfo] = []
    # Convenience field with the full document markdown (already includes any image references).
    markdown: Optional[str] = None

    def all_text(self) -> str:
        """Return the concatenated markdown of all blocks (useful for quick RAG demos)."""
        return "\n\n".join(
            block.markdown for page in self.pages for block in page.blocks
        )
