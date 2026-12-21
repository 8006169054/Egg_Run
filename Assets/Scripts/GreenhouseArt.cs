using System.Collections.Generic;
using UnityEngine;

namespace EggRun.UnityPrototype
{
    internal sealed class GreenhouseArt
    {
        private readonly Transform root;
        private readonly Shader shader;
        private readonly Dictionary<Color, Material> materials = new Dictionary<Color, Material>();
        private readonly List<Material> customMaterials = new List<Material>();
        private Texture2D paving;

        private static readonly Color Clay = new Color32(160, 89, 65, 255);
        private static readonly Color Sand = new Color32(226, 166, 117, 255);
        private static readonly Color Brass = new Color32(206, 151, 86, 255);
        private static readonly Color Teal = new Color32(57, 108, 101, 255);
        private static readonly Color Leaf = new Color32(66, 112, 77, 255);
        private static readonly Color Parchment = new Color32(237, 218, 182, 255);
        internal static readonly Color EggColor = new Color32(91, 226, 186, 255);

        internal GreenhouseArt(Transform root)
        {
            this.root = root;
            shader = Resources.Load<Shader>("GardenSurface");
        }

        internal static Vector3 Position(int cell) => new Vector3(
            (GreenhouseLayout.X(cell) - (GreenhouseLayout.Width - 1) * 0.5f) * GreenhouseLayout.CellSize,
            0,
            (GreenhouseLayout.Z(cell) - (GreenhouseLayout.Height - 1) * 0.5f) * GreenhouseLayout.CellSize);

        internal void BuildGround()
        {
            float width = GreenhouseLayout.Width * GreenhouseLayout.CellSize;
            float depth = GreenhouseLayout.Height * GreenhouseLayout.CellSize;
            Box(root, "Garden ground", new Vector3(0, -0.41f, 0), new Vector3(84, 0.4f, 84), Leaf);
            GameObject floor = Box(root, "Stone floor", new Vector3(0, -0.17f, 0), new Vector3(width, 0.34f, depth), Sand, true);
            paving = StoneTexture();
            Material stone = Surface(new Color32(219, 167, 131, 255));
            stone.mainTexture = paving;
            stone.mainTextureScale = new Vector2(12, 14);
            floor.GetComponent<Renderer>().sharedMaterial = stone;

            for (int cell = 0; cell < GreenhouseLayout.Width * GreenhouseLayout.Height; cell++)
            {
                Vector3 here = Position(cell);
                if (GreenhouseLayout.Kind(cell) == '#')
                    Planter(here, cell);
                else if (GreenhouseLayout.Kind(cell) == '+')
                    Hurdle(here);
            }

            for (int i = 0; i < 5; i++)
            {
                float z = -13.25f + i * 3.15f;
                BuildArch(Vector3.forward * z, 13.1f, 3.15f, 4.45f, Teal);
                foreach (int side in new[] { -1, 1 })
                {
                    Box(root, "Pavilion column", new Vector3(side * 13.1f, 1.58f, z), new Vector3(0.32f, 3.2f, 0.32f), Teal);
                    Lamp(new Vector3(side * 12.0f, 0, z));
                }
            }

            for (int i = -3; i <= 3; i++)
            {
                float x = i * 4.1f;
                float y = 3.15f + 4.45f * Mathf.Sqrt(1 - Mathf.Pow(x / 13.1f, 2));
                Beam(new Vector3(x, y, -13.25f), new Vector3(x, y, -0.65f), 0.105f, Brass);
                Ball(root, "Distant cypress", new Vector3(x, 2.2f + (i & 1), -19.4f - (i & 1) * 1.3f),
                    new Vector3(3.2f, 6.7f, 3.4f), Color.Lerp(Leaf, Teal, 0.35f));
                Ball(root, "Distant cypress", new Vector3(x, 2.2f + (i & 1), 19.4f + (i & 1) * 1.3f),
                    new Vector3(3.2f, 6.7f, 3.4f), Color.Lerp(Leaf, Teal, 0.35f));
            }

            Vector3 home = Position(GreenhouseLayout.Home);
            Box(root, "Safe courtyard", home + Vector3.up * 0.025f, new Vector3(3.15f, 0.045f, 2.75f), Teal);
            Box(root, "Safe threshold", home + new Vector3(0, 0.05f, -1.23f), new Vector3(3.15f, 0.025f, 0.12f), Brass);
            BuildArch(home + Vector3.forward * 0.95f, 1.57f, 2.10f, 0.92f, Brass);
            Lamp(home + new Vector3(-1.42f, 0, 0.95f));
            Lamp(home + new Vector3(1.42f, 0, 0.95f));

            Vector3 nest = Position(GreenhouseLayout.Egg);
            Cylinder(root, "Pedestal plinth", nest + Vector3.up * 0.18f, new Vector3(2.03f, 0.18f, 2.03f), Clay);
            Cylinder(root, "Pedestal neck", nest + Vector3.up * 0.47f, new Vector3(1.39f, 0.20f, 1.39f), Sand);
            Cylinder(root, "Pedestal cap", nest + Vector3.up * 0.72f, new Vector3(1.76f, 0.09f, 1.76f), Brass);
            Lamp(nest + new Vector3(1.15f, 0, -0.6f));
            Lamp(nest + new Vector3(-1.15f, 0, -0.6f));
        }

