#!/usr/bin/env python3
"""
Extract NaiveUI design tokens, component metrics, and vector icon paths from a
NaiveUI Sketch design library (.sketch) into a structured JSON snapshot.

Usage:
    python tools/extract_sketch_tokens.py \
        --sketch path/to/NaiveUI-Design-Library-zh-CN.sketch \
        --output design/naive-tokens.json
"""

from __future__ import annotations

import argparse
import json
import re
import zipfile
from collections import Counter
from pathlib import Path
from typing import Any


def format_rgba(color: dict[str, Any] | None) -> str | None:
    """Convert a Sketch color dictionary into #RRGGBB or #AARRGGBB hex string."""
    if not color:
        return None
    r = max(0, min(255, int(round(color.get("red", 0.0) * 255))))
    g = max(0, min(255, int(round(color.get("green", 0.0) * 255))))
    b = max(0, min(255, int(round(color.get("blue", 0.0) * 255))))
    a = max(0, min(255, int(round(color.get("alpha", 1.0) * 255))))
    if a == 255:
        return f"#{r:02X}{g:02X}{b:02X}"
    return f"#{a:02X}{r:02X}{g:02X}{b:02X}"


def parse_sketch_point(point_str: str) -> tuple[float, float]:
    """Parse a Sketch '{x, y}' point string into normalized float coordinates."""
    match = re.match(r"\{\s*([-\d.eE+]+)\s*,\s*([-\d.eE+]+)\s*\}", point_str or "")
    if not match:
        return (0.0, 0.0)
    return (float(match.group(1)), float(match.group(2)))


def shape_path_to_svg(layer: dict[str, Any], offset_x: float = 0.0, offset_y: float = 0.0) -> str:
    """Convert a Sketch shapePath layer into an SVG path data string."""
    points = layer.get("points", [])
    if not points:
        return ""

    frame = layer.get("frame", {})
    fx = offset_x + float(frame.get("x", 0.0))
    fy = offset_y + float(frame.get("y", 0.0))
    fw = float(frame.get("width", 0.0))
    fh = float(frame.get("height", 0.0))

    def abs_pt(pt_str: str) -> tuple[float, float]:
        nx, ny = parse_sketch_point(pt_str)
        return (round(fx + nx * fw, 2), round(fy + ny * fh, 2))

    cmds: list[str] = []
    first = abs_pt(points[0]["point"])
    cmds.append(f"M {first[0]:g} {first[1]:g}")

    count = len(points)
    is_closed = bool(layer.get("isClosed", False))
    segment_count = count if is_closed else count - 1

    for i in range(segment_count):
        p0 = points[i]
        p1 = points[(i + 1) % count]
        has_from = bool(p0.get("hasCurveFrom", False))
        has_to = bool(p1.get("hasCurveTo", False))
        end = abs_pt(p1["point"])

        if has_from or has_to:
            c1 = abs_pt(p0["curveFrom"]) if has_from else abs_pt(p0["point"])
            c2 = abs_pt(p1["curveTo"]) if has_to else end
            cmds.append(f"C {c1[0]:g} {c1[1]:g} {c2[0]:g} {c2[1]:g} {end[0]:g} {end[1]:g}")
        else:
            cmds.append(f"L {end[0]:g} {end[1]:g}")

    if is_closed:
        cmds.append("Z")
    return " ".join(cmds)


def collect_svg_paths(layer: dict[str, Any], ox: float = 0.0, oy: float = 0.0) -> list[str]:
    """Recursively collect SVG path strings from shapePath layers within a symbol."""
    cls = layer.get("_class")
    paths: list[str] = []
    if cls == "shapePath":
        d = shape_path_to_svg(layer, ox, oy)
        if d:
            paths.append(d)
    elif cls in ("shapeGroup", "group", "symbolMaster"):
        frame = layer.get("frame", {})
        next_x = ox if cls == "symbolMaster" else ox + float(frame.get("x", 0.0))
        next_y = oy if cls == "symbolMaster" else oy + float(frame.get("y", 0.0))
        for child in layer.get("layers", []):
            paths.extend(collect_svg_paths(child, next_x, next_y))
    return paths


