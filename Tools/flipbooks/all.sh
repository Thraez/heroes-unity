#!/bin/sh
# Makes every flipbook sheet again (about twelve minutes). Needs Python with numpy and Pillow.
cd "$(dirname "$0")" || exit 1
for s in fire_burst plume water_wave dust_puff leaf_swirl light_flash ice_shatter \
  water_burst lightning_strike slash_arc finisher shadow_burst root_burst portal_swirl frost_burst; do python $s.py || exit 1; done
python rising.py || exit 1
# The three fusion sheets start from a simulation (about seven minutes more), so they need Blender 5.3 and are not made here:
#   blender -b -P fuse_sim.py -- OUT && python fuse_pack.py OUT
