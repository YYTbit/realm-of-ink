using System.Collections.Generic;
using UnityEngine;


namespace RealmOfInk.Combat.Integration
{
    // Static Blender surfaces share the flight coordinate system. A leaf holds
    // triangle indices, so empty arches, doors and holes never act as solid walls.
    sealed class Facade
    {
        struct Face
        {
            public int a,b,c;
            public Bounds bounds;
        }
        sealed class Node
        {
            public Bounds bounds;
            public Node left,right;
            public int first,end;
        }
        readonly MeshFilter filter;
        readonly List<Vector3> positions=new();
        readonly Mesh original;
        public bool Intact=>filter.sharedMesh==original && original.GetIndexCount(0)==faces.Count*3;
        readonly List<Face> faces=new();
        readonly Node tree=new();
        public Facade(Transform model,Transform reference)
        {
            filter=model.GetComponent<MeshFilter>();
            var map=reference.worldToLocalMatrix*model.localToWorldMatrix;
            original=filter.sharedMesh;
            foreach(var p in original.vertices) positions.Add(map.MultiplyPoint3x4(p));
            var ids=original.triangles;
            for(int i=0;i<ids.Length;i+=3) Add(ids[i],ids[i+1],ids[i+2]);
            Build(tree,0,faces.Count,0);

        }

        void Add(int a,int b,int c)
        {
            Bounds box=new(positions[a],Vector3.zero);
            box.Encapsulate(positions[b]);box.Encapsulate(positions[c]);
            faces.Add(new Face{a=a,b=b,c=c,bounds=box});
        }

        void Build(Node node,int first,int end,int depth)
        {
            node.first=first;node.end=end;
            node.left=node.right=null;
            if(first==end) return;
            var bounds=faces[first].bounds;
            for(int i=first+1;i<end;i++) bounds.Encapsulate(faces[i].bounds);
            node.bounds=bounds;
            if(end-first<=12 || depth>=24) return;
            var size=bounds.size;
            int axis=size.x>size.y?(size.x>size.z?0:2):(size.y>size.z?1:2);
            int split=first;
            for(int i=first;i<end;i++)
                if(faces[i].bounds.center[axis]<bounds.center[axis])
                {
                    var f=faces[i];faces[i]=faces[split];faces[split++]=f;
                }
            if(split==first || split==end) split=(first+end)/2;
            Build(node.left=new Node(),first,split,depth+1);
            Build(node.right=new Node(),split,end,depth+1);
        }

        public void Check(InkRelief wave,int id)
        {
            if(filter.gameObject.activeInHierarchy && faces.Count>0) Query(tree,wave,id);
        }

        void Query(Node node,InkRelief wave,int id)
        {
            if(!wave.Overlaps(node.bounds)) return;
            if(node.left!=null) { Query(node.left,wave,id); Query(node.right,wave,id); return; }
            for(int i=node.first;i<node.end;i++)
            {
                var f=faces[i];
                if(wave.Overlaps(f.bounds)) wave.CheckFace(id,positions[f.a],positions[f.b],positions[f.c]);
            }
        }
    }
}
