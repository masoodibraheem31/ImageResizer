# Image Resizer & Compressor (.NET 8)

An ASP.NET Core Web API for resizing and compressing images to meet strict upload limits (e.g., ≤100 KB) with minimal quality loss. It uses ImageSharp to preserve aspect ratio, strip metadata (EXIF/ICC/XMP), and encode as JPEG or WebP. Includes a compress-only endpoint for keeping original dimensions.

## Features
- Resize to a target size (KB) with binary-search on quality and gentle progressive downscaling when needed.
- Compress-only (no resize) at a fixed quality or the highest quality that fits under a given KB cap.
- Strips EXIF/ICC/XMP metadata to reduce file size without changing pixels.
- Controller-based API with Swagger/OpenAPI for quick browser testing.

## Endpoints

- **POST `/api/Image/resize`**
  - **Query:**
    - `maxKb`: `int` (default `100`)
    - `maxWidth`: `int` (default `1600`)
    - `maxHeight`: `int` (default `1600`)
    - `format`: `jpeg` | `webp` (default `jpeg`)
  - **Behavior:**
    - Constrains dimensions within `maxWidth` x `maxHeight`, strips metadata, then finds the best encoder quality to fit under `maxKb`; if necessary, progressively downscales.

- **POST `/api/Image/compress`**
  - **Query:**
    - `format`: `jpeg` | `webp` (default `jpeg`)
    - `quality`: `int` (default `75`; used only if `maxKb` is not provided)
    - `stripMetadata`: `bool` (default `true`)
    - `maxKb`: `int?` (if provided, auto-tunes quality to fit under this limit)
    - `minQuality`: `int` (default `40`)
    - `maxQuality`: `int` (default `95`)
  - **Behavior:**
    - No resizing; re-encodes at fixed quality or binary-searches quality to fit under `maxKb`.

## Quick Start

**Prerequisites:**
- .NET 8 SDK

**Steps:**
1. `dotnet restore`
2. `dotnet run`
3. Open Swagger UI at:
   - `https://localhost:5001/swagger`
   - or `http://localhost:5000/swagger`
