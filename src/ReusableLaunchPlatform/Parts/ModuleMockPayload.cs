using System;
using UnityEngine;

namespace ReusableLaunchPlatform
{
    /// <summary>
    /// The Mock Payload part: a cylinder whose diameter, height and mass are set in the editor.
    /// The settings cannot be changed in flight.
    /// </summary>
    public class ModuleMockPayload : PartModule, IPartMassModifier, IPartSizeModifier
    {
        public const string PartName = "rlMockPayload";
        private const string MeshName = "rlMockPayloadMesh";
        private const string Fairings = "Squad/Parts/Aero/fairings/";
        private const float DefaultDiameter = 1.25f;
        private const float DefaultHeight = 1.25f;

        [KSPField(isPersistant = true, guiActive = true, guiActiveEditor = true, guiActiveUnfocused = true, unfocusedRange = 2000f, guiName = "Payload mass", guiUnits = " t", guiFormat = "F1")]
        [UI_FloatEdit(scene = UI_Scene.Editor, minValue = 0.1f, maxValue = 100f, incrementLarge = 10f, incrementSmall = 1f, incrementSlide = 0.1f, sigFigs = 1)]
        public float payloadMass = 1f;

        [KSPField(isPersistant = true, guiActive = true, guiActiveEditor = true, guiActiveUnfocused = true, unfocusedRange = 2000f, guiName = "Diameter", guiUnits = " m", guiFormat = "F2")]
        [UI_FloatEdit(scene = UI_Scene.Editor, minValue = 0.625f, maxValue = 10f, incrementLarge = 1.25f, incrementSmall = 0.625f, incrementSlide = 0.025f, sigFigs = 3)]
        public float diameter = DefaultDiameter;

        [KSPField(isPersistant = true, guiActive = true, guiActiveEditor = true, guiActiveUnfocused = true, unfocusedRange = 2000f, guiName = "Height", guiUnits = " m", guiFormat = "F2")]
        [UI_FloatEdit(scene = UI_Scene.Editor, minValue = 0.25f, maxValue = 20f, incrementLarge = 2.5f, incrementSmall = 0.5f, incrementSlide = 0.05f, sigFigs = 2)]
        public float height = DefaultHeight;

        [KSPField(isPersistant = true, guiActiveEditor = true, guiName = "Finish")]
        [UI_ChooseOption(scene = UI_Scene.Editor, options = new[] { "White", "Banded", "Striped", "Silver" })]
        public string finish = "White";

        [KSPField(isPersistant = true, guiActiveEditor = true, guiName = "Nose cone", guiUnits = "%", guiFormat = "F0")]
        [UI_FloatRange(scene = UI_Scene.Editor, minValue = 0f, maxValue = 100f, stepIncrement = 5f)]
        public float noseCone;

        public override void OnLoad(ConfigNode node)
        {
            // Runs for the prefab too, so the parts list shows the cylinder.
            Rebuild();
        }

        public override void OnStart(StartState state)
        {
            Rebuild();
            foreach (string field in new[] { nameof(diameter), nameof(height), nameof(payloadMass), nameof(finish), nameof(noseCone) })
            {
                Fields[field].uiControlEditor.onFieldChanged = OnEdited;
                Fields[field].uiControlEditor.onSymmetryFieldChanged = OnEdited;
            }
        }

        public void Start()
        {
            if (HighLogic.LoadedSceneIsEditor || HighLogic.LoadedSceneIsFlight) UpdateDragCube();
        }

        private void OnEdited(BaseField field, object oldValue)
        {
            MoveAttachedParts();
            Rebuild();
            UpdateDragCube();
            if (EditorLogic.fetch != null) GameEvents.onEditorShipModified.Fire(EditorLogic.fetch.ship);
        }

        private Vector3 NodePosition(AttachNode node) =>
            new Vector3(0f, node.id == "top" ? height / 2f : -height / 2f, 0f);

        private void MoveAttachedParts()
        {
            foreach (AttachNode node in part.attachNodes)
            {
                Part other = node.attachedPart;
                if (other == null) continue;
                Vector3 delta = part.transform.TransformDirection(NodePosition(node) - node.position);
                if (other == part.parent)
                {
                    part.transform.position -= delta;
                    part.attPos0 = part.transform.localPosition;
                }
                else
                {
                    other.transform.position += delta;
                    other.attPos0 = other.transform.localPosition;
                }
            }
        }

        private void Rebuild()
        {
            foreach (AttachNode node in part.attachNodes)
            {
                node.position = NodePosition(node);
                node.originalPosition = node.position;
                node.size = Mathf.Clamp(Mathf.RoundToInt(diameter / 1.25f), 0, 3);
            }

            Transform model = part.transform.Find("model");
            if (model == null) return;

            // Hide the placeholder stock model named in the part config.
            foreach (Transform child in model)
                if (child.name != MeshName) child.gameObject.SetActive(false);

            Transform shape = model.Find(MeshName);
            if (shape == null)
            {
                var created = new GameObject(MeshName);
                created.layer = model.gameObject.layer;
                shape = created.transform;
                shape.SetParent(model, false);
                created.AddComponent<MeshFilter>();
                Shader shader = Shader.Find("KSP/Diffuse");
                created.AddComponent<MeshRenderer>().sharedMaterials = new[] { new Material(shader), new Material(shader) };
                created.AddComponent<MeshCollider>().convex = true;
            }

            Paint(shape.GetComponent<MeshRenderer>());
            Mesh mesh = CylinderMesh.Build(diameter / 2f, height, height * noseCone / 100f);
            shape.GetComponent<MeshFilter>().sharedMesh = mesh;
            shape.GetComponent<MeshCollider>().sharedMesh = mesh;
        }

        // Stock textures, so the part matches the game and ships no images of its own.
        private void Paint(MeshRenderer renderer)
        {
            string skin = finish == "Banded" ? "fairings_diff_grey"
                : finish == "Striped" ? "fairings_diff_orange"
                : finish == "Silver" ? "fairings_silverDiffuse"
                : "fairings_diff";
            // Instances belonging to this renderer, so parts can differ from one another.
            Material[] materials = renderer.materials;
            materials[0].mainTexture = GameDatabase.Instance.GetTexture(Fairings + skin, false);
            materials[1].mainTexture = GameDatabase.Instance.GetTexture(Fairings + "fairingsCap", false);
        }

        private void UpdateDragCube()
        {
            if (DragCubeSystem.Instance == null) return;
            DragCube cube = DragCubeSystem.Instance.RenderProceduralDragCube(part);
            part.DragCubes.Procedural = true;
            part.DragCubes.ClearCubes();
            part.DragCubes.Cubes.Add(cube);
            part.DragCubes.ResetCubeWeights();
            part.DragCubes.ForceUpdate(true, true, false);
        }

        public float GetModuleMass(float defaultMass, ModifierStagingSituation sit) => payloadMass - defaultMass;

        public ModifierChangeWhen GetModuleMassChangeWhen() => ModifierChangeWhen.FIXED;

        public Vector3 GetModuleSize(Vector3 defaultSize, ModifierStagingSituation sit) =>
            new Vector3(diameter - DefaultDiameter, height - DefaultHeight, diameter - DefaultDiameter);

        public ModifierChangeWhen GetModuleSizeChangeWhen() => ModifierChangeWhen.FIXED;

        public override string GetInfo() =>
            "Stands in for a payload on a proving flight. Set its mass, diameter and height to the " +
            "largest payload you want the route to carry.";
    }
}
