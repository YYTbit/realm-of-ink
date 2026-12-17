"""Compare the checked-in Unity captures. Run with Python, Pillow and NumPy."""
from pathlib import Path

import numpy as np
from PIL import Image


DEMO = Path(__file__).resolve().parents[1] / "demo"


def load_rgb(path, size):
    with Image.open(DEMO / path) as image:
        if image.size != size:
            raise ValueError(f"{path} has size {image.size}, expected {size}")
        return np.asarray(image.convert("RGB"), dtype=np.int32)


def luma(rgb):
    # Display-referred luma on 8-bit values, not linear irradiance.
    r, g, b = rgb.transpose(2, 0, 1)
    return (2126 * r + 7152 * g + 722 * b) / 10000


def highlights():
    for material in ("gouraud_pervertex", "phong_perpixel"):
        frame = load_rgb(f"lighting/{material}.png", (1920, 1080))
        region = luma(frame[432:507, 691:825])
        counts = {t: int((region >= t).sum()) for t in (180, 200, 220, 240)}
        print(material, "peak", region.max(), "pixels at or above threshold", counts)


def pigments():
    for mode in ("lit", "ink"):
        frame = load_rgb(f"art/unity-{mode}.png", (1280, 800))
        y = luma(frame)
        print(mode, f"mean {y.mean():.2f} std {y.std():.2f}",
              "pixels at or above 210", int((y >= 210).sum()))


if __name__ == "__main__":
    highlights()
    pigments()
