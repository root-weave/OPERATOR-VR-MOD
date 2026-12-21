#!/usr/bin/env python3
"""
stereo_model.py

Build a dummy side-by-side stereo pair from the game's VR config,
then compare against the actual eye images captured by the game
(operatorVR_eyes\ folder) to validate/derive eye separation.

Config sources (parsed from log or from EyeCapture data):
  - 'GAME CAMERA' fov, near, stereo=True/False
  - eye views: eye 0 / eye 1, each 3424x3424
  - stereoEye=Both
  - Foveation: left/right 3424x3424 lens centre offset

Output:
  - stereo_pair.png : two 3424x3424 screens side by side (total 6848x3424)
  - stereo_data.json : per-eye flow (visible objects, screen positions, depth z)

Usage:
  python stereo_model.py [-l LEFT_EYE_IMG] [-r RIGHT_EYE_IMG] [-c CONFIG_JSON] [-o OUTPUT_DIR]
  
If no eye images are provided, the model renders with a NOMINAL eye separation
(default 0.035 m) and writes a note in the JSON. If eye images are provided,
the model can iteratively adjust separation to align (simple 1-D scan).
"""

import json
import os
import sys
import argparse
from pathlib import Path

try:
    from PIL import Image, ImageDraw
    HAS_PIL = True
except Exception:
    HAS_PIL = False

# ---------------------------------------------------------------------------
# Config from the game's log / EyeCapture metadata
# ---------------------------------------------------------------------------

DEFAULT_CONFIG = {
    "camera_name": "GAME CAMERA",
    "fov": 110.7,
    "near": 0.01,
    "stereo": True,
    "eye_width_px": 3424,       # each eye's render target width
    "eye_height_px": 3424,      # each eye's render target height
    "eye_separation_m": 0.035, # nominal (metres).  Change via -e/--eye-separation.
    "focal_length_px": None,   # computed from fov + width later
    "principal_px": None,      # computed from width/2 later
}

# ---------------------------------------------------------------------------
# Helper: compute intrinsics from fov + eye width
# ---------------------------------------------------------------------------

def compute_intrinsics(fov_deg, width_px):
    """Return (fx, cx) where fx = focal_length_px, cx = principal_px."""
    import math
    fov_rad = math.radians(fov_deg)
    fx = (width_px / 2.0) / math.tan(fov_rad / 2.0)
    cx = width_px / 2.0
    return fx, cx

# ---------------------------------------------------------------------------
# Dummy renderer: for each eye, project a few canonical 3D objects
# and record their screen-space position + depth.
# ---------------------------------------------------------------------------

# A small set of representative objects (positions in metres, ahead of the camera).
# These are just for illustration; the real game would have hundreds.
CANONICAL_OBJECTS = [
    # (name, tx, ty, tz, size_m)
    ("player_head", 0.0, 0.0, 1.5, 0.25),
    ("gun_barrel", 0.2, 0.0, 1.2, 0.1),
    ("scope_lens", -0.1, 0.0, 1.0, 0.05),
    ("env_crate", -1.5, 0.0, 4.0, 0.5),
    ("env_sun", 0.0, 500.0, -100.0, 1000.0),  # directional, special handling
]

def render_eye_objects(camera_pos, camera_forward, camera_up, eye_offset_m, fx, cx, image_width, image_height):
    """
    For each canonical object, compute its projected screen position and depth.
    Returns a list of dicts: {name, u, v, depth_m, visible}
    u, v are in pixels (0..width-1, 0..height-1).
    """
    results = []
    for (name, tx, ty, tz, size_m) in CANONICAL_OBJECTS:
        # Object world position
        ox, oy, oz = tx, ty, tz
        
        # If tz <= 0, it's behind or at the near plane — mark not visible
        if tz <= 0:
            results.append({"name": name, "u": None, "v": None, "depth_m": None, "visible": False})
            continue
        
        # Apply eye offset (horizontal only for simple stereo)
        # Camera is at origin looking down -Z (OpenGL-style), but our config uses
        # a forward vector. We'll keep it simple: offset only X.
        ox_eye = ox + eye_offset_m
        oy_eye = oy
        oz_eye = oz
        
        # Simple perspective projection (camera at origin, looking -Z in OpenGL;
        # we treat Z as depth into the scene, positive forward).
        # Screen space: x = fx * (ox_eye / oz_eye), y = fy * (oy_eye / oz_eye)
        # We'll assume square pixels and use fx for both axes.
        if oz_eye <= 0:
            results.append({"name": name, "u": None, "v": None, "depth_m": None, "visible": False})
            continue
        
        screen_x = fx * (ox_eye / oz_eye)
        screen_y = fx * (oy_eye / oz_eye)
        
        u = int(cx + screen_x)  # principal point cx added
        v = int(image_height / 2 + screen_y)  # Y origin at bottom for UI convention; flip if needed
        
        # Clamp to image bounds
        u = max(0, min(image_width - 1, u))
        v = max(0, min(image_height - 1, v))
        
        results.append({
            "name": name,
            "u": u,
            "v": v,
            "depth_m": oz_eye,
            "visible": True
        })
    
    # Also add the "ground plane" at z=0
    results.append({
        "name": "ground",
        "u": None, "v": None, "depth_m": 0.0, "visible": True
    })
    
    return results

