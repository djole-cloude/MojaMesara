#!/usr/bin/env python3
"""Shared project.yaml reader used by project-config.sh (and as a fallback by project-config.ps1).

Usage:
  project_config.py dump  <project.yaml>                      raw YAML as JSON
  project_config.py dump-ascii <project.yaml>                 same, ASCII-escaped (used by project-config.ps1)
  project_config.py get   <project.yaml> <key> [default]      resolved value (scalar as text, else JSON)
  project_config.py rows  <project.yaml> <key> <field>...     one TAB-separated line per list item;
                                                              list-valued fields are joined with '|'
  project_config.py json-get <key> [default]                  read JSON on stdin, print a field
Keys are dotted paths from the YAML root; numeric segments index lists (pr_gate.steps.0.run).
{{a.b}} placeholders in string values resolve recursively; undefined keys and cycles exit 3.
Requires PyYAML for the YAML commands; json-get needs only the standard library.
"""
import datetime
import json
import re
import sys

PLACEHOLDER = re.compile(r"(?<!\$)\{\{\s*([A-Za-z_][A-Za-z0-9_]*(?:\.[A-Za-z0-9_]+)*)\s*\}\}")
MISSING = object()


class ConfigError(Exception):
    pass


def load(path):
    try:
        import yaml  # noqa: WPS433
    except ImportError:
        raise ConfigError("PyYAML is not installed (pip install pyyaml)")
    with open(path, encoding="utf-8") as handle:
        data = yaml.safe_load(handle)
    return normalise(data if data is not None else {})


def normalise(node):
    if isinstance(node, (datetime.date, datetime.datetime)):
        return node.isoformat()
    if isinstance(node, dict):
        return {str(k): normalise(v) for k, v in node.items()}
    if isinstance(node, list):
        return [normalise(v) for v in node]
    return node


def raw(cfg, key):
    node = cfg
    for seg in key.split("."):
        if isinstance(node, dict) and seg in node:
            node = node[seg]
        elif isinstance(node, list) and seg.isdigit() and int(seg) < len(node):
            node = node[int(seg)]
        else:
            return MISSING
    return node


def resolve_text(cfg, text, stack=()):
    def repl(match):
        key = match.group(1)
        if key in stack:
            raise ConfigError("placeholder cycle: " + " -> ".join(stack + (key,)))
        value = raw(cfg, key)
        if value is MISSING:
            raise ConfigError("placeholder {{%s}} is not defined in project.yaml" % key)
        if value is None:
            return ""
        if isinstance(value, (dict, list)):
            raise ConfigError("placeholder {{%s}} points to a list or map" % key)
        if isinstance(value, bool):
            return "true" if value else "false"
        return resolve_text(cfg, str(value), stack + (key,))

    return PLACEHOLDER.sub(repl, text)


def resolve(cfg, node):
    if isinstance(node, str):
        return resolve_text(cfg, node)
    if isinstance(node, dict):
        return {k: resolve(cfg, v) for k, v in node.items()}
    if isinstance(node, list):
        return [resolve(cfg, v) for v in node]
    return node


def render(value):
    if value is None:
        return ""
    if isinstance(value, bool):
        return "true" if value else "false"
    if isinstance(value, (dict, list)):
        return json.dumps(value, ensure_ascii=False)
    return str(value)


def field_text(value):
    if isinstance(value, list):
        return "|".join(render(v) for v in value)
    return render(value).replace("\t", " ").replace("\n", " ")


def main(argv):
    try:
        sys.stdout.reconfigure(newline="\n", encoding="utf-8")
    except (AttributeError, ValueError):
        pass
    if len(argv) < 2:
        print(__doc__, file=sys.stderr)
        return 64
    cmd = argv[1]
    try:
        if cmd == "dump":
            sys.stdout.write(json.dumps(load(argv[2]), ensure_ascii=False))
        elif cmd == "dump-ascii":
            sys.stdout.write(json.dumps(load(argv[2]), ensure_ascii=True))
        elif cmd == "get":
            cfg = load(argv[2])
            value = raw(cfg, argv[3])
            if value is MISSING:
                if len(argv) > 4:
                    sys.stdout.write(argv[4])
                    return 0
                return 1
            sys.stdout.write(render(resolve(cfg, value)))
        elif cmd == "rows":
            cfg = load(argv[2])
            value = raw(cfg, argv[3])
            if value is MISSING or value is None:
                return 0
            for item in resolve(cfg, value):
                if isinstance(item, dict):
                    sys.stdout.write("\t".join(field_text(item.get(f)) for f in argv[4:]) + "\n")
                else:
                    sys.stdout.write(field_text(item) + "\n")
        elif cmd == "json-get":
            text = sys.stdin.read()
            data = json.loads(text) if text.strip() else {}
            value = raw(data, argv[2])
            if value is MISSING:
                sys.stdout.write(argv[3] if len(argv) > 3 else "")
            else:
                sys.stdout.write(render(value))
        else:
            print("unknown command: " + cmd, file=sys.stderr)
            return 64
    except ConfigError as err:
        print("project.yaml: %s" % err, file=sys.stderr)
        return 3
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv))
