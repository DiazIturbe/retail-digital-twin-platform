// Assets/Scripts/ProductImageAssigner.cs
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

namespace JD.Retail
{
    /// <summary>
    /// Editor/runtime helper that (re)binds product images to all
    /// RetailZoneHighlighter instances in the open scene(s).
    /// Pure static utility — not a component.
    /// </summary>
    public static class ProductImageAssigner
    {
        // ---------------------------------------------------------
        // PUBLIC API
        // ---------------------------------------------------------

        /// <summary>
        /// Rebind images for all zones using their own image fields.
        /// Returns (applied, missingOrBlank).
        /// </summary>
        public static (int applied, int missing) RebindAll(bool logSummary = true)
        {
            var zones = FindAllZones();
            int applied = 0, missing = 0;

            foreach (var z in zones)
            {
                if (!z)
                {
                    missing++;
                    continue;
                }

                if (z.BindOwnImage()) applied++;
                else                  missing++;
            }

            if (logSummary)
                Debug.Log($"[ProductImageAssigner] RebindAll -> applied:{applied}  missing/blank:{missing}");

            return (applied, missing);
        }

        /// <summary>Force a single zone to rebind (useful from Inspector buttons).</summary>
        public static bool RebindOne(RetailZoneHighlighter zone, string overrideKey = null)
        {
            if (!zone) return false;

            if (string.IsNullOrWhiteSpace(overrideKey))
                return zone.BindOwnImage();

            return zone.TryAssignTextureFromFileName(NormalizeKey(overrideKey));
        }

        // ---------------------------------------------------------
        // SHARED HELPERS (also used by RetailZoneHighlighter)
        // ---------------------------------------------------------

        /// <summary>
        /// Normalizes many CSV/file naming quirks into a Resources key.
        /// NOW ONLY trims, removes wrapping quotes, and strips extension.
        /// It DOES NOT remove suffixes like "_4_671x" or collapse spaces.
        /// </summary>
        public static string NormalizeKey(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return null;

            var v = raw.Trim().Trim('"');

            // Common "no image" placeholders
            if (string.Equals(v, "false", StringComparison.OrdinalIgnoreCase)) return null;
            if (string.Equals(v, "0",     StringComparison.OrdinalIgnoreCase)) return null;

            // strip extension
            if (v.EndsWith(".png",  StringComparison.OrdinalIgnoreCase)) v = v[..^4];
            else if (v.EndsWith(".jpg",  StringComparison.OrdinalIgnoreCase)) v = v[..^4];
            else if (v.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase)) v = v[..^5];

            // leave the rest as-is (including "_4_671x 1", spaces, etc.)
            return v;
        }

        /// <summary>
        /// Attempts to load a Texture2D from common product image folders in Resources.
        /// Returns null if not found.
        /// </summary>
        public static Texture2D TryLoadTextureFromResources(string key)
        {
            if (string.IsNullOrWhiteSpace(key)) return null;

            key = NormalizeKey(key);
            if (string.IsNullOrWhiteSpace(key)) return null;

            string[] roots =
            {
                "ProductImages",
                "ProductImages/Footwear",
                "ProductImages/Apparel",
                "ProductImages/Accessories"
            };

            foreach (var root in roots)
            {
                var t = Resources.Load<Texture2D>($"{root}/{key}");
                if (t) return t;

                var lower = key.ToLowerInvariant();
                if (!string.Equals(lower, key, StringComparison.Ordinal))
                {
                    t = Resources.Load<Texture2D>($"{root}/{lower}");
                    if (t) return t;
                }
            }

            // cache-based fallback
            BuildCacheIfNeeded();
            if (_textureCache.TryGetValue(key, out var cachedTex))
                return cachedTex;

            return null;
        }

        // ---------------------------------------------------------
        // INTERNAL: zone discovery + texture cache
        // ---------------------------------------------------------

        private static readonly Dictionary<string, Texture2D> _textureCache =
            new Dictionary<string, Texture2D>(StringComparer.OrdinalIgnoreCase);
        private static bool _cacheBuilt;

        private static void BuildCacheIfNeeded()
        {
            if (_cacheBuilt) return;
            _cacheBuilt = true;

            _textureCache.Clear();

            string[] roots =
            {
                "ProductImages",
                "ProductImages/Footwear",
                "ProductImages/Apparel",
                "ProductImages/Accessories"
            };

            foreach (var root in roots)
            {
                var all = Resources.LoadAll<Texture2D>(root);
                foreach (var tex in all)
                {
                    if (!tex) continue;
                    var norm = NormalizeKey(tex.name);
                    if (string.IsNullOrWhiteSpace(norm)) continue;

                    if (!_textureCache.ContainsKey(norm))
                        _textureCache[norm] = tex;
                }
            }

            Debug.Log($"[ProductImageAssigner] Built texture cache: {_textureCache.Count} normalized keys.");
        }

        private static RetailZoneHighlighter[] FindAllZones()
        {
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                return Resources.FindObjectsOfTypeAll<RetailZoneHighlighter>()
                    .Where(o => o && !UnityEditor.EditorUtility.IsPersistent(o) && o.gameObject.scene.IsValid())
                    .ToArray();
            }
#endif
            return UnityEngine.Object.FindObjectsByType<RetailZoneHighlighter>(FindObjectsSortMode.None);
        }
    }
}