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


def _to_blender(mesh, cfg, pivot=(0.0, 0.0, 0.0)):
    xs = float(cfg.get("fbx", {}).get("x_sign", 1))
    px, py, pz = pivot
    verts = [((x - px) * xs, z - pz, y - py) for (x, y, z) in mesh.verts]   # relative to the object origin (= pivot)
    flip = xs > 0                       # swapping two axes mirrors the mesh: reverse winding to keep normals outward
    faces = [tuple(reversed(f)) if flip else tuple(f) for f in mesh.faces]
    return verts, faces


def fbx_cfg_mirrors_location(cfg):
    return bool(cfg.get("fbx", {}).get("mirror_node_locations", False))


def _make_object(name, mesh, cfg, meta, pivot=(0.0, 0.0, 0.0), coll=None):
    verts, faces = _to_blender(mesh, cfg, pivot)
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
    xs = float(cfg.get("fbx", {}).get("x_sign", 1))
    # axis_forward 'Z' makes the FBX exporter/Unity importer apply a 180 deg turn about Y to node transforms but compensate only the
    # mesh data, so object locations arrive mirrored in X/Z (found by the V2.3 Smoke_Parts test). Pre-mirror them here.
    lc = -1.0 if fbx_cfg_mirrors_location(cfg) else 1.0
    obj.location = (pivot[0] * xs * lc, pivot[2] * lc, pivot[1])
    if coll is None:
        coll = bpy.data.collections.new(name)
        bpy.context.scene.collection.children.link(coll)
        coll["if_spec"] = json.dumps(meta, sort_keys=True)      # lets a hand-edited .blend be re-exported with its metadata
        coll["if_pipeline"] = 1
    coll.objects.link(obj)
    obj["if_asset"] = meta.get("name", name)
    return obj


def _make_attachment(name, pos, cfg, coll):
    """Empty marking an attachment point in the .blend (informational: Unity builds the ATT_ objects from the sidecar)."""
    xs = float(cfg.get("fbx", {}).get("x_sign", 1))
    e = bpy.data.objects.new(name, None)
    e.empty_display_type = "PLAIN_AXES"
    e.empty_display_size = 0.08
    e.location = (pos[0] * xs, pos[2], pos[1])
    coll.objects.link(e)
    return e


def export_fbx(objs, filepath, cfg):
    fbx = cfg.get("fbx", {})
    if not isinstance(objs, (list, tuple)):
        objs = [objs]
    try:
        bpy.ops.object.select_all(action="DESELECT")
    except Exception:
        pass
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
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
    if spec.parts:
        coll = None
        objs = []
        for p in spec.parts:
            o = _make_object(p["name"], p["mesh"], cfg, meta, pivot=tuple(p["pivot"]), coll=coll)
            coll = o.users_collection[0]
            if coll.name != spec.name:
                coll.name = spec.name
            objs.append(o)
        for a in spec.attachments:
            _make_attachment(a["name"], a["pos"], cfg, coll)
    else:
        objs = [_make_object(spec.name, spec.mesh, cfg, meta)]
    Path(blend_path).parent.mkdir(parents=True, exist_ok=True)
    export_fbx(objs, fbx_path, cfg)
    save_blend(blend_path)
    return info()


def reexport(blend_path, name, fbx_path, cfg):
    """Opens an existing (possibly hand-edited) .blend and exports its asset collection again (all mesh objects of the collection)."""
    bpy.ops.wm.open_mainfile(filepath=str(blend_path))
    coll = bpy.data.collections.get(name)
    if coll is None:
        raise RuntimeError("collection '%s' not found in %s" % (name, blend_path))
    objs = [o for o in coll.objects if o.type == "MESH"]
    if not objs:
        raise RuntimeError("collection '%s' contains no mesh object" % name)
    if "if_spec" not in coll:
        raise RuntimeError("collection '%s' has no 'if_spec' custom property (was this .blend created by the pipeline?)" % name)
    meta = json.loads(coll["if_spec"])
    xs = float(cfg.get("fbx", {}).get("x_sign", 1))
    lo = [1e9, 1e9, 1e9]
    hi = [-1e9, -1e9, -1e9]
    tris = 0
    roles = []
    for obj in objs:
        me = obj.data
        for v in me.vertices:
            p = obj.matrix_world @ v.co
            u = (p.x * xs, p.z, p.y)
            for k in range(3):
                lo[k] = min(lo[k], u[k])
                hi[k] = max(hi[k], u[k])
        tris += sum(len(p.vertices) - 2 for p in me.polygons)
        for i in sorted({p.material_index for p in me.polygons}):
            if i < len(me.materials) and me.materials[i] is not None and me.materials[i].name not in roles:
                roles.append(me.materials[i].name)
    export_fbx(objs, fbx_path, cfg)
    d = info()
    d.update({"meta": meta, "bounds": (tuple(lo), tuple(hi)), "tris": tris, "roles": roles})
    return d
