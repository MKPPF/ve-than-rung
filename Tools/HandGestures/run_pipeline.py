"""CLI adapter. All ML source lives in HandGestureControl.ipynb definition cells."""
import argparse
import asyncio
import json
import os
from pathlib import Path
import sys
import threading
from types import SimpleNamespace

ROOT = Path(__file__).resolve().parent


def load_pipeline(runtime_only=False):
    notebook = ROOT / "HandGestureControl.ipynb"
    document = json.loads(notebook.read_text(encoding="utf-8"))
    namespace = {"__name__": "hand_gesture_notebook", "__file__": str(notebook)}
    for cell in document["cells"]:
        metadata = cell["metadata"]
        if (cell["cell_type"] == "code" and metadata.get("pipeline") == "definitions" and
                (not runtime_only or metadata.get("runtime"))):
            exec(compile("".join(cell["source"]), f"{notebook}#{cell['id']}", "exec"), namespace)
    return SimpleNamespace(**namespace)


def stop_with_unity():
    # Unity owns the write end. Exit even if the webcam driver is stuck in read().
    try:
        os.read(sys.stdin.fileno(), 1)
    finally:
        os._exit(0)


def request_windows_camera_access():
    """Ask Windows from the process that will actually open the camera."""
    try:
        from winrt.runtime import ApartmentType, init_apartment, uninit_apartment
        from winrt.windows.security.authorization.appcapabilityaccess import (
            AppCapability, AppCapabilityAccessStatus,
        )
    except ImportError:
        # Older installations still use the camera backend's access check.
        return True

    async def request():
        camera = AppCapability.create("webcam")
        async with asyncio.timeout(45):
            return await camera.request_access_async()

    try:
        init_apartment(ApartmentType.SINGLE_THREADED)
        try:
            status = asyncio.run(request())
        finally:
            uninit_apartment()
    except TimeoutError:
        print("Windows camera permission request timed out.", file=sys.stderr)
        return False
    except OSError as error:
        print(f"Windows camera permission API failed: {error}", file=sys.stderr)
        return getattr(error, "winerror", None) not in (5, -2147024891)

    print(f"Windows camera permission: {status.name}", file=sys.stderr)
    return status in (AppCapabilityAccessStatus.ALLOWED, AppCapabilityAccessStatus.NOT_DECLARED_BY_APP)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("action", choices=("prepare", "collect", "train", "play", "doctor"))
    parser.add_argument("--subject", default="p01")
    parser.add_argument("--split", choices=("train", "val", "test"), default="train")
    parser.add_argument("--hand", choices=("Left", "Right"), default="Right")
    parser.add_argument("--camera", type=int, default=0)
    parser.add_argument("--port", type=int, default=5057)
    parser.add_argument("--preview-port", type=int)
    parser.add_argument("--session")
    parser.add_argument("--move-hand", choices=("Auto", "Left", "Right"), default="Auto")
    parser.add_argument("--movement-style", choices=("both", "point", "palm"), default="both")
    parser.add_argument("--dead-zone", type=float, default=0.08)
    parser.add_argument("--per-class", type=int, default=2000)
    parser.add_argument("--epochs", type=int, default=200)
    parser.add_argument("--data", nargs="+", type=Path)
    args = parser.parse_args()
    if args.preview_port is not None:
        if (args.action != "play" or not 1 <= args.preview_port <= 65535 or
                not args.session or len(args.session) != 32 or
                any(char not in "0123456789abcdef" for char in args.session)):
            parser.error("Embedded preview requires play, a UDP port and a Unity session ID.")
    pipeline = load_pipeline(runtime_only=args.action in ("play", "doctor"))
    # Load native inference libraries before waiting on Unity's pipe in a background thread.
    if args.preview_port is not None:
        threading.Thread(target=stop_with_unity, daemon=True).start()
        # Granular consent for unpackaged desktop apps is available from Windows 11 24H2.
        if sys.platform == "win32" and sys.getwindowsversion().build >= 26100 and not request_windows_camera_access():
            return 21
    if args.action == "prepare":
        pipeline.prepare_data(per_class=args.per_class)
    elif args.action == "collect":
        pipeline.collect_data(subject=args.subject, split=args.split, hand=args.hand, camera=args.camera)
    elif args.action == "train":
        paths = args.data or [pipeline.HAGRID_PATH]
        if args.data is None and pipeline.WEBCAM_PATH.exists():
            paths.append(pipeline.WEBCAM_PATH)
        pipeline.train_model(paths, epochs=args.epochs)
    elif args.action == "play":
        try:
            pipeline.run_controller(camera=args.camera, move_hand=args.move_hand, port=args.port,
                                    movement_style=args.movement_style, dead_zone=args.dead_zone,
                                    preview_port=args.preview_port, session=args.session)
        except pipeline.CameraUnavailable:
            if args.preview_port is None:
                raise
            return 20
    else:
        import numpy as np
        model = pipeline.load_model(pipeline.MODEL_PATH)
        assert pipeline.predict(model, np.zeros(42)).shape == (len(pipeline.LABELS),)
        with pipeline.create_detector() as detector:
            hands = pipeline.detect(detector, np.zeros((256, 256, 3), dtype=np.uint8), 1)
            assert not hands
        print("Notebook definitions, MediaPipe model and video inference work (no camera opened).")


if __name__ == "__main__":
    sys.exit(main())
