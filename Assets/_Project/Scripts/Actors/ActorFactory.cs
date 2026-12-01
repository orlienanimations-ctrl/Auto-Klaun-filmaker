using PMW.Core;
using UnityEngine;

namespace PMW.Actors
{
    /// <summary>
    /// Builds complete, ready-to-use actors at runtime from a definition + model prefab.
    /// You never have to assemble character or vehicle prefabs by hand.
    /// </summary>
    public static class ActorFactory
    {
        /// <summary>Set by the App from PMWSettings.</summary>
        public static RuntimeAnimatorController DefaultCharacterController;
        public static ActorCatalog Catalog;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { DefaultCharacterController = null; Catalog = null; }

        public static Actor SpawnCharacter(CharacterDefinition def, string actorId, Vector3 pos, Quaternion rot)
        {
            if (def == null) { PMWLog.Error("SpawnCharacter: definition is null."); return null; }
            var root = new GameObject("Actor_" + def.Label);
            root.SetActive(false); // configure everything before Awake/OnEnable run
            root.transform.SetPositionAndRotation(pos, rot);

            var cc = root.AddComponent<CharacterController>();
            cc.height = def.Height;
            cc.radius = def.Radius;
            cc.center = new Vector3(0f, def.Height * 0.5f, 0f);
            cc.stepOffset = Mathf.Min(0.35f, def.Height * 0.25f);
            cc.slopeLimit = 50f;
            cc.skinWidth = 0.03f;

            var motor = root.AddComponent<CharacterMotor>();
            motor.WalkSpeed = def.WalkSpeed;
            motor.RunSpeed = def.RunSpeed;
            motor.JumpHeight = def.JumpHeight;

            // Agent is created disabled (root is still inactive) so no "not on NavMesh" warnings appear;
            // CharacterNavigator enables it once the character stands on a NavMesh.
            var agent = root.AddComponent<UnityEngine.AI.NavMeshAgent>();
            agent.enabled = false;
            root.AddComponent<CharacterNavigator>();

            var actor = root.AddComponent<Actor>();
            actor.Id = ActorRegistry.UniqueId(string.IsNullOrEmpty(actorId) ? def.Id : actorId);
            actor.DisplayName = def.Label;
            actor.Kind = ActorKind.Character;
            actor.DefinitionId = def.Id;

            BuildLivingModel(actor, motor, def.ModelPrefab, def.AvatarOverride,
                def.ControllerOverride != null ? def.ControllerOverride : DefaultCharacterController, def.Height, def.Radius, def.Label);
            var look = root.AddComponent<CharacterAppearance>();
            look.Definition = def;

            root.SetActive(true);
            return actor;
        }

        /// <summary>Creates the visual model + animator for characters and animals (also used when swapping models).</summary>
        static void BuildLivingModel(Actor actor, CharacterMotor motor, GameObject prefab, Avatar avatarOverride,
                                     RuntimeAnimatorController ctrl, float height, float radius, string label)
        {
            Transform model;
            if (prefab != null)
            {
                model = Object.Instantiate(prefab, actor.transform).transform;
                model.localPosition = Vector3.zero;
                model.localRotation = Quaternion.identity;
                StripPhysics(model.gameObject);
            }
            else
            {
                PMWLog.Warn($"'{label}' has no model prefab – using a capsule placeholder.");
                var cap = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                Object.DestroyImmediate(cap.GetComponent<Collider>());
                cap.transform.SetParent(actor.transform, false);
                cap.transform.localPosition = new Vector3(0f, height * 0.5f, 0f);
                cap.transform.localScale = new Vector3(radius * 2f, height * 0.5f, radius * 2f);
                model = cap.transform;
            }
            model.name = "Model";
            actor.Model = model;

            var anim = model.GetComponentInChildren<Animator>();
            if (anim == null && prefab != null) anim = model.gameObject.AddComponent<Animator>();
            if (anim != null)
            {
                if (avatarOverride != null) anim.avatar = avatarOverride;
                if (ctrl != null) anim.runtimeAnimatorController = ctrl;
                else PMWLog.Warn($"No Animator Controller for '{label}' (PMWSettings / Definition). Run the Setup Wizard.");
                anim.applyRootMotion = false;
                anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                var bridge = model.gameObject.AddComponent<CharacterAnimatorBridge>();
                bridge.Init(anim, motor);
            }
            actor.Animator = anim;
        }

