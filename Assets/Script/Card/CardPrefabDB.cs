using System.Collections.Generic;
using UnityEngine;

public class CardPrefabDB : MonoBehaviour
{
    [SerializeField] private string resourcesRoot = "Prefab/Card";

    private readonly Dictionary<string, GameObject> _map = new();

    public void Build()
    {
        _map.Clear();
        var all = Resources.LoadAll<GameObject>(resourcesRoot);

        for (int i = 0; i < all.Length; i++)
        {
            var prefab = all[i];
            if (prefab == null) continue;
            string key = prefab.name;

            if (_map.ContainsKey(key))
            {
                continue;
            }

            _map[key] = prefab;
        }
        Debug.Log($"[CardPrefabDB] Loaded {_map.Count} card prefabs from Resources/{resourcesRoot} (including subfolders).");
    }

    public GameObject Get(string cardName)
    {
        if (string.IsNullOrEmpty(cardName)) return null;
        return _map.TryGetValue(cardName, out var prefab) ? prefab : null;
    }
}
