#!/bin/sh
# Renders each mockup page to PNG with headless Chrome, plus a dazed variant. Usage: sh render.sh [a b c d]
cd "$(dirname "$0")"
CHROME="C:/Program Files/Google/Chrome/Application/chrome.exe"
DIR="$(pwd -W)"
mkdir -p png
for page in ${@:-a b c d}; do
  f=$(ls "$page"-*.html | head -1); base="${f%.html}"
  for v in "" dazed; do
    out="png/$base${v:+-$v}.png"; hash="${v:+#$v}"
    "$CHROME" --headless=new --disable-gpu --force-device-scale-factor=1 --hide-scrollbars --allow-file-access-from-files \
      --virtual-time-budget=3000 --window-size=1080,2400 --screenshot="$DIR/$out" "file:///$DIR/$f$hash" >/dev/null 2>&1
    echo "$out"
  done
done
# side-by-side sheet from the main frames
"$CHROME" --headless=new --disable-gpu --force-device-scale-factor=1 --hide-scrollbars --allow-file-access-from-files \
  --virtual-time-budget=3000 --window-size=2260,1330 --screenshot="$DIR/all.png" "file:///$DIR/all.html" >/dev/null 2>&1
echo all.png
