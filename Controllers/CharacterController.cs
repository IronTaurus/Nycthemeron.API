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
    public class CharactersController : ControllerBase
    {
        private readonly GameDbContext _context;

        public CharactersController(GameDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<CharacterSheetDto>>> GetCharacters()
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");
            if (userId == 0)
                return Unauthorized("Invalid user token");

                // Check if the logged-in user is an Admin
                var isAdmin = User.IsInRole("Admin");

            var charactersQuery = _context.CharacterSheets
                .Include(c => c.Agility)
                .Include(c => c.Body)
                .Include(c => c.Mind)
                .Include(c => c.Mystic)
                .Include(c => c.Presence)
                .Include(c => c.Inventory)
                    .ThenInclude(i => i.Items)
                .Include(c => c.PartyMember)
                    .ThenInclude(pm => pm.Party)
                .Include(c => c.Cards)
                .Include(c => c.Talents)
                .AsQueryable();

            var characters = isAdmin
                ? await charactersQuery.ToListAsync()
                : await charactersQuery.Where(c => c.UserId == userId).ToListAsync();

            return Ok(characters.Select(MapCharacterToDto));
        }

        [HttpPost]
        public async Task<ActionResult<CharacterSheetDto>> CreateCharacter([FromBody] CharacterSheetCreateDto dto)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");
            if (userId == 0)
                return Unauthorized("Invalid user token");

            var user = await _context.Users
                .Include(u => u.Characters)
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null)
                return Unauthorized("User not found");

            if (string.IsNullOrWhiteSpace(dto.Name))
                return BadRequest("Character name is required.");

            var inventory = new Inventory();
            var character = new CharacterSheet
            {
                UserId = userId,
                Name = dto.Name,
                Age = dto.Age,
                Race = dto.Race,
                Sex = dto.Sex,
                MaxHitpoints = dto.MaxHitpoints,
                CurrentHitpoints = dto.CurrentHitpoints,
                TempHitpoints = dto.TempHitpoints,
                BaseArmor = dto.BaseArmor,
                CurrentArmor = dto.CurrentArmor,
                MagicalArmor = dto.MagicalArmor,
                BaseSpirit = dto.BaseSpirit,
                CurrentSpirit = dto.CurrentSpirit,
                Movement = 0,
                Initiative = 0,
                TalentPoints = dto.TalentPoints,
                Agility = dto.Agility == null ? new CharacterAttribute { Title = "Agility", Value = 0, Aspiration = 0 } : new CharacterAttribute { Title = dto.Agility.Title ?? "Agility", Value = dto.Agility.Value, Aspiration = dto.Agility.Aspiration },
                Body = dto.Body == null ? new CharacterAttribute { Title = "Body", Value = 0, Aspiration = 0 } : new CharacterAttribute { Title = dto.Body.Title ?? "Body", Value = dto.Body.Value, Aspiration = dto.Body.Aspiration },
                Mind = dto.Mind == null ? new CharacterAttribute { Title = "Mind", Value = 0, Aspiration = 0 } : new CharacterAttribute { Title = dto.Mind.Title ?? "Mind", Value = dto.Mind.Value, Aspiration = dto.Mind.Aspiration },
                Mystic = dto.Mystic == null ? new CharacterAttribute { Title = "Mystic", Value = 0, Aspiration = 0 } : new CharacterAttribute { Title = dto.Mystic.Title ?? "Mystic", Value = dto.Mystic.Value, Aspiration = dto.Mystic.Aspiration },
                Presence = dto.Presence == null ? new CharacterAttribute { Title = "Presence", Value = 0, Aspiration = 0 } : new CharacterAttribute { Title = dto.Presence.Title ?? "Presence", Value = dto.Presence.Value, Aspiration = dto.Presence.Aspiration },
                Inventory = inventory
            };

            if (dto.PartyId.HasValue)
            {
                var party = await _context.Parties
                    .Include(p => p.PartyMembers)
                    .FirstOrDefaultAsync(p => p.Id == dto.PartyId.Value);

                if (party == null)
                    return BadRequest("Party not found.");

                var partyMember = await _context.PartyMembers
                    .FirstOrDefaultAsync(pm => pm.PartyId == party.Id && pm.UserId == userId);

                if (partyMember == null)
                {
                    partyMember = new PartyMember
                    {
                        PartyId = party.Id,
                        UserId = userId,
                        IsGameMaster = false
                    };
                    _context.PartyMembers.Add(partyMember);
                    await _context.SaveChangesAsync();
                }

                character.PartyMemberId = partyMember.Id;
            }

            inventory.CharacterSheet = character;
            _context.CharacterSheets.Add(character);
            await _context.SaveChangesAsync();

            return Ok(MapCharacterToDto(character));
        }

        private static CharacterSheetDto MapCharacterToDto(CharacterSheet c)
        {
            CharacterAttributeDto MapAttribute(CharacterAttribute attr) => new()
            {
                Title = attr.Title,
                Value = attr.Value,
                Aspiration = attr.Aspiration
            };

            ItemDto MapItemToDto(Item i) => i switch
            {
                Weapon w => new WeaponDto
                {
                    Id = w.Id,
                    Title = w.Title,
                    Notes = w.Notes,
                    IsEquipped = w.IsEquipped,
                    EquippedSlot = w.EquippedSlot,
                    ItemType = "Weapon",
                    Type = w.Type,
                    Damage = w.Damage,
                    Range = w.Range,
                    InitativeMod = w.InitativeMod,
                    MovementMod = w.MovementMod,
                    Grip = w.Grip,
                    WeightClass = w.WeightClass,
                    ReloadPenalty = w.ReloadPenalty,
                    DamageTypes = w.DamageTypes,
                    Penalties = w.Penalties,
                    Effects = w.Effects
                },
                Armor a => new ArmorDto
                {
                    Id = a.Id,
                    Title = a.Title,
                    Notes = a.Notes,
                    IsEquipped = a.IsEquipped,
                    EquippedSlot = a.EquippedSlot,
                    ItemType = "Armor",
                    ArmorValue = a.ArmorValue,
                    Initative = a.Initative,
                    Resistances = a.Resistances,
                    Penalties = a.Penalties,
                    Effects = a.Effects
                },
                Other o => new OtherDto
                {
                    Id = o.Id,
                    Title = o.Title,
                    Notes = o.Notes,
                    IsEquipped = o.IsEquipped,
                    EquippedSlot = o.EquippedSlot,
                    ItemType = "Other",
                    Quantity = o.Quantity
                },
                Container co => new ContainerDto
                {
                    Id = co.Id,
                    Title = co.Title,
                    Notes = co.Notes,
                    IsEquipped = co.IsEquipped,
                    EquippedSlot = co.EquippedSlot,
                    ItemType = "Container",
                    ContainedItems = co.ContainingItems?.Select(MapItemToDto).ToList() ?? new List<ItemDto>()
                },
                Accessory ac => new AccessoryDto
                {
                    Id = ac.Id,
                    Title = ac.Title,
                    Notes = ac.Notes,
                    IsEquipped = ac.IsEquipped,
                    EquippedSlot = ac.EquippedSlot,
                    ItemType = "Accessory",
                    Effects = ac.Effects
                },
                _ => throw new InvalidOperationException($"Unknown item type: {i.GetType().Name}")
            };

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
                Agility = MapAttribute(c.Agility),
                Body = MapAttribute(c.Body),
                Mind = MapAttribute(c.Mind),
                Mystic = MapAttribute(c.Mystic),
                Presence = MapAttribute(c.Presence),
                PartyId = c.PartyMember?.PartyId,
                Talents = c.Talents.Select(t => new TalentDto
                {
                    Id = t.Id,
                    Title = t.Title,
                    Cost = t.Cost,
                    Description = t.Description
                }).ToList(),
                Cards = c.Cards.Select(card => new CardDto
                {
                    Id = card.Id,
                    MainClass = card.MainClass,
                    SubClass = card.SubClass,
                    Tier = card.Tier,
                    Charges = card.Charges,
                    SunTitle = card.SunTitle,
                    SunAbilityType = card.SunAbilityType,
                    SunActionTypes = card.SunActionTypes,
                    SunRequirements = card.SunRequirements,
                    SunRuleText = card.SunRuleText,
                    SunSpiritCost = card.SunSpiritCost,
                    MoonTitle = card.MoonTitle,
                    MoonAbilityType = card.MoonAbilityType,
                    MoonActionTypes = card.MoonActionTypes,
                    MoonRequirements = card.MoonRequirements,
                    MoonRuleText = card.MoonRuleText,
                    MoonSpiritCost = card.MoonSpiritCost
                }).ToList(),
                Inventory = new InventoryDto
                {
                    Id = c.Inventory.Id,
                    Items = c.Inventory.Items?.Select(MapItemToDto).ToList() ?? new List<ItemDto>(),
                    MainHandId = c.Inventory.MainHandId,
                    OffHandId = c.Inventory.OffHandId,
                    EquippedArmorId = c.Inventory.EquippedArmorId
                }
            };
        }
    }
}