namespace Nycthemeron.API.Models
{
    public class Party
    {
        public int Id { get; set; }
        public string? Name { get; set; }
        public List<PartyMember> PartyMembers { get; set; } = new();
        
        // The Game Master of the Party (references a User)
        public int? GameMasterUserId { get; set; }
        public User? GameMasterUser { get; set; }
    }
}