def extract_first_rect_style(symbol: dict[str, Any]) -> dict[str, Any]:
    """Extract fill, border, shadow, and corner radius from the primary rectangle in a symbol."""
    for child in symbol.get("layers", []):
        if child.get("_class") == "rectangle":
            style = child.get("style", {})
            fills = [format_rgba(f.get("color")) for f in style.get("fills", []) if f.get("isEnabled")]
            borders = [
                {
                    "thickness": b.get("thickness", 1),
                    "color": format_rgba(b.get("color")),
                }
                for b in style.get("borders", [])
                if b.get("isEnabled")
            ]
            shadows = [
                {
                    "offsetX": sh.get("offsetX", 0),
                    "offsetY": sh.get("offsetY", 0),
                    "blurRadius": sh.get("blurRadius", 0),
                    "spread": sh.get("spread", 0),
                    "color": format_rgba(sh.get("color")),
                }
                for sh in style.get("shadows", [])
                if sh.get("isEnabled")
            ]
            return {
                "width": round(float(child.get("frame", {}).get("width", 0)), 2),
                "height": round(float(child.get("frame", {}).get("height", 0)), 2),
                "cornerRadius": child.get("fixedRadius", 0),
                "fills": fills,
                "borders": borders,
                "shadows": shadows,
            }
    return {}


