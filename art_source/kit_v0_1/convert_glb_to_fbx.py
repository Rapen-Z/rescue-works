"""Run in Blender (not ordinary Python): blender -b -P convert_glb_to_fbx.py -- /path/to/RescueWorks_ArtKit
Converts separate models to FBX, preserving hierarchy; verify axes and PBR material appearance in Unity.
This optional Blender script has not been executed in the generating environment.
"""
import bpy, sys
from pathlib import Path
args=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
root=Path(args[0]).resolve() if args else Path(__file__).resolve().parents[1]
out=root/'fbx';out.mkdir(exist_ok=True)
for f in sorted((root/'models').glob('*.glb')):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(f))
    bpy.ops.export_scene.fbx(filepath=str(out/(f.stem+'.fbx')),use_selection=False,object_types={'EMPTY','MESH'},axis_forward='-Z',axis_up='Y',add_leaf_bones=False,bake_anim=False,apply_unit_scale=True,mesh_smooth_type='FACE')
    print('Exported', f.name)
