using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nycthemeron.API.Data;
using Nycthemeron.API.Models;
using System.Security.Claims;

namespace Nycthemeron.API.Controllers
{
    [ApiController]
    [Route("[controller]")]
    [Authorize]
    public class PartyController : ControllerBase
    {
        private readonly GameDbContext _context;

        public PartyController(GameDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<PartyDto>>> GetParties()
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");
            if (userId == 0)
                return Unauthorized("Invalid user token");

            var parties = await _context.Parties
                .Include(p => p.GameMasterUser)
                .Include(p => p.PartyMembers)
                    .ThenInclude(pm => pm.User)
                .OrderBy(p => p.Id)
                .ToListAsync();

            var isAdmin = User.IsInRole("Admin");
            if (!isAdmin)
            {
                parties = parties
                    .Where(p => p.GameMasterUserId == userId || p.PartyMembers.Any(pm => pm.UserId == userId))
                    .ToList();
            }

            var partyDtos = new List<PartyDto>();
            foreach (var party in parties)
            {
                partyDtos.Add(await MapPartyToDtoAsync(party));
            }

            return Ok(partyDtos);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<PartyDto>> GetParty(int id)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");
            if (userId == 0)
                return Unauthorized("Invalid user token");

            var party = await _context.Parties
                .Include(p => p.GameMasterUser)
                .Include(p => p.PartyMembers)
                    .ThenInclude(pm => pm.User)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (party == null)
                return NotFound();

            var isAdmin = User.IsInRole("Admin");
            if (!isAdmin && party.GameMasterUserId != userId && !party.PartyMembers.Any(pm => pm.UserId == userId))
                return Forbid();

            return Ok(await MapPartyToDtoAsync(party));
        }

        [HttpPost]
        public async Task<ActionResult<PartyDto>> CreateParty([FromBody] PartyCreateDto dto)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");
            if (userId == 0)
                return Unauthorized("Invalid user token");

            if (string.IsNullOrWhiteSpace(dto.Name))
                return BadRequest("Party name is required.");

            var gameMasterUserId = dto.GameMasterUserId ?? userId;
            var gameMaster = await _context.Users.FindAsync(gameMasterUserId);
            if (gameMaster == null)
                return BadRequest("Game master user not found.");

            var party = new Party
            {
                Name = dto.Name,
                GameMasterUserId = gameMasterUserId
            };

            _context.Parties.Add(party);
            await _context.SaveChangesAsync();

            var gmMember = new PartyMember
            {
                PartyId = party.Id,
                UserId = gameMasterUserId,
                IsGameMaster = true
            };
            _context.PartyMembers.Add(gmMember);
            await _context.SaveChangesAsync();

            return Ok(await MapPartyToDtoAsync(party));
        }

        [HttpPost("{partyId}/members")]
        public async Task<ActionResult<PartyMemberDto>> AddMemberToParty(int partyId, [FromBody] AddPartyMemberDto dto)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");
            if (userId == 0)
                return Unauthorized("Invalid user token");

            var party = await _context.Parties
                .Include(p => p.PartyMembers)
                .FirstOrDefaultAsync(p => p.Id == partyId);

            if (party == null)
                return NotFound();

            var isAdmin = User.IsInRole("Admin");
            if (!isAdmin && party.GameMasterUserId != userId)
                return Forbid();

            var memberUser = await _context.Users.FindAsync(dto.UserId);
            if (memberUser == null)
                return BadRequest("User not found.");

            var existingMember = await _context.PartyMembers
                .FirstOrDefaultAsync(pm => pm.PartyId == partyId && pm.UserId == dto.UserId);

            if (existingMember != null)
                return Ok(MapMemberToDto(existingMember));

            var member = new PartyMember
            {
                PartyId = party.Id,
                UserId = dto.UserId,
                IsGameMaster = false
            };

            _context.PartyMembers.Add(member);
            await _context.SaveChangesAsync();

