"""Arithmetic check of Tavern's safe viewport and projected glass targets.
Does not evaluate Unity font metrics, rendering or input on device.
"""
from math import tan, radians, sin, cos

screens = [(1280,720), (1920,1080), (2340,1080), (2400,1080), (2560,1440), (2960,1440)]
count = 0

def check(width, height, left, right, bottom, top):
    safe_w, safe_h = width-left-right, height-top-bottom
    scale = min(safe_h/600, safe_w/960)
    w = safe_w/scale
    origin_y = top+(safe_h-600*scale)/2
    assert w >= 959.999 and w/4 >= 212              # menu
    assert w/2 >= 424 and 550+30+12 <= 600         # journal and sheets, incl. entrance
    assert 240 < w/2-168                           # bottom buttons vs central readout
    for focus in (0, .5, 1):
        for sway in (-.018,.018):
            angle = radians(2.4*focus)
            z = 2.52-.13*focus
            depth = z*cos(angle)+.402*sin(angle)
            focal = height/2/tan(radians(18))
            y = (height/2 + focal*(.402*cos(angle)-z*sin(angle))/depth-origin_y)/scale
            previous = 0
            for slot in (-1,0,1):
                x = (width/2 + focal*(.43*slot-sway)/depth-left)/scale
                x = min(w-57,max(57,x))
                assert previous <= x-57
                assert x+57 <= w and 114 <= y <= 490, (x,y,w)
                assert min(y,457)+57 < 520          # controls begin at y=520
                previous = x+57

for width,height in screens:
    for left,right,bottom,top in ((0,0,0,0),(80,0,32,0),(0,80,32,0),(80,80,32,24)):
        check(width,height,left,right,bottom,top)
        count += 1
print(f"{count} viewport cases passed")
