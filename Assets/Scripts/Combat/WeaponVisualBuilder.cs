using UnityEngine;

namespace BlobKnight
{
    /// <summary>
    /// Builds cute chunky 3D cel-shaded weapons attached to the hero's WeaponSocket,
    /// including Soul Knight homage meme weapons (Salted Fish, Bounce Bubble Gun, Golden Banana!).
    /// </summary>
    public static class WeaponVisualBuilder
    {
        public static Transform BuildWeaponModel(
            WeaponKind kind, Transform parent,
            Material matMetal, Material matGrip, Material matGold, Material matAccent,
            Material matFishBlue = null, Material matFishBelly = null)
        {
            var root = new GameObject($"Weapon_{kind}");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = Vector3.zero;
            root.transform.localRotation = Quaternion.identity;

            Material fishMain = matFishBlue != null ? matFishBlue : matAccent;
            Material fishSub = matFishBelly != null ? matFishBelly : matMetal;

            Transform muzzle;
            switch (kind)
            {
                case WeaponKind.StarburstShotgun:
                    Part(PrimitiveType.Cube, "Grip", root.transform, new Vector3(0f, -0.07f, -0.04f), new Vector3(14f, 0f, 0f), new Vector3(0.09f, 0.18f, 0.11f), matGrip);
                    Part(PrimitiveType.Cube, "Body", root.transform, new Vector3(0f, 0.02f, 0.16f), Vector3.zero, new Vector3(0.16f, 0.15f, 0.44f), matMetal);
                    Part(PrimitiveType.Cube, "GoldTrim", root.transform, new Vector3(0f, 0.04f, 0.24f), Vector3.zero, new Vector3(0.18f, 0.08f, 0.14f), matGold);
                    Part(PrimitiveType.Cylinder, "BarrelL", root.transform, new Vector3(-0.045f, 0.04f, 0.44f), new Vector3(90f, 0f, 0f), new Vector3(0.085f, 0.16f, 0.085f), matMetal);
                    Part(PrimitiveType.Cylinder, "BarrelR", root.transform, new Vector3(0.045f, 0.04f, 0.44f), new Vector3(90f, 0f, 0f), new Vector3(0.085f, 0.16f, 0.085f), matMetal);
                    Part(PrimitiveType.Cube, "CoreGlow", root.transform, new Vector3(0f, 0.105f, 0.18f), Vector3.zero, new Vector3(0.08f, 0.05f, 0.22f), matAccent);
                    muzzle = CreateMuzzle(root.transform, new Vector3(0f, 0.04f, 0.62f));
                    break;

                case WeaponKind.JadeStaff:
                    Part(PrimitiveType.Cylinder, "Shaft", root.transform, new Vector3(0f, 0.02f, 0.22f), new Vector3(90f, 0f, 0f), new Vector3(0.065f, 0.36f, 0.065f), matGrip);
                    Part(PrimitiveType.Cube, "Collar", root.transform, new Vector3(0f, 0.02f, 0.48f), new Vector3(0f, 0f, 45f), new Vector3(0.14f, 0.14f, 0.09f), matGold);
                    Part(PrimitiveType.Sphere, "Crystal", root.transform, new Vector3(0f, 0.02f, 0.60f), Vector3.zero, new Vector3(0.16f, 0.16f, 0.22f), matAccent);
                    muzzle = CreateMuzzle(root.transform, new Vector3(0f, 0.02f, 0.74f));
                    break;

                case WeaponKind.SaltedFishCannon:
                    // Hilarious Soul Knight iconic Salted Fish held by the tail!
                    Part(PrimitiveType.Cube, "TailFin", root.transform, new Vector3(0f, 0.02f, -0.05f), new Vector3(0f, 0f, 45f), new Vector3(0.12f, 0.22f, 0.14f), fishMain);
                    Part(PrimitiveType.Sphere, "FishBody", root.transform, new Vector3(0f, 0.04f, 0.28f), Vector3.zero, new Vector3(0.18f, 0.24f, 0.66f), fishMain);
                    Part(PrimitiveType.Sphere, "FishBelly", root.transform, new Vector3(0f, -0.02f, 0.28f), Vector3.zero, new Vector3(0.15f, 0.14f, 0.54f), fishSub);
                    Part(PrimitiveType.Cube, "DorsalFin", root.transform, new Vector3(0f, 0.16f, 0.24f), new Vector3(-16f, 0f, 0f), new Vector3(0.05f, 0.12f, 0.26f), fishMain);
                    Part(PrimitiveType.Sphere, "DeadEyeL", root.transform, new Vector3(-0.075f, 0.08f, 0.48f), Vector3.zero, new Vector3(0.06f, 0.06f, 0.06f), matGold);
                    Part(PrimitiveType.Sphere, "DeadEyeR", root.transform, new Vector3( 0.075f, 0.08f, 0.48f), Vector3.zero, new Vector3(0.06f, 0.06f, 0.06f), matGold);
                    muzzle = CreateMuzzle(root.transform, new Vector3(0f, 0.04f, 0.68f));
                    break;

                case WeaponKind.BounceBubbleGun:
                    // Cute futuristic violet bubble blaster with big round glowing tank
                    Part(PrimitiveType.Cube, "Grip", root.transform, new Vector3(0f, -0.07f, -0.02f), new Vector3(14f, 0f, 0f), new Vector3(0.085f, 0.18f, 0.10f), matGrip);
                    Part(PrimitiveType.Cube, "Frame", root.transform, new Vector3(0f, 0.02f, 0.18f), Vector3.zero, new Vector3(0.13f, 0.13f, 0.36f), matMetal);
                    Part(PrimitiveType.Sphere, "BubbleTank", root.transform, new Vector3(0f, 0.14f, 0.16f), Vector3.zero, new Vector3(0.22f, 0.22f, 0.24f), matAccent);
                    Part(PrimitiveType.Cylinder, "Funnel", root.transform, new Vector3(0f, 0.03f, 0.42f), new Vector3(90f, 0f, 0f), new Vector3(0.18f, 0.10f, 0.18f), matGold);
                    muzzle = CreateMuzzle(root.transform, new Vector3(0f, 0.03f, 0.56f));
                    break;

                case WeaponKind.LaserBanana:
                    // Curved chunky Golden Banana blaster matching our yellow hero!
                    Part(PrimitiveType.Cube, "Stem", root.transform, new Vector3(0f, -0.06f, -0.04f), new Vector3(22f, 0f, 0f), new Vector3(0.07f, 0.14f, 0.08f), matGrip);
                    Part(PrimitiveType.Sphere, "BananaSeg1", root.transform, new Vector3(0f, 0.01f, 0.12f), new Vector3(-14f, 0f, 0f), new Vector3(0.13f, 0.14f, 0.32f), matGold);
                    Part(PrimitiveType.Sphere, "BananaSeg2", root.transform, new Vector3(0f, 0.06f, 0.34f), new Vector3(-28f, 0f, 0f), new Vector3(0.12f, 0.13f, 0.32f), matGold);
                    Part(PrimitiveType.Sphere, "BananaTip", root.transform, new Vector3(0f, 0.13f, 0.50f), Vector3.zero, new Vector3(0.08f, 0.08f, 0.10f), matAccent);
                    muzzle = CreateMuzzle(root.transform, new Vector3(0f, 0.11f, 0.60f));
                    break;

                default:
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
