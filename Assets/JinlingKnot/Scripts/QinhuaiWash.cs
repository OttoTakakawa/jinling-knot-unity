using UnityEngine;
using UnityEngine.UI;

namespace JinlingKnot
{
    // Only the outer strips of the play view are tinted. No camera copy or full-screen pass.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class QinhuaiWash : MaskableGraphic
    {
        public enum Style { Sky, Water, Progress, LeftRule, RightRule }
        public Style Kind { get; set; }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = rectTransform.rect;
            void Quad(float bottom, float top, Color bl, Color tl, Color tr, Color br)
            {
                int k = vh.currentVertCount;
                vh.AddVert(new Vector2(r.xMin,bottom), bl * color, Vector2.zero);
                vh.AddVert(new Vector2(r.xMin,top), tl * color, Vector2.zero);
                vh.AddVert(new Vector2(r.xMax,top), tr * color, Vector2.zero);
                vh.AddVert(new Vector2(r.xMax,bottom), br * color, Vector2.zero);
                vh.AddTriangle(k,k+1,k+2);
                vh.AddTriangle(k,k+2,k+3);
            }
            if (Kind == Style.Sky)
            {
                Color high = new Color32(209,238,234,238), mid = new Color32(207,239,230,204);
                float split = r.yMax - r.height*.26f;
                Quad(split,r.yMax,mid,high,high,mid);
                Color low = new Color32(194,232,228,0);
                Quad(r.yMin,split,low,mid,mid,low);
            }
            else if (Kind == Style.Water)
            {
                Color dark = new Color32(9,35,73,225), deep = new Color32(11,40,82,190);
                Color clear = new Color32(11,41,82,0);
                Quad(r.yMin,r.yMax,dark,clear,clear,deep);
            }
            else
            {
                Color left = Kind == Style.Progress ? new Color32(118,200,255,255) :
                             Kind == Style.LeftRule ? new Color(1,1,1,0) : Color.white;
                Color right = Kind == Style.Progress ? new Color32(194,255,243,255) :
                              Kind == Style.RightRule ? new Color(1,1,1,0) : Color.white;
                Quad(r.yMin,r.yMax,left,left,right,right);
            }
        }
    }
}
