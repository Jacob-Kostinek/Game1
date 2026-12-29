#if UNITY_EDITOR || DEBUG
using System.Collections.Generic;
using InfinityForge.Characters;
using InfinityForge.Combat;
using InfinityForge.Inventory;
using InfinityForge.Weapons;
using UnityEngine;
using UnityEngine.InputSystem;

namespace InfinityForge.DevTools
{
    /// <summary>
    /// DEVELOPER TOOL (Editor and development builds only). Ctrl+F2 opens the V4/V5 character, enemy and weapon visuals inspector inside the real
    /// Arena: show any weapon type in any of the 7 rarities in the player's hands (without changing the equipped weapon or any stat), play recoil,
    /// cycle every rarity automatically, spawn the enemy archetypes in a row (visual-only dummies that walk back and forth, attack, flinch and die),
    /// trigger the player's down / get-up pose through a real death, and switch lighting presets to judge the models in day, dusk and night.
    /// Nothing here is saved; closing the panel restores the lighting. Enemy archetype dummies need the Editor (they load prefabs from the project).
    /// </summary>
    public sealed class DevVisualsShowcase : MonoBehaviour
    {
        private bool open;
        private Rect window = new Rect(360f, 20f, 360f, 560f);
        private Vector2 scroll;
        private string status = string.Empty;

        private PlayerWeaponVisuals visuals;
        private PlayerEquipment equipment;
        private WeaponCatalog weapons;
        private bool cycling;
        private float cycleTimer;
        private int cycleIndex;
        private WeaponDefinition shownDef;

        private sealed class Dummy
        {
            public GameObject go;
            public ProceduralCharacterAnimator anim;
            public float centerZ, dir = 1f, speed;
            public float x;
        }
        private readonly List<Dummy> dummies = new List<Dummy>();

        private Light sun;
        private Color sunColor; private float sunIntensity; private Quaternion sunRotation; private bool sunSaved;
        private int lightIndex;
        private static readonly string[] LightNames = { "Scene default", "Midday", "Dusk", "Night (dim)" };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if (FindAnyObjectByType<DevVisualsShowcase>() != null) return;
            DontDestroyOnLoad(new GameObject("DevVisualsShowcase", typeof(DevVisualsShowcase)));
        }

        private void Update()
        {
            Keyboard k = Keyboard.current;
            if (k != null && k.f2Key.wasPressedThisFrame && (k.leftCtrlKey.isPressed || k.rightCtrlKey.isPressed)) { open = !open; if (!open) RestoreLight(); }

            if (cycling && visuals != null && shownDef != null)
            {
                cycleTimer -= Time.unscaledDeltaTime;
                if (cycleTimer <= 0f)
                {
                    cycleTimer = 1.6f;
                    cycleIndex = (cycleIndex + 1) % 7;
                    visuals.DevShow(shownDef, (Rarity)cycleIndex);
                    status = "Cycling: " + (Rarity)cycleIndex;
                }
            }
            for (int i = dummies.Count - 1; i >= 0; i--)
            {
                Dummy d = dummies[i];
                if (d.go == null) { dummies.RemoveAt(i); continue; }
                Transform t = d.go.transform;
                Vector3 p = t.position;
                p.z += d.dir * d.speed * Time.deltaTime;
                if (p.z > d.centerZ + 3.5f) d.dir = -1f; else if (p.z < d.centerZ - 3.5f) d.dir = 1f;
                t.position = p;
                t.rotation = Quaternion.LookRotation(new Vector3(0f, 0f, d.dir), Vector3.up);
            }
        }

        private void OnDisable() { RestoreLight(); }

        private void OnGUI()
        {
            if (!open) return;
            window = GUILayout.Window(0x5635, window, Draw, "V4/V5 visuals (Ctrl+F2)");
        }

        private void Find()
        {
            if (visuals == null) visuals = FindAnyObjectByType<PlayerWeaponVisuals>();
            if (equipment == null) equipment = FindAnyObjectByType<PlayerEquipment>();
            if (weapons == null && equipment != null) weapons = equipment.Catalog;
        }

