"""Generate Weakest Link app icon — broken chain link on dark background."""
from PIL import Image, ImageDraw, ImageFont
import math

def create_icon(size):
    """Create a single icon at given size."""
    img = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    draw = ImageDraw.Draw(img)

    pad = max(1, size // 32)
    cx, cy = size // 2, size // 2

    # Outer glow rings (golden)
    for i in range(4):
        r = size // 2 - pad - i
        draw.ellipse(
            [cx - r, cy - r, cx + r, cy + r],
            fill=None,
            outline=(200, 150, 40, max(10, 50 - i * 12)),
            width=max(1, size // 80)
        )

    # Dark background circle
    bg_r = size // 2 - pad - 4
    draw.ellipse([cx - bg_r, cy - bg_r, cx + bg_r, cy + bg_r], fill=(10, 14, 22, 255))

    # Inner ring
    ir = bg_r - max(2, size // 16)
    draw.ellipse(
        [cx - ir, cy - ir, cx + ir, cy + ir],
        fill=None,
        outline=(25, 35, 55, 200),
        width=max(1, size // 50)
    )

    # === CHAIN LINKS ===
    link_rx = int(size * 0.24)
    link_ry = int(size * 0.15)
    thickness = max(2, int(size * 0.065))
    offset_x = int(size * 0.09)
    link_cy = cy - int(size * 0.06)  # shift links up to make room for text

    gold = (220, 165, 35)
    gold_light = (245, 195, 55)
    orange = (215, 120, 25)
    orange_light = (240, 150, 45)

    # --- Left link (complete, gold) ---
    def draw_ellipse_ring(cx_, cy_, rx_, ry_, rot_deg, color, color_highlight, w, gap_start=None, gap_end=None):
        """Draw thick ellipse ring with optional gap."""
        steps = 300
        segments = []
        current_seg = []

        for i in range(steps + 1):
            angle_deg = (i * 360 / steps) % 360

            if gap_start is not None:
                # Normalize gap check
                if gap_start < gap_end:
                    in_gap = gap_start <= angle_deg <= gap_end
                else:
                    in_gap = angle_deg >= gap_start or angle_deg <= gap_end

                if in_gap:
                    if current_seg:
                        segments.append(current_seg)
                        current_seg = []
                    continue

            angle = math.radians(angle_deg + rot_deg)
            x = cx_ + rx_ * math.cos(angle)
            y = cy_ + ry_ * math.sin(angle)
            current_seg.append((x, y))

        if current_seg:
            segments.append(current_seg)

        for seg in segments:
            if len(seg) > 1:
                # Shadow
                shadow_pts = [(x + 1, y + 1) for x, y in seg]
                draw.line(shadow_pts, fill=(0, 0, 0, 100), width=w + 2, joint="curve")
                # Main
                draw.line(seg, fill=color, width=w, joint="curve")
                # Highlight (thinner, lighter)
                if w > 3:
                    draw.line(seg, fill=color_highlight, width=max(1, w // 3), joint="curve")

        return segments

    # Left link — full ring
    draw_ellipse_ring(cx - offset_x, link_cy, link_rx, link_ry, -12, gold, gold_light, thickness)

    # Right link — broken with gap
    gap_s = 130  # gap start angle
    gap_e = 175  # gap end angle
    segs = draw_ellipse_ring(cx + offset_x, link_cy, link_rx, link_ry, 12, orange, orange_light, thickness,
                              gap_start=gap_s, gap_end=gap_e)

    # === BREAK SPARKS ===
    if size >= 24:
        for gap_edge_deg in [gap_s, gap_e]:
            angle = math.radians(gap_edge_deg + 12)
            sx = cx + offset_x + link_rx * math.cos(angle)
            sy = link_cy + link_ry * math.sin(angle)
            spark_r = max(1, size // 20)

            # Glow
            if size >= 48:
                for gr in range(spark_r * 3, 0, -1):
                    alpha = max(5, 60 - gr * 8)
                    draw.ellipse([sx - gr, sy - gr, sx + gr, sy + gr], fill=(255, 200, 60, alpha))

            # Core spark
            draw.ellipse(
                [sx - spark_r, sy - spark_r, sx + spark_r, sy + spark_r],
                fill=(255, 220, 80)
            )
            # Hot center
            cr = max(1, spark_r // 2)
            draw.ellipse([sx - cr, sy - cr, sx + cr, sy + cr], fill=(255, 255, 200))

        # Small radiating lines from break center
        if size >= 48:
            bcx = cx + offset_x + link_rx * math.cos(math.radians((gap_s + gap_e) / 2 + 12))
            bcy = link_cy + link_ry * math.sin(math.radians((gap_s + gap_e) / 2 + 12))
            for ray_angle in range(-50, 51, 20):
                ra = math.radians(ray_angle + (gap_s + gap_e) / 2 + 12 + 180)
                line_len = max(3, size // 12)
                ex = bcx + line_len * math.cos(ra)
                ey = bcy + line_len * math.sin(ra)
                draw.line([(bcx, bcy), (ex, ey)], fill=(255, 200, 50, 150), width=max(1, size // 80))

    # === "WL" TEXT ===
    if size >= 32:
        try:
            font_size = max(9, int(size * 0.17))
            font = ImageFont.truetype("C:/Windows/Fonts/arialbd.ttf", font_size)
            text = "WL"
            bbox = draw.textbbox((0, 0), text, font=font)
            tw = bbox[2] - bbox[0]
            th = bbox[3] - bbox[1]
            tx = cx - tw // 2
            ty = cy + int(size * 0.18)

            # Shadow
            draw.text((tx + 1, ty + 1), text, fill=(0, 0, 0, 200), font=font)
            # Text in silver-blue
            draw.text((tx, ty), text, fill=(170, 190, 215), font=font)
        except Exception:
            pass

    return img


def create_ico(path, sizes=None):
    """Create a multi-resolution .ico file."""
    if sizes is None:
        sizes = [16, 24, 32, 48, 64, 128, 256]

    images = []
    for s in sizes:
        img = create_icon(s)
        images.append(img)

    images[0].save(
        path,
        format="ICO",
        sizes=[(s, s) for s in sizes],
        append_images=images[1:]
    )
    print(f"Icon saved: {path}")


if __name__ == "__main__":
    create_ico(r"I:\NEWEAKLINKEROID\Assets\Images\weakest_link_app.ico")
    preview = create_icon(256)
    preview.save(r"I:\NEWEAKLINKEROID\Assets\Images\weakest_link_app_preview.png")
    print("Done")
