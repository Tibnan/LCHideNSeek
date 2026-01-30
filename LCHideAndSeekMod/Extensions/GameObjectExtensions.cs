using UnityEngine;

namespace LCHideAndSeekMod.Extensions
{
    public static class GameObjectExtensions
    {
        public static bool HasComponent<T>(this GameObject go, out T component) where T : Behaviour
        {
            component = go.GetComponent<T>();
            return component != null;
        }
    }
}