        internal Transform BuildCourier(Transform parent, out Transform[] boots)
        {
            Transform puppet = Child(parent, "Courier model", Vector3.zero);
            Ball(puppet, "Coat", new Vector3(0, 0.86f, 0), new Vector3(0.83f, 0.94f, 0.64f), Teal);
            Ball(puppet, "Face", new Vector3(0, 1.38f, 0.02f), new Vector3(0.66f, 0.64f, 0.67f), Sand);
            Ball(puppet, "Helmet shell", new Vector3(0, 1.57f, -0.025f), new Vector3(0.82f, 0.43f, 0.84f), Parchment);
            Cylinder(puppet, "Helmet brim", new Vector3(0, 1.48f, 0), new Vector3(0.89f, 0.025f, 0.91f), Brass);
            Ball(puppet, "Canvas backpack", new Vector3(0, 0.91f, -0.30f), new Vector3(0.59f, 0.66f, 0.29f), Clay);
            Box(puppet, "Backpack clasp", new Vector3(0, 0.94f, -0.449f), new Vector3(0.26f, 0.12f, 0.025f), Brass);
            boots = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                int side = i == 0 ? -1 : 1;
                Ball(puppet, "Sleeve", new Vector3(side * 0.42f, 0.82f, 0.04f), new Vector3(0.29f, 0.45f, 0.30f), Teal);
                Ball(puppet, "Glove", new Vector3(side * 0.43f, 0.60f, 0.11f), new Vector3(0.22f, 0.24f, 0.24f), Sand);
                boots[i] = Ball(puppet, "Boot", new Vector3(side * 0.19f, 0.20f, 0.06f),
                    new Vector3(0.30f, 0.38f, 0.49f), new Color32(96, 70, 50, 255)).transform;
            }
            return puppet;
        }

        internal Transform BuildGuardian(out Renderer eye)
        {
            Transform model = Child(root, "Bronze guardian", Position(GreenhouseLayout.Guardian));
            Ball(model, "Body", new Vector3(0, 1.24f, 0), new Vector3(2.02f, 2.26f, 1.69f), new Color32(126, 116, 82, 255));
            Ball(model, "Moss cap", new Vector3(0, 1.95f, -0.12f), new Vector3(1.68f, 0.77f, 1.35f), Leaf);
            Ball(model, "Porcelain mask", new Vector3(0, 1.40f, 0.52f), new Vector3(1.48f, 0.80f, 0.74f), Brass);
            Ball(model, "Visor", new Vector3(0, 1.43f, 0.84f), new Vector3(1.19f, 0.53f, 0.19f), new Color32(39, 54, 54, 255));
            eye = Ball(model, "Signal eye", new Vector3(0, 1.44f, 0.94f), new Vector3(0.52f, 0.12f, 0.060f), EggColor).GetComponent<Renderer>();
            eye.sharedMaterial = Surface(EggColor, EggColor * 0.55f);
            foreach (int side in new[] { -1, 1 })
            {
                Ball(model, "Shoulder guard", new Vector3(side * 1.06f, 1.26f, 0), new Vector3(0.61f, 0.92f, 0.76f), Brass);
                Ball(model, "Foot", new Vector3(side * 0.50f, 0.24f, 0.14f), new Vector3(0.68f, 0.49f, 0.91f), Clay);
            }
            return model;
        }

        internal Transform BuildEgg(Transform parent, Vector3 at, float size)
        {
            Transform model = Child(parent, "Waterlight egg", at);
            model.localScale = Vector3.one * size;
            GameObject shell = Ball(model, "Shell", Vector3.zero, new Vector3(0.85f, 1.19f, 0.85f), EggColor);
            shell.GetComponent<Renderer>().sharedMaterial = Surface(EggColor, EggColor * 0.18f);
            for (int i = 0; i < 5; i++)
            {
                float angle = i * Mathf.PI * 2 / 5;
                Ball(model, "Marbling", new Vector3(Mathf.Cos(angle) * 0.379f, (i % 2) * 0.28f - 0.13f, Mathf.Sin(angle) * 0.379f),
                    new Vector3(0.20f, 0.23f, 0.20f), Parchment);
            }
            return model;
        }

        private void Planter(Vector3 at, int cell)
        {
            float width = GreenhouseLayout.CellSize - 0.04f;
            Box(root, "Planter wall", at + Vector3.up * 0.56f, new Vector3(width, 1.12f, width), Clay, true, 8);
            Box(root, "Planter trim", at + Vector3.up * 1.12f, new Vector3(width + 0.05f, 0.15f, width + 0.05f), Sand);
            for (int j = 0; j < 3; j++)
            {
                float angle = (cell * 21 + j * 120) * Mathf.Deg2Rad;
                Vector3 foliage = at + new Vector3(Mathf.Cos(angle) * 0.78f, 1.26f + 0.08f * j, Mathf.Sin(angle) * 0.72f);
                Ball(root, "Sage foliage", foliage, new Vector3(1.68f, 0.86f, 1.52f), Color.Lerp(Leaf, Teal, j * 0.18f));
                if ((cell + j) % 5 == 0)
                    Ball(root, "Marigold", foliage + Vector3.up * 0.43f, new Vector3(0.32f, 0.16f, 0.32f), Brass);
            }
        }

