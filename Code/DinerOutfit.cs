// Fixed poses use the walker's mesh tools without spawning another physics rig.
// Garment coordinates are relative to the pelvis, with +X facing the table.
internal static class DinerOutfit
{
    public static void Dress( GameObject npc, bool seated, bool woman, int variant )
    {
        var cut = new Tailor();
        Color skin = variant % 3 == 0 ? new(.74f,.49f,.36f) :
            variant % 3 == 1 ? new(.57f,.33f,.23f) : new(.82f,.59f,.44f);
        if ( woman )
        {
            new DinerWoman().Build( npc, seated, skin, variant );
            return;
        }
        Color leather = new(.11f,.08f,.07f), brass = new(.88f,.64f,.33f);
        Color cloth = (variant % 3) switch
        {
            0 => new(.095f,.115f,.16f), 1 => new(.19f,.31f,.32f), _ => new(.41f,.16f,.13f)
        };
        Color bottom = new(.29f,.39f,.5f);
        float hip = seated ? 22 : 37;
        var body = new GameObject( true, "Tailored outfit" ) { Parent = npc };
        body.LocalPosition = Vector3.Up * hip;
        body.LocalRotation = Rotation.Identity;
        var head = new GameObject( true, "Head" ) { Parent = body };
        head.LocalPosition = new(0,0,27);
        head.LocalRotation = Rotation.FromYaw( (variant % 3 - 1)*9 );
        WalkerOutfit.DrawPortrait( cut, head, skin, leather );

        cut.Round( skin,16,new(16,2.5f,2.6f),new(23,2.3f,2.4f) );
        cut.Round( bottom,20,new(-4,4,6.6f),new(0,5,7),new(3,4.5f,6.6f) );
        cut.Round( cloth,20,new(2,4.6f,6.8f),new(4,5.25f,7.6f),new(8,4.9f,7.3f),
            new(14,5.4f,8.4f),new(17,4.7f,8.6f),new(20,3,3.2f) );
        float waist = 7;
        float front = 5;
        cut.Tube( leather,new(2.6f,front,waist),new(4.1f,front,waist) );
        cut.Panel( brass,new(front+.1f,-1,2.7f),new(front+.1f,1,2.7f),new(front+.1f,1,4),new(front+.1f,-1,4) );
        foreach ( int side in new[] {-1,1} )
        {
            float arm = side * (9);
            float leg = side * (3.6f);
            float knee = seated ? 16 : 0;
            float bend = seated ? -1 : -17;
            float floor = -hip;
            float shoulder = 18;
            cut.Panel( cloth*.83f,new(2.8f,side*1,shoulder+2),new(1,side*4,shoulder+1),
                new(5,side*3,shoulder-3),new(5.6f,side*.45f,shoulder-4) );
            cut.Tube( cloth,new(5,2,2,1,arm),new(10,2.25f,2.1f,0,arm),
                new(shoulder-2,2.7f,2.4f,0,arm),new(shoulder,1.7f,1.5f,0,arm*.86f) );
            cut.Tube( cloth*.87f,new(5,2.2f,2.25f,1,arm),new(7,2.35f,2.28f,1,arm) );
            if ( seated )
            {
                cut.Profile( skin,arm,1.5f,new(0,5),new(13,8.5f),new(14,10.6f),new(1,8) );
                cut.Tube( skin,new(8.2f,2.5f,1.4f,15,arm),new(10.6f,2.6f,1.4f,15,arm) );
            }
            else
                cut.Tube( skin,new(-8,1.4f,1,3,arm),new(-4,1.9f,1.45f,2,arm),new(6,2,1.8f,1,arm) );

            if ( seated )
                cut.Profile( bottom*.95f,leg,3.2f,
                    new(-3,-3.5f),new(17,-3.5f),new(18,1),new(1,3.4f) );
            else
                cut.Tube( bottom,new(-19,2.6f,2.5f,0,leg),new(-8,3.5f,3.3f,0,leg),new(0,4,3.5f,0,leg) );
            cut.Tube( bottom,new(floor+2,2,1.8f,knee,leg),
                new(bend-6,2.7f,2.5f,knee-.7f,leg),new(bend+1,2.45f,2.4f,knee,leg) );
            cut.Tube( leather,
                new(floor+.2f,4.8f,2,knee+2,leg),new(floor+2,5,2.2f,knee+2,leg),new(floor+3.5f,2.5f,2,knee,leg) );
        }
        cut.AttachTo( body, "Clothing", Vector3.One );
    }
}
