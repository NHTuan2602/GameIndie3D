using UnityEngine;

[ExecuteAlways]
public class BaoThuLook : MonoBehaviour
{
    public SkinnedMeshRenderer body;
    public Transform head;
    public Cast role;
    MaterialPropertyBlock props;
    static readonly int Face=Shader.PropertyToID("_TgvHead"),Suit=Shader.PropertyToID("_TgvBody");

    void LateUpdate()=>Refresh();
    public void Refresh()
    {
        if(!body||!head)return;
        props??=new MaterialPropertyBlock();
        props.SetMatrix(Face,Matrix4x4.TRS(head.position,head.rotation,transform.lossyScale*head.localScale.x).inverse);
        props.SetMatrix(Suit,transform.worldToLocalMatrix);
        body.SetPropertyBlock(props);
    }
}
