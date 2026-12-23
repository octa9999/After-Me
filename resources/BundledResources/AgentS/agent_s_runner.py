"""Safe Agent S3 planning sidecar. Never executes model-generated Python."""

from __future__ import annotations

import ast
import base64
import io
import json
import os
import re
import sys
from contextlib import redirect_stdout
from typing import Any


DEFAULT_MAX_STEPS = 64
MAX_ALLOWED_STEPS = 128
MAX_ACTIONS_PER_STEP = 12
MAX_TEXT_LENGTH = 5000
SCREEN_CENTER_RE = re.compile(r"\b(?:center|middle)\s+of\s+(?:the\s+)?(?:visible\s+)?(?:screen|display|desktop)\b", re.IGNORECASE)
POINTER_MOVE_RE = re.compile(r"\b(?:move|place|position)\b.{0,80}\b(?:cursor|pointer|mouse)\b|\b(?:cursor|pointer|mouse)\b.{0,80}\b(?:move|place|position)\b", re.IGNORECASE)
NEGATED_POINTER_MOVE_RE = re.compile(r"\b(?:do\s+not|don't|never)\s+(?:move|place|position)\b", re.IGNORECASE)


def configured_max_steps(value: str | None) -> int:
    """Return a bounded per-task planning budget, configurable for long desktop workflows."""
    if value is None or not value.strip():
        return DEFAULT_MAX_STEPS
    try:
        steps = int(value.strip())
    except ValueError as exc:
        raise ValueError("HEYCLICKY_AGENT_S_MAX_STEPS must be an integer") from exc
    if not 1 <= steps <= MAX_ALLOWED_STEPS:
        raise ValueError(
            f"HEYCLICKY_AGENT_S_MAX_STEPS must be between 1 and {MAX_ALLOWED_STEPS}"
        )
    return steps


def normalize_screenshot(image_bytes: bytes) -> tuple[bytes, int, int]:
    """Encode screenshots as PNG because the bundled Agent S OpenAI adapter labels images as PNG."""
    from PIL import Image

    try:
        with Image.open(io.BytesIO(image_bytes)) as source:
            source.load()
            width, height = source.size
            converted = source.convert("RGB")
            output = io.BytesIO()
            converted.save(output, format="PNG", optimize=False)
            return output.getvalue(), width, height
    except Exception as exc:
        raise ValueError("Agent S could not decode the current desktop screenshot") from exc


def _literal(node: ast.AST) -> Any:
    try:
        return ast.literal_eval(node)
    except (ValueError, TypeError, SyntaxError) as exc:
        raise ValueError("Agent S action arguments must be literal values") from exc


def _point(x: Any, y: Any, width: int, height: int) -> tuple[int, int]:
    if not isinstance(x, (int, float)) or isinstance(x, bool):
        raise ValueError("Agent S returned a non-numeric x coordinate")
    if not isinstance(y, (int, float)) or isinstance(y, bool):
        raise ValueError("Agent S returned a non-numeric y coordinate")
    if not (0 <= x < width and 0 <= y < height):
        raise ValueError("Agent S returned a point outside the latest screenshot")
    return round(x), round(y)


