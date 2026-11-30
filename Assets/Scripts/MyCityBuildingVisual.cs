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
        if (prefab == null) { AddPrototypeArchitecture(root, key, footprint, height); AddFacadeDetails(root, key, footprint, height, entrance); return false; }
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
        int[] indices = {0,5,4,0,3,5, 4,2,1,4,5,2, 0,4,1, 3,2,5};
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

    // Exterior-only prototype: reuse existing materials and preserve navigation anchors.
    private static void AddFacadeDetails(Transform root, string key, Vector3 size, float height, Vector3 entrance)
    {
        if (root.Find("Facade architectural details") != null) return;
        var facade = root.Find("Facade");
        var roof = root.Find("Roof");
        if (facade == null || roof == null) return;
        var wallRenderer = facade.GetComponent<Renderer>();
        var roofRenderer = roof.GetComponent<Renderer>();
        if (wallRenderer == null || roofRenderer == null) return;
        var trim = roofRenderer.sharedMaterial;
        var wall = wallRenderer.sharedMaterial;
        var group = new GameObject("Facade architectural details").transform;
        group.SetParent(root, false);
        float x = size.x * .5f, z = size.z * .5f;
        for (int side = -1; side <= 1; side += 2)
        {
            for (int corner = -1; corner <= 1; corner += 2)
                Detail(group, "Corner pilaster", new Vector3(side*(x-.10f),height*.5f,corner*(z-.10f)), new Vector3(.24f,height,.24f), wall);
            Detail(group, "Eave trim", new Vector3(0,height-.10f,side*z), new Vector3(size.x+.18f,.18f,.18f), trim);
            Detail(group, "Side eave trim", new Vector3(side*x,height-.10f,0), new Vector3(.18f,.18f,size.z+.18f), trim);
        }
        // Sills match the actual existing window positions rather than guessing a new grid.
        foreach (Transform child in root)
        {
            if (child.name != "Window" && child.name != "Window side") continue;
            var p = child.localPosition;
            var d = child.localScale;
            bool front = child.name == "Window";
            p.y -= d.y*.5f;
            if (front) p.z -= .07f; else p.x += .07f;
            Detail(group, "Window sill", p, front ? new Vector3(d.x+.16f,.10f,.20f) : new Vector3(.20f,.10f,d.z+.16f), trim);
        }
        // Canopy faces the existing simulation entrance; no new collider or doorway.
        bool sideDoor = Mathf.Abs(entrance.x) > Mathf.Abs(entrance.z);
        Vector3 outward = sideDoor ? new Vector3(Mathf.Sign(entrance.x),0,0) : new Vector3(0,0,Mathf.Sign(entrance.z));
        Vector3 canopy = new Vector3(entrance.x, Mathf.Min(height-.15f,2.05f), entrance.z) + outward*.30f;
        Detail(group, "Entrance canopy", canopy, sideDoor ? new Vector3(.75f,.15f,1.5f) : new Vector3(1.5f,.15f,.75f), trim);
        if (key != "Apartment" && height > 1f)
            Detail(group, "Chimney", new Vector3(x*.45f,height+.95f,z*.45f), new Vector3(.45f,1.45f,.45f), wall);
    }

    private static void Detail(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
    {
        // Use the built-in cube mesh, but do not create even a temporary physics collider.
        var part = new GameObject(name);
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        part.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        part.AddComponent<MeshRenderer>().sharedMaterial = material;
    }

    private Mesh ownedMesh;
    private void OnDestroy()
    {
        if (ownedMesh != null) Destroy(ownedMesh);
    }
}
