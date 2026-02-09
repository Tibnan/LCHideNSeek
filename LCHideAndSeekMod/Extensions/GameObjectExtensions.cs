using UnityEngine;

namespace LCHideAndSeekMod.Extensions
{
    public static class GameObjectExtensions
    {
        public static bool TryGetComponent<T>(this GameObject go, out T component) where T : Component
        {
            component = go.GetComponent<T>();
            return component != null;
        }

        public static bool TryGetComponentsInChildren<T>(this GameObject go, out T[] components) where T : Component
        {
            components = go.GetComponentsInChildren<T>();
            return components.Length > 0;
        }
    }
}