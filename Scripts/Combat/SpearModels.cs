// Both art files keep their source transforms and attribution. The combat root is
// the physical point, with the shaft extending down its local Y axis.
public sealed class SpearModels
{
    public const float Length=3.28f;
    private readonly Node3D gold, egyptian;
    public SpearModels(Node parent)
    {
        var library=Pivot(parent,default);
        library.Name="SpearTemplates"; library.Hide();
        gold=Prepare(library,false);
        egyptian=Prepare(library,true);
    }
    private static Node3D Prepare(Node parent,bool final)
    {
        var holder=Pivot(parent,default);
        holder.Name=final?"EgyptianSpear":"GoldSpear";
        var source=Add(holder,Assets.Load(final?"egyptian_spear":"gold_spear"));
        var root=Assets.Part(source,"RootNode");
        // Undo the presentation tilt above the FBX root. The gold point is
        // at -128.177 source units, with the wide face in the YZ plane.
        var authored=root.Transform;
        for(var n=root.GetParent<Node3D>();n!=holder;n=n.GetParent<Node3D>())
            authored=n.Transform*authored;
        float scale=final?Length/4.72445f:Length/293.17224f;
        var facing=final?Basis.Identity:new Basis(Vector3.Up,Pi/2)*new Basis(Vector3.Back,Pi);
        var origin=final?V(.0273f,2.3363235f,-.00589f):Y(-128.17676f);
        var aligned=new Transform3D(facing.Scaled(Vector3.One*scale),default);
        aligned.Origin=-(aligned.Basis*origin);
        source.Transform=aligned*authored.AffineInverse()*source.Transform;
        foreach(var mesh in source.FindChildren("*","MeshInstance3D",true,false).OfType<MeshInstance3D>())
        {
            for(int i=0;i<mesh.Mesh.GetSurfaceCount();i++)
            {
                if(mesh.GetActiveMaterial(i) is not StandardMaterial3D mat)continue;
                // Keep the texture, normals and metal maps. Give dark metal
                // a warm reflection so the edge reads against the dusk sky.
                var m=(StandardMaterial3D)mat.Duplicate();
                string slot=mat.ResourceName;
                if(slot=="Dark_Handle")continue;
                m.EmissionEnabled=true;
                m.Emission=new Color(slot switch {
                    "Light_metal"=>"976c27","Dark"=>"ffbe43","Red_shining"=>"ff9f15",
                    "Gold"=>"ffad28",_=>"ffae2c"});
                m.EmissionEnergyMultiplier=slot switch {
                    "Dark"=>.95f,"Red_shining"=>2.2f,"Light_metal"=>.37f,"Gold"=>.26f,_=>.42f};
                if(!final)
                {
                    m.AlbedoColor=new Color("bc975d");
                    m.EmissionTexture=m.AlbedoTexture;
                    m.Roughness=.65f;
                }
                else if(slot=="Gold") m.AlbedoColor=new Color("c48028");
                mesh.SetSurfaceOverrideMaterial(i,m);
            }
        }
        return holder;
    }
    public Node3D Instance(Node parent,bool final)
        => Add(parent,(Node3D)(final?egyptian:gold).Duplicate(0));

    public static Basis Horizontal(Vector3 forward)
    {
        // Preserve the animated Y axis even during the overhead wind-up.
        var side=Vector3.Up.Cross(forward);
        if(side.LengthSquared()<.00001f)side=Vector3.Right.Cross(forward);
        side=side.Normalized();
        return new Basis(forward.Cross(side),forward,side);
    }
}
