using System;
using static System.MathF;

// Smooth parametric surfaces. The first coordinate wraps around each section.
// Indexed vertices share normals across both triangles and the closing seam.
internal sealed class DinerWoman
{
    sealed class Batch
    {
        public readonly List<Vertex> Vertices = new();
        public readonly List<int> Indices = new();
    }
    readonly Dictionary<Color,Batch> batches = new();
    readonly Color ivory = new(.96f,.96f,1), blue = new(.16f,.39f,.81f),
        brown = new(.105f,.055f,.046f), caramel = new(.32f,.17f,.135f),
        dark = new(.047f,.029f,.025f), rose = new(.63f,.24f,.22f);
    Color skin;

    void Surface( Color color, int n, int rows, Func<float,float,Vector3> point )
    {
        if ( !batches.TryGetValue( color, out var batch ) ) batches[color] = batch = new();
        int start = batch.Vertices.Count;
        var grid = new Vector3[(rows+1)*n];
        for ( int j=0; j<=rows; j++ )
            for ( int i=0; i<n; i++ )
                grid[j*n+i] = point( Tau*i/n, (float)j/rows );
        for ( int j=0; j<=rows; j++ )
        for ( int i=0; i<n; i++ )
        {
            int k=j*n+i, next=j*n+(i+1)%n;
            var tangent = (grid[next]-grid[j*n+(i+n-1)%n]).Normal;
            var rise = grid[j==rows ? k : k+n]-grid[j==0 ? k : k-n];
            var normal = tangent.Cross( rise ).Normal;
            batch.Vertices.Add( new Vertex(grid[k],normal,tangent,Vector4.Zero) );
            if ( j==rows ) continue;
            int a=start+k, b=start+next;
            batch.Indices.Add(a); batch.Indices.Add(b); batch.Indices.Add(b+n);
            batch.Indices.Add(a); batch.Indices.Add(b+n); batch.Indices.Add(a+n);
        }
    }

    void Oval( Color color, Vector3 center, Vector3 radius, int sides=20 )
    {
        Surface( color,sides,sides/2,(a,t) =>
        {
            float v=(t-.5f)*(PI-.002f);
            return center + radius * new Vector3(Cos(a)*Cos(v),Sin(a)*Cos(v),Sin(v));
        } );
    }

    // Cubic interpolation keeps the outlines continuous at the waist, jaw and calves.
    void Shape( Color color, params Tailor.Ring[] rings )
    {
        Surface( color,48,(rings.Length-1)*5,(a,t)=>Section(rings,a,t) );
    }

    static Vector3 Section( Tailor.Ring[] rings, float a, float t )
    {
        float v=t*(rings.Length-1);
        int i=Math.Min((int)v,rings.Length-2);
        Vector3 At( int index )
        {
            var r=rings[Math.Clamp(index,0,rings.Length-1)];
            return new(r.X+r.Depth*Cos(a),r.Y+r.Width*Sin(a),r.Z);
        }
        float u=v-i;
        var p=At(i-1); var q=At(i); var r=At(i+1); var s=At(i+2);
        return q+.5f*u*(r-p+u*(2*p-5*q+4*r-s+u*(3*(q-r)+s-p)));
    }

    void Strand( Color color, Func<float,Vector3> path, Func<float,float> radius, int steps=18 )
    {
        Surface( color,10,steps,(a,t) =>
        {
            var axis=(path(t+.001f)-path(t-.001f)).Normal;
            var right=axis.Cross( Abs(axis.x)<.9f ? Vector3.Forward : Vector3.Up ).Normal;
            return path(t)+radius(t)*(Cos(a)*right+Sin(a)*axis.Cross(right));
        } );
    }

    public void Build( GameObject npc, bool seated, Color tone, int variant )
    {
        skin=tone;
        float hip=seated ? 22 : 34;
        Shape( skin,new(16.5f,3.18f,6.5f),new(17.6f,2.8f,6),
            new(19,1.94f,2.45f),new(21.8f,1.85f,1.95f) );
        foreach ( int s in new[]{-1,1} ) Limbs( s,seated,hip );
        Dress( seated );
        Face();
        Hair( variant );
        var material=Material.Load("materials/dev/primary_white.vmat");
        foreach ( var (color,batch) in batches )
        {
            var mesh=new Mesh(material);
            mesh.CreateVertexBuffer(batch.Vertices.Count,batch.Vertices);
            mesh.CreateIndexBuffer(batch.Indices.Count,batch.Indices);
            mesh.Bounds=BBox.FromPoints(batch.Vertices.Select(v=>v.Position));
            var part=new GameObject(true,"Diner guest") { Parent=npc, LocalPosition=Vector3.Up*hip,
                LocalRotation=Rotation.Identity, NetworkMode=NetworkMode.Never };
            var renderer=part.Components.Create<ModelRenderer>();
            renderer.Model=Model.Builder.AddMesh(mesh).Create();
            renderer.Tint=color;
        }
    }

