"""
Blender adapter (the ONLY module that imports bpy). Kept deliberately small and conservative so it keeps working across
Blender versions: meshes are created with Mesh.from_pydata, materials by name, export through bpy.ops.export_scene.fbx
with arguments filtered against what the installed exporter actually accepts (dropped ones are logged).
Mapping Unity -> Blender: (x, y, z) -> (x*x_sign, z, y); the FBX exporter settings in pipeline_config.json convert back.
"""
import json
import os
import sys
from pathlib import Path

import bpy

import if_geo as geo


def info():
    return {"blenderVersion": bpy.app.version_string, "python": sys.version.split()[0]}


def environment_checks(paths):
    checks = []

    def add(name, ok, detail=""):
        checks.append({"name": name, "ok": bool(ok), "detail": detail})

    add("blender version", True, bpy.app.version_string)
    add("python version", True, sys.version.split()[0])
    fbx_ok = hasattr(bpy.ops.export_scene, "fbx")
    if not fbx_ok:
        try:
            import addon_utils
            addon_utils.enable("io_scene_fbx", default_set=False, persistent=False)
            fbx_ok = hasattr(bpy.ops.export_scene, "fbx")
        except Exception as e:
            add("fbx addon enable", False, str(e))
    add("FBX exporter operator", fbx_ok, "bpy.ops.export_scene.fbx")
    add("save_as_mainfile operator", hasattr(bpy.ops.wm, "save_as_mainfile"))
    add("mesh.from_pydata", hasattr(bpy.types.Mesh, "from_pydata"))
    try:
        paths.logs.mkdir(parents=True, exist_ok=True)
        t = paths.logs / ".write_test"
        t.write_text("x")
        t.unlink()
        add("log folder writable", True, str(paths.logs))
    except Exception as e:
        add("log folder writable", False, str(e))
    return checks


def reset_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    try:
        bpy.context.preferences.filepaths.save_version = 0      # no .blend1 backups
    except Exception:
        pass
    try:
        us = bpy.context.scene.unit_settings
        us.system = "METRIC"
        us.scale_length = 1.0
    except Exception:
        pass


def _material(name):
    mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    rgb = geo.ROLE_COLORS.get(name, (0.6, 0.6, 0.6))
    mat.diffuse_color = (rgb[0], rgb[1], rgb[2], 1.0)
    try:
        mat.use_nodes = True          # deprecated/always-on in newer Blender; harmless
    except Exception:
        pass
    nt = getattr(mat, "node_tree", None)
    if nt is not None:
        bsdf = nt.nodes.get("Principled BSDF")
        if bsdf is not None:
            for key, val in (("Base Color", (rgb[0], rgb[1], rgb[2], 1.0)), ("Roughness", 1.0), ("Metallic", 0.0)):
                try:
                    bsdf.inputs[key].default_value = val
                except Exception:
                    pass
    return mat


def _to_blender(mesh, cfg):
    xs = float(cfg.get("fbx", {}).get("x_sign", 1))
    verts = [(x * xs, z, y) for (x, y, z) in mesh.verts]
    flip = xs > 0                       # swapping two axes mirrors the mesh: reverse winding to keep normals outward
    faces = [tuple(reversed(f)) if flip else tuple(f) for f in mesh.faces]
    return verts, faces


def _make_object(name, mesh, cfg, meta):
    verts, faces = _to_blender(mesh, cfg)
    me = bpy.data.meshes.new(name)
    me.from_pydata(verts, [], faces)
    me.update()
    for role in mesh.roles:
        me.materials.append(_material(role))
    me.polygons.foreach_set("material_index", list(mesh.mat))
    if hasattr(me, "shade_flat"):
        me.shade_flat()
    else:
        for p in me.polygons:
            p.use_smooth = False
    me.update()
    obj = bpy.data.objects.new(name, me)
    coll = bpy.data.collections.new(name)
    bpy.context.scene.collection.children.link(coll)
    coll.objects.link(obj)
    coll["if_spec"] = json.dumps(meta, sort_keys=True)      # lets a hand-edited .blend be re-exported with its metadata
    coll["if_pipeline"] = 1
    obj["if_asset"] = name
    return obj


def export_fbx(obj, filepath, cfg):
    fbx = cfg.get("fbx", {})
    try:
        bpy.ops.object.select_all(action="DESELECT")
    except Exception:
        pass
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    wanted = dict(
        filepath=str(filepath), use_selection=True, object_types={"MESH"},
        global_scale=float(fbx.get("global_scale", 1.0)), apply_unit_scale=True,
        apply_scale_options=fbx.get("apply_scale_options", "FBX_SCALE_UNITS"),
        bake_space_transform=True, axis_forward=fbx.get("axis_forward", "-Z"), axis_up=fbx.get("axis_up", "Y"),
        mesh_smooth_type="FACE", use_mesh_modifiers=False, add_leaf_bones=False, bake_anim=False,
        path_mode="STRIP", embed_textures=False, use_custom_props=False, use_tspace=False,
    )
    valid = {p.identifier for p in bpy.ops.export_scene.fbx.get_rna_type().properties}
    dropped = sorted(k for k in wanted if k not in valid)
    kwargs = {k: v for k, v in wanted.items() if k in valid}
    if dropped:
        print("[if_bpy] FBX exporter does not know these options in this Blender version, skipped: %s" % ", ".join(dropped))
    result = bpy.ops.export_scene.fbx(**kwargs)
    if "FINISHED" not in result:
        raise RuntimeError("FBX export returned %s" % (result,))


def save_blend(path):
    result = bpy.ops.wm.save_as_mainfile(filepath=str(path), check_existing=False, compress=False)
    if "FINISHED" not in result:
        raise RuntimeError("saving .blend returned %s" % (result,))


def build_and_save(spec, meta, blend_path, fbx_path, cfg):
    reset_scene()
    obj = _make_object(spec.name, spec.mesh, cfg, meta)
    Path(blend_path).parent.mkdir(parents=True, exist_ok=True)
    export_fbx(obj, fbx_path, cfg)
    save_blend(blend_path)
    return info()


def reexport(blend_path, name, fbx_path, cfg):
    """Opens an existing (possibly hand-edited) .blend and exports its asset collection again."""
    bpy.ops.wm.open_mainfile(filepath=str(blend_path))
    coll = bpy.data.collections.get(name)
    if coll is None:
        raise RuntimeError("collection '%s' not found in %s" % (name, blend_path))
    objs = [o for o in coll.objects if o.type == "MESH"]
    if not objs:
        raise RuntimeError("collection '%s' contains no mesh object" % name)
    obj = objs[0]
    meta = json.loads(coll["if_spec"]) if "if_spec" in coll else None
    if meta is None:
        raise RuntimeError("collection '%s' has no 'if_spec' custom property (was this .blend created by the pipeline?)" % name)
    me = obj.data
    xs = float(cfg.get("fbx", {}).get("x_sign", 1))
    pts = [obj.matrix_world @ v.co for v in me.vertices]
    unity = [(p.x * xs, p.z, p.y) for p in pts]
    lo = tuple(min(p[k] for p in unity) for k in range(3))
    hi = tuple(max(p[k] for p in unity) for k in range(3))
    tris = sum(len(p.vertices) - 2 for p in me.polygons)
    used = sorted({p.material_index for p in me.polygons})
    roles = [me.materials[i].name for i in used if i < len(me.materials) and me.materials[i] is not None]
    export_fbx(obj, fbx_path, cfg)
    d = info()
    d.update({"meta": meta, "bounds": (lo, hi), "tris": tris, "roles": roles})
    return d
