namespace Billiards.EditorTools
{
    /// <summary>What makes two tables look different, apart from their dimensions and materials.</summary>
    public sealed class TableStyle
    {
        /// <summary>Bronze corners, brass rings and black pockets.</summary>
        public static readonly TableStyle Pool = new TableStyle
        {
            Corner = Swatch.Casting,
            CornerReach = 0.105f,
            CornerRise = 0.0012f,
            Collar = Swatch.Leather,
            FittingsSubmesh = TableArt.TrimSubmesh,
            HasSights = true
        };

        /// <summary>The pool table in the background: brass rings and sights would be thinner than a pixel there.</summary>
        public static readonly TableStyle DistantPool = new TableStyle
        {
            Corner = Swatch.Casting,
            CornerReach = 0.105f,
            CornerRise = 0.0012f,
            Collar = Swatch.Leather,
            HasRoundCollar = true,
            FittingsSubmesh = TableArt.MatteSubmesh
        };

        /// <summary>Tan leather around the pockets, white nets, turned legs and no marks on the rails.</summary>
        public static readonly TableStyle Snooker = new TableStyle
        {
            Corner = Swatch.PocketPlate,
            CornerReach = 0.085f,
            Collar = Swatch.PocketPlate,
            HasRoundCollar = true,
            FittingsSubmesh = TableArt.MatteSubmesh,
            HasNets = true,
            HasTurnedLegs = true
        };

        private TableStyle() { }

        public Swatch Corner { get; private set; }

        /// <summary>How far a corner piece reaches along the rail, from the centre of the pocket.</summary>
        public float CornerReach { get; private set; }

        /// <summary>How far a corner piece stands proud of the wood.</summary>
        public float CornerRise { get; private set; }

        /// <summary>Leather around the pockets, either one round roll or flatter with a brass edge.</summary>
        public Swatch Collar { get; private set; }
        public bool HasRoundCollar { get; private set; }

        /// <summary>Polished metal or dull leather.</summary>
        public int FittingsSubmesh { get; private set; }

        public bool HasSights { get; private set; }
        public bool HasNets { get; private set; }
        public bool HasTurnedLegs { get; private set; }
    }
}
