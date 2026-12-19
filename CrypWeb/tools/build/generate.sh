#!/bin/sh
# Writes the files that are generated from the plugin sources (they are not in git, see .gitignore).
# Run it after a checkout and after changing plugins.exclude, plugins.isolate, presentations.include, app.css or docs.css.
set -e
cd "$(dirname "$0")/../.."
python3 tools/gen/plugins.py
python3 tools/gen/presentations.py
python3 tools/gen/dark.py