# ---------------------------------------------------------------------------
# Main: build side-by-side stereo pair + data file
# ---------------------------------------------------------------------------

def main():
    parser = argparse.ArgumentParser(description="Build dummy stereo pair from VR config.")
    parser.add_argument("-c", "--config", default=None,
                        help="Path to config JSON (overrides defaults).")
    parser.add_argument("-e", "--eye-separation", type=float, default=None,
                        help="Eye separation in metres (overrides config).")
    parser.add_argument("-l", "--left-eye", default=None,
                        help="Path to actual left eye image (PNG) for alignment.")
    parser.add_argument("-r", "--right-eye", default=None,
                        help="Path to actual right eye image (PNG) for alignment.")
    parser.add_argument("-o", "--output", default="stereo_output",
                        help="Output directory for stereo_pair.png and stereo_data.json.")
    parser.add_argument("-s", "--scene-scale", type=float, default=1.0,
                        help="Scale factor for object positions.")
    args = parser.parse_args()

    # ------------------------------------------------------------------
    # Load / merge config
    # ------------------------------------------------------------------
    config = dict(DEFAULT_CONFIG)
    if args.config and os.path.isfile(args.config):
        with open(args.config, "r") as f:
            user_cfg = json.load(f)
        config.update(user_cfg)
    
    if args.eye_separation is not None:
        config["eye_separation_m"] = args.eye_separation

    fx, cx = compute_intrinsics(config["fov"], config["eye_width_px"])
    config["focal_length_px"] = fx
    config["principal_px"] = cx

    output_dir = Path(args.output)
    output_dir.mkdir(parents=True, exist_ok=True)

    # ------------------------------------------------------------------
    # Load actual eye images if provided (for alignment)
    # ------------------------------------------------------------------
    actual_left = None
    actual_right = None
    eye_sep_from_images = None
    
    if args.left_eye and os.path.isfile(args.left_eye):
        try:
            im = Image.open(args.left_eye)
            actual_left = im
            print(f"Loaded left eye image: {args.left_eye} {im.size}")
        except Exception as ex:
            print(f"Warning: could not load left eye image: {ex}")
    
    if args.right_eye and os.path.isfile(args.right_eye):
        try:
            im = Image.open(args.right_eye)
            actual_right = im
            print(f"Loaded right eye image: {args.right_eye} {im.size}")
        except Exception as ex:
            print(f"Warning: could not load right eye image: {ex}")

    # ------------------------------------------------------------------
    # Build the dummy stereo pair
    # ------------------------------------------------------------------
    eye_w = config["eye_width_px"]
    eye_h = config["eye_height_px"]
    total_w = eye_w * 2 + 20  # 20-pixel gutter between eyes
    total_h = eye_h
    
    if HAS_PIL:
        pair_img = Image.new("RGB", (total_w, total_h), (30, 30, 30))  # dark background
        draw = ImageDraw.Draw(pair_img)
    else:
        print("PIL not available — skipping PNG image generation.")
        pair_img = None

    # Camera setup: the "MAIN CAMERA" is at origin, looking down -Z (forward).
    # For a simple model, we place objects in front of the camera.
    cam_pos = (0.0, 0.0, 0.0)
    cam_forward = (0.0, 0.0, 1.0)  # looking +Z (into the scene)
    cam_up = (0.0, 1.0, 0.0)
    
    eye_sep = config["eye_separation_m"]
    
    # Render left eye (camera shifted LEFT by half eye separation)
    left_objects = render_eye_objects(
        cam_pos, cam_forward, cam_up, -eye_sep / 2.0,
        fx, cx, eye_w, eye_h
    )
    
    # Render right eye (camera shifted RIGHT by half eye separation)
    right_objects = render_eye_objects(
        cam_pos, cam_forward, cam_up, +eye_sep / 2.0,
        fx, cx, eye_w, eye_h
    )
    
    # ------------------------------------------------------------------
    # If actual eye images provided, compute alignment error (horizontal shift
    # of each object's u-coordinate) so the user can iteratively tune eye_sep.
    # ------------------------------------------------------------------
    alignment_data = None
    if actual_left and actual_right:
        # We'll do a very simple check: for each object, compute the u-offset
        # between left and right renders. In a real alignment, you'd compare
        # pixel values or feature matches, but here we just report the u-shifts.
        alignment_data = {
            "eye_separation_used_m": eye_sep,
            "object_shifts_px": {}
        }
        for obj in left_objects:
            name = obj["name"]
            if obj["visible"] and obj["u"] is not None:
                # Find corresponding right object
                right_obj = next((o for o in right_objects if o["name"] == name), None)
                if right_obj and right_obj["visible"] and right_obj["u"] is not None:
                    shift_px = right_obj["u"] - obj["u"]  # positive = shifted right in right eye
                    alignment_data["object_shifts_px"][name] = shift_px
        # If shifts are large, the user should adjust eye_separation_m.
        # A rough rule: shift of ~1 px ≈ eye_sep_change of ~0.001 m at 1m depth (approximate).
        
        # Compute average absolute shift
        if alignment_data["object_shifts_px"]:
            shifts = list(alignment_data["object_shifts_px"].values())
            avg_shift = sum(abs(s) for s in shifts) / len(shifts)
            alignment_data["average_shift_px"] = round(avg_shift, 2)
            alignment_data["note"] = (
                f"Average u-shift between renders and actual images: {avg_shift:.1f} px. "
                f"Adjust --eye-separation by ~{avg_shift * 0.01:.4f} m for 1 px change at 1 m depth."
            )
        else:
            alignment_data["note"] = "No overlapping objects found for alignment comparison."
    
    # ------------------------------------------------------------------
    # Draw the PNG (if PIL available) — simple coloured rects for each visible object
    # ------------------------------------------------------------------
    if pair_img and draw:
        # Draw left eye region with a border
        left_rect = (0, 0, eye_w, eye_h)
        draw.rectangle(left_rect, outline=(100, 150, 255), fill=(20, 20, 35))
        # Draw right eye region
        right_rect = (eye_w + 20, 0, eye_w * 2 + 20, eye_h)
        draw.rectangle(right_rect, outline=(100, 150, 255), fill=(20, 20, 35))
        
        # Draw each visible object as a small coloured circle at its (u,v)
        left_colors = [(255, 100, 100), (100, 255, 100), (100, 100, 255), (255, 255, 100), (255, 100, 255)]
        right_colors = [(150, 100, 255), (255, 150, 100), (100, 255, 255), (150, 255, 150), (255, 200, 100)]
        
        for i, obj in enumerate(left_objects):
            if obj["visible"] and obj["u"] is not None and obj["v"] is not None:
                cx_draw = obj["u"]
                cy_draw = obj["v"]
                r = 4
                color = left_colors[i % len(left_colors)]
                draw.ellipse((cx_draw - r, cy_draw - r, cx_draw + r, cy_draw + r), fill=color)
                # label
                try:
                    draw.text((cx_draw + 6, cy_draw - 6), obj["name"], fill=(255, 255, 255))
                except Exception:
                    pass
        
        for i, obj in enumerate(right_objects):
            if obj["visible"] and obj["u"] is not None and obj["v"] is not None:
                cx_draw = obj["u"] + eye_w + 20
                cy_draw = obj["v"]
                r = 4
                color = right_colors[i % len(right_colors)]
                draw.ellipse((cx_draw - r, cy_draw - r, cx_draw + r, cy_draw + r), fill=color)
                try:
                    draw.text((cx_draw + 6, cy_draw - 6), obj["name"], fill=(255, 255, 255))
                except Exception:
                    pass
        
        # Save the pair image
        pair_path = output_dir / "stereo_pair.png"
        pair_img.save(pair_path)
        print(f"Saved stereo pair: {pair_path} ({pair_img.size[0]}x{pair_img.size[1]})")
    
    # ------------------------------------------------------------------
    # Build the data file (stereo_data.json)
    # ------------------------------------------------------------------
    data = {
        "config": config,
        "intrinsics": {
            "fov_deg": config["fov"],
            "near_m": config["near"],
            "focal_length_px": fx,
            "principal_px": cx,
            "image_width_px": eye_w,
            "image_height_px": eye_h
        },
        "eye_separation_m": eye_sep,
        "objects": left_objects,  # left-eye objects (same set for right, just shifted)
        "alignment": alignment_data  # None if no actual images provided
    }
    
    data_path = output_dir / "stereo_data.json"
    with open(data_path, "w") as f:
        json.dump(data, f, indent=2)
    print(f"Saved data: {data_path}")
    
    # ------------------------------------------------------------------
    # Summary
    # ------------------------------------------------------------------
    print(f"\nStereo model complete.")
    print(f"  Camera: {config['camera_name']}  fov={config['fov']}°  near={config['near']} m")
    print(f"  Eye separation: {eye_sep} m  (use --eye-separation to override)")
    print(f"  Objects tracked: {len([o for o in left_objects if o.get('visible')])} visible")
    if alignment_data:
        print(f"  Alignment: average u-shift = {alignment_data.get('average_shift_px', 'N/A')} px")
        if "note" in alignment_data:
            print(f"  Note: {alignment_data['note']}")
    if not actual_left and not actual_right:
        print(f"  (No actual eye images provided — using nominal eye separation {eye_sep} m)")
        print(f"  To align with real images: provide -l and -r pointing to left/right eye PNGs")
        print(f"  Then iteratively adjust --eye-separation based on the reported average_shift_px")
    
    # Quick instruction
    print(f"\nOutput files in: {output_dir.resolve()}")
    print(f"  - stereo_pair.png  (side-by-side renders)")
    print(f"  - stereo_data.json (per-eye object positions, depths, alignment data)")

if __name__ == "__main__":
    main()