    void Limbs( int s, bool seated, float hip )
    {
        float y=s*3.45f, k=seated ? 16 : 0, z=seated ? -1 : -16;
        Shape( skin,new(-hip+2.3f,1.24f,1.18f,k,y),new(-hip+5,1.27f,1.22f,k,y),
            new(z-6,2.28f,2.1f,k-.55f,y),new(z-2,2.1f,2,k,y),new(z,2.42f,2.32f,k,y),
            new(z+1.6f,2.15f,2.1f,k,y) );
        if ( seated ) Oval(skin,new(13.5f,y,-.7f),new(5,3.27f,2.85f));
        else Shape(skin,new(-17,2.26f,2.21f,0,y),new(-13,2.8f,2.64f,.2f,y),
            new(-9,3.65f,3.32f,0,y),new(-7,3.58f,3.29f,0,y));
        // Wide padded collar and heel, tapering slightly into the toe box.
        float floor=-hip;
        Surface(ivory,48,12,(a,t)=>
        {
            float c=Cos(a), roll=.14f*Sin(PI*t);
            return new(k+2+(4.87f+roll)*c,y+(2.18f-.22f*c+roll)*Sin(a),floor+.12f+1.54f*t);
        });
        Tailor.Ring[] upper = { new(floor+.15f,4.87f,2.18f,k+2,y),new(floor+1.6f,4.91f,2.14f,k+2,y),
            new(floor+2.53f,4.54f,2.1f,k+1.85f,y),new(floor+3.07f,3.58f,2.14f,k+1.03f,y),
            new(floor+4.5f,2.62f,2.31f,k,y),new(floor+5.1f,2.54f,2.33f,k,y),
            new(floor+5.24f,1.15f,1.12f,k,y) };
        Surface(ivory,48,32,(a,t)=>
        {
            var p=Section(upper,a,t);
            return p+new Vector3(0,-.22f*Cos(a)*Sin(a)*(1-t),0);
        });
        for ( int i=0; i<3; i++ )
            Strand(ivory,t=>new(k+2.83f+i*.65f,y+2.42f*t-1.21f,
                floor+4.22f-.42f*i-.52f*Pow(2*t-1,2)),t=>.125f,10);
        float arm=s*7.15f;
        Shape(skin,new(5,1.12f,1.1f,0,arm),new(8,1.29f,1.23f,0,arm),
            new(14,1.58f,1.5f,0,arm*.93f),new(16.8f,1.63f,1.54f,0,arm*.84f),
            new(18,.15f,.16f,0,arm*.78f));
        Vector3 elbow=new(0,arm,5.6f), wrist=seated ? new(13,arm,9.4f) : new(6.01f,s*3.6f,1.5f);
        Oval(skin,elbow,new(1.24f,1.18f,1.22f));
        Strand(skin,t=>elbow+(wrist-elbow)*t,t=>1.19f-.43f*t+.16f*Sin(Tau*t),14);
        Oval(skin,wrist+(seated ? new Vector3(1.5f,0,0) : new Vector3(.2f,-s*1.4f,-.4f)),
            seated ? new(2.24f,1.28f,.87f) : new(1,2,1.1f));
    }

    void Dress( bool seated )
    {
        // The skirt and bodice share a tangent at the waist. The neckline follows
        // the same profile as the skin above it, including the shallow center dip.
        Vector3 Torso( float a, float z )
        {
            float c=Cos(a), y=Sin(a), u=Min(1,(z-4)/9);
            float ease=u*u*(3-2*u);
            float fullness=Exp(-Pow((z-12.55f)/2.35f,2));
            float depth=3.38f+.38f*ease-.58f*Max(0,(z-13)/3.5f);
            float width=4.92f+1.58f*ease;
            float contour=2.19f*Max(0,c)*fullness*(1-.33f*Exp(-62*y*y));
            return new((depth+contour)*c,width*y,z);
        }
        float Neckline( float a ) => 13.42f+Max(0,Cos(a))*(.79f*Sin(PI*Abs(Sin(a)))-1.08f*Exp(-23*Sin(a)*Sin(a)));
        Surface(blue,96,36,(a,t)=>Torso(a,4+(Neckline(a)-4)*t));
        Surface(skin,96,20,(a,t)=>Torso(a,Neckline(a)+(16.5f-Neckline(a))*t));
        foreach ( int s in new[]{-1,1} )
            Strand(blue,t=>new(2.98f*Cos(PI*t)+.3f,s*(4.73f+.24f*Sin(PI*t)),13.24f+5.03f*Sin(PI*t)),t=>.13f);

        Surface(blue,96,40,(a,t)=>
        {
            float c=Cos(a), f=1-t;
            float u=Min(1,f/.7f), curve=u*u*(3-2*u);
            float seat=Sin(PI*Min(1,f/.96f));
            seat*=seat;
            float width=4.92f+2.96f*curve+.72f*seat;
            if ( seated )
            {
                float lap=Max(0,c);
                float reach=3.38f+3.5f*curve+6.2f*lap*(1-Pow(1-f,4));
                return new(reach*c,width*Sin(a),4-7.48f*f+5.4f*lap*f*(1-Pow(f,6)));
            }
            float back=Max(0,-c);
            return new((3.38f+1.85f*curve+1.76f*seat*back)*c-.54f*seat,
                width*Sin(a),4-12.25f*f);
        });
    }

