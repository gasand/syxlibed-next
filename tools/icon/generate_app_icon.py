"""Regenerates the program icon (src/SyxLibEd.Next/Assets/SyxLibEd.Next.ico).

Usage, from the root folder of the repository:  python tools/icon/generate_app_icon.py
Needs Pillow (pip install pillow).

The drawing is the SysexDB logo: a 4x4 grid whose rows are the bytes F0 (1111 0000) and
F7 (1111 0111), which open and close every SysEx message. If the logo of the website
changes, update this script and src/SyxLibEd.Next/Ui/Controls/LogoMark.cs, which draws the
same grid in the header of the window.
"""

from pathlib import Path

from PIL import Image, ImageDraw

ICON_PATH = Path(__file__).resolve().parents[2] / "src" / "SyxLibEd.Next" / "Assets" / "SyxLibEd.Next.ico"

# Sizes in the coordinate system of the logo SVG (a square of 64 units).
SVG_SIZE = 64
TILE_RADIUS = 13
TILE_BORDER_WIDTH = 1.5
SQUARE_SIZE = 9
SQUARE_RADIUS = 2
SQUARE_POSITIONS = [9, 21.33, 33.67, 46]

# Colors of the SysexDB design system (the CSS variables of the website).
TILE_COLOR = "#141619"
TILE_BORDER_COLOR = "#2a2e34"
LIT_COLOR = "#ff5b1f"
UNLIT_COLOR = "#2f343b"

# F0 and F7 in binary, one nibble per row.
LIT_ROWS = ["1111", "0000", "1111", "0111"]

# The sizes Windows uses for the title bar, the taskbar and File Explorer.
ICON_SIZES = [16, 20, 24, 32, 40, 48, 64, 256]

# Drawn larger and then scaled down, so that the edges come out smooth.
OVERSAMPLING = 4


def draw_logo(pixel_size: int) -> Image.Image:
    drawing_size = pixel_size * OVERSAMPLING
    scale = drawing_size / SVG_SIZE
    image = Image.new("RGBA", (drawing_size, drawing_size), (0, 0, 0, 0))
    draw = ImageDraw.Draw(image)

    draw.rounded_rectangle(
        [0, 0, drawing_size - 1, drawing_size - 1],
        radius=TILE_RADIUS * scale,
        fill=TILE_COLOR,
        outline=TILE_BORDER_COLOR,
        width=max(1, round(TILE_BORDER_WIDTH * scale)),
    )

    for row_index, row in enumerate(LIT_ROWS):
        for column_index, bit in enumerate(row):
            left = SQUARE_POSITIONS[column_index] * scale
            top = SQUARE_POSITIONS[row_index] * scale
            draw.rounded_rectangle(
                [left, top, left + SQUARE_SIZE * scale, top + SQUARE_SIZE * scale],
                radius=SQUARE_RADIUS * scale,
                fill=LIT_COLOR if bit == "1" else UNLIT_COLOR,
            )

    return image.resize((pixel_size, pixel_size), Image.LANCZOS)


def main() -> None:
    ICON_PATH.parent.mkdir(parents=True, exist_ok=True)
    icon_images = [draw_logo(size) for size in ICON_SIZES]
    largest = icon_images[-1]
    largest.save(
        ICON_PATH,
        format="ICO",
        sizes=[(size, size) for size in ICON_SIZES],
        append_images=icon_images[:-1],
    )
    print(f"Written {ICON_PATH}")


if __name__ == "__main__":
    main()
