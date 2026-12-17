"""Measure the Tavern rim against a head-local lip marker, in metres."""
from math import cos, sin, radians
from mathutils import Vector


def check_sip(scene, rig, action):
    first, last = action.frame_range
    bones = rig.pose.bones
    errors = []
    for frame in range(int(first), int(last)+1):
        phase = (frame-first)/(last-first)
        if not .54 <= phase <= .74:
            continue
        scene.frame_set(frame)
        head = bones['Head']
        world = rig.matrix_world
        rest = world.inverted() @ Vector((0,.109,1.467))
        mouth = world @ head.matrix @ head.bone.matrix_local.inverted() @ rest
        centre = (bones['RightHandIndex1'].head + bones['RightHandPinky1'].head +
                  2*bones['RightHandThumb3'].head)/4
        u = min(1, (phase-.48)/.16)
        tilt = radians(65*u*u*(3-2*u))
        rim = world @ centre + Vector((0,-.047*sin(tilt)-.043*cos(tilt),
                              .047*cos(tilt)-.043*sin(tilt)))
        errors.append((mouth-rim).length)
    print(f'{action.name} rim to mouth marker: {len(errors)} frames, max {max(errors)*1000:.2f} mm')
    assert max(errors) < .010, (action.name, max(errors))