        /// <summary>Swaps the model of an existing character (character editor). Keeps id, position, driver and needs.</summary>
        public static void ReplaceCharacterModel(Actor actor, CharacterDefinition def)
        {
            if (actor == null || def == null || actor.Kind != ActorKind.Character) return;
            if (actor.Model != null) Object.DestroyImmediate(actor.Model.gameObject);
            BuildLivingModel(actor, actor.Motor, def.ModelPrefab, def.AvatarOverride,
                def.ControllerOverride != null ? def.ControllerOverride : DefaultCharacterController, def.Height, def.Radius, def.Label);
            actor.DefinitionId = def.Id;
            actor.SetVisible(true);
            if (actor.Animator != null) actor.Animator.speed = actor.Driver is IPosingDriver ? 0f : 1f;
            var look = actor.GetComponent<CharacterAppearance>();
            if (look != null) { look.Definition = def; look.ResetToDefaults(); }
        }

        public static Actor SpawnAnimal(AnimalDefinition def, string actorId, Vector3 pos, Quaternion rot)
        {
            if (def == null) { PMWLog.Error("SpawnAnimal: definition is null."); return null; }
            float height = def.Height, radius = def.Radius;
            if ((height <= 0f || radius <= 0f) && def.ModelPrefab != null)
            {
                // Bounds straight from the prefab asset (no instantiation needed).
                var pt = def.ModelPrefab.transform;
                if (TryGetLocalMeshBounds(pt, pt, out var bb))
                {
                    if (height <= 0f) height = Mathf.Max(0.3f, bb.max.y);
                    if (radius <= 0f) radius = Mathf.Clamp(Mathf.Min(bb.extents.x, bb.extents.z), 0.12f, height * 0.5f);
                }
            }
            if (height <= 0f) height = 0.6f;
            if (radius <= 0f) radius = 0.25f;

            var root = new GameObject("Animal_" + def.Label);
            root.SetActive(false);
            root.transform.SetPositionAndRotation(pos, rot);
            var cc = root.AddComponent<CharacterController>();
            cc.height = Mathf.Max(height, radius * 2f + 0.01f);
            cc.radius = radius;
            cc.center = new Vector3(0f, cc.height * 0.5f, 0f);
            cc.stepOffset = Mathf.Min(0.3f, cc.height * 0.3f);
            cc.skinWidth = 0.02f;
            var motor = root.AddComponent<CharacterMotor>();
            motor.WalkSpeed = def.WalkSpeed;
            motor.RunSpeed = def.RunSpeed;
            motor.JumpHeight = 0f;
            var agent = root.AddComponent<UnityEngine.AI.NavMeshAgent>();
            agent.enabled = false;
            root.AddComponent<CharacterNavigator>();
            var actor = root.AddComponent<Actor>();
            actor.Id = ActorRegistry.UniqueId(string.IsNullOrEmpty(actorId) ? def.Id : actorId);
            actor.DisplayName = def.Label;
            actor.Kind = ActorKind.Animal;
            actor.DefinitionId = def.Id;
            BuildLivingModel(actor, motor, def.ModelPrefab, null, def.Controller, cc.height, radius, def.Label);
            root.SetActive(true);
            return actor;
        }