def parse_actions(code: str, width: int, height: int) -> list[dict[str, Any]]:
    """Extract explicit GUI calls; all non-allowlisted Python is ignored."""
    if not code or len(code) > 100_000:
        raise ValueError("Agent S returned an empty or oversized action")
    if width <= 0 or height <= 0:
        raise ValueError("Screenshot dimensions must be positive")

    tree = ast.parse(code, mode="exec")
    calls = sorted(
        (
            node
            for node in ast.walk(tree)
            if isinstance(node, ast.Call)
            and isinstance(node.func, ast.Attribute)
            and isinstance(node.func.value, ast.Name)
            and node.func.value.id == "pyautogui"
        ),
        key=lambda node: (node.lineno, node.col_offset),
    )
    if len(calls) > MAX_ACTIONS_PER_STEP:
        raise ValueError("Agent S returned too many desktop actions in one step")

    actions: list[dict[str, Any]] = []
    for call in calls:
        name = call.func.attr
        args = [_literal(arg) for arg in call.args]
        kwargs = {item.arg: _literal(item.value) for item in call.keywords if item.arg is not None}

        if name in ("click", "doubleClick", "rightClick"):
            raw_x = args[0] if len(args) >= 1 else kwargs.get("x")
            raw_y = args[1] if len(args) >= 2 else kwargs.get("y")
            if raw_x is None or raw_y is None:
                continue
            x, y = _point(raw_x, raw_y, width, height)
            button = kwargs.get("button", "left")
            if button not in ("left", "right"):
                raise ValueError("Agent S returned an unsupported mouse button")
            clicks = kwargs.get("clicks", 2 if name == "doubleClick" else 1)
            if not isinstance(clicks, int) or isinstance(clicks, bool) or clicks not in (1, 2):
                raise ValueError("Agent S returned an unsupported click count")
            action = "right_click" if name == "rightClick" or button == "right" else ("double_click" if clicks == 2 else "click")
            actions.append({"action": action, "x": x, "y": y})
        elif name == "moveTo":
            raw_x = args[0] if len(args) >= 1 else kwargs.get("x")
            raw_y = args[1] if len(args) >= 2 else kwargs.get("y")
            if raw_x is None or raw_y is None:
                continue
            x, y = _point(raw_x, raw_y, width, height)
            actions.append({"action": "move", "x": x, "y": y})
        elif name == "dragTo":
            raw_x = args[0] if len(args) >= 1 else kwargs.get("x")
            raw_y = args[1] if len(args) >= 2 else kwargs.get("y")
            if raw_x is None or raw_y is None:
                continue
            x, y = _point(raw_x, raw_y, width, height)
            actions.append({"action": "drag_to", "x": x, "y": y})
        elif name in ("write", "typewrite"):
            if not args or not isinstance(args[0], str):
                continue
            text = args[0]
            if len(text) > MAX_TEXT_LENGTH:
                raise ValueError("Agent S returned text over the 5000 character limit")
            actions.append({"action": "type", "text": text})
        elif name == "press":
            if len(args) != 1 or not isinstance(args[0], str) or not args[0].strip():
                continue
            key = args[0].strip()
            if len(key) > 64:
                raise ValueError("Agent S returned an oversized key name")
            actions.append({"action": "press", "key": key})
        elif name == "hotkey":
            if not args or not all(isinstance(key, str) for key in args):
                continue
            key = "+".join(item.strip() for item in args if item.strip())
            if not key or len(key) > 64:
                raise ValueError("Agent S returned an invalid key chord")
            actions.append({"action": "press", "key": key})
        elif name == "scroll":
            amount = args[0] if args else kwargs.get("clicks")
            if not isinstance(amount, (int, float)) or isinstance(amount, bool):
                continue
            # PyAutoGUI uses positive for up; HeyClicky's native actuator uses positive for down.
            lines = -int(amount)
            if lines == 0 or abs(lines) > 25:
                raise ValueError("Agent S returned a scroll outside the 25-line limit")
            raw_x = args[1] if len(args) >= 2 else kwargs.get("x")
            raw_y = args[2] if len(args) >= 3 else kwargs.get("y")
            action = {"action": "scroll", "lines": lines}
            if raw_x is not None or raw_y is not None:
                if raw_x is None or raw_y is None:
                    raise ValueError("Agent S scroll targets must include both x and y coordinates")
                x, y = _point(raw_x, raw_y, width, height)
                action.update({"x": x, "y": y})
            actions.append(action)
        elif name == "hscroll":
            raise ValueError("Agent S horizontal scrolling is not supported by the Windows desktop bridge")

    if len(actions) > MAX_ACTIONS_PER_STEP:
        raise ValueError("Agent S returned too many supported actions in one step")
    return actions


