public partial class EnemyKnight
{
    private const float WardRadius=.55f;
    private Vector3 wardNormal;
    private float wardScale;
    private void GiveWard()
    {
        ward?.QueueFree();
        var mat=new ShaderMaterial {Shader=new Shader {Code="""
            shader_type spatial;
            render_mode unshaded, blend_add, cull_disabled, depth_draw_never;
            float ring(float r,float radius,float width){
                return 1.0-smoothstep(width,width+.012,abs(r-radius));
            }
            void fragment(){
                vec2 p=UV*2.-1.;
                float r=length(p);
                if(r>1.)discard;
                float a=atan(p.y,p.x+.00001);
                float angle=a+TIME*.68;
                float facet=cos(mod(angle+.392699,.785398)-.392699)*r;
                float filigree=ring(facet,.69,.008)+ring(facet,.43,.004);
                float rays=pow(abs(cos(angle*12.)),12.)*ring(r,.84,.043);
                float rim=ring(r,.954,.017)+ring(r,.77,.006)+rays;
                float heat=pow(r,4.)*.26+.10+.07*sin(29.*r-TIME*6.+sin(5.*a));
                ALBEDO=vec3(1.,.037,.14)*(heat+.73*filigree+rim)+vec3(1.,.6,.4)*(.6*rim+ring(r,.23,.013));
                ALPHA=.89;
            }
            """}};
        ward=ShowMesh(Rig.Root,new QuadMesh {Size=Vector2.One*WardRadius*2},mat,default);
        ((MeshInstance3D)ward).CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
        wardTime=3; AimWard();
        game.Fx.Sparks(ward.GlobalPosition,"ff235d",9);
    }
    private void AimWard()
    {
        if(ward==null)return;
        wardScale=.08f+.92f*SmoothStep(0,.14f,Min(wardTime,3-wardTime));
        wardNormal=(Hero.Chest-Chest).Normalized();
        if(wardNormal.IsZeroApprox())wardNormal=Front;
        var hand=Rig.MotionRig.WardHand(Chest+Y(.1f)+wardNormal*.51f-GlobalBasis.X*.13f,wardScale);
        ward.GlobalTransform=new Transform3D(new Basis(new Quaternion(Vector3.Back,wardNormal)).Scaled(Vector3.One*wardScale),
            hand+wardNormal*.21f);
    }
    internal bool WardCast(Vector3 from,Vector3 to,out Vector3 impact)
    {
        impact=default;
        if(!Alive || !Shielded || ward==null)return false;
        float rate=(to-from).Dot(wardNormal);
        if(rate>=-.00001f)return false;
        float t=(ward.GlobalPosition-from).Dot(wardNormal)/rate;
        if(t is <0 or >1)return false;
        impact=from.Lerp(to,t);
        return impact.DistanceTo(ward.GlobalPosition)<=WardRadius*wardScale;
    }
}
