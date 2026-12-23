namespace CampusMarket.Models
{
    public enum FreeformRequestType { Role, Listing };
    public class FreeformRequest
    {
        public FreeformRequestType Type { get; set; } = FreeformRequestType.Listing;
        public RoleRequest? RoleRequest { get; set; }
        public Listing? Listing { get; set; }
    }
}