def correct_screen_center_target(
    task: str, actions: list[dict[str, Any]], width: int, height: int
) -> list[dict[str, Any]]:
    """Use exact display geometry when a task explicitly asks to move the pointer to screen center."""
    if (
        width <= 0
        or height <= 0
        or not SCREEN_CENTER_RE.search(task)
        or not POINTER_MOVE_RE.search(task)
        or NEGATED_POINTER_MOVE_RE.search(task)
    ):
        return actions

    return [
        {**action, "x": width // 2, "y": height // 2}
        if action.get("action") == "move"
        else action
        for action in actions
    ]


def ensure_explicit_center_move(
    task: str, actions: list[dict[str, Any]], width: int, height: int
) -> list[dict[str, Any]]:
    """Honor an explicit, non-destructive center-move request if grounding emitted no action."""
    if actions or width <= 0 or height <= 0:
        return actions
    if (
        SCREEN_CENTER_RE.search(task)
        and POINTER_MOVE_RE.search(task)
        and not NEGATED_POINTER_MOVE_RE.search(task)
    ):
        return [{"action": "move", "x": width // 2, "y": height // 2}]
    return actions


def _emit(payload: dict[str, Any]) -> None:
    sys.stdout.write(json.dumps(payload, separators=(",", ":"), ensure_ascii=False) + "\n")
    sys.stdout.flush()


def main() -> int:
    base_url = os.environ.get("HEYCLICKY_MODAL_BASE_URL", "").strip().rstrip("/")
    api_key = os.environ.get("HEYCLICKY_MODAL_API_KEY", "").strip()
    model = os.environ.get("HEYCLICKY_MODAL_MODEL", "Heyclicky").strip() or "Heyclicky"
    if not base_url or not api_key:
        _emit({"status": "error", "error": "The private Modal model is not configured."})
        return 2

    try:
        start = json.loads(sys.stdin.readline())
        task = str(start.get("task", "")).strip()
        width = int(start.get("width", 0))
        height = int(start.get("height", 0))
        max_steps = configured_max_steps(os.environ.get("HEYCLICKY_AGENT_S_MAX_STEPS"))
        if not task or len(task) > 8000:
            raise ValueError("Desktop task must contain 1 to 8000 characters")
        if width <= 0 or height <= 0:
            raise ValueError("No usable desktop screenshot was provided")

        from gui_agents.s3.agents.agent_s import AgentS3
        from gui_agents.s3.agents.grounding import OSWorldACI

        engine = {
            "engine_type": "openai",
            "model": model,
            "base_url": base_url,
            "api_key": api_key,
            "temperature": 0.0,
        }
        grounding_engine = {**engine, "grounding_width": width, "grounding_height": height}
        grounding = OSWorldACI(
            env=None,
            platform="windows",
            engine_params_for_generation=engine,
            engine_params_for_grounding=grounding_engine,
            width=width,
            height=height,
        )
        agent = AgentS3(
            engine,
            grounding,
            platform="windows",
            max_trajectory_length=4,
            enable_reflection=False,
        )

        current = start
        for step in range(1, max_steps + 1):
            width = int(current.get("width", 0))
            height = int(current.get("height", 0))
            if width <= 0 or height <= 0:
                raise ValueError("A refreshed desktop screenshot has invalid dimensions")
            grounding.width = width
            grounding.height = height
            grounding.engine_params_for_grounding["grounding_width"] = width
            grounding.engine_params_for_grounding["grounding_height"] = height
            image_bytes = base64.b64decode(current.get("screenshot", ""), validate=True)
            if not image_bytes:
                raise ValueError("A fresh desktop screenshot is required for each Agent S step")
            image, image_width, image_height = normalize_screenshot(image_bytes)
            if (image_width, image_height) != (width, height):
                raise ValueError("The desktop screenshot dimensions do not match the current screen bounds")
            with redirect_stdout(sys.stderr):
                _, predictions = agent.predict(
                    instruction=task,
                    observation={"screenshot": image},
                )
            if not predictions:
                raise ValueError("Agent S returned no next action")
            code = predictions[0].strip()
            status_token = code.upper().strip(" `.!\r\n")
            if status_token == "DONE":
                _emit({"status": "done", "step": step})
                return 0
            if status_token == "FAIL":
                _emit({"status": "failed", "step": step, "error": "Agent S could not complete the desktop task."})
                return 1
            if status_token in ("NEXT", "WAIT"):
                _emit({"status": "wait", "step": step})
            else:
                actions = parse_actions(code, width, height)
                actions = correct_screen_center_target(task, actions, width, height)
                actions = ensure_explicit_center_move(task, actions, width, height)
                if not actions:
                    _emit({"status": "error", "step": step, "error": "Agent S did not return a supported desktop action."})
                    return 1
                _emit({"status": "actions", "step": step, "actions": actions})

            next_line = sys.stdin.readline()
            if not next_line:
                return 0
            current = json.loads(next_line)
            if int(current.get("width", 0)) <= 0 or int(current.get("height", 0)) <= 0:
                raise ValueError("A refreshed desktop screenshot has invalid dimensions")

        _emit({
            "status": "limit",
            "step": max_steps,
            "error": f"The desktop task reached its configured {max_steps}-step limit.",
        })
        return 1
    except Exception as exc:
        _emit({"status": "error", "error": f"Agent S desktop planning failed: {type(exc).__name__}: {exc}"})
        return 1


if __name__ == "__main__":
    raise SystemExit(main())
