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
        if (prefab == null) { AddPrototypeArchitecture(root, key, footprint, height); return false; }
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
    // Transitional mesh detail, not a finished art asset. No new physics colliders.
    private static void AddPrototypeArchitecture(Transform root, string key, Vector3 footprint, float height)
    {
        var roof = root.Find("Roof");
        if (roof == null) return;
        var renderer = roof.GetComponent<Renderer>();
        if (renderer == null) return;
        var detail = new GameObject("Architectural roof mesh");
        detail.transform.SetParent(root, false);
        float x = footprint.x * .5f + .22f;
        float z = footprint.z * .5f + .22f;
        float y = height + .36f;
        float rise = key == "Apartment" ? .45f : key == "Cottage" ? 1.65f : 1.15f;
        var vertices = new Vector3[] {
            new Vector3(-x,y,-z), new Vector3(x,y,-z),
            new Vector3(x,y,z), new Vector3(-x,y,z),
            new Vector3(0,y+rise,-z), new Vector3(0,y+rise,z)
        };
        // Separate triangles provide crisp roof planes and gable faces.
        int[] indices = {0,4,5,0,5,3, 4,1,2,4,2,5, 0,1,4, 3,5,2};
        var flat = new Vector3[indices.Length];
        var triangles = new int[indices.Length];
        var uv = new Vector2[indices.Length];
        for (int i=0;i<indices.Length;i++) {
            flat[i]=vertices[indices[i]];
            triangles[i]=i;
            uv[i]=new Vector2(flat[i].x+flat[i].z,flat[i].y+flat[i].z);
        }
        var mesh = new Mesh { name = "MyCity gabled roof" };
        mesh.vertices=flat; mesh.triangles=triangles; mesh.uv=uv;
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        detail.AddComponent<MeshFilter>().sharedMesh=mesh;
        detail.AddComponent<MeshRenderer>().sharedMaterial=renderer.sharedMaterial;
        detail.AddComponent<MyCityBuildingVisual>().ownedMesh=mesh;
    }

    private Mesh ownedMesh;
    private void OnDestroy()
    {
        if (ownedMesh != null) Destroy(ownedMesh);
    }
}
