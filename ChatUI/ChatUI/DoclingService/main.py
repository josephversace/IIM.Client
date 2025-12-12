import uuid
import shutil
import tempfile
from pathlib import Path

from fastapi import FastAPI, UploadFile, File, HTTPException
from fastapi.staticfiles import StaticFiles

from converters import convert_document
from models import DoclingDocument

IMAGE_OUTPUT_DIR = Path("./scratch/images").resolve()
IMAGE_OUTPUT_DIR.mkdir(parents=True, exist_ok=True)

IMAGE_URL_PREFIX = "/images"

app = FastAPI(
    title="Docling Extraction Service",
    description="PDF/DOCX → Markdown + Blocks + Images using Docling + RapidOCR",
    version="1.3",
)

# Host extracted images
app.mount(IMAGE_URL_PREFIX, StaticFiles(directory=str(IMAGE_OUTPUT_DIR)), name="images")


@app.get("/health")
def health():
    return {"status": "ok", "service": "docling"}


@app.post("/convert", response_model=DoclingDocument)
async def convert_from_path(path: str):
    file_path = Path(path)
    if not file_path.exists():
        raise HTTPException(status_code=404, detail=f"File not found: {path}")

    return convert_document(
        file_path=str(file_path),
        output_img_dir=IMAGE_OUTPUT_DIR,
        img_url_prefix=IMAGE_URL_PREFIX
    )


@app.post("/upload", response_model=DoclingDocument)
async def convert_via_upload(file: UploadFile = File(...)):
    temp_file = Path(tempfile.gettempdir()) / f"{uuid.uuid4()}_{file.filename}"

    with open(temp_file, "wb") as buffer:
        shutil.copyfileobj(file.file, buffer)

    try:
        result = convert_document(
            file_path=str(temp_file),
            output_img_dir=IMAGE_OUTPUT_DIR,
            img_url_prefix=IMAGE_URL_PREFIX
        )
        return result
    finally:
        if temp_file.exists():
            temp_file.unlink(missing_ok=True)
