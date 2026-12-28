#!/usr/bin/env python3
"""Contact sheet maker for Style Lab captures (Task V1.1).

Reads PNGs from StyleLab/Captures (git-ignored) and writes one labelled sheet to StyleLab/Contact (git-ignored).

Usage (from the project root):
    python Tools/StyleLab/make_contact_sheet.py                      # every capture
    python Tools/StyleLab/make_contact_sheet.py --filter 1920x1080    # only names containing the text
    python Tools/StyleLab/make_contact_sheet.py --filter Toon --cols 2 --thumb 640
    python Tools/StyleLab/make_contact_sheet.py --sort style          # group by style instead of name

Needs Pillow (pip install pillow). The label under each thumbnail is the capture's file name
(scenario_style_camera_WxH_timestamp), so style/camera/scenario/resolution stay visible.
"""
import argparse
import datetime
import os
import sys

try:
    from PIL import Image, ImageDraw
except ImportError:
    sys.exit("Pillow is required: pip install pillow")


def main():
    root = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
    p = argparse.ArgumentParser()
    p.add_argument("--dir", default=os.path.join(root, "StyleLab", "Captures"))
    p.add_argument("--out", default=os.path.join(root, "StyleLab", "Contact"))
    p.add_argument("--filter", default="", help="only files whose name contains this text")
    p.add_argument("--cols", type=int, default=3)
    p.add_argument("--thumb", type=int, default=480, help="thumbnail width in pixels")
    p.add_argument("--sort", choices=["name", "style", "time"], default="name")
    a = p.parse_args()

    if not os.path.isdir(a.dir):
        sys.exit("No capture folder yet: " + a.dir)
    files = [f for f in os.listdir(a.dir) if f.lower().endswith(".png") and a.filter.lower() in f.lower()]
    if not files:
        sys.exit("No matching PNG files in " + a.dir)

    def key(f):
        parts = f[:-4].split("_")
        if a.sort == "style" and len(parts) > 1:
            return (parts[1], f)
        if a.sort == "time":
            return os.path.getmtime(os.path.join(a.dir, f))
        return f
    files.sort(key=key)

    label_h, pad = 34, 12
    thumbs = []
    for f in files:
        im = Image.open(os.path.join(a.dir, f)).convert("RGB")
        h = max(1, round(im.height * a.thumb / im.width))
        thumbs.append((f, im.resize((a.thumb, h), Image.LANCZOS)))

    cols = max(1, min(a.cols, len(thumbs)))
    rows = (len(thumbs) + cols - 1) // cols
    cell_h = max(t.height for _, t in thumbs) + label_h
    sheet = Image.new("RGB", (cols * (a.thumb + pad) + pad, rows * (cell_h + pad) + pad), (24, 28, 36))
    draw = ImageDraw.Draw(sheet)
    for i, (name, im) in enumerate(thumbs):
        x = pad + (i % cols) * (a.thumb + pad)
        y = pad + (i // cols) * (cell_h + pad)
        sheet.paste(im, (x, y))
        draw.text((x + 2, y + im.height + 4), name[:-4], fill=(235, 240, 245))

    os.makedirs(a.out, exist_ok=True)
    out = os.path.join(a.out, "contact_" + datetime.datetime.now().strftime("%Y%m%d-%H%M%S") + ".png")
    sheet.save(out)
    print("Wrote", out, "(%d images)" % len(thumbs))


if __name__ == "__main__":
    main()
