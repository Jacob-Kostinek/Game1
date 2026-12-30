"""
Dimension enemy kit (Phase 11): 7 dimensions x 6 archetypes = 42 creature assets named Chr_<Key>_<Species>
(Key = Wasteland, Sands, Frozen, Inferno, Cyber, Void, Celestial; Species = Swarmer, Skitter, Spitter, Brute, Elder, Colossus).
Each uses the SAME rig part names as the Grasslands creatures (Body, Head, Tail, LegFR/FL/BR/BL) so the existing procedural animator and
CharacterRigBuilder layout apply unchanged. What differs per dimension is the silhouette (extra shapes on Body/Head) and the material palette
(roles IF_Chr_<Key>Hide/Dark/Bone/Eye/Moss/Glow, colours in Editor/AssetPipeline/DimensionCharacterMaterials.cs). Original designs by Infinity Forge Games.
"""
import if_geo as geo
from if_geo import MeshData, bevel_box, box, prism, spike, scaled
from if_pipeline import AssetSpec
import kit_chr as kc

KEYS = ["Wasteland", "Sands", "Frozen", "Inferno", "Cyber", "Void", "Celestial"]
SPECIES = ["Swarmer", "Skitter", "Spitter", "Brute", "Elder", "Colossus"]
SCALE = {"Swarmer": (1.0, 1.0), "Skitter": (0.62, 0.9), "Spitter": (0.95, 0.95), "Brute": (1.35, 1.12), "Elder": (1.25, 1.0), "Colossus": (2.2, 1.1)}
SPECIES_EXTRAS = {"Brute": kc._brute_extras, "Spitter": kc._spitter_extras, "Elder": kc._elder_extras, "Colossus": kc._colossus_extras}
BUDGET = (400, 3200)
SUFFIX = {"IF_Chr_SwarmerHide": "Hide", "IF_Chr_SwarmerDark": "Dark", "IF_Chr_SwarmerBone": "Bone", "IF_Chr_SwarmerEye": "Eye",
          "IF_Chr_SwarmerMoss": "Moss", "IF_Chr_SwarmerGlow": "Glow"}


def _extras(key):
    """Dimension signature shapes in Swarmer space (before the species scale). Returns {part: MeshData}."""
    body, head = MeshData(), MeshData()
    if key == "Wasteland":      # patched scrap plates, an exhaust pipe and a riveted head plate
        bevel_box(body, -0.30, 1.22, -0.40, 0.30, 1.36, 0.25, 0.04, geo.S_BONE)
        prism(body, 0.18, -0.30, 1.30, 0.07, 0.42, 6, geo.S_DARK)
        box(body, -0.28, 0.92, -0.10, -0.24, 1.10, 0.12, geo.S_MOSS)
        bevel_box(head, -0.20, 1.02, 0.55, 0.20, 1.14, 0.95, 0.03, geo.S_BONE)
    elif key == "Sands":        # dorsal sail of fins and a swept head crest
        for i, z in enumerate((0.30, 0.12, -0.06, -0.24)):
            spike(body, (0.0, 1.28, z), (0.0, 1.78 - 0.08 * i, z - 0.14), 0.22, geo.S_BONE, 0.06)
        spike(head, (0.0, 1.16, 0.55), (0.0, 1.50, 0.18), 0.20, geo.S_MOSS, 0.06)
    elif key == "Frozen":       # ice crystals on shoulders and a frosted back slab
        for sx in (1, -1):
            spike(body, (sx * 0.30, 1.28, 0.10), (sx * 0.38, 1.82, 0.04), 0.18, geo.S_GLOW, 0.18)
            spike(body, (sx * 0.22, 1.28, -0.14), (sx * 0.26, 1.64, -0.20), 0.14, geo.S_GLOW, 0.14)
        bevel_box(body, -0.24, 1.24, -0.42, 0.24, 1.34, 0.18, 0.04, geo.S_BONE)
    elif key == "Inferno":      # curved horns and glowing ember vents
        for sx in (1, -1):
            spike(head, (sx * 0.18, 1.14, 0.58), (sx * 0.50, 1.72, 0.40), 0.14, geo.S_DARK, 0.14)
            spike(head, (sx * 0.30, 1.40, 0.50), (sx * 0.46, 1.80, 0.58), 0.08, geo.S_DARK, 0.08)
        for z in (0.20, -0.05, -0.30):
            box(body, -0.14, 1.28, z, 0.14, 1.36, z + 0.12, geo.S_GLOW)
    elif key == "Cyber":        # antenna, chest panel and visor strip
        spike(body, (0.0, 1.28, -0.10), (0.0, 1.98, -0.10), 0.07, geo.S_GLOW, 0.07)
        bevel_box(body, -0.20, 0.92, 0.40, 0.20, 1.12, 0.52, 0.03, geo.S_DARK)
        box(body, -0.12, 0.98, 0.52, 0.12, 1.04, 0.56, geo.S_GLOW)
        box(head, -0.22, 1.06, 0.62, 0.22, 1.12, 0.74, geo.S_GLOW)
    elif key == "Void":         # detached orbiting shards, an extra eye and a dark mantle
        for sx, z in ((1, 0.15), (-1, -0.10)):
            spike(body, (sx * 0.52, 1.50, z), (sx * 0.62, 1.96, z + 0.1), 0.14, geo.S_GLOW, 0.14)
        bevel_box(body, -0.26, 1.22, -0.44, 0.26, 1.46, 0.20, 0.06, geo.S_DARK)
        box(head, -0.05, 1.20, 0.74, 0.05, 1.30, 0.82, geo.S_EYE)
    elif key == "Celestial":    # halo ring and gilded plates
        prism(head, 0.0, 0.40, 1.52, 0.30, 0.04, 10, geo.S_GLOW)
        for sx in (1, -1):
            bevel_box(body, sx * 0.34 - 0.03, 1.00, -0.30, sx * 0.34 + 0.03, 1.46, 0.18, 0.02, geo.S_BONE)
        bevel_box(body, -0.16, 1.26, -0.30, 0.16, 1.34, 0.14, 0.03, geo.S_GLOW)
    return {"Body": body, "Head": head}


