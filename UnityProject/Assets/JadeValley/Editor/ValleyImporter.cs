using System;
using System.IO;
using System.Text;
using UnityEditor.AssetImporters;
using UnityEngine;
using UnityEngine.Rendering;

namespace JadePreview {
    // Stable keys keep saved scene mesh references intact across imports.
    [ScriptedImporter(1, "jadegeo")]
    public sealed class ValleyImporter : ScriptedImporter {
        static string Text(BinaryReader reader) {
            int len = reader.ReadInt32();
            if (len < 0 || len > 16000000) throw new InvalidDataException();
            return Encoding.UTF8.GetString(reader.ReadBytes(len));
        }
        public override void OnImportAsset(AssetImportContext context) {
            using (var reader = new BinaryReader(File.OpenRead(context.assetPath))) {
                if (reader.ReadInt32() != 314159) throw new InvalidDataException("JadeGeo version");
                int count = reader.ReadInt32();
                for(int k=0; k<count; k++) {
                    string id = Text(reader);
                    int vn = reader.ReadInt32(), tn = reader.ReadInt32();
                    if(vn<1 || vn>5000000 || tn<3 || tn>15000000 || tn%3!=0) throw new InvalidDataException(id);
                    var positions = new Vector3[vn]; var normals = new Vector3[vn];
                    var uvs = new Vector2[vn]; var colors = new Color32[vn];
                    var floats = new float[vn*12];
                    Buffer.BlockCopy(reader.ReadBytes(floats.Length*4), 0, floats, 0, floats.Length*4);
                    for(int i=0,q=0;i<vn;i++,q+=12) {
                        positions[i]=new Vector3(floats[q],floats[q+1],floats[q+2]);
                        normals[i]=new Vector3(floats[q+3],floats[q+4],floats[q+5]);
                        uvs[i]=new Vector2(floats[q+6],floats[q+7]);
                        colors[i]=new Color(floats[q+8],floats[q+9],floats[q+10],floats[q+11]);
                    }
                    int[] indices=new int[tn];
                    Buffer.BlockCopy(reader.ReadBytes(tn*4),0,indices,0,tn*4);
                    var mesh=new Mesh{name=id,indexFormat=vn>65535 ? IndexFormat.UInt32 : IndexFormat.UInt16};
                    mesh.vertices=positions; mesh.normals=normals; mesh.uv=uvs; mesh.colors32=colors;
                    mesh.triangles=indices; mesh.RecalculateBounds();
                    if(id.StartsWith("HD_",StringComparison.Ordinal))mesh.RecalculateTangents();
                    context.AddObjectToAsset(id,mesh);
                }
                var layout = new TextAsset(Text(reader)){name="Layout"};
                context.AddObjectToAsset("Layout",layout);
                context.SetMainObject(layout);
            }
        }
    }
}
