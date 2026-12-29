using System.Collections.Generic;
using UnityEngine;

namespace ApexRush
{
    /// <summary>
    /// Renders trackside pine forests, corner chevron beacons, and floodlight towers
    /// using GPU Instancing (Graphics.DrawMeshInstanced) in batched 1023-instance draw calls.
    /// </summary>
    public class InstancedPropRenderer : MonoBehaviour
    {
        public Mesh mesh;
        public Material material;
        readonly List<Matrix4x4[]> batches = new List<Matrix4x4[]>();

        public void SetInstances(List<Matrix4x4> matrices)
        {
            batches.Clear();
            if (material != null) material.enableInstancing = true;
            for (int i = 0; i < matrices.Count; i += 1023)
            {
                int count = Mathf.Min(1023, matrices.Count - i);
                batches.Add(matrices.GetRange(i, count).ToArray());
            }
        }

        void Update()
        {
            if (mesh == null || material == null) return;
            foreach (var b in batches)
                Graphics.DrawMeshInstanced(mesh, 0, material, b, b.Length);
        }
    }
}