        private void Hurdle(Vector3 at)
        {
            Box(root, "Low jump rail", at + Vector3.up * 0.27f,
                new Vector3(GreenhouseLayout.CellSize, 0.54f, 0.38f), Teal, true);
            Box(root, "Jump rail marker", at + Vector3.up * 0.57f,
                new Vector3(GreenhouseLayout.CellSize, 0.08f, 0.44f), Brass);
        }

        private void BuildArch(Vector3 center, float halfWidth, float spring, float rise, Color color)
        {
            for (int section = 0; section < 20; section++)
            {
                float a = section * Mathf.PI / 20;
                float b = (section + 1) * Mathf.PI / 20;
                Vector3 start = center + new Vector3(Mathf.Cos(a) * halfWidth, spring + Mathf.Sin(a) * rise, 0);
                Vector3 end = center + new Vector3(Mathf.Cos(b) * halfWidth, spring + Mathf.Sin(b) * rise, 0);
                Beam(start, end, 0.17f, color);
            }
        }

        private void Lamp(Vector3 at)
        {
            Cylinder(root, "Lamp foot", at + Vector3.up * 0.30f, new Vector3(0.38f, 0.30f, 0.38f), Clay);
            Color glow = new Color32(255, 177, 90, 255);
            Ball(root, "Amber lamp", at + Vector3.up * 0.68f, new Vector3(0.37f, 0.43f, 0.37f), glow)
                .GetComponent<Renderer>().sharedMaterial = Surface(glow, glow * 0.48f);
            Cylinder(root, "Lamp crown", at + Vector3.up * 0.90f, new Vector3(0.43f, 0.045f, 0.43f), Brass);
        }

        private static Transform Child(Transform parent, string name, Vector3 at)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            child.localPosition = at;
            return child;
        }

        private GameObject Box(Transform parent, string name, Vector3 at, Vector3 size, Color color, bool solid = false, int layer = 0) =>
            Primitive(parent, PrimitiveType.Cube, name, at, size, color, solid, layer);

        private GameObject Ball(Transform parent, string name, Vector3 at, Vector3 size, Color color) =>
            Primitive(parent, PrimitiveType.Sphere, name, at, size, color);

        private void Cylinder(Transform parent, string name, Vector3 at, Vector3 size, Color color) =>
            Primitive(parent, PrimitiveType.Cylinder, name, at, size, color);

        private void Beam(Vector3 a, Vector3 b, float thickness, Color color)
        {
            Vector3 delta = b - a;
            GameObject beam = Box(root, "Greenhouse rib", (a + b) * 0.5f,
                new Vector3(thickness, thickness, delta.magnitude), color);
            beam.transform.rotation = Quaternion.LookRotation(delta);
        }

        private GameObject Primitive(Transform parent, PrimitiveType shape, string name, Vector3 at,
            Vector3 size, Color color, bool solid = false, int layer = 0)
        {
            GameObject piece = GameObject.CreatePrimitive(shape);
            piece.name = name;
            piece.layer = layer;
            piece.transform.SetParent(parent, false);
            piece.transform.localPosition = at;
            piece.transform.localScale = size;
            piece.GetComponent<Renderer>().sharedMaterial = Surface(color);
            if (!solid)
                piece.GetComponent<Collider>().enabled = false;
            return piece;
        }

        private Material Surface(Color color, Color emission = default)
        {
            if (emission == default && materials.TryGetValue(color, out Material cached))
                return cached;
            var material = new Material(shader) { color = color };
            material.SetColor("_EmissionColor", emission);
            if (emission == default)
                materials.Add(color, material);
            else
                customMaterials.Add(material);
            return material;
        }

        private static Texture2D StoneTexture()
        {
            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGB24, true) { wrapMode = TextureWrapMode.Repeat };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                int row = y / 32;
                for (int x = 0; x < size; x++)
                {
                    int offsetX = (x + row % 2 * 32) % 128;
                    int col = offsetX / 64;
                    int jitter = (x * 31 + y * 23) % 8;
                    int tile = 239 - ((row * 31 + col * 13) % 22) + jitter;
                    bool groove = y % 32 < 2 || offsetX % 64 < 2;
                    byte value = (byte)(groove ? 132 : tile);
                    pixels[y * size + x] = new Color32(value, value, value, 255);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
        }

        internal void Release()
        {
            foreach (Material material in materials.Values)
                Object.Destroy(material);
            foreach (Material material in customMaterials)
                Object.Destroy(material);
            if (paving != null)
                Object.Destroy(paving);
        }
    }
}
