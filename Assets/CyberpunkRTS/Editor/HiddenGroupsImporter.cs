using UnityEditor;
using UnityEngine;

public class HiddenGroupsImporter : AssetPostprocessor
{
    public override uint GetVersion() => 1;

    void OnPostprocessModel(GameObject root)
    {
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
        {
            string n = t.name;
            if (n.EndsWith("_Upgrade_Mk2") || n.EndsWith("_Upgrade_Mk3") || n.EndsWith("_Damage") || n.Contains("_Damage_"))
                t.gameObject.SetActive(false);
        }
    }
}
