using UnityEngine;

namespace LastShutter
{
    /// <summary>
    /// Eight products on the Watsons wall shelf. The mount controls orientation
    /// and scale. No trigger, ray target, rigid body or light is added.
    /// See ArtSources/Stock/Pharmacy for original pack, print and Blender sources.
    /// </summary>
    public static class PharmacyStock
    {
        public static void Build(Transform parent)
        {
            ShopStockCentralEast.BuildPack(parent, "Pharmacy", "ShopStock/Pharmacy/");
        }
    }
}
