using System;
using UnityEngine;

namespace JinlingKnot
{
    [Serializable] public class CityGroup { public Transform root; public float start; }
    // KnotGame.Awake binds the river material and can run the capture checks immediately.
    [DefaultExecutionOrder(-100)]
    public sealed class CityRig : MonoBehaviour
    {
        public CityGroup[] groups;
        public Material[] materials;
        public MeshRenderer willowTrunks, willowLeaves;
        Mesh houses, willows;
        Material bankInk;

        void Awake()
        {
            houses = new QinhuaiHouses().Build();
            bankInk = new Material(Shader.Find("Jinling/City")) { name = "Qinhuai riverbank" };
            bankInk.SetFloat("_VertexInk", 1);
            var bank = new GameObject("Qinhuai river houses");
            bank.transform.SetParent(transform, false);
            bank.AddComponent<MeshFilter>().sharedMesh = houses;
            var renderer = bank.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = bankInk;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Array.Resize(ref materials, materials.Length + 1);
            materials[materials.Length - 1] = bankInk;

            // Reuse the imported trunk renderer for the entire grove. Keep both
            // source meshes intact and share the houses' reflection and finale fade.
            if (willowTrunks && willowLeaves)
            {
                willows = new QinhuaiWillows().Build();
                willowTrunks.GetComponent<MeshFilter>().sharedMesh = willows;
                willowTrunks.sharedMaterial = bankInk;
                willowTrunks.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                willowLeaves.enabled = false;
            }
        }

        void OnDestroy()
        {
            if (houses) Destroy(houses);
            if (willows) Destroy(willows);
            if (bankInk) Destroy(bankInk);
        }

        public void Reveal(float distance)
        {
            foreach(var g in groups)
            {
                float t=Mathf.Clamp01((distance-g.start)/6);
                g.root.gameObject.SetActive(t>0);
                g.root.localPosition=Vector3.down*(1-Mathf.SmoothStep(0,1,t))*6;
            }
        }
        public void Darkness(float amount)
        {
            foreach(var m in materials) m.SetFloat("_Darkness",amount);
            gameObject.SetActive(amount<.9999f);
        }
    }
}