def _boss_extras(key, tier):
    """Boss add-ons (Swarmer space): tier 0 = armoured champion, 1 = crowned lord, 2 = dimension ruler (halo of floating shards)."""
    body, head = MeshData(), MeshData()
    for sx in (1, -1):
        bevel_box(body, sx * 0.34 - 0.13, 1.18, -0.36, sx * 0.34 + 0.13, 1.40, 0.32, 0.05, geo.S_DARK)
        spike(body, (sx * 0.36, 1.38, 0.0), (sx * 0.42, 1.80 + 0.10 * tier, -0.06), 0.18, geo.S_BONE, 0.16)
    box(body, -0.12, 0.88, 0.46, 0.12, 1.12, 0.54, geo.S_GLOW)                                  # glowing core
    if tier >= 1:
        for i in range(5):
            x = -0.20 + 0.10 * i
            spike(head, (x, 1.18, 0.50), (x * 1.3, 1.62 + 0.06 * (2 - abs(i - 2)), 0.40), 0.10, geo.S_GLOW, 0.08)
        bevel_box(body, -0.22, 1.24, -0.46, 0.22, 1.50, 0.02, 0.06, geo.S_DARK)
    if tier >= 2:
        prism(head, 0.0, 0.40, 1.78, 0.46, 0.05, 12, geo.S_GLOW)
        for a in range(4):
            x = (0.62, -0.62, 0.0, 0.0)[a]; z = (0.0, 0.0, 0.62, -0.62)[a]
            spike(body, (x, 1.30, z), (x * 1.1, 1.94, z * 1.1), 0.16, geo.S_GLOW, 0.16)
    return {"Body": body, "Head": head}


def _build(key, species, tier=None):
    k, kx = SCALE[species]
    base = kc.build_swarmer()
    ex = {"Body": MeshData(), "Head": MeshData()}
    if species in SPECIES_EXTRAS:
        for n, m in SPECIES_EXTRAS[species]().items():
            ex[n].append(m)
    for n, m in _extras(key).items():
        ex[n].append(m)
    if tier is not None:
        for n, m in _boss_extras(key, tier).items():
            ex[n].append(m)
    parts = []
    for p in base.parts:
        mesh = p["mesh"]
        if p["name"] in ex:
            merged = MeshData(mesh.roles)
            merged.append(mesh)
            merged.append(ex[p["name"]])
            mesh = merged
        mesh = scaled(mesh, k * kx, k, k)
        mesh.roles = [("IF_Chr_" + key + SUFFIX[r]) if r in SUFFIX else r for r in mesh.roles]
        piv = p["pivot"]
        parts.append(kc._part(p["name"], mesh, (piv[0] * k * kx, piv[1] * k, piv[2] * k)))
    atts = [{"name": a["name"], "pos": (a["pos"][0] * k * kx, a["pos"][1] * k, a["pos"][2] * k)} for a in base.attachments]
    name = "Chr_%s_%s" % (key, species) if tier is None else "Chr_Boss%s%d_%s" % (key, tier + 1, species)
    return AssetSpec(name, kc.CATEGORY, None, [], params={"dimension": key, "archetype": species.lower()}, budget=BUDGET,
                     blocks_movement=False, parts=parts, attachments=atts,
                     tags=["character", "enemy", "procedural-animation", "faceted-natural", "dimension-enemy", key.lower(), species.lower()],
                     notes="Visual only. Dimension variant of the %s archetype; gameplay stays on the Enemy prefab." % species)


def _make(key, species):
    return lambda: _build(key, species)


# boss models: one per boss, the species of the boss's gameplay model (must match WorldExpansion dimension tables: name Chr_Boss<Key><1..3>_<Species>)
BOSS_MODELS = {
    "Wasteland": ["Brute", "Colossus", "Colossus"], "Sands": ["Skitter", "Colossus", "Colossus"], "Frozen": ["Spitter", "Colossus", "Elder"],
    "Inferno": ["Brute", "Elder", "Colossus"], "Cyber": ["Spitter", "Swarmer", "Colossus"], "Void": ["Skitter", "Colossus", "Elder"],
    "Celestial": ["Elder", "Colossus", "Colossus"],
}


def _make_boss(key, tier, species):
    return lambda: _build(key, species, tier)


BUILDERS = {"Chr_%s_%s" % (k, s): _make(k, s) for k in KEYS for s in SPECIES}
for _k, _models in BOSS_MODELS.items():
    for _t, _s in enumerate(_models):
        BUILDERS["Chr_Boss%s%d_%s" % (_k, _t + 1, _s)] = _make_boss(_k, _t, _s)
