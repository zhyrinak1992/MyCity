using UnityEngine;

// Optional exterior prefabs. Existing simulation roots and colliders remain intact.
public sealed class MyCityBuildingVisual : MonoBehaviour
{
    public Vector3 expectedFootprint;
    public float expectedHeight;
    public Vector3 entranceLocal;

    public static bool TryAttach(Transform root, string definition, Vector3 footprint, float height, Vector3 entrance)
    {
        string key;
        switch (definition)
        {
            case "Жилой дом": key = "House"; break;
            case "Коттедж": key = "Cottage"; break;
            case "Многоквартирный дом": key = "Apartment"; break;
            default: return false;
        }
        var prefab = Resources.Load<GameObject>("MyCity/BuildingVisuals/" + key);
        if (prefab == null) return false;
        // Only explicitly authored compatible prefabs may replace exterior renderers.
        var metadata = prefab.GetComponent<MyCityBuildingVisual>();
        if (metadata == null || (metadata.expectedFootprint - footprint).sqrMagnitude > .01f ||
            Mathf.Abs(metadata.expectedHeight - height) > .1f ||
            (metadata.entranceLocal - entrance).sqrMagnitude > .04f ||
            prefab.GetComponentsInChildren<Collider>(true).Length != 0 ||
            prefab.GetComponentsInChildren<Renderer>(true).Length == 0) return false;
        var previous = root.GetComponentsInChildren<Renderer>(true);
        var visual = Instantiate(prefab, root, false);
        visual.name = "Detailed exterior";
        visual.transform.localPosition = Vector3.zero;
        visual.transform.localRotation = Quaternion.identity;
        visual.transform.localScale = Vector3.one;
        foreach (var renderer in previous) renderer.enabled = false;
        return true;
    }
}