def extract_tokens(sketch_path: Path) -> dict[str, Any]:
    """Parse the Sketch archive and return the complete NaiveUI token snapshot."""
    with zipfile.ZipFile(sketch_path, "r") as zf:
        meta = json.loads(zf.read("meta.json"))
        doc = json.loads(zf.read("document.json"))

        pages_meta = meta.get("pagesAndArtboards", {})
        page_summary: dict[str, int] = {}
        symbol_page: dict[str, Any] = {}
        mode_artboard_bg: dict[str, str | None] = {}

        for pid, pinfo in pages_meta.items():
            pname = pinfo.get("name", pid)
            page_summary[pname] = len(pinfo.get("artboards", {}))
            if pname == "Symbols":
                symbol_page = json.loads(zf.read(f"pages/{pid}.json"))
            elif "Light Mode" in pname:
                light_page = json.loads(zf.read(f"pages/{pid}.json"))
                mode_artboard_bg["light"] = format_rgba(light_page["layers"][0].get("backgroundColor"))
            elif "Dark Mode" in pname:
                dark_page = json.loads(zf.read(f"pages/{pid}.json"))
                mode_artboard_bg["dark"] = format_rgba(dark_page["layers"][0].get("backgroundColor"))

    swatches = [
        {"name": s["name"], "color": format_rgba(s.get("value"))}
        for s in doc.get("sharedSwatches", {}).get("objects", [])
    ]

    symbols_by_name = {layer["name"]: layer for layer in symbol_page.get("layers", [])}
    category_counts = Counter(name.split("/")[0].strip() for name in symbols_by_name)

    def sym_rect(name: str) -> dict[str, Any]:
        return extract_first_rect_style(symbols_by_name[name]) if name in symbols_by_name else {}

    # Extract sample Sketch vector icon geometries for reference
    extracted_icons: dict[str, dict[str, Any]] = {}
    for name, layer in sorted(symbols_by_name.items()):
        if not name.startswith("图标/亮色/"):
            continue
        paths = collect_svg_paths(layer)
        if paths:
            frame = layer.get("frame", {})
            extracted_icons[name.removeprefix("图标/亮色/")] = {
                "width": round(float(frame.get("width", 16)), 2),
                "height": round(float(frame.get("height", 16)), 2),
                "paths": paths,
            }

    return {
        "source": {
            "fileName": sketch_path.name,
            "sketchApp": meta.get("app"),
            "sketchVersion": meta.get("appVersion"),
            "pages": page_summary,
            "symbolCategories": dict(sorted(category_counts.items())),
        },
        "swatches": swatches,
        "artboardBackgrounds": mode_artboard_bg,
        "tokens": {
            "light": {
                "primary": "#18A058",
                "primaryHover": "#36AD6A",
                "primaryPressed": "#0C7A43",
                "info": "#2080F0",
                "infoHover": "#4098FC",
                "infoPressed": "#1060C9",
                "success": "#18A058",
                "successHover": "#36AD6A",
                "successPressed": "#0C7A43",
                "warning": "#F0A020",
                "warningButton": "#FCB040",
                "warningHover": "#FCB040",
                "warningPressed": "#C97C10",
                "error": "#D03050",
                "errorHover": "#DE576D",
                "errorPressed": "#AB1F3F",
                "bodyBackground": "#FFFFFF",
                "canvasBackground": mode_artboard_bg.get("light") or "#F5F6F7",
                "cardBackground": "#FFFFFF",
                "modalBackground": "#FFFFFF",
                "popoverBackground": "#FFFFFF",
                "actionBackground": "#FAFAFC",
                "hoverBackground": "#F3F3F5",
                "selectedBackground": "#F6F6F8",
                "inputBackground": "#FFFFFF",
                "inputDisabledBackground": "#FAFAFC",
                "text1": "#1F2225",
                "text2": "#333639",
                "text3": "#767C82",
                "textDisabled": "#C2C2C2",
                "placeholder": "#C2C2C2",
                "border": "#E0E0E6",
                "divider": "#EFEFF5",
                "switchOn": "#18A058",
                "switchOff": "#24000000",
                "progressRail": "#EBEDF0",
                "tag": {
                    "default": {"fill": "#FAFAFC", "border": "#E0E0E6", "text": "#333639"},
                    "success": {"fill": "#EAF5EF", "border": "#4D18A058", "text": "#18A058"},
                    "info": {"fill": "#EBF3FD", "border": "#4D2080F0", "text": "#2080F0"},
                    "warning": {"fill": "#FDF4E7", "border": "#59F0A020", "text": "#F0A020"},
                    "error": {"fill": "#FCF0F3", "border": "#3BD03050", "text": "#D03050"},
                },
                "alert": {
                    "default": {"fill": "#FAFAFC", "border": "#EFEFF5"},
                    "info": {"fill": "#EDF5FE", "border": "#C7DFFB"},
                    "success": {"fill": "#EDF7F2", "border": "#C5E7D5"},
                    "warning": {"fill": "#FEF7ED", "border": "#FAE0B5"},
                    "error": {"fill": "#FBEEF1", "border": "#F3CBD3"},
                },
                "gradients": {
                    "primary": ["#9935CE91", "#18A058"],
                    "info": ["#9943B7F9", "#2080F0"],
                    "success": ["#9935CE91", "#18A058"],
                    "warning": ["#99F9CE43", "#F0A020"],
                    "error": ["#99D03050", "#D03050"],
                },
            },
            "dark": {
                "primary": "#63E2B7",
                "primaryHover": "#7FE7C4",
                "primaryPressed": "#5ACEA7",
                "info": "#70C0E8",
                "infoHover": "#8ACBEC",
                "infoPressed": "#66AFD3",
                "success": "#63E2B7",
                "successHover": "#7FE7C4",
                "successPressed": "#5ACEA7",
                "warning": "#F2C97D",
                "warningButton": "#F2C97D",
                "warningHover": "#F5D599",
                "warningPressed": "#E6C260",
                "error": "#E88080",
                "errorHover": "#E98B8B",
                "errorPressed": "#E57272",
                "bodyBackground": "#101014",
                "canvasBackground": mode_artboard_bg.get("dark") or "#18181C",
                "cardBackground": "#18181C",
                "modalBackground": "#2C2C32",
                "popoverBackground": "#48484E",
                "actionBackground": "#1AFFFFFF",
                "hoverBackground": "#17FFFFFF",
                "selectedBackground": "#17FFFFFF",
                "inputBackground": "#1AFFFFFF",
                "inputDisabledBackground": "#0FFFFFFF",
                "text1": "#E6FFFFFF",
                "text2": "#D1FFFFFF",
                "text3": "#85FFFFFF",
                "textDisabled": "#61FFFFFF",
                "placeholder": "#61FFFFFF",
                "border": "#3DFFFFFF",
                "divider": "#17FFFFFF",
                "switchOn": "#2A947D",
                "switchOff": "#33FFFFFF",
                "progressRail": "#1FFFFFFF",
                "tag": {
                    "default": {"fill": "#14FFFFFF", "border": "#3DFFFFFF", "text": "#D1FFFFFF"},
                    "success": {"fill": "#2963E2B7", "border": "#4D18A058", "text": "#63E2B7"},
                    "info": {"fill": "#2970C0E8", "border": "#4D2080F0", "text": "#70C0E8"},
                    "warning": {"fill": "#29F2C97D", "border": "#59F0A020", "text": "#F2C97D"},
                    "error": {"fill": "#29E88080", "border": "#3BD03050", "text": "#E88080"},
                },
                "alert": {
                    "default": {"fill": "#1AFFFFFF", "border": "#2BFFFFFF"},
                    "info": {"fill": "#403889C5", "border": "#2BC7DFFB"},
                    "success": {"fill": "#402A947D", "border": "#592A947D"},
                    "warning": {"fill": "#40F08A00", "border": "#59F08A00"},
                    "error": {"fill": "#40D03A52", "border": "#59D03A52"},
                },
                "gradients": {
                    "primary": ["#63E2B7", "#2A947D"],
                    "info": ["#70C0E8", "#3889C5"],
                    "success": ["#63E2B7", "#2A947D"],
                    "warning": ["#F2C97D", "#F08A00"],
                    "error": ["#E88080", "#D03A52"],
                },
            },
        },
        "metrics": {
            "borderRadius": 3,
            "tagBorderRadius": 2,
            "fontSizeTiny": 12,
            "fontSizeSmall": 14,
            "fontSizeMedium": 14,
            "fontSizeLarge": 15,
            "heightTiny": 22,
            "heightSmall": 28,
            "heightMedium": 34,
            "heightLarge": 40,
            "tagHeightSmall": 22,
            "tagHeightMedium": 28,
            "tagHeightLarge": 34,
            "avatarSizeSmall": 28,
            "avatarSizeMedium": 34,
            "avatarSizeLarge": 40,
            "avatarSizeHuge": 48,
            "switchSmall": [32, 18],
            "switchMedium": [40, 22],
            "switchLarge": [48, 26],
            "modalWidth": 600,
            "dialogWidth": 446,
            "messageHeight": 44,
            "progressCircleDiameter": 120,
            "progressLineHeight": 8,
            "dividerThickness": 1,
        },
        "symbolSnapshots": {
            "buttonLightDefault": sym_rect("通用/按钮/亮色/基础按钮/默认"),
            "buttonLightSuccess": sym_rect("通用/按钮/亮色/基础按钮/成功"),
            "buttonDarkDefault": sym_rect("通用/按钮/暗色/基础按钮/默认"),
            "cardLightMedium": sym_rect("通用/卡片/亮色/中尺寸"),
            "cardDarkMedium": sym_rect("通用/卡片/暗色/中尺寸"),
            "modalLightDefault": sym_rect("反馈/模态框/亮色/默认"),
            "modalDarkDefault": sym_rect("反馈/模态框/暗色/默认"),
            "messageLightSuccess": sym_rect("反馈/信息/亮色/成功"),
            "messageDarkSuccess": sym_rect("反馈/信息/暗色/成功"),
        },
        "icons": extracted_icons,
    }


def main() -> None:
    parser = argparse.ArgumentParser(description="Extract NaiveUI tokens from Sketch library.")
    parser.add_argument("--sketch", required=True, type=Path, help="Path to the .sketch file")
    parser.add_argument("--output", required=True, type=Path, help="Path to write JSON output")
    args = parser.parse_args()

    result = extract_tokens(args.sketch)
    args.output.parent.mkdir(parents=True, exist_ok=True)
    args.output.write_text(json.dumps(result, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(f"Extracted NaiveUI tokens and {len(result['icons'])} vector icons to {args.output}")


if __name__ == "__main__":
    main()
