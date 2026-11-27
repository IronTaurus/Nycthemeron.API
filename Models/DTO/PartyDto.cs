namespace Nycthemeron.API.Models
{
    public class PartyDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int? GameMasterUserId { get; set; }
        public string? GameMasterUserName { get; set; }
        public List<PartyMemberDto> PartyMembers { get; set; } = new();
    }

    public class PartyMemberDto
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string? UserName { get; set; }
        public bool IsGameMaster { get; set; }
        public List<int> CharacterIds { get; set; } = new();
    }

    public class PartyCreateDto
    {
        public string Name { get; set; } = string.Empty;
        public int? GameMasterUserId { get; set; }
    }
}