        private void Draw(int id)
        {
            Find();
            scroll = GUILayout.BeginScrollView(scroll);
            GUILayout.Label("Visual-only: nothing here changes the equipped weapon, stats, loot, saves or AI.");
            if (visuals == null) { GUILayout.Label("No PlayerWeaponVisuals on the Player. Run Tools > Infinity Forge > Assets > Characters > Adopt both."); }
            else
            {
                GUILayout.Label("Weapon in hands (type)");
                if (weapons != null)
                    foreach (WeaponDefinition def in weapons.definitions)
                        if (def != null && GUILayout.Button(def.displayName)) { shownDef = def; cycling = false; visuals.DevShow(def, Rarity.Common); status = "Showing " + def.displayName + " (Common)"; }
                GUILayout.Label("Rarity of the shown weapon");
                GUILayout.BeginHorizontal();
                for (int r = 0; r < 7; r++)
                    if (GUILayout.Button(((Rarity)r).ToString().Substring(0, 3)) && shownDef != null) { cycling = false; cycleIndex = r; visuals.DevShow(shownDef, (Rarity)r); status = shownDef.displayName + " " + (Rarity)r; }
                GUILayout.EndHorizontal();
                if (GUILayout.Button(cycling ? "Stop cycling rarities" : "Cycle all 7 rarities")) { cycling = !cycling && shownDef != null; cycleTimer = 0f; }
                if (GUILayout.Button("Recoil kick (no shot)")) visuals.DevKick();
                if (GUILayout.Button("Show the equipped weapon again")) { visuals.Refresh(); shownDef = equipment != null && equipment.HasWeapon ? equipment.Definition : null; status = "Showing the equipped weapon"; }
                if (GUILayout.Button("Clear preview cache + rarity materials (after editing profiles)")) { var s = WeaponPreviewService.Get(visuals.Catalog, weapons); s.ClearCache(); visuals.Refresh(); status = "Caches cleared"; }
            }

            GUILayout.Space(6f);
            GUILayout.Label("Player pose");
            if (GUILayout.Button("Kill player (plays the down pose; respawns normally)"))
            {
                Damageable d = equipment != null ? equipment.GetComponent<Damageable>() : null;
                if (d != null) d.TakeDamage(d.Health.Max * 10d);
            }

            GUILayout.Space(6f);
            GUILayout.Label("Enemy archetypes (dummies, Editor only)");
#if UNITY_EDITOR
            if (GUILayout.Button("Spawn archetype row in front of the player")) SpawnRow();
            if (GUILayout.Button("All: attack")) foreach (Dummy d in dummies) if (d.anim != null) d.anim.TriggerAttack();
            if (GUILayout.Button("All: hit reaction")) foreach (Dummy d in dummies) if (d.anim != null) d.anim.TriggerHit();
            if (GUILayout.Button("All: death animation (removes them)")) KillDummies();
            if (GUILayout.Button("Clear dummies")) ClearDummies();
#else
            GUILayout.Label("(Editor only)");
#endif
            GUILayout.Label("Dummies: " + dummies.Count + "   death copies alive: " + CorpseEffects.ActiveCount);

            GUILayout.Space(6f);
            GUILayout.Label("Lighting: " + LightNames[lightIndex]);
            if (GUILayout.Button("Next lighting preset")) NextLight();
            GUILayout.Label("Previews rendered (thumbnails + large): " + WeaponPreviewService.RenderCount + "   cached thumbnails: " + WeaponPreviewService.CachedCount);
            if (status.Length > 0) GUILayout.Label(status);
            GUILayout.EndScrollView();
            GUI.DragWindow(new Rect(0, 0, 10000, 20));
        }

#if UNITY_EDITOR
        private static readonly string[] ArchetypeNames = { "Chr_Skitter", "Chr_Swarmer", "Chr_Spitter", "Chr_Brute", "Chr_Elder", "Chr_Colossus" };

        private void SpawnRow()
        {
            ClearDummies();
            if (equipment == null) return;
            Transform player = equipment.transform;
            Vector3 origin = player.position + player.forward * 0f + Vector3.right * 6f;
            float x = origin.x;
            for (int i = 0; i < ArchetypeNames.Length; i++)
            {
                var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Characters/" + ArchetypeNames[i] + ".prefab");
                if (prefab == null) { status = ArchetypeNames[i] + ".prefab missing: generate characters and build prefabs (Assets > Pipeline > 3d, then 4)."; continue; }
                Vector3 pos = new Vector3(x + i * 3.2f, 0.0f, player.position.z);
                float ground = player.position.y - 1f;     // the Player capsule's feet (CharacterController default)
                pos.y = ground;
                GameObject go = Instantiate(prefab, pos, Quaternion.identity);
                go.name = "DevDummy_" + ArchetypeNames[i];
                var dummy = new Dummy { go = go, anim = go.GetComponent<ProceduralCharacterAnimator>(), centerZ = pos.z, speed = 1.5f + 0.4f * (i % 3), x = pos.x, dir = i % 2 == 0 ? 1f : -1f };
                dummies.Add(dummy);
            }
            status = "Spawned " + dummies.Count + " archetype dummies to the right of the player.";
        }

        private void KillDummies()
        {
            foreach (Dummy d in dummies)
            {
                if (d.go == null) continue;
                Transform model = d.go.transform.Find("Model");
                if (model != null) CorpseEffects.Spawn(model);
                Destroy(d.go);
            }
            dummies.Clear();
        }

        private void ClearDummies()
        {
            foreach (Dummy d in dummies) if (d.go != null) Destroy(d.go);
            dummies.Clear();
        }
#endif

        private void NextLight()
        {
            if (sun == null)
            {
                foreach (Light l in FindObjectsByType<Light>()) if (l.type == LightType.Directional) { sun = l; break; }
                if (sun == null) { status = "No directional light found."; return; }
            }
            if (!sunSaved) { sunColor = sun.color; sunIntensity = sun.intensity; sunRotation = sun.transform.rotation; sunSaved = true; }
            lightIndex = (lightIndex + 1) % LightNames.Length;
            switch (lightIndex)
            {
                case 0: RestoreLight(); break;
                case 1: sun.color = new Color(1f, 0.98f, 0.92f); sun.intensity = sunIntensity * 1.1f; sun.transform.rotation = Quaternion.Euler(62f, 30f, 0f); break;
                case 2: sun.color = new Color(1f, 0.62f, 0.38f); sun.intensity = sunIntensity * 0.9f; sun.transform.rotation = Quaternion.Euler(14f, -50f, 0f); break;
                case 3: sun.color = new Color(0.45f, 0.55f, 0.95f); sun.intensity = sunIntensity * 0.35f; sun.transform.rotation = Quaternion.Euler(40f, 140f, 0f); break;
            }
        }

        private void RestoreLight()
        {
            if (sun != null && sunSaved) { sun.color = sunColor; sun.intensity = sunIntensity; sun.transform.rotation = sunRotation; }
            lightIndex = 0;
        }
    }
}
#endif