            return Ok(MapMemberToDto(member));
        }

        [HttpPost("{partyId}/characters")]
        public async Task<ActionResult<CharacterSheetDto>> AddCharacterToParty(int partyId, [FromBody] PartyCharacterCreateDto dto)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");
            if (userId == 0)
                return Unauthorized("Invalid user token");

            var party = await _context.Parties
                .Include(p => p.PartyMembers)
                .FirstOrDefaultAsync(p => p.Id == partyId);

            if (party == null)
                return NotFound();

            var isAdmin = User.IsInRole("Admin");
            if (!isAdmin && party.GameMasterUserId != userId && !party.PartyMembers.Any(pm => pm.UserId == userId))
                return Forbid();

            var character = await _context.CharacterSheets
                .Include(c => c.PartyMember)
                .FirstOrDefaultAsync(c => c.Id == dto.CharacterId);

            if (character == null)
                return BadRequest("Character not found.");

            if (character.UserId != dto.UserId)
                return BadRequest("Character does not belong to the specified user.");

            var member = await _context.PartyMembers
                .FirstOrDefaultAsync(pm => pm.PartyId == partyId && pm.UserId == dto.UserId);

            if (member == null)
            {
                member = new PartyMember
                {
                    PartyId = partyId,
                    UserId = dto.UserId,
                    IsGameMaster = false
                };
                _context.PartyMembers.Add(member);
                await _context.SaveChangesAsync();
            }

            character.PartyMemberId = member.Id;
            await _context.SaveChangesAsync();

            return Ok(MapCharacterToDto(character));
        }

        private async Task<PartyDto> MapPartyToDtoAsync(Party party)
        {
            var characterLookup = await _context.CharacterSheets
                .Where(c => c.PartyMemberId.HasValue && c.PartyMemberId.Value != 0)
                .GroupBy(c => c.PartyMemberId!.Value)
                .Select(g => new { PartyMemberId = g.Key, CharacterIds = g.Select(c => c.Id).ToList() })
                .ToDictionaryAsync(x => x.PartyMemberId, x => x.CharacterIds);

            return new PartyDto
            {
                Id = party.Id,
                Name = party.Name ?? string.Empty,
                GameMasterUserId = party.GameMasterUserId,
                GameMasterUserName = party.GameMasterUser?.UserName,
                PartyMembers = party.PartyMembers.Select(member => new PartyMemberDto
                {
                    Id = member.Id,
                    UserId = member.UserId,
                    UserName = member.User?.UserName,
                    IsGameMaster = member.IsGameMaster,
                    CharacterIds = characterLookup.TryGetValue(member.Id, out var ids) ? ids : new List<int>()
                }).ToList()
            };
        }

        private static PartyMemberDto MapMemberToDto(PartyMember member, List<int>? characterIds = null)
        {
            return new PartyMemberDto
            {
                Id = member.Id,
                UserId = member.UserId,
                UserName = member.User?.UserName,
                IsGameMaster = member.IsGameMaster,
                CharacterIds = characterIds ?? new List<int>()
            };
        }

        private static CharacterSheetDto MapCharacterToDto(CharacterSheet c)
        {
            return new CharacterSheetDto
            {
                Id = c.Id,
                Name = c.Name,
                Age = c.Age,
                Race = c.Race,
                Sex = c.Sex,
                MaxHitpoints = c.MaxHitpoints,
                CurrentHitpoints = c.CurrentHitpoints,
                TempHitpoints = c.TempHitpoints,
                BaseArmor = c.BaseArmor,
                CurrentArmor = c.CurrentArmor,
                MagicalArmor = c.MagicalArmor,
                BaseSpirit = c.BaseSpirit,
                CurrentSpirit = c.CurrentSpirit,
                Movement = c.Movement,
                Initiative = c.Initiative,
                TalentPoints = c.TalentPoints,
                PartyId = c.PartyMember?.PartyId,
                Agility = new CharacterAttributeDto
                {
                    Title = c.Agility.Title,
                    Value = c.Agility.Value,
                    Aspiration = c.Agility.Aspiration
                },
                Body = new CharacterAttributeDto
                {
                    Title = c.Body.Title,
                    Value = c.Body.Value,
                    Aspiration = c.Body.Aspiration
                },
                Mind = new CharacterAttributeDto
                {
                    Title = c.Mind.Title,
                    Value = c.Mind.Value,
                    Aspiration = c.Mind.Aspiration
                },
                Mystic = new CharacterAttributeDto
                {
                    Title = c.Mystic.Title,
                    Value = c.Mystic.Value,
                    Aspiration = c.Mystic.Aspiration
                },
                Presence = new CharacterAttributeDto
                {
                    Title = c.Presence.Title,
                    Value = c.Presence.Value,
                    Aspiration = c.Presence.Aspiration
                },
                Talents = new List<TalentDto>(),
                Cards = new List<CardDto>(),
                Inventory = new InventoryDto
                {
                    Id = c.Inventory?.Id ?? 0,
                    Items = new List<ItemDto>()
                }
            };
        }
    }

    public class AddPartyMemberDto
    {
        public int UserId { get; set; }
    }

    public class PartyCharacterCreateDto
    {
        public int UserId { get; set; }
        public int CharacterId { get; set; }
    }
}
