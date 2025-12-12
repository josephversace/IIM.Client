# converters.py — Optimized for AMD Strix Halo (CPU-focused)
# Docling 2.63.0 API
import uuid
from pathlib import Path
from docling.document_converter import DocumentConverter, PdfFormatOption
from docling.datamodel.base_models import InputFormat
from docling.datamodel.pipeline_options import ThreadedPdfPipelineOptions
from docling.datamodel.accelerator_options import AcceleratorDevice, AcceleratorOptions
from docling_core.types.doc import TextItem, TableItem, PictureItem
from models import DoclingDocument, DoclingPage, DoclingBlock, ImageInfo

# For Strix Halo: Use all available CPU cores for maximum throughput
import multiprocessing
CPU_THREADS = multiprocessing.cpu_count()  # Should be ~16 on Strix Halo


def get_converter() -> DocumentConverter:
    """
    Create a DocumentConverter optimized for AMD Strix Halo.
    
    Since Docling doesn't support AMD GPUs well (ROCm/DirectML issues),
    we optimize for multi-threaded CPU processing instead.
    
    Strix Halo has excellent single-threaded and multi-threaded performance,
    so we maximize thread usage and batch sizes.
    """
    
    # Configure for CPU with maximum threads
    accelerator_options = AcceleratorOptions(
        num_threads=CPU_THREADS,  # Use all cores
        device=AcceleratorDevice.CPU,
    )
    
    # Configure pipeline for high throughput on CPU
    # With 128GB RAM, we can afford larger batch sizes
    pipeline_options = ThreadedPdfPipelineOptions(
        accelerator_options=accelerator_options,
        # Batch sizes - higher = more memory but better throughput
        # With 128GB RAM you can go aggressive here
        ocr_batch_size=8,       # Increase if you have memory headroom
        layout_batch_size=8,    # Increase if you have memory headroom
        table_batch_size=4,
        # Enable features
        do_ocr=True,
        do_table_structure=True,
    )
    
    # Create converter with PDF-specific options
    converter = DocumentConverter(
        format_options={
            InputFormat.PDF: PdfFormatOption(
                pipeline_options=pipeline_options,
            ),
        }
    )
    
    return converter


# Module-level converter (singleton for efficiency - avoids model reload)
_converter: DocumentConverter | None = None


def get_default_converter() -> DocumentConverter:
    """Get or create the default converter (singleton pattern)."""
    global _converter
    if _converter is None:
        _converter = get_converter()
        print(f"✅ Docling initialized with {CPU_THREADS} CPU threads")
    return _converter


def convert_document(
    file_path: str, 
    output_img_dir: Path, 
    img_url_prefix: str,
    converter: DocumentConverter | None = None
) -> DoclingDocument:
    """
    Convert a document using Docling 2.x API.
    """
    
    # Use provided converter or get default
    if converter is None:
        converter = get_default_converter()
    
    result = converter.convert(file_path)
    
    # Access the DoclingDocument from the result
    doc = result.document
    
    # Get the full markdown export
    markdown = doc.export_to_markdown()
    
    # Build page-based structure by iterating items
    pages_dict: dict[int, list[DoclingBlock]] = {}
    images: list[ImageInfo] = []
    
    # Iterate through all items in reading order
    for item, level in doc.iterate_items():
        # Get page number from provenance if available
        page_num = 1
        if hasattr(item, 'prov') and item.prov:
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
            
            if hasattr(item, 'image') and item.image:
                try:
                    img_id = f"img_{uuid.uuid4().hex[:8]}"
                    img_filename = f"{img_id}.png"
                    img_path = output_img_dir / img_filename
                    
                    output_img_dir.mkdir(parents=True, exist_ok=True)
                    pil_image = item.image.pil_image
                    if pil_image:
                        pil_image.save(str(img_path))
                        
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
    
    if not pages:
        pages.append(DoclingPage(page_number=1, blocks=[]))
    
    return DoclingDocument(
        id=str(uuid.uuid4()),
        title=Path(file_path).name,
        pages=pages,
        images=images,
        markdown=markdown
    )