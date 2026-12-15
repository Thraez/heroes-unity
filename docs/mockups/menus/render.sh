#!/bin/sh
# Renders each menu mockup to png/ with headless Chrome, then the sheet all.png. Usage: sh render.sh [page.html ...]
# A page name with #hash renders that state, saved as name-hash.png.
cd "$(dirname "$0")"
CHROME="C:/Program Files/Google/Chrome/Application/chrome.exe"
DIR="$(pwd -W)"
mkdir -p png
PAGES=${@:-"1-boss-select.html 2-team-pick.html 3-results.html 3-results.html#loss 4-pause.html 5-settings.html 6-lab.html 6-lab.html#end 7-boss-info.html 8-tutorial.html 8-tutorial.html#hint"}
for p in $PAGES; do
  f="${p%%#*}"; h=""; case "$p" in *"#"*) h="${p#*#}";; esac
  out="png/${f%.html}${h:+-$h}.png"
  "$CHROME" --headless=new --disable-gpu --force-device-scale-factor=1 --hide-scrollbars --allow-file-access-from-files \
    --virtual-time-budget=3000 --window-size=1080,2400 --screenshot="$DIR/$out" "file:///$DIR/$f${h:+#$h}" >/dev/null 2>&1
  echo "$out"
done
"$CHROME" --headless=new --disable-gpu --force-device-scale-factor=1 --hide-scrollbars --allow-file-access-from-files \
  --virtual-time-budget=3000 --window-size=1908,3174 --screenshot="$DIR/all.png" "file:///$DIR/all.html" >/dev/null 2>&1
echo all.png
