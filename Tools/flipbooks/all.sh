#!/bin/sh
# Makes every flipbook sheet again (about twelve minutes). Needs Python with numpy and Pillow.
cd "$(dirname "$0")" || exit 1
for s in fire_burst plume water_wave dust_puff leaf_swirl light_flash ice_shatter \
  water_burst lightning_strike slash_arc finisher shadow_burst root_burst portal_swirl frost_burst; do python $s.py || exit 1; done
for s in heal-bloom ember-swirl; do python rising.py $s || exit 1; done
