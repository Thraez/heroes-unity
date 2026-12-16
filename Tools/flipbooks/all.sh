#!/bin/sh
# Makes every flipbook sheet again (about four minutes). Needs Python with numpy and Pillow.
cd "$(dirname "$0")" || exit 1
for s in fire_burst plume water_splash water_wave dust_puff leaf_swirl light_flash ice_shatter; do python $s.py || exit 1; done
