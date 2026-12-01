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
                PMWLog.Warn($"Character '{def.Label}' has no model prefab – using a capsule placeholder.");
                var cap = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                Object.DestroyImmediate(cap.GetComponent<Collider>());
                cap.transform.SetParent(root.transform, false);
                cap.transform.localPosition = new Vector3(0f, def.Height * 0.5f, 0f);
                cap.transform.localScale = new Vector3(def.Radius * 2f, def.Height * 0.5f, def.Radius * 2f);
                model = cap.transform;
            }
            model.name = "Model";
            actor.Model = model;

            var anim = model.GetComponentInChildren<Animator>();
            if (anim == null && def.ModelPrefab != null) anim = model.gameObject.AddComponent<Animator>();
            if (anim != null)
            {
                if (def.AvatarOverride != null) anim.avatar = def.AvatarOverride;
                var ctrl = def.ControllerOverride != null ? def.ControllerOverride : DefaultCharacterController;
                if (ctrl != null) anim.runtimeAnimatorController = ctrl;
                else PMWLog.Warn("No Animator Controller assigned (PMWSettings > Character Controller). Run the Setup Wizard.");
                anim.applyRootMotion = false;
                anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                if (anim.avatar == null) PMWLog.Warn($"Character '{def.Label}' has no Avatar – humanoid animations will not play.", def);
                var bridge = model.gameObject.AddComponent<CharacterAnimatorBridge>();
                bridge.Init(anim, motor);
            }
            actor.Animator = anim;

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

            root.SetActive(true);
            vc.SetSimulated(false); // parked until a driver takes over
            return actor;
        }

        /// <summary>Spawns from the catalog by kind + definition id (used when loading takes/productions).</summary>
        public static Actor SpawnFromCatalog(ActorKind kind, string definitionId, string actorId, Vector3 pos, Quaternion rot)
        {
            if (Catalog == null) { PMWLog.Error("ActorFactory.Catalog not set."); return null; }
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