    void Face()
    {
        Tailor.Ring[] head = { new(20.55f,.36f,.55f,2.52f),new(20.96f,2.14f,1.58f,1.6f),
            new(22,3.21f,2.42f,.69f),new(23.6f,3.91f,3.26f,.19f),new(24.22f,4,3.48f,.12f),
            new(24.7f,3.79f,3.46f),new(25.45f,3.68f,3.41f),new(26.4f,3.82f,3.49f),
            new(28,3.65f,3.38f),new(29.6f,2.6f,2.68f),new(30.38f,.25f,.28f) };
        Surface(skin,96,80,(a,t)=>Section(head,a,t));

        // Project the makeup onto the same interpolated cheek and chin surface.
        Vector3 OnFace( float y, float z, float offset=.026f )
        {
            float lo=0, hi=1;
            for ( int j=0; j<23; j++ )
            {
                float mid=(lo+hi)*.5f;
                if ( Section(head,0,mid).z<z ) lo=mid;
                else hi=mid;
            }
            float width=Section(head,PI/2,lo).y;
            return Section(head,Asin(y/width),lo)+Vector3.Forward*offset;
        }
        Surface(rose,64,6,(a,t)=>
        {
            float y=1.12f*Cos(a)*(.002f+t);
            float bow=.21f+.11f*Exp(-Pow((Abs(y)-.34f)/.22f,2));
            return OnFace(y,22.48f+.14f*y*y+Sin(a)*(t+.002f)*(Sin(a)>0 ? bow : .29f));
        });
        Strand(new(.39f,.13f,.12f),t=>
        {
            float y=2.15f*t-1.075f;
            return OnFace(y,22.46f+.14f*y*y,.048f);
        },t=>.008f+.018f*Sin(PI*t),32);
        Shape(skin,new(23.29f,.29f,.42f,4.02f),new(23.72f,.67f,.61f,4.39f),
            new(24.14f,.61f,.42f,4.27f),new(25.83f,.36f,.35f,3.69f));
        foreach ( int s in new[]{-1,1} )
        {
            Vector3 Eye( float t, float h=0, float offset=.048f ) =>
                OnFace(s*(.54f+2.04f*t),25.13f+.035f*t+h,offset);
            Vector3 Lid( float t ) => Eye(t,.49f*Sin(PI*t),.088f);
            Surface(ivory,24,32,(a,t)=>Eye(t,-s*.49f*Sin(a)*Max(.003f,Sin(PI*t)),.065f+.036f*Cos(a)));
            Strand(dark,Lid,t=>.025f+.058f*Sin(PI*t)+.028f*t);
            Strand(caramel,t=>Eye(t,-.485f*Sin(PI*t),.078f),t=>.024f);
            for ( int j=0; j<12; j++ )
            {
                float f=.14f+j*.076f;
                var start=Lid(f);
                Strand(dark,t=>start+new Vector3(.14f*t,s*(f-.38f)*.36f*t,
                    (.19f+.14f*f)*t*t+.036f*t),t=>.042f*(1-.96f*t),6);
            }
            Strand(caramel,t=>OnFace(s*(.61f+2.02f*t),26.34f+.2f*Sin(PI*t)-.15f*t,.074f),
                t=>.094f+.036f*Sin(PI*t)-.077f*t*t);
            void Disc( Color shade, float radius, float offset ) =>
                Surface(shade,36,5,(a,t)=>OnFace(s*1.48f+radius*Cos(a)*(t+.001f),
                    25.14f+radius*Sin(a)*(t+.001f),offset));
            Disc(new(.18f,.29f,.27f),.434f,.121f);
            Disc(dark,.29f,.144f);
            Oval(ivory,OnFace(s*1.48f+.09f,25.29f,.165f),new(.028f,.068f,.071f),12);
        }
    }

    void Hair( int variant )
    {
        // Blend crown and lengths as one surface, with a shorter front hairline.
        Tailor.Ring[] hair = {
            new(8.9f,.1f,3.98f,-5.32f),new(9.55f,1.17f,4.72f,-5.3f),
            new(12,1.54f,5.55f,-5.1f),new(18,1.88f,5.24f,-4.3f),
            new(23,2.52f,4.16f,-2.55f),new(26,3.37f,4.08f,-1.6f),
            new(28.5f,4.25f,3.86f,-.34f),new(30.5f,2.63f,2.71f,-.4f),
            new(31.15f,.12f,.12f,-.39f) };
        Surface(brown,80,64,(a,t)=>Section(hair,a,t));
        foreach ( int s in new[]{-1,1} )
        {
            Vector3 Lock( float t ) => new(2.32f+1.49f*t-2.37f*Exp(-Pow((t-.32f)/.2f,2)),
                s*(.65f+3.86f*(1-Exp(-8*t))),29.42f-(s==1 ? 19 : 16+variant%2)*t);
            Strand(brown,Lock,t=>.12f+.94f*Sin(PI*Pow(Max(0,t),.62f)),36);
        }
    }
}
