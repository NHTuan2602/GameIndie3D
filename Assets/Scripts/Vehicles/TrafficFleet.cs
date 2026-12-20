using UnityEngine;

public sealed class TrafficFleet : ScriptableObject
{
    public GameObject[] cars;
    public GameObject Spawn(int index,float x,float z,bool approaching)
    {
        var src=cars[index%cars.Length];
        var root=new GameObject(src.name+(approaching?" • Ngược chiều":" • Cùng chiều"));
        root.tag="Obstacle";
        var model=Instantiate(src,root.transform,false);
        model.transform.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
        foreach(var c in model.GetComponentsInChildren<Collider>())c.enabled=false;
        foreach(var rb in model.GetComponentsInChildren<Rigidbody>())rb.isKinematic=true;
        var meshes=model.GetComponentsInChildren<MeshRenderer>();
        if(meshes.Length==0){Destroy(root);return null;}
        var box=meshes[0].bounds;
        foreach(var mesh in meshes)box.Encapsulate(mesh.bounds);
        float width=box.size.z>6?6.9f:5.6f;
        float unit=width/Mathf.Max(.01f,box.size.x);
        model.transform.localScale*=unit;
        model.transform.localPosition=-new Vector3(box.center.x,box.min.y,box.center.z)*unit;
        var hull=root.AddComponent<BoxCollider>();
        var size=box.size*unit;
        hull.center=Vector3.up*(size.y*.5f);
        hull.size=new Vector3(size.x*.91f,size.y*.94f,size.z*.93f);
        hull.isTrigger=true;
        root.AddComponent<Obstacle>().type=ObstacleType.InstantDeath;
        root.transform.SetPositionAndRotation(new Vector3(x,.401f,z),Quaternion.Euler(0,approaching?180:0,0));
        var traffic=root.AddComponent<SmartTrafficVehicle>();
        traffic.defaultSpeed=approaching?Random.Range(22,36):Random.Range(21,31);
        Destroy(root,approaching?12:39);
        return root;
    }
}
