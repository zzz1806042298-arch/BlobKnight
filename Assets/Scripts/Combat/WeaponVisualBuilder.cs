using UnityEngine;

namespace BlobKnight
{
    /// <summary>
    /// Builds cute chunky 3D cel-shaded weapons attached to the hero's WeaponSocket,
    /// matching our BlobKnight/Toon art bible.
    /// </summary>
    public static class WeaponVisualBuilder
    {
        public static Transform BuildWeaponModel(
            WeaponKind kind, Transform parent,
            Material matMetal, Material matGrip, Material matGold, Material matAccent)
        {
            var root = new GameObject($"Weapon_{kind}");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = Vector3.zero;
            root.transform.localRotation = Quaternion.identity;

            Transform muzzle;
            switch (kind)
            {
                case WeaponKind.StarburstShotgun:
                    // Chunky Soul Knight sci-fi blunderbuss shotgun
                    Part(PrimitiveType.Cube, "Grip", root.transform, new Vector3(0f, -0.07f, -0.04f), new Vector3(14f, 0f, 0f), new Vector3(0.09f, 0.18f, 0.11f), matGrip);
                    Part(PrimitiveType.Cube, "Body", root.transform, new Vector3(0f, 0.02f, 0.16f), Vector3.zero, new Vector3(0.16f, 0.15f, 0.44f), matMetal);
                    Part(PrimitiveType.Cube, "GoldTrim", root.transform, new Vector3(0f, 0.04f, 0.24f), Vector3.zero, new Vector3(0.18f, 0.08f, 0.14f), matGold);
                    Part(PrimitiveType.Cylinder, "BarrelL", root.transform, new Vector3(-0.045f, 0.04f, 0.44f), new Vector3(90f, 0f, 0f), new Vector3(0.085f, 0.16f, 0.085f), matMetal);
                    Part(PrimitiveType.Cylinder, "BarrelR", root.transform, new Vector3(0.045f, 0.04f, 0.44f), new Vector3(90f, 0f, 0f), new Vector3(0.085f, 0.16f, 0.085f), matMetal);
                    Part(PrimitiveType.Cube, "CoreGlow", root.transform, new Vector3(0f, 0.105f, 0.18f), Vector3.zero, new Vector3(0.08f, 0.05f, 0.22f), matAccent);
                    muzzle = CreateMuzzle(root.transform, new Vector3(0f, 0.04f, 0.62f));
                    break;

                case WeaponKind.JadeStaff:
                    // Stylized arcane crystal staff
                    Part(PrimitiveType.Cylinder, "Shaft", root.transform, new Vector3(0f, 0.02f, 0.22f), new Vector3(90f, 0f, 0f), new Vector3(0.065f, 0.36f, 0.065f), matGrip);
                    Part(PrimitiveType.Cube, "Collar", root.transform, new Vector3(0f, 0.02f, 0.48f), new Vector3(0f, 0f, 45f), new Vector3(0.14f, 0.14f, 0.09f), matGold);
                    Part(PrimitiveType.Sphere, "Crystal", root.transform, new Vector3(0f, 0.02f, 0.60f), Vector3.zero, new Vector3(0.16f, 0.16f, 0.22f), matAccent);
                    muzzle = CreateMuzzle(root.transform, new Vector3(0f, 0.02f, 0.74f));
                    break;

                default:
                    // Iconic chunky Soul Knight starter Arcane Pistol
                    Part(PrimitiveType.Cube, "Grip", root.transform, new Vector3(0f, -0.07f, -0.02f), new Vector3(16f, 0f, 0f), new Vector3(0.085f, 0.18f, 0.10f), matGrip);
                    Part(PrimitiveType.Cube, "Slide", root.transform, new Vector3(0f, 0.03f, 0.14f), Vector3.zero, new Vector3(0.12f, 0.13f, 0.36f), matMetal);
                    Part(PrimitiveType.Cube, "Barrel", root.transform, new Vector3(0f, 0.03f, 0.36f), Vector3.zero, new Vector3(0.095f, 0.095f, 0.14f), matGold);
                    Part(PrimitiveType.Cube, "ArcaneStrip", root.transform, new Vector3(0f, 0.10f, 0.16f), Vector3.zero, new Vector3(0.06f, 0.04f, 0.22f), matAccent);
                    muzzle = CreateMuzzle(root.transform, new Vector3(0f, 0.03f, 0.46f));
                    break;
            }

            return muzzle;
        }

        private static Transform CreateMuzzle(Transform parent, Vector3 pos)
        {
            var go = new GameObject("MuzzlePoint");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            return go.transform;
        }

        private static void Part(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 euler, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localEulerAngles = euler;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            var col = go.GetComponent<Collider>();
            if (col != null) Object.Destroy(col);
        }
    }
}
