#!/bin/bash
set -eu
mkdir -p Reviews/frames
"${BLENDER:-blender}" -b SourceAssets/Melody/Melody.blend -t 1 --python-exit-code 1 -P Tools/Blender/render_melody.py -- --reel
for name in Turntable Idle FacialExpressions Reactions PickGlass Drink Pour; do
  "${FFMPEG:-ffmpeg}" -loglevel error -framerate 10 -i "Reviews/frames/$name%03d.png" -c:v libx264 -threads 1 -crf 17 -pix_fmt yuv420p -movflags +faststart -y "Reviews/$name.mp4"
done
