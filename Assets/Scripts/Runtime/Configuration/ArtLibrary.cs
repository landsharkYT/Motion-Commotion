using System;
using System.Collections.Generic;
using UnityEngine;

namespace MotionCommotion
{
    /// <summary>
    /// Sprites that level files can use. Artists drag sprites onto the list; a level file refers to each one by its sprite name
    /// ("art" on an object, "preview" on the level). Rendering the art in levels is not implemented yet.
    /// </summary>
    [CreateAssetMenu(menuName="Motion Commotion/Art library")]
    public sealed class ArtLibrary : ScriptableObject
    {
        [Tooltip("Drag sprites here. Level files refer to each sprite by its name.")]
        public Sprite[] Sprites = new Sprite[0];

        public bool TryGet(string key, out Sprite sprite)
        {
            sprite = null;
            if (string.IsNullOrEmpty(key) || Sprites == null) return false;
            foreach (var candidate in Sprites)
                if (candidate && string.Equals(candidate.name, key, StringComparison.Ordinal)) { sprite = candidate; return true; }
            return false;
        }

        private void OnValidate()
        {
            if (Sprites == null) return;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var sprite in Sprites)
                if (sprite && !seen.Add(sprite.name))
                    Debug.LogWarning($"Art library \"{name}\" has more than one sprite named \"{sprite.name}\". Level files will use the first one; rename one of them.", this);
        }
    }
}
