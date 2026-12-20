// Source meshes retain their UVs and material maps. Each wrapper is centered on
// the palm, with the cutting edge extending up local Y for all authored poses.
public static class RelicBlades
{
    public static Node3D Stone(Node parent)
    {
        var hand=Pivot(parent,default);
        hand.Name="StoneSword";
        var art=Add(hand,Assets.Load("stone_sword"));
        var mesh=Assets.Part(art,"Object_2");
        var source=mesh.Transform;
        for(var n=mesh.GetParent<Node3D>();n!=hand;n=n.GetParent<Node3D>())source=n.Transform*source;
        const float scale=1.38f/(18.29f+3.44f);
        art.Transform=new Transform3D(Basis.FromScale(Vector3.One*scale),Y(3.44f*scale))*
            source.AffineInverse()*art.Transform;
        Pivot(hand,Y(.134f)).Name="BladeBase";
        Pivot(hand,Y(1.38f)).Name="BladeTip";
        return hand;
    }

    public static Node3D Demon(Node parent)
    {
        var grip=Pivot(parent,default);grip.Name="DemonSword";
        var art=Add(grip,Assets.Load("demon_sword"));
        var root=Assets.Part(art,"RootNode");
        var source=root.Transform;
        for(var n=root.GetParent<Node3D>();n!=grip;n=n.GetParent<Node3D>())source=n.Transform*source;
        float size=2.92f/(5.37f+3.88f);
        var axis=(new Basis(Vector3.Up,1.05f)*new Basis(Vector3.Back,Pi)).Scaled(Vector3.One*size);
        art.Transform=new Transform3D(axis,Y(3.88f*size))*source.AffineInverse()*art.Transform;
        foreach(var part in art.FindChildren("*","MeshInstance3D",true,false).OfType<MeshInstance3D>())
        {
            if(part.GetActiveMaterial(0) is not StandardMaterial3D sourceMat)continue;
            var mat=(StandardMaterial3D)sourceMat.Duplicate();
            mat.EmissionEnabled=true;
            mat.Emission=new Color("ffae49");
            mat.EmissionTexture=sourceMat.AlbedoTexture;
            mat.EmissionEnergyMultiplier=.14f;
            mat.AlbedoColor=new Color("d5ad99");
            part.MaterialOverride=mat;
        }
        Pivot(grip,Y(2.92f)).Name="DemonTip";
        return grip;
    }
}
