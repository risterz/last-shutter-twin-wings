using System;
using UnityEngine;

namespace LastShutter
{
    // The same bay position and facing that produce the original fascia also
    // locate its display. Never mirror a mesh: logos, normals and writing must
    // read correctly from the walking lane on all three wall orientations.
    internal static class ShopStockCatalog
    {
        // The stock envelope is at most 0.41 m either side of the mount.
        // Even the foremost lip stays 0.53 m behind the closed glass line.
        internal const float Setback = .94f;

        internal static void Mount(Transform parent, string fascia, Vector3 threshold,
                                   Vector3 front, float scale = 1f)
        {
            // Keep the on-disk sign keys unchanged. Only the product catalog
            // and its hierarchy use the corresponding normalized names.
            string key = fascia switch { "GSC" => "Gsc", "HM" => "Hm", _ => fascia };
            var mount = new GameObject("Stock Display - " + key) { layer = 8 }.transform;
            mount.SetParent(parent, false);
            mount.localPosition = threshold - front * Setback;
            mount.localRotation = Quaternion.LookRotation(front, Vector3.up);
            mount.localScale = Vector3.one * scale;

            // Each collection declines unrelated keys before loading assets.
            // A missing collection must fail startup QA, not leave an empty bay.
            if (!ShopStockCentralWest.Build(mount, key) &&
                !ShopStockCentralEast.Build(mount, key) &&
                !ShopStockWestNorth.Build(mount, key) &&
                !ShopStockWestOuter.Build(mount, key) &&
                !ShopStockEastNorth.Build(mount, key) &&
                !ShopStockEastOuter.Build(mount, key))
                throw new InvalidOperationException("No product display for storefront: " + fascia);
        }
    }
}
