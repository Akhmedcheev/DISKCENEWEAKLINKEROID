"""Build proper ICO manually — bypass Pillow's buggy ICO writer."""
from PIL import Image, ImageFilter
import struct
import io
import os

SRC = r"I:\NEWEAKLINKEROID\Assets\Images\icon_source.png"
OUT_ICO = r"I:\NEWEAKLINKEROID\Assets\Images\New_Weakest_Link.ico"

src = Image.open(SRC).convert("RGBA")

# Generate frames with sharpening for small sizes
frames = {}
for s in [256, 128, 64, 48]:
    frames[s] = src.resize((s, s), Image.LANCZOS)
for s in [32, 24, 16]:
    f = src.resize((s, s), Image.LANCZOS)
    f = f.filter(ImageFilter.SHARPEN)
    if s <= 24:
        f = f.filter(ImageFilter.SHARPEN)
    frames[s] = f

def frame_to_png_bytes(img):
    buf = io.BytesIO()
    img.save(buf, format="PNG")
    return buf.getvalue()

def frame_to_bmp_bytes(img):
    """Convert RGBA image to ICO-style DIB (no file header, double height for AND mask)."""
    w, h = img.size
    pixels = img.load()

    # BMP info header (BITMAPINFOHEADER) - 40 bytes
    header = struct.pack('<IiiHHIIiiII',
        40,          # biSize
        w,           # biWidth
        h * 2,       # biHeight (doubled for XOR+AND mask)
        1,           # biPlanes
        32,          # biBitCount (32-bit ARGB)
        0,           # biCompression (BI_RGB)
        0,           # biSizeImage (can be 0 for BI_RGB)
        0, 0,        # biXPelsPerMeter, biYPelsPerMeter
        0, 0         # biClrUsed, biClrImportant
    )

    # XOR mask - pixel data bottom-to-top, BGRA
    xor_data = bytearray()
    for y in range(h - 1, -1, -1):
        for x in range(w):
            r, g, b, a = pixels[x, y]
            xor_data.extend([b, g, r, a])

    # AND mask - 1 bit per pixel, bottom-to-top
    row_bytes = ((w + 31) // 32) * 4  # padded to 4 bytes
    and_data = bytearray()
    for y in range(h - 1, -1, -1):
        row = bytearray(row_bytes)
        for x in range(w):
            _, _, _, a = pixels[x, y]
            if a < 128:
                byte_idx = x // 8
                bit_idx = 7 - (x % 8)
                row[byte_idx] |= (1 << bit_idx)
        and_data.extend(row)

    return header + bytes(xor_data) + bytes(and_data)

# Build ICO file
sizes_order = [16, 24, 32, 48, 64, 128, 256]
image_data_list = []

for s in sizes_order:
    img = frames[s]
    if s == 256:
        # 256px stored as PNG inside ICO
        data = frame_to_png_bytes(img)
    else:
        # Smaller sizes as BMP DIB
        data = frame_to_bmp_bytes(img)
    image_data_list.append((s, data))

# ICO header: 2+2+2 = 6 bytes
num_images = len(image_data_list)
ico_header = struct.pack('<HHH', 0, 1, num_images)  # reserved, type=ICO, count

# Directory entries: 16 bytes each
dir_entries = bytearray()
data_offset = 6 + num_images * 16  # after header + all directory entries

for s, data in image_data_list:
    w = 0 if s == 256 else s  # 0 means 256 in ICO spec
    h = 0 if s == 256 else s
    entry = struct.pack('<BBBBHHII',
        w,              # bWidth
        h,              # bHeight
        0,              # bColorCount (0 = no palette)
        0,              # bReserved
        1,              # wPlanes
        32,             # wBitCount
        len(data),      # dwBytesInRes
        data_offset     # dwImageOffset
    )
    dir_entries.extend(entry)
    data_offset += len(data)

# Write ICO file
with open(OUT_ICO, 'wb') as f:
    f.write(ico_header)
    f.write(bytes(dir_entries))
    for _, data in image_data_list:
        f.write(data)

fsize = os.path.getsize(OUT_ICO)
print(f"ICO saved: {fsize:,} bytes, {num_images} frames")
for s, data in image_data_list:
    fmt = "PNG" if s == 256 else "BMP"
    print(f"  {s}px: {len(data):,} bytes ({fmt})")
