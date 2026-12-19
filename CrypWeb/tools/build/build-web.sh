#!/bin/sh
# Builds everything the web app needs and publishes it to ./dist (served by Cloudflare Workers static assets).
# Pass --skip-templates to reuse the templates copied before.
set -e
cd "$(dirname "$0")/../.."
if [ "$1" != "--skip-templates" ]; then
  tools/build/copy-templates.sh
fi
# component list, icons, presentations and the dark variant of the interface: generated, not in git
tools/build/generate.sh
# the documentation (wwwroot/docs) from the doc.xml files of the plugins and the template descriptions
python3 tools/gen/docs.py
# the file lists of the offline dialog (needs the templates, docs/, vfs/ and wpf-res/)
python3 tools/gen/offline.py
rm -rf dist
dotnet publish CrypWeb.App -c Release -nologo -v:q -o dist/_publish
mv dist/_publish/wwwroot/* dist/ 2>/dev/null || true
rm -rf dist/_publish
# Cloudflare compresses on the fly; the precompressed Blazor copies would only be extra files.
find dist \( -name '*.br' -o -name '*.gz' \) -not -path 'dist/vfs/*' -not -path 'dist/templates/*' -delete
echo "dist ready: $(find dist -type f | wc -l | tr -d ' ') files, $(du -sh dist | cut -f1)"
