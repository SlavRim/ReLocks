using UnityEngine;
using Verse;

namespace Locks
{
    /// <summary>Textures used by the lock UI. Loaded on the main thread at startup.</summary>
    [StaticConstructorOnStartup]
    internal static class LockTextures
    {
        public static readonly Texture2D Locked = ContentFinder<Texture2D>.Get("lock", false) ?? BaseContent.BadTex;
        public static readonly Texture2D Unlocked = ContentFinder<Texture2D>.Get("unlock", false) ?? BaseContent.BadTex;

        public static Texture2D For(bool locked)
        {
            return locked ? Locked : Unlocked;
        }
    }

    /// <summary>Text colors used by the lock UI.</summary>
    internal static class LockColors
    {
        public static readonly Color Pending = new Color(1f, 0.85f, 0.4f);
        public static readonly Color Blocked = new Color(1f, 0.45f, 0.45f);
        public static readonly Color Muted = new Color(0.65f, 0.65f, 0.65f);
    }
}
