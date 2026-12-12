# 블렌더·FBX·OBJ 머리카락 모형을 hair_vroid.py 가 읽는 GLB 로 바꾼다 (블렌더 4 안에서 실행).
#   blender -b --python ETC/Tools/hair_glb.py -- <입력 .blend|.fbx|.obj> <출력 .glb> [잘게 나누기 단계]
# 잘게 나누기 단계(기본 0)를 주면 모든 메시에 Catmull-Clark 나누기를 그 단계만큼 걸어 각진 저해상도 머리를 둥글린다.
import bpy, sys

a = sys.argv[sys.argv.index("--") + 1:]
src, dst = a[0], a[1]
levels = int(a[2]) if len(a) > 2 else 0
if src.lower().endswith(".blend"):
    bpy.ops.wm.open_mainfile(filepath=src)
else:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    if src.lower().endswith(".fbx"): bpy.ops.import_scene.fbx(filepath=src)
    elif src.lower().endswith(".obj"): bpy.ops.wm.obj_import(filepath=src)
for o in bpy.data.objects:  # 숨긴 물체도 내보낸다
    o.hide_set(False); o.hide_viewport = False; o.hide_render = False
    if levels and o.type == "MESH":
        m = o.modifiers.new("나누기", "SUBSURF"); m.levels = levels; m.render_levels = levels
bpy.ops.export_scene.gltf(filepath=dst, export_format="GLB", export_apply=True, use_visible=False,
                          export_animations=False, export_skins=False, export_morph=False)
