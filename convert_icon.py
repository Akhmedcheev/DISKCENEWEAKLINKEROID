"""Convert a PNG to multi-resolution ICO for Windows app icon."""
import sys
from PIL import Image

def png_to_ico(png_path, ico_path):
    img = Image.open(png_path).convert("RGBA")

    sizes = [16, 24, 32, 48, 64, 128, 256]
    images = []
    for s in sizes:
        resized = img.resize((s, s), Image.LANCZOS)
        images.append(resized)

    images[0].save(
        ico_path,
        format="ICO",
        sizes=[(s, s) for s in sizes],
        append_images=images[1:]
    )
    print(f"Created {ico_path} with sizes {sizes}")

if __name__ == "__main__":
    src = sys.argv[1] if len(sys.argv) > 1 else r"I:\NEWEAKLINKEROID\Assets\Images\icon_source.png"
    dst = sys.argv[2] if len(sys.argv) > 2 else r"I:\NEWEAKLINKEROID\Assets\Images\weakest_link_app.ico"
    png_to_ico(src, dst)
