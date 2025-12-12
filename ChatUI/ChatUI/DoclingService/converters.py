# converters.py — VALID FOR DOCLING 2.63.0 API
import uuid
from pathlib import Path
from docling.document_converter import DocumentConverter
from docling_core.types.doc import TextItem, TableItem, PictureItem
from models import DoclingDocument, DoclingPage, DoclingBlock, ImageInfo


def convert_document(file_path: str, output_img_dir: Path, img_url_prefix: str) -> DoclingDocument:
    """
    Convert a document using Docling 2.x API.
    
    In Docling 2.x:
    - result.document is a DoclingDocument object
    - Use result.document.export_to_markdown() for markdown export
    - Use result.document.iterate_items() to walk through content
    - Pages are accessed via result.pages (list of Page objects with metadata)
    """
    
    # Create converter with defaults
    converter = DocumentConverter()
    result = converter.convert(file_path)
    
    # Access the DoclingDocument from the result
    doc = result.document
    
    # Get the full markdown export
    markdown = doc.export_to_markdown()
    
    # Build page-based structure by iterating items
    # Group items by page number
    pages_dict: dict[int, list[DoclingBlock]] = {}
    images: list[ImageInfo] = []
    
    # Iterate through all items in reading order
    for item, level in doc.iterate_items():
        # Get page number from provenance if available
        page_num = 1  # Default
        if hasattr(item, 'prov') and item.prov:
            # prov is a list of ProvenanceItem; take the first one's page
            if len(item.prov) > 0 and hasattr(item.prov[0], 'page_no'):
                page_num = item.prov[0].page_no or 1
        
        # Determine block type and extract content
        if isinstance(item, TextItem):
            block_type = str(item.label) if hasattr(item, 'label') else "text"
            block_text = item.text if hasattr(item, 'text') else ""
            
            block = DoclingBlock(
                block_type=block_type,
                markdown=block_text,
                section_heading=None,
                role=None
            )
            
            if page_num not in pages_dict:
                pages_dict[page_num] = []
            pages_dict[page_num].append(block)
            
        elif isinstance(item, TableItem):
            block_type = "table"
            # Export table to markdown
            try:
                table_md = item.export_to_markdown()
            except Exception:
                table_md = "[Table]"
            
            block = DoclingBlock(
                block_type=block_type,
                markdown=table_md,
                section_heading=None,
                role=None
            )
            
            if page_num not in pages_dict:
                pages_dict[page_num] = []
            pages_dict[page_num].append(block)
            
        elif isinstance(item, PictureItem):
            block_type = "picture"
            
            # Handle picture/image extraction if the item has image data
            if hasattr(item, 'image') and item.image:
                try:
                    img_id = f"img_{uuid.uuid4().hex[:8]}"
                    img_filename = f"{img_id}.png"
                    img_path = output_img_dir / img_filename
                    
                    # Save the image
                    output_img_dir.mkdir(parents=True, exist_ok=True)
                    pil_image = item.image.pil_image
                    if pil_image:
                        pil_image.save(str(img_path))
                        
                        # Extract caption text if available
                        caption_text = None
                        if hasattr(item, 'caption') and item.caption:
                            cap = item.caption
                            if isinstance(cap, str):
                                caption_text = cap
                            elif hasattr(cap, 'text'):
                                caption_text = cap.text
                        
                        images.append(ImageInfo(
                            id=img_id,
                            page_number=page_num,
                            kind="picture",
                            path=f"{img_url_prefix}/{img_filename}",
                            caption=caption_text
                        ))
                except Exception as e:
                    print(f"Warning: Could not save image: {e}")
            
            block = DoclingBlock(
                block_type=block_type,
                markdown="<!-- image -->",
                section_heading=None,
                role=None
            )
            
            if page_num not in pages_dict:
                pages_dict[page_num] = []
            pages_dict[page_num].append(block)
    
    # Convert pages_dict to sorted list of DoclingPage
    pages = []
    for page_num in sorted(pages_dict.keys()):
        pages.append(DoclingPage(
            page_number=page_num,
            blocks=pages_dict[page_num]
        ))
    
    # If no pages were created (empty document), create at least one
    if not pages:
        pages.append(DoclingPage(page_number=1, blocks=[]))
    
    return DoclingDocument(
        id=str(uuid.uuid4()),
        title=Path(file_path).name,
        pages=pages,
        images=images,
        markdown=markdown
    )