        public static Actor SpawnVehicle(VehicleDefinition def, string actorId, Vector3 pos, Quaternion rot)
        {
            if (def == null) { PMWLog.Error("SpawnVehicle: definition is null."); return null; }
            var root = new GameObject("Vehicle_" + def.Label);
            root.SetActive(false);
            root.transform.SetPositionAndRotation(pos, rot);

            Transform model;
            if (def.ModelPrefab != null)
            {
                model = Object.Instantiate(def.ModelPrefab, root.transform).transform;
                model.localPosition = Vector3.zero;
                model.localRotation = Quaternion.identity;
                StripPhysics(model.gameObject);
            }
            else
            {
                var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.DestroyImmediate(cube.GetComponent<Collider>());
                cube.transform.SetParent(root.transform, false);
                cube.transform.localPosition = new Vector3(0f, 0.8f, 0f);
                cube.transform.localScale = new Vector3(2f, 1.4f, 4.4f);
                model = cube.transform;
            }
            model.name = "Model";

            // Collider from mesh bounds (in root-local space; works while the object is inactive).
            var box = root.AddComponent<BoxCollider>();
            if (TryGetLocalMeshBounds(root.transform, model, out var b))
            {
                box.center = b.center + new Vector3(0f, 0.15f, 0f);
                box.size = new Vector3(b.size.x, Mathf.Max(0.5f, b.size.y - 0.3f), b.size.z);
            }
            else
            {
                box.center = new Vector3(0f, 0.8f, 0f);
                box.size = new Vector3(2f, 1.4f, 4.4f);
            }

            var rb = root.AddComponent<Rigidbody>();
            rb.mass = def.Mass;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            var vc = root.AddComponent<VehicleController>();
            vc.Definition = def;

            var actor = root.AddComponent<Actor>();
            actor.Id = ActorRegistry.UniqueId(string.IsNullOrEmpty(actorId) ? def.Id : actorId);
            actor.DisplayName = def.Label;
            actor.Kind = ActorKind.Vehicle;
            actor.DefinitionId = def.Id;
            actor.Model = model;

            // States for lock/unlock and occupancy (shown in menus, recorded into takes).
            var state = root.AddComponent<PMW.World.ObjectState>();
            state.Id = "veh:" + actor.Id;
            state.Initial.Add(new PMW.World.StateEntry { Key = VehicleController.LockedKey, Value = "nein" });

            root.SetActive(true);
            vc.SetSimulated(false); // parked until a driver takes over
            return actor;
        }

        /// <summary>Spawns from the catalog by kind + definition id (used when loading takes/productions).</summary>
        public static Actor SpawnFromCatalog(ActorKind kind, string definitionId, string actorId, Vector3 pos, Quaternion rot)
        {
            if (Catalog == null) { PMWLog.Error("ActorFactory.Catalog not set."); return null; }
            if (kind == ActorKind.Animal)
            {
                var an = Catalog.FindAnimal(definitionId);
                if (an == null) { PMWLog.Warn($"Animal definition '{definitionId}' not found in catalog."); return null; }
                return SpawnAnimal(an, actorId, pos, rot);
            }
            if (kind == ActorKind.Vehicle)
            {
                var v = Catalog.FindVehicle(definitionId);
                if (v == null) { PMWLog.Warn($"Vehicle definition '{definitionId}' not found in catalog."); return null; }
                return SpawnVehicle(v, actorId, pos, rot);
            }
            var c = Catalog.FindCharacter(definitionId);
            if (c == null) { PMWLog.Warn($"Character definition '{definitionId}' not found in catalog."); return null; }
            return SpawnCharacter(c, actorId, pos, rot);
        }

        /// <summary>Bounds of all meshes under <paramref name="model"/>, expressed in <paramref name="space"/> local coordinates.</summary>
        public static bool TryGetLocalMeshBounds(Transform space, Transform model, out Bounds bounds)
        {
            var result = default(Bounds);
            bool any = false;
            var toLocal = space.worldToLocalMatrix;
            void Add(Mesh mesh, Transform t)
            {
                if (mesh == null) return;
                var mb = mesh.bounds;
                var m = toLocal * t.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var corner = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var p = m.MultiplyPoint3x4(corner);
                    if (!any) { result = new Bounds(p, Vector3.zero); any = true; }
                    else result.Encapsulate(p);
                }
            }
            foreach (var mf in model.GetComponentsInChildren<MeshFilter>(true)) Add(mf.sharedMesh, mf.transform);
            foreach (var sm in model.GetComponentsInChildren<SkinnedMeshRenderer>(true)) Add(sm.sharedMesh, sm.transform);
            bounds = result;
            return any;
        }

        static void StripPhysics(GameObject go)
        {
            foreach (var rb in go.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(rb);
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
        }
    }
}
