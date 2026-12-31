public sealed class BurgerDiner : Component
{
    static readonly Color Red = new( .84f, .075f, .045f ), Cream = new( 1, .89f, .66f ),
        Ink = new( .075f, .1f, .12f ), Gold = new( 1, .59f, .08f ), Steel = new( .55f, .62f, .64f );
    GameObject rear, bar, fixtureParent, door, drawer, cash, order;
    TextRenderer tillLabel, orderLabel;
    Walking player;
    int wallet = 10, tillBalance = 50;
    bool open, waitingForPickup;
    static readonly Vector3 Pickup = new(40,9,41);

    GameObject Node( string name, Vector3 position, GameObject parent = null )
        => new GameObject( true, name ) { Parent = parent ?? fixtureParent ?? GameObject, LocalPosition = position, LocalRotation = Rotation.Identity, NetworkMode = NetworkMode.Never };

    GameObject Part( string name, Vector3 pos, Vector3 size, Color color, bool solid = false,
        GameObject parent = null, bool round = false )
    {
        var part = Node( name, pos, parent );
        var mesh = Node( "Mesh", default, part );
        var renderer = mesh.Components.Create<ModelRenderer>();
        renderer.Model = Model.Load( round ? "models/dev/sphere.vmdl" : "models/dev/box.vmdl" );
        renderer.Tint = color;
        mesh.LocalScale = size / renderer.Model.Bounds.Size;
        mesh.LocalPosition = -renderer.Model.Bounds.Center * mesh.LocalScale;
        if ( solid ) part.Components.Create<BoxCollider>().Scale = size;
        return part;
    }

    TextRenderer Label( string text, Vector3 pos, float height )
    {
        var panel = Node( "Lettering", pos );
        panel.LocalRotation = Rotation.FromYaw( 90 );
        var label = panel.Components.Create<TextRenderer>();
        label.Text = text;
        label.FontSize = 64;
        label.FontWeight = 800;
        label.Scale = height / 64;
        label.Color = Cream;
        return label;
    }

    protected override void OnStart()
    {
        door = Part( "Sliding door", new(100,-500,46), new(136,4,92), Red, true );
        foreach ( int side in new[] { -1, 1 } )
        {
            Part( "Push rail", new(0,side*3,-6), new(112,2,3), Steel, false, door );
            Part( "Inset", new(0,side*2.1f,19), new(112,1,30), Ink, false, door );
        }
        Part( "Entrance sign", new(100,-493,106), new(178,2,25), Ink );
        Label( "STACK  /  BURGERS", new(100,-491,106), 15 );

        Interior();
        // Face the entrance, beyond the slider sensor and clear of both aisles.
        Person( 100,-665,90,false,true,2 );
        for ( int i = 0; i < 6; i++ )
            Booth( -150, -630 - 138*i, i );

        // The service fixtures share a coordinate system facing across the aisle.
        bar = Node( "Lunch counter", new(250,-1000,0) );
        bar.LocalRotation = Rotation.FromYaw( 90 );
        BuildBar();
    }

    void Interior()
    {
        var tile = new Color(.73f,.63f,.51f);
        var grout = new Color(.26f,.23f,.21f);
        Part( "Quarry tile", new(100,-1000,.05f), new(588,988,.1f), tile );
        Part( "Ceiling", new(100,-1000,121), new(600,1000,2), Steel );
        for ( int x = -188; x < 394; x += 16 )
        {
            Part( "Grout", new(x,-1000,.12f), new(.38f,988,.04f), grout );
            if ( (x+188)%48 == 0 ) Part( "Ceiling grid", new(x,-1000,119.7f), new(1,988,.6f), Cream );
        }
        for ( int y = -512; y > -1494; y -= 16 )
        {
            Part( "Grout", new(100,y,.12f), new(588,.38f,.04f), grout );
            if ( (y+512)%48 == 0 ) Part( "Ceiling grid", new(100,y,119.7f), new(588,1,.6f), Cream );
        }
        foreach ( int x in new[] { -193,393 } )
        {
            Part( "Ceramic dado", new(x,-1000,24), new(2,988,48), Cream );
            Part( "Black trim", new(x,-1000,48), new(4,988,3), Ink );
        }
        for ( int y = -580; y >= -1420; y -= 120 )
        {
            Part( "Window frame", new(-193,y,82), new(2,118,65), Ink );
            Part( "Daylight pane", new(-191,y,82), new(2,112,59), new(.54f,.79f,.92f) );
            Part( "Mullion", new(-189,y,82), new(2,2,60), Steel );
            Part( "Sill", new(-189,y,51), new(9,118,2), Cream );
        }
        foreach ( int x in new[] { -70,180 } )
        for ( int y = -610; y >= -1410; y -= 200 )
        {
            Part( "Pendant stem", new(x,y,111), new(1,1,18), Ink );
            Part( "Brass socket", new(x,y,102), new(6,6,5), Gold );
            Part( "Opal globe", new(x,y,94), new(19,19,17), new(3,2.5f,1.65f), round:true );
            var light = Node( "Warm light", new(x,y,83) ).Components.Create<PointLight>();
            light.Radius = 235;
            light.LightColor = new Color(1,.79f,.55f) * 2;
            light.Shadows = false;
        }
        rear = Part( "Rear slider", new(-92,-1500,45), new(72,3,90), Steel, true );
        foreach ( int sign in new[] {-1,1} )
        {
            Part( "Inset pane", new(0,sign*2,10), new(63,1,61), new(.42f,.61f,.67f), false, rear );
            Part( "Push bar", new(0,sign*4,-5), new(65,3,2), Ink, false, rear );
        }
        Part( "Exit light", new(-92,-1493,104), new(42,2,16), Red );
        Label( "EXIT", new(-92,-1491,104), 12 );
        Part( "Rear landing", new(-92,-1575,-4), new(204,150,8), Steel, true );
        foreach ( int x in new[] {-192,8} )
            Part( "Parapet", new(x,-1575,23), new(4,150,46), Ink, true );
        Part( "Parapet", new(-92,-1648,23), new(204,4,46), Ink, true );
    }

    void BuildBar()
    {
        fixtureParent = bar;
        Part( "Enamel counter", new(0,0,19), new(650,30,38), Ink, true );
        Part( "Stone top", new(0,0,39), new(656,36,2), Cream, true );
        Part( "Chrome rim", new(0,18,38), new(656,2,2), Steel );
        Part( "Foot rail", new(0,22,8), new(640,2,2), Steel );
        for ( int x = -280; x <= 280; x += 56 )
        {
            if ( System.Math.Abs(x) <= 56 ) continue;
            Part( "Pedestal", new(x,39,14), new(4,4,28), Steel, true );
            Part( "Stool base", new(x,39,1), new(18,18,2), Ink, round:true );
            Part( "Vinyl stool", new(x,39,28), new(18,18,5), Red, true, round:true );
            Part( "Chair back", new(x,48,36), new(15,2,16), Ink, true );
        }
        Part( "Menu board", new(0,-138,85), new(530,6,54), Ink );
        Label( "STACK    /    HAMBURGERS     $5", new(0,-134,85), 27 );
        for ( int x = -240; x <= 240; x += 120 )
        {
            Part( "Grill station", new(x,-110,18), new(112,54,36), Steel, true );
            Part( "Griddle", new(x,-110,37), new(109,50,2), Ink );
            for ( int i = -2; i <= 2; i++ )
                Part( "Dial", new(x+i*18,-82,30), new(5,3,5), Red, round:true );
        }
        Person( -40,-34,90,false,true,0 );
        Person( 40,-34,90,false,false,1 );
        Part( "Register", new(-40,4,45), new(24,18,10), Ink, true );
        drawer = Part( "Cash drawer", new(-40,4,42), new(22,16,1), Steel );
        Part( "Drawer front", new(0,8,1), new(23,1,4), Ink, false, drawer );
        cash = Node( "Banknotes", new(0,2,1), drawer );
        foreach ( int x in new[] { -7,0,7 } )
        {
            Part( "Bills", new(x,0,0), new(5,9,1), new(.18f,.62f,.28f), false, cash );
            Part( "Band", new(x,0,.55f), new(5,2,.2f), Cream, false, cash );
        }
        Part( "Till display", new(-40,5,56), new(38,3,13), Ink, true );
        tillLabel = Label( "", new(-40,7,56), 3.5f );
        Part( "Order display", new(40,-5,52), new(47,4,24), Ink, true );
        orderLabel = Label( "", new(40,-2,52), 3.5f );
        Part( "Pickup tray", new(40,9,40.5f), new(24,14,1), Red, true );
        fixtureParent = null;
        UpdateSigns();
    }

    void Person( int x, int y, int yaw, bool seated, bool woman, int variant )
    {
        var npc = Node( seated ? "Customer" : fixtureParent is null ? "Standing customer" : "Cashier", new(x,y,0) );
        npc.LocalRotation = Rotation.FromYaw( yaw );
        DinerOutfit.Dress( npc, seated, woman, variant );
        var body = npc.Components.Create<BoxCollider>();
        body.Scale = new(16,17,seated ? 52 : 65);
        body.Center = Vector3.Up * body.Scale.z / 2;
    }

    void Booth( int x, int y, int index )
    {
        Part( "Pedestal", new(x,y,14), new(9,9,28), Steel, true );
        Part( "Table", new(x,y,29), new(58,32,2), Cream, true );
        foreach ( int side in new[] { -1, 1 } )
        {
            Part( "Bench", new(x,y+side*34,8), new(60,23,16), Cream, true );
            Part( "Cushion", new(x,y+side*34,17), new(60,23,3), Red, true );
            Part( "Backrest", new(x,y+side*47,21), new(60,5,42), Cream, true );
            Part( "Piping", new(x,y+side*47,42), new(60,5,1), Cream );
            Part( "Vinyl insert", new(x,y+side*44,30), new(56,3,20), Red );
            Person( x+side*10,y+side*33,-side*90,true,side == (index%2 == 0 ? 1 : -1),index );
            Burger( new(x+side*10,y+side*9,30), false );
        }
    }

    GameObject Burger( Vector3 pos, bool carry )
    {
        var food = Node( "Hamburger", pos + Vector3.Up * 2 );
        void Layer( string name, float z, float width, float height, Color color )
            => Part( name, new(0,0,z), new(width,width,height), color, false, food, true );
        Layer( "Bun", -1.4f, 5, 1.2f, Gold );
        Layer( "Beef", -.65f, 5.3f, 1, new(.3f,.11f,.045f) );
        Layer( "Lettuce", -.1f, 5.6f, .5f, new(.32f,.75f,.1f) );
        Layer( "Tomato", .2f, 5, .5f, Red );
        Layer( "Crown", 1, 5, 2, Gold );
        if ( carry )
        {
            food.Components.Create<BoxCollider>().Scale = new(5,5,4);
            var body = food.Components.Create<Rigidbody>();
            body.MassOverride = .3f;
            food.Components.Create<Grabbable>().Body = body;
        }
        return food;
    }

    void UpdateSigns()
    {
        tillLabel.Text = !open ? "E  OPEN TILL" : tillBalance > 0 ? $"E  TAKE ${tillBalance}" : "E  CLOSE";
        orderLabel.Text = $"E  BURGER  $5\nWALLET  ${wallet}";
    }

    protected override void OnUpdate()
    {
        if ( !player.IsValid() ) player = Scene.GetAllComponents<Walking>().FirstOrDefault( w => !w.Guest );
        if ( !player.IsValid() || !player.Rig.Hips.IsValid() ) return;
        var p = player.Rig.Hips.WorldPosition.WithZ( 0 );
        bool near = System.MathF.Abs( p.x - 100 ) < 100 && System.MathF.Abs( p.y + 500 ) < 110;
        door.LocalPosition = door.LocalPosition.WithX( door.LocalPosition.x.Approach( near ? 240 : 100, Time.Delta * 205 ) );
        bool atExit = System.MathF.Abs( p.x + 92 ) < 65 && System.MathF.Abs( p.y + 1500 ) < 90;
        rear.LocalPosition = rear.LocalPosition.WithX( rear.LocalPosition.x.Approach( atExit ? -16 : -92, Time.Delta * 170 ) );
        p = bar.WorldTransform.PointToLocal( p );
        var pickupPoint = bar.WorldTransform.PointToWorld( Pickup );
        drawer.LocalPosition = drawer.LocalPosition.WithY( drawer.LocalPosition.y.Approach( open ? 20 : 4, Time.Delta * 60 ) );
        if ( waitingForPickup && (!order.IsValid() || order.WorldPosition.Distance( pickupPoint ) >= 8) )
        {
            waitingForPickup = false;
            UpdateSigns();
        }
        if ( !Input.Pressed( "Use" ) || p.y < 18 ) return;
        if ( p.Distance( new(-40,18,0) ) < 39 )
        {
            if ( open && tillBalance > 0 )
            {
                if ( drawer.LocalPosition.y < 19 ) return;
                wallet += tillBalance;
                tillBalance = 0;
                cash.Enabled = false;
            }
            else open = !open;
        }
        else if ( p.Distance( new(40,18,0) ) < 39 )
        {
            if ( waitingForPickup )
            {
                orderLabel.Text = "PICK UP ORDER";
                return;
            }
            if ( wallet < 5 ) { orderLabel.Text = "NEED $5"; return; }
            order = Burger( pickupPoint, true );
            waitingForPickup = true;
            wallet -= 5;
            tillBalance += 5;
            cash.Enabled = true;
        }
        UpdateSigns();
    